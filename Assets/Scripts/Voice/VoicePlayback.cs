// Uzak oyuncunun sesini kafasındaki 3D AudioSource'tan çalar: jitter tamponu (~100 ms), 2–25 m düşüş, duvar arkasında boğuk ses.
// Konuşan hayalet + dinleyen canlı ise low-pass + yankı (GDD 8). OnAudioFilterRead ile sabit "1" klibi çarpılır → Unity 3D konumlandırması korunur.
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Voice
{
    [RequireComponent(typeof(AudioSource))]
    public class VoicePlayback : MonoBehaviour
    {
        static readonly HashSet<ulong> s_Muted = new HashSet<ulong>();
        /// <summary>Oyuncu bazlı yerel susturma (Tab listesi).</summary>
        public static void SetMuted(ulong clientId, bool muted) { if (muted) s_Muted.Add(clientId); else s_Muted.Remove(clientId); }
        public static bool IsMuted(ulong clientId) => s_Muted.Contains(clientId);

        /// <summary>[A-LİSTESİ] Taban kazanç: ilk 2 kişilik testte ses çok kısıktı (~+8 dB). Yumuşak sınırlayıcı patlamayı önler.</summary>
        public const float BaseGain = 2.5f;
        const float LimiterKnee = 0.6f;

        // [A-LİSTESİ] Yankı kapısı: şu an hoparlörden duyulan uzak ses seviyesi (yaklaşık, mesafe dahil).
        // VoiceCapture bunu kullanarak hoparlörden mikrofona sızan sesi geri göndermez (karşı tarafın kendi sesini duyması).
        static float s_RemoteLevel, s_RemoteLevelTime = -10f;
        /// <summary>Son ~0.35 sn içinde hoparlörden çalınan en yüksek uzak ses seviyesi (0-1).</summary>
        public static float RecentRemoteLevel => Time.unscaledTime - s_RemoteLevelTime < 0.35f ? s_RemoteLevel : 0f;
        static void ReportRemoteLevel(float lvl)
        {
            float now = Time.unscaledTime;
            if (now - s_RemoteLevelTime >= 0.35f || lvl > s_RemoteLevel) { s_RemoteLevel = lvl; s_RemoteLevelTime = now; }
        }

        /// <summary>Yumuşak dizli sınırlayıcı: |x| ≤ diz → doğrusal, üstü tanh ile 1'e asimptotik.</summary>
        static float SoftLimit(float x)
        {
            float a = x < 0f ? -x : x;
            if (a <= LimiterKnee) return x;
            float y = LimiterKnee + (1f - LimiterKnee) * (float)System.Math.Tanh((a - LimiterKnee) / (1f - LimiterKnee));
            return x < 0f ? -y : y;
        }

        [Tooltip("Codec örnekleme hızı. 0 = GameBalance.voiceCodecRate")]
        [SerializeField] int codecRateOverride = 0;
        [Tooltip("Duvar arkası kontrolü aralığı (sn)")]
        [SerializeField] float occlusionInterval = 0.25f;

        PlayerController m_Controller;
        AudioSource m_Source;
        AudioLowPassFilter m_LowPass;
        AudioEchoFilter m_Echo;

        // Ses iş parçacığı ile paylaşılan halka tampon
        readonly object m_Lock = new object();
        float[] m_Ring;
        int m_Write, m_Read, m_Count;
        bool m_Buffering = true;
        int m_JitterSamples, m_MaxSamples, m_CodecRate, m_OutRate;
        double m_Frac;
        float m_LastSample;
        volatile float m_Level;
        volatile float m_Gain = 1f;
        volatile bool m_IsLocal;
        float[] m_Decode = new float[1024];
        float m_OcclusionTimer;
        bool m_Occluded;
        float m_MouthLevel;
        float m_LastPacketTime = -10f;
        bool m_Ready;

        /// <summary>Ağız animasyonu için 0-1 seviye.</summary>
        public float MouthLevel => m_MouthLevel;
        /// <summary>Son 0.3 sn içinde ses paketi geldi mi?</summary>
        public bool IsReceiving => Time.time - m_LastPacketTime < 0.3f;
        public PlayerController Speaker => m_Controller;

        void Awake()
        {
            m_Controller = GetComponentInParent<PlayerController>();
            m_Source = GetComponent<AudioSource>();
            var b = GameBalance.Current;
            m_CodecRate = codecRateOverride > 0 ? codecRateOverride : b.voiceCodecRate;
            m_OutRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            m_JitterSamples = Mathf.Max(80, m_CodecRate * b.voiceJitterMs / 1000);
            m_MaxSamples = m_CodecRate * 2; // 2 sn
            m_Ring = new float[m_MaxSamples];

            m_LowPass = GetComponent<AudioLowPassFilter>();
            if (m_LowPass == null) m_LowPass = gameObject.AddComponent<AudioLowPassFilter>();
            m_Echo = GetComponent<AudioEchoFilter>();
            if (m_Echo == null) m_Echo = gameObject.AddComponent<AudioEchoFilter>();
            m_LowPass.enabled = false;
            m_Echo.enabled = false;
            m_Echo.delay = 140f; m_Echo.decayRatio = 0.4f; m_Echo.wetMix = 0.55f; m_Echo.dryMix = 1f;

            SetupSource(b);
        }

        void SetupSource(GameBalance b)
        {
            m_Source.playOnAwake = false;
            m_Source.loop = true;
            m_Source.spatialBlend = 1f;
            m_Source.dopplerLevel = 0f;
            m_Source.spread = 0f;
            m_Source.minDistance = b.voiceMinDistance;
            m_Source.maxDistance = b.voiceMaxDistance;
            m_Source.rolloffMode = AudioRolloffMode.Custom;
            m_Source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, BuildRolloff(b.voiceMinDistance, b.voiceMaxDistance));
            m_Source.priority = 32;
            // Sabit 1.0 klibi: OnAudioFilterRead'de ses örnekleriyle çarpılır (3D kazanç ve pan korunur)
            int len = m_OutRate;
            var clip = AudioClip.Create("VoiceCarrier", len, 1, m_OutRate, false);
            var ones = new float[len];
            for (int i = 0; i < len; i++) ones[i] = 1f;
            clip.SetData(ones, 0);
            m_Source.clip = clip;
        }

        /// <summary>Logaritmik (min/d) düşüş, maxDistance'ta 0'a iner.</summary>
        static AnimationCurve BuildRolloff(float min, float max)
        {
            var keys = new List<Keyframe>();
            min = Mathf.Max(0.1f, min); max = Mathf.Max(min + 0.5f, max);
            keys.Add(new Keyframe(0f, 1f));
            const int steps = 14;
            for (int i = 0; i <= steps; i++)
            {
                float d = Mathf.Lerp(min, max, i / (float)steps);
                float v = Mathf.Clamp01(min / d);
                float edge = Mathf.Clamp01((max - d) / (max * 0.25f)); // son %25'te sıfıra yumuşak in
                keys.Add(new Keyframe(d / max, v * edge));
            }
            var c = new AnimationCurve(keys.ToArray());
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        void Start()
        {
            m_Ready = true;
        }

        void Update()
        {
            if (m_Controller == null || !m_Controller.IsSpawned) return;
            m_IsLocal = m_Controller.IsOwner;
            if (m_Controller.IsOwner)
            {
                // Yerel oyuncunun kendi sesi ASLA yerelde çalınmaz (kendini duyma yok)
                if (m_Source.isPlaying) m_Source.Stop();
                lock (m_Lock) { m_Count = 0; m_Read = m_Write = 0; m_Buffering = true; }
                m_MouthLevel = 0f;
                return;
            }
            if (!m_Source.isPlaying && m_Ready) m_Source.Play();

            bool muted = IsMuted(m_Controller.OwnerClientId);
            m_Gain = muted ? 0f : GameSettings.VoiceVolume * BaseGain;
            m_Source.volume = 1f; // ses seviyesi m_Gain ile (ayar 0-1 × BaseGain) uygulanır, sınırlayıcıdan geçer

            // Hayalet sesi / duvar arkası
            var local = PlayerController.Local;
            bool ghostFx = m_Controller.IsGhost && local != null && !local.IsGhost;
            m_OcclusionTimer -= Time.deltaTime;
            if (m_OcclusionTimer <= 0f)
            {
                m_OcclusionTimer = occlusionInterval;
                m_Occluded = false;
                var cam = local != null && local.Look != null ? local.Look.LookOrigin : (Camera.main != null ? Camera.main.transform.position : transform.position);
                Vector3 to = transform.position - cam;
                float d = to.magnitude;
                if (d > 0.5f && d < GameBalance.Current.voiceMaxDistance)
                    m_Occluded = Physics.Raycast(cam, to / d, d - 0.4f, Layers.OcclusionMask, QueryTriggerInteraction.Ignore);
            }
            var b = GameBalance.Current;
            bool lp = ghostFx || m_Occluded;
            if (m_LowPass.enabled != lp) m_LowPass.enabled = lp;
            if (lp) m_LowPass.cutoffFrequency = ghostFx ? (m_Occluded ? b.ghostVoiceLowpass * 0.7f : b.ghostVoiceLowpass) : b.occludedVoiceLowpass;
            if (m_Echo.enabled != ghostFx) m_Echo.enabled = ghostFx;

            float target = m_Level;
            if (!muted && IsReceiving)
            {
                // Hoparlörden çıkan yaklaşık seviye (mesafe düşüşü dahil) → yankı kapısı
                float dist = local != null ? Vector3.Distance(local.transform.position, transform.position) : 0f;
                float roll = Mathf.Clamp01(b.voiceMinDistance / Mathf.Max(b.voiceMinDistance, dist));
                ReportRemoteLevel(Mathf.Min(1f, m_Level * m_Gain) * roll * GameSettings.MasterVolume);
            }
            m_MouthLevel = Mathf.Lerp(m_MouthLevel, target, 1f - Mathf.Exp(-20f * Time.deltaTime));
            if (!IsReceiving) m_MouthLevel = Mathf.Lerp(m_MouthLevel, 0f, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        /// <summary>VoiceNetwork çağırır: μ-law çerçeveyi çöz ve tampona yaz (ana iş parçacığı).</summary>
        public void PushEncoded(byte[] data, int offset, int count, ushort seq)
        {
            if (m_Controller != null && m_Controller.IsOwner) return;
            if (m_Decode.Length < count) m_Decode = new float[count];
            int n = VoiceCodec.Decode(data, offset, count, m_Decode);
            m_LastPacketTime = Time.time;
            lock (m_Lock)
            {
                // Çok gerideysek (tampon şiştiyse) eskiyi at → gecikme birikmesin
                int limit = m_JitterSamples * 4;
                if (m_Count + n > limit)
                {
                    int drop = m_Count + n - m_JitterSamples * 2;
                    drop = Mathf.Min(drop, m_Count);
                    m_Read = (m_Read + drop) % m_MaxSamples;
                    m_Count -= drop;
                }
                for (int i = 0; i < n; i++)
                {
                    m_Ring[m_Write] = m_Decode[i];
                    m_Write = (m_Write + 1) % m_MaxSamples;
                }
                m_Count = Mathf.Min(m_MaxSamples, m_Count + n);
            }
        }

        // Ses iş parçacığı
        void OnAudioFilterRead(float[] data, int channels)
        {
            if (m_Ring == null || channels <= 0) return;
            if (m_IsLocal) { System.Array.Clear(data, 0, data.Length); m_Level = 0f; return; }
            float gain = m_Gain;
            double step = (double)m_CodecRate / m_OutRate;
            int frames = data.Length / channels;
            double sumSq = 0;
            lock (m_Lock)
            {
                if (m_Buffering && m_Count >= m_JitterSamples) m_Buffering = false;
                for (int f = 0; f < frames; f++)
                {
                    float s = 0f;
                    if (!m_Buffering && m_Count > 1)
                    {
                        float a = m_Ring[m_Read];
                        float bnext = m_Ring[(m_Read + 1) % m_MaxSamples];
                        s = a + (bnext - a) * (float)m_Frac;
                        m_Frac += step;
                        while (m_Frac >= 1.0 && m_Count > 1)
                        {
                            m_Frac -= 1.0;
                            m_Read = (m_Read + 1) % m_MaxSamples;
                            m_Count--;
                        }
                        m_LastSample = s;
                    }
                    else
                    {
                        if (!m_Buffering) m_Buffering = true; // alt akış → yeniden tamponla
                        m_LastSample *= 0.95f; // tıkırtısız sönüm
                        s = m_LastSample;
                    }
                    sumSq += s * s;
                    float v = SoftLimit(s * gain);
                    int baseIdx = f * channels;
                    for (int c = 0; c < channels; c++) data[baseIdx + c] *= v;
                }
            }
            m_Level = frames > 0 ? Mathf.Sqrt((float)(sumSq / frames)) : 0f;
        }

        void OnDisable()
        {
            lock (m_Lock) { m_Count = 0; m_Read = m_Write = 0; m_Buffering = true; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Muted.Clear(); s_RemoteLevel = 0f; s_RemoteLevelTime = -10f; }
    }
}
