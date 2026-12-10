// Split from SettingsPanel.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Voice;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>Menüde (oyuncu yokken) mikrofon seviyesini ölçer ve 3 sn kaydedip geri çalar. Oyundayken VoiceCapture kullanılır.</summary>
    public static class MicTester
    {
        static AudioClip s_Monitor, s_Record;
        static string s_Device;
        static float[] s_Buf = new float[320];
        static GameObject s_Host;
        static AudioSource s_Source;
        static float s_RecordEnd;
        public static bool IsRecording => s_Record != null && Time.unscaledTime < s_RecordEnd;
        public static bool IsPlaying => s_Source != null && s_Source.isPlaying;

        public static float Level
        {
            get
            {
                Pump();
                var clip = s_Monitor;
                if (clip == null) return 0f;
                int pos = Microphone.GetPosition(s_Device);
                if (pos < s_Buf.Length) return 0f;
                try { clip.GetData(s_Buf, pos - s_Buf.Length); } catch { return 0f; }
                float sum = 0f; foreach (var f in s_Buf) sum += f * f;
                return Mathf.Sqrt(sum / s_Buf.Length) * 1.5f;
            }
        }

        static string Dev(string d) => string.IsNullOrEmpty(d) ? null : d;

        public static void StartMonitor(string device)
        {
            if (Application.isBatchMode || VoiceCapture.Devices.Length == 0) return;
            if (s_Monitor != null && s_Device == Dev(device)) return;
            StopMonitor();
            s_Device = Dev(device);
            try { s_Monitor = Microphone.Start(s_Device, true, 1, 16000); } catch { s_Monitor = null; }
        }

        public static void StopMonitor()
        {
            if (s_Monitor != null) { try { Microphone.End(s_Device); } catch { } }
            s_Monitor = null;
        }

        public static void Restart() { if (s_Monitor != null) { var d = GameSettings.MicDevice; StopMonitor(); StartMonitor(d); } }

        public static void RecordAndPlay(string device)
        {
            if (VoiceCapture.Devices.Length == 0) return;
            bool hadMonitor = s_Monitor != null;
            StopMonitor();
            s_Device = Dev(device);
            try { s_Record = Microphone.Start(s_Device, false, 3, 16000); } catch { s_Record = null; return; }
            s_RecordEnd = Time.unscaledTime + 3.05f;
            s_ResumeMonitor = hadMonitor;
            EnsureHost();
        }

        static bool s_ResumeMonitor;

        static void EnsureHost()
        {
            if (s_Host != null) return;
            s_Host = new GameObject("MicTester") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(s_Host);
            s_Source = s_Host.AddComponent<AudioSource>();
            s_Source.spatialBlend = 0f; s_Source.playOnAwake = false;
            s_Host.AddComponent<MicTesterPump>();
        }

        /// <summary>Kayıt bitince çal.</summary>
        public static void Pump()
        {
            if (s_Record != null && Time.unscaledTime >= s_RecordEnd)
            {
                try { Microphone.End(s_Device); } catch { }
                if (s_Source != null) { s_Source.clip = s_Record; s_Source.volume = Mathf.Clamp01(AudioManager.GetVolume(SoundCategory.Voice)); s_Source.Play(); }
                s_Record = null;
                if (s_ResumeMonitor) { s_ResumeMonitor = false; StartMonitor(GameSettings.MicDevice); }
            }
        }
    }
}
