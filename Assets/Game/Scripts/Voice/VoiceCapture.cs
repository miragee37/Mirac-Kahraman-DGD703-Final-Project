// Mikrofon yakalama (yalnızca yerel oyuncuda): 16 kHz mono, 20 ms çerçeveler, bas-konuş (V) veya açık mikrofon (eşik + bekleme).
// Çerçeveleri VoiceCodec ile kodlayıp VoiceNetwork'e verir; PlayerController.IsTalking'i günceller. Mikrofon yoksa sessizce devre dışı kalır.
using System;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Voice
{
    public class VoiceCapture : MonoBehaviour
    {
        /// <summary>Yerel oyuncunun yakalayıcısı (yoksa null).</summary>
        public static VoiceCapture Local { get; private set; }
        /// <summary>Ses kartı/mikrofon durumu değişti (UI ayarlar ekranı için).</summary>
        public static event Action<string> OnStatusChanged;
        /// <summary>Kendini sustur (UI).</summary>
        public static bool SelfMuted;

        [Tooltip("Mikrofon kayıt tampon uzunluğu (sn)")]
        [SerializeField] int clipSeconds = 1;
        [Tooltip("Mikrofon kazancı (çarpan)")]
        [SerializeField] float inputGain = 1.5f;
        [Tooltip("Yankı kapısı: uzak ses çalarken mikrofon seviyesi (uzak seviye × bu oran) altındaysa yankı say")]
        [SerializeField] float echoGateRatio = 0.6f;
        [Tooltip("Yankı sayılan çerçevelerin kazancı (bas-konuş)")]
        [SerializeField] float echoDuck = 0.2f;

        PlayerController m_Controller;
        AudioClip m_Clip;
        string m_Device;
        int m_DeviceRate;
        int m_LastPos;
        bool m_Running;
        float[] m_Read = new float[256];
        float[] m_Resampled = new float[8192];
        float[] m_Accum = new float[16000];
        int m_AccumCount;
        float[] m_Frame;
        byte[] m_Encoded;
        float m_Hangover;
        float m_RestartTimer;
        bool m_SettingsDirty;
        ushort m_Seq;

        public bool HasMicrophone { get; private set; }
        public bool IsRunning => m_Running;
        public string DeviceName => string.IsNullOrEmpty(m_Device) ? Loc.T("voice.default") : m_Device;
        /// <summary>Şu an ses gönderiliyor mu?</summary>
        public bool IsTransmitting { get; private set; }
        /// <summary>Son çerçevenin RMS seviyesi (0-1), ayarlar ekranındaki seviye göstergesi için.</summary>
        public float Level { get; private set; }
        public string Status { get; private set; } = "";

        void Awake() { m_Controller = GetComponentInParent<PlayerController>(); }

        void OnEnable() { GameSettings.OnChanged += HandleSettingsChanged; }

        void OnDisable()
        {
            GameSettings.OnChanged -= HandleSettingsChanged;
            StopMic();
            if (Local == this) Local = null;
            SetTalking(false);
        }

        void HandleSettingsChanged() { m_SettingsDirty = true; }

        static string[] SafeDevices()
        {
            try { return Microphone.devices ?? new string[0]; } catch { return new string[0]; }
        }

        /// <summary>Kullanılabilir mikrofon adları.</summary>
        public static string[] Devices => SafeDevices();

        void StartMic()
        {
            StopMic();
            if (FenerUtil.HasArg("-nomic") || Application.isBatchMode) { SetStatus(Loc.T("voice.off")); HasMicrophone = false; return; }
            var devices = SafeDevices();
            if (devices.Length == 0) { HasMicrophone = false; SetStatus(Loc.T("ui.SetMicNone")); return; }
            string wanted = GameSettings.MicDevice;
            m_Device = null;
            if (!string.IsNullOrEmpty(wanted)) foreach (var d in devices) if (d == wanted) m_Device = d;
            var b = GameBalance.Current;
            int rate = b.voiceCaptureRate;
            try
            {
                Microphone.GetDeviceCaps(m_Device, out int minF, out int maxF);
                if (minF != 0 || maxF != 0) rate = Mathf.Clamp(rate, minF, maxF == 0 ? 48000 : maxF);
                m_Clip = Microphone.Start(m_Device, true, Mathf.Max(1, clipSeconds), rate);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FENER] Mikrofon başlatılamadı: " + e.Message);
                m_Clip = null;
            }
            if (m_Clip == null) { HasMicrophone = false; SetStatus(Loc.T("voice.openFailed")); return; }
            HasMicrophone = true;
            m_DeviceRate = m_Clip.frequency;
            m_LastPos = 0;
            m_AccumCount = 0;
            m_Running = true;
            int frameSamples = b.VoiceCaptureFrameSamples;
            m_Frame = new float[frameSamples];
            m_Encoded = new byte[Mathf.Max(64, b.VoiceCodecFrameSamples + 8)];
            SetStatus(Loc.F("voice.device", DeviceName));
        }

        void StopMic()
        {
            if (m_Running)
            {
                try { Microphone.End(m_Device); } catch { }
            }
            m_Running = false;
            m_Clip = null;
            IsTransmitting = false;
        }

        void SetStatus(string s) { Status = s; OnStatusChanged?.Invoke(s); }

        void Update()
        {
            if (m_Controller == null || !m_Controller.IsSpawned || !m_Controller.IsOwner)
            {
                if (m_Running) StopMic();
                return;
            }
            Local = this;
            if (!m_Running)
            {
                m_RestartTimer -= Time.unscaledDeltaTime;
                if (m_RestartTimer <= 0f || m_SettingsDirty) { m_RestartTimer = 5f; m_SettingsDirty = false; StartMic(); }
                if (!m_Running) { Level = 0f; SetTalking(false); return; }
            }
            if (m_SettingsDirty)
            {
                m_SettingsDirty = false;
                if (GameSettings.MicDevice != (m_Device ?? "")) { StartMic(); if (!m_Running) return; }
            }
            if (!Microphone.IsRecording(m_Device)) { StopMic(); m_RestartTimer = 2f; return; }
            ReadMic();
        }

        void ReadMic()
        {
            int pos = Microphone.GetPosition(m_Device);
            int len = m_Clip.samples;
            int avail = pos - m_LastPos;
            if (avail < 0) avail += len;
            if (avail <= 0) return;
            if (avail > len / 2) { m_LastPos = pos; return; } // donma sonrası çok geride kaldı → atla
            // GetData dizinin tamamını okur → sabit boyutlu parçalarla oku (artan kısım sonraki kareye kalır)
            int chunk = m_Read.Length;
            while (avail >= chunk)
            {
                m_Clip.GetData(m_Read, m_LastPos);
                m_LastPos = (m_LastPos + chunk) % len;
                avail -= chunk;
                Append(m_Read, chunk);
            }
            ProcessFrames();
        }

        void Append(float[] buf, int n)
        {
            int target = GameBalance.Current.voiceCaptureRate;
            float[] src = buf; int count = n;
            if (m_DeviceRate != target)
            {
                if (m_Resampled.Length < n * 4) m_Resampled = new float[n * 4];
                count = VoiceCodec.Resample(buf, n, m_DeviceRate, target, m_Resampled);
                src = m_Resampled;
            }
            if (m_AccumCount + count > m_Accum.Length) m_AccumCount = 0; // taşma: at
            Array.Copy(src, 0, m_Accum, m_AccumCount, count);
            m_AccumCount += count;
        }

        void ProcessFrames()
        {
            var b = GameBalance.Current;
            int fs = m_Frame.Length;
            int offset = 0;
            while (m_AccumCount - offset >= fs)
            {
                for (int i = 0; i < fs; i++) m_Frame[i] = Mathf.Clamp(m_Accum[offset + i] * inputGain, -1f, 1f);
                offset += fs;
                float rms = VoiceCodec.Rms(m_Frame, 0, fs);
                Level = rms;

                // [A-LİSTESİ] Yankı kapısı: hoparlörden çalan uzak ses mikrofona sızıp konuşana geri gitmesin
                // (2 kişilik testte "kendi sesimi duyuyorum" şikâyeti). Uzak ses çalarken açık mikrofon eşiği yükselir;
                // bas-konuşta ise uzak sesten zayıf kalan (yankı olması muhtemel) çerçeveler kısılır.
                float remote = VoicePlayback.RecentRemoteLevel;
                float echoFloor = remote * echoGateRatio;
                bool likelyEcho = remote > 0.002f && rms < echoFloor;

                bool transmit;
                if (SelfMuted) transmit = false;
                else if (GameSettings.PushToTalk) transmit = GameInput.PushToTalkHeld;
                else
                {
                    if (rms >= Mathf.Max(GameSettings.MicThreshold, echoFloor)) m_Hangover = b.voiceHangoverSeconds;
                    else m_Hangover -= b.voiceFrameMs / 1000f;
                    transmit = m_Hangover > 0f;
                }
                IsTransmitting = transmit;
                SetTalking(transmit && rms > 0.004f);
                if (!transmit) continue;
                if (likelyEcho) for (int i = 0; i < fs; i++) m_Frame[i] *= echoDuck;

                int bytes = VoiceCodec.Encode(m_Frame, fs, b.voiceCaptureRate, b.voiceCodecRate, m_Encoded);
                VoiceNetwork.SendLocalFrame(m_Encoded, bytes, m_Seq++);
            }
            if (offset > 0)
            {
                int rem = m_AccumCount - offset;
                if (rem > 0) Array.Copy(m_Accum, offset, m_Accum, 0, rem);
                m_AccumCount = rem;
            }
        }

        void SetTalking(bool t)
        {
            if (m_Controller != null && m_Controller.IsSpawned && m_Controller.IsOwner) m_Controller.SetTalkingLocal(t);
        }

        void OnApplicationFocus(bool focus)
        {
            // Bas-konuşta odak kaybında iletimi kes
            if (!focus && GameSettings.PushToTalk) { IsTransmitting = false; SetTalking(false); }
        }
    }
}
