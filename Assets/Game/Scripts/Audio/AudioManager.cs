// Merkezi ses yöneticisi: havuzlanmış AudioSource'lar, 3D/2D/UI çalma, objeye bağlı (takipli) döngüler,
// kategori ses seviyeleri (PlayerPrefs) ve Netcode üzerinden "fener_sfx" adlı mesajla ağ yayını (PlayNet).
// MainMenu sahnesine Assets/Game/Prefabs/Audio/AudioManager.prefab'ı koyun; sahneler arası yaşar.
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Audio
{
    /// <summary>PlayAttached'ın döndürdüğü tutamaç; StopHandle ile durdurulur.</summary>
    public struct SoundHandle
    {
        internal int index;
        internal int gen;
        public bool IsValid => gen != 0;
        public static readonly SoundHandle None = default;
        public bool IsPlaying => AudioManager.IsPlaying(this);
        public void Stop(float fade = 0.08f) => AudioManager.StopHandle(this, fade);
    }

    [DefaultExecutionOrder(-500)]
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour
    {
        public const string NetMessageName = "fener_sfx";
        public const string KeyMaster = "vol_master", KeySfx = "vol_sfx", KeyMusic = "vol_music", KeyVoice = "vol_voice", KeyUI = "vol_ui";

        public static AudioManager Instance { get; private set; }
        /// <summary>Ses seviyesi değişince tetiklenir (VoicePlayback vb. dinleyebilir).</summary>
        public static event Action VolumesChanged;

        [SerializeField, Tooltip("Ses kütüphanesi (Assets/Game/Settings/SfxLibrary.asset)")] SfxLibrary library;
        [SerializeField, Tooltip("Havuzdaki AudioSource sayısı")] int poolSize = 32;
        [SerializeField, Tooltip("Editörde bilinmeyen id için bir kez uyarı yaz")] bool logUnknownIds = true;

        public SfxLibrary Library { get => library; set { library = value; if (library) library.Invalidate(); } }

        sealed class Voice
        {
            public AudioSource src;
            public int gen;
            public string id;
            public Transform follow;
            public bool hadFollow;
            public SoundCategory cat;
            public float baseVol;
            public float fade = 1f;       // 0..1 çarpan
            public float fadeSpeed;       // >0 ise sönüp duracak
            public float startTime;
            public bool loop;
            public bool Busy => gen != 0 && (src.isPlaying || loop);
        }

        Voice[] voices;
        int genCounter;
        static bool quitting;
        CustomMessagingManager registeredCmm;
        readonly List<ulong> sendTargets = new List<ulong>(8);
#if UNITY_EDITOR
        static readonly HashSet<string> warned = new HashSet<string>();
#endif

        // ------------------------------------------------------------------ volumes
        // [POLISH] Varsayılanlar: müzik efektlerin altında kalsın. Kayıtlı PlayerPrefs değeri olan oyuncu kendi değerini korur.
        // Ambiyansın ayrı kaydırıcısı yok: efekt seviyesi × AmbienceMix (0.85 × 0.82 ≈ 0.70).
        public const float DefaultSfx = 0.85f, DefaultMusic = 0.55f, AmbienceMix = 0.82f;
        static bool volLoaded;
        static float vMaster = 1, vSfx = 1, vMusic = 1, vVoice = 1, vUI = 1;

        static void LoadVolumes()
        {
            if (volLoaded) return;
            volLoaded = true;
            vMaster = PlayerPrefs.GetFloat(KeyMaster, Fener.Core.GameSettings.DefaultMaster);
            vSfx = PlayerPrefs.GetFloat(KeySfx, DefaultSfx);
            vMusic = PlayerPrefs.GetFloat(KeyMusic, DefaultMusic);
            vVoice = PlayerPrefs.GetFloat(KeyVoice, 1f);
            vUI = PlayerPrefs.GetFloat(KeyUI, 1f);
            AudioListener.volume = Mathf.Clamp01(vMaster);
        }

        /// <summary>Kategori seviyesi (0..1). Ana ses (master) AudioListener.volume ile ayrıca uygulanır.
        /// Ambiyans "vol_sfx" ayarını kullanır.</summary>
        public static float GetVolume(SoundCategory c)
        {
            LoadVolumes();
            switch (c)
            {
                case SoundCategory.Music: return vMusic;
                case SoundCategory.Voice: return vVoice;
                case SoundCategory.UI: return vUI;
                case SoundCategory.Ambience: return vSfx * AmbienceMix;
                default: return vSfx;
            }
        }
        public static float MasterVolume { get { LoadVolumes(); return vMaster; } }

        public static void SetVolume(SoundCategory c, float v)
        {
            LoadVolumes();
            v = Mathf.Clamp01(v);
            switch (c)
            {
                case SoundCategory.Music: vMusic = v; PlayerPrefs.SetFloat(KeyMusic, v); break;
                case SoundCategory.Voice: vVoice = v; PlayerPrefs.SetFloat(KeyVoice, v); break;
                case SoundCategory.UI: vUI = v; PlayerPrefs.SetFloat(KeyUI, v); break;
                default: vSfx = v; PlayerPrefs.SetFloat(KeySfx, v); break;
            }
            ApplyVolumes();
        }
        public static void SetMasterVolume(float v)
        {
            LoadVolumes();
            vMaster = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(KeyMaster, vMaster);
            AudioListener.volume = vMaster;
            ApplyVolumes();
        }
        public static void SetSfxVolume(float v) => SetVolume(SoundCategory.Sfx, v);
        public static void SetMusicVolume(float v) => SetVolume(SoundCategory.Music, v);
        public static void SetVoiceVolume(float v) => SetVolume(SoundCategory.Voice, v);
        public static void SetUIVolume(float v) => SetVolume(SoundCategory.UI, v);

        static void ApplyVolumes()
        {
            if (Instance != null) Instance.RefreshAllVolumes();
            VolumesChanged?.Invoke();
        }

        // ------------------------------------------------------------------ lifecycle
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null; quitting = false; volLoaded = false; VolumesChanged = null;
#if UNITY_EDITOR
            warned.Clear();
#endif
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (transform.parent != null) transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            LoadVolumes();
            BuildPool();
            HookCoreBridge();
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            UnregisterNet();
            Instance = null;
        }

        void OnApplicationQuit() { quitting = true; }

        void BuildPool()
        {
            voices = new Voice[Mathf.Max(4, poolSize)];
            for (int i = 0; i < voices.Length; i++)
            {
                var go = new GameObject("Voice_" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.dopplerLevel = 0f;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.spread = 0f;
                voices[i] = new Voice { src = s };
            }
        }

        /// <summary>Fener.Core.Sfx köprüsü: Core'un statik delegelerini bu yöneticiye bağlar.</summary>
        static void HookCoreBridge()
        {
            Fener.Core.Sfx.PlayHandler = (id, p, v, pi) => Play(id, p, v, pi);
            Fener.Core.Sfx.PlayNetHandler = (id, p) => PlayNet(id, p);
            Fener.Core.Sfx.PlayUIHandler = id => PlayUI(id);
        }

        /// <summary>Örnek yoksa (ör. Island sahnesi doğrudan oynatıldıysa) editörde prefab'dan otomatik oluşturur.</summary>
        static AudioManager Get()
        {
            if (Instance != null) return Instance;
            if (quitting || !Application.isPlaying) return null;
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Audio/AudioManager.prefab");
            if (prefab != null) { var go = Instantiate(prefab); go.name = "AudioManager (auto)"; }
            else
            {
                var lib = UnityEditor.AssetDatabase.LoadAssetAtPath<SfxLibrary>("Assets/Game/Settings/SfxLibrary.asset");
                if (lib != null) { var go = new GameObject("AudioManager (auto)"); go.AddComponent<AudioManager>().library = lib; }
            }
#endif
            return Instance;
        }

        // ------------------------------------------------------------------ public static API
        /// <summary>3D (kütüphanedeki spatialBlend'e göre) yerel ses çalar.</summary>
        public static void Play(string id, Vector3 pos, float vol = 1f, float pitch = 1f)
        {
            var m = Get(); if (m == null) return;
            m.PlayInternal(id, pos, null, vol, pitch, false, false);
        }
        /// <summary>2D arayüz sesi.</summary>
        public static void PlayUI(string id)
        {
            var m = Get(); if (m == null) return;
            m.PlayInternal(id, Vector3.zero, null, 1f, 1f, true, false);
        }
        /// <summary>2D (konumsuz) ses, seviye ve perde ile.</summary>
        public static SoundHandle Play2D(string id, float vol = 1f, float pitch = 1f, bool loop = false)
        {
            var m = Get(); if (m == null) return SoundHandle.None;
            return m.PlayInternal(id, Vector3.zero, null, vol, pitch, true, loop);
        }
        /// <summary>Bir Transform'u takip eden ses (ör. fişek cızırtısı, hortlak fısıltısı). StopHandle ile durdurun.</summary>
        public static SoundHandle PlayAttached(string id, Transform t, bool loop, float vol = 1f, float pitch = 1f)
        {
            var m = Get(); if (m == null) return SoundHandle.None;
            return m.PlayInternal(id, t != null ? t.position : Vector3.zero, t, vol, pitch, false, loop);
        }
        public static void StopHandle(SoundHandle h, float fade = 0.08f)
        {
            var m = Instance; if (m == null || !h.IsValid) return;
            var v = m.Resolve(h); if (v == null) return;
            if (fade <= 0.001f) m.Release(v);
            else v.fadeSpeed = 1f / fade;
        }
        public static bool IsPlaying(SoundHandle h)
        {
            var m = Instance; if (m == null || !h.IsValid) return false;
            var v = m.Resolve(h);
            return v != null && v.src.isPlaying && v.fadeSpeed <= 0f;
        }
        public static void SetHandleVolume(SoundHandle h, float vol)
        {
            var m = Instance; if (m == null) return;
            var v = m.Resolve(h); if (v == null) return;
            if (m.library != null && m.library.TryGet(v.id, out var e)) v.baseVol = e.volume * vol;
            m.ApplyVolume(v);
        }
        public static void SetHandlePitch(SoundHandle h, float pitch)
        {
            var m = Instance; if (m == null) return;
            var v = m.Resolve(h); if (v != null) v.src.pitch = pitch;
        }
        /// <summary>Ses id'si kütüphanede var mı?</summary>
        public static bool HasSound(string id) { var m = Get(); return m != null && m.library != null && m.library.Has(id); }

        /// <summary>Zemine göre adım sesi (FootstepSurface bileşenine bakar; yoksa kum).</summary>
        public static void PlayFootstep(Vector3 pos, Collider ground, float vol = 1f)
        {
            Play(FootstepSurface.GetFootstepId(ground), pos, vol);
        }

        /// <summary>Ağ sesi: sunucuda çağrılırsa herkese, istemcide çağrılırsa sunucu üzerinden herkese yayınlanır.
        /// Ağ yoksa yerel çalar. Çağıran taraf sesi hemen yerelde duyar.</summary>
        public static void PlayNet(string id, Vector3 pos) => PlayNet(id, pos, 1f);
        public static void PlayNet(string id, Vector3 pos, float vol)
        {
            var nm = NetworkManager.Singleton;
            var m = Get();
            if (nm == null || !nm.IsListening || m == null)
            {
                Play(id, pos, vol);
                return;
            }
            m.EnsureNet();
            if (nm.IsServer)
            {
                if (nm.IsHost || !Application.isBatchMode) m.PlayInternal(id, pos, null, vol, 1f, false, false);
                m.Broadcast(id, pos, vol, ulong.MaxValue);
            }
            else
            {
                m.PlayInternal(id, pos, null, vol, 1f, false, false);
                m.SendToServer(id, pos, vol);
            }
        }

        // ------------------------------------------------------------------ core
        SoundHandle PlayInternal(string id, Vector3 pos, Transform follow, float vol, float pitch, bool twoD, bool loop)
        {
            if (string.IsNullOrEmpty(id) || voices == null) return SoundHandle.None;
            if (library == null || !library.TryGet(id, out var e))
            {
#if UNITY_EDITOR
                if (logUnknownIds && id != null && warned.Add(id))
                    Debug.LogWarning("[Audio] Bilinmeyen ses id'si: '" + id + "' (sessizce atlanıyor)");
#endif
                return SoundHandle.None;
            }
            var clip = library.PickClip(e);
            if (clip == null) return SoundHandle.None;

            var v = Acquire(e);
            var s = v.src;
            s.Stop();
            s.clip = clip;
            s.loop = loop;
            s.spatialBlend = twoD ? 0f : e.spatialBlend;
            s.minDistance = Mathf.Max(0.01f, e.minDistance);
            s.maxDistance = Mathf.Max(s.minDistance + 0.01f, e.maxDistance);
            s.pitch = Mathf.Clamp(pitch * (1f + UnityEngine.Random.Range(-e.pitchRandom, e.pitchRandom)), 0.05f, 3f);
            s.ignoreListenerPause = e.category == SoundCategory.UI;
            s.transform.position = follow != null ? follow.position : pos;
            v.id = e.id;
            v.cat = e.category;
            v.baseVol = e.volume * vol;
            v.fade = 1f;
            v.fadeSpeed = 0f;
            v.follow = follow;
            v.hadFollow = follow != null;
            v.loop = loop;
            v.startTime = Time.unscaledTime;
            v.gen = ++genCounter;
            if (genCounter == int.MaxValue) genCounter = 1;
            ApplyVolume(v);
            s.Play();
            return new SoundHandle { index = Array.IndexOf(voices, v), gen = v.gen };
        }

        Voice Acquire(SfxEntry e)
        {
            // Aynı sesin kopya sınırı
            if (e.maxInstances > 0)
            {
                int count = 0; Voice oldestSame = null;
                foreach (var v in voices)
                {
                    if (!v.Busy || v.id != e.id || v.loop) continue;
                    count++;
                    if (oldestSame == null || v.startTime < oldestSame.startTime) oldestSame = v;
                }
                if (count >= e.maxInstances && oldestSame != null) return oldestSame;
            }
            Voice oldest = null, oldestAny = null;
            foreach (var v in voices)
            {
                if (!v.Busy) return v;
                if (!v.loop && (oldest == null || v.startTime < oldest.startTime)) oldest = v;
                if (oldestAny == null || v.startTime < oldestAny.startTime) oldestAny = v;
            }
            return oldest ?? oldestAny;
        }

        Voice Resolve(SoundHandle h)
        {
            if (voices == null || h.index < 0 || h.index >= voices.Length) return null;
            var v = voices[h.index];
            return v.gen == h.gen ? v : null;
        }

        void Release(Voice v)
        {
            v.src.Stop();
            v.src.clip = null;
            v.gen = 0; v.follow = null; v.hadFollow = false; v.loop = false; v.fadeSpeed = 0f; v.id = null;
        }

        void ApplyVolume(Voice v)
        {
            v.src.volume = Mathf.Clamp01(v.baseVol * v.fade * GetVolume(v.cat));
        }

        void RefreshAllVolumes()
        {
            if (voices == null) return;
            foreach (var v in voices) if (v.gen != 0) ApplyVolume(v);
        }

        void Update()
        {
            PollNet();
            if (voices == null) return;
            float dt = Time.unscaledDeltaTime;
            foreach (var v in voices)
            {
                if (v.gen == 0) continue;
                if (v.hadFollow)
                {
                    if (v.follow != null) v.src.transform.position = v.follow.position;
                    else if (v.loop) { v.fadeSpeed = Mathf.Max(v.fadeSpeed, 10f); v.hadFollow = false; }
                }
                if (v.fadeSpeed > 0f)
                {
                    v.fade -= v.fadeSpeed * dt;
                    if (v.fade <= 0f) { Release(v); continue; }
                    ApplyVolume(v);
                }
                if (!v.loop && !v.src.isPlaying && Time.unscaledTime - v.startTime > 0.05f && !AudioListener.pause) Release(v);
            }
        }

        // ------------------------------------------------------------------ network
        void PollNet()
        {
            var nm = NetworkManager.Singleton;
            CustomMessagingManager cmm = null;
            if (nm != null && nm.IsListening) cmm = nm.CustomMessagingManager;
            if (cmm == registeredCmm) return;
            UnregisterNet();
            registeredCmm = cmm;
            if (cmm != null)
            {
                try { cmm.RegisterNamedMessageHandler(NetMessageName, OnNetMessage); }
                catch (Exception ex) { Debug.LogWarning("[Audio] fener_sfx kaydı başarısız: " + ex.Message); registeredCmm = null; }
            }
        }

        void EnsureNet() => PollNet();

        void UnregisterNet()
        {
            if (registeredCmm == null) return;
            try { registeredCmm.UnregisterNamedMessageHandler(NetMessageName); } catch { }
            registeredCmm = null;
        }

        void OnNetMessage(ulong sender, FastBufferReader reader)
        {
            string id; Vector3 pos; float vol;
            try
            {
                reader.ReadValueSafe(out id, true);
                reader.ReadValueSafe(out pos);
                reader.ReadValueSafe(out vol);
            }
            catch (Exception ex) { Debug.LogWarning("[Audio] fener_sfx okunamadı: " + ex.Message); return; }

            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer)
            {
                if (sender == NetworkManager.ServerClientId) return; // kendi mesajımız
                if (nm.IsHost || !Application.isBatchMode) PlayInternal(id, pos, null, vol, 1f, false, false);
                Broadcast(id, pos, vol, sender);
            }
            else
            {
                PlayInternal(id, pos, null, vol, 1f, false, false);
            }
        }

        void Broadcast(string id, Vector3 pos, float vol, ulong exclude)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || registeredCmm == null || id == null) return;
            sendTargets.Clear();
            foreach (var c in nm.ConnectedClientsIds)
                if (c != NetworkManager.ServerClientId && c != exclude && c != nm.LocalClientId) sendTargets.Add(c);
            if (sendTargets.Count == 0) return;
            using (var w = new FastBufferWriter(32 + id.Length, Allocator.Temp))
            {
                if (!Write(w, id, pos, vol)) return;
                try { registeredCmm.SendNamedMessage(NetMessageName, sendTargets, w, NetworkDelivery.Reliable); }
                catch (Exception ex) { Debug.LogWarning("[Audio] fener_sfx gönderilemedi: " + ex.Message); }
            }
        }

        void SendToServer(string id, Vector3 pos, float vol)
        {
            if (registeredCmm == null || id == null) return;
            using (var w = new FastBufferWriter(32 + id.Length, Allocator.Temp))
            {
                if (!Write(w, id, pos, vol)) return;
                try { registeredCmm.SendNamedMessage(NetMessageName, NetworkManager.ServerClientId, w, NetworkDelivery.Reliable); }
                catch (Exception ex) { Debug.LogWarning("[Audio] fener_sfx gönderilemedi: " + ex.Message); }
            }
        }

        static bool Write(FastBufferWriter w, string id, Vector3 pos, float vol)
        {
            try
            {
                w.WriteValueSafe(id, true);
                w.WriteValueSafe(pos);
                w.WriteValueSafe(vol);
                return true;
            }
            catch (Exception ex) { Debug.LogWarning("[Audio] fener_sfx yazılamadı: " + ex.Message); return false; }
        }
    }
}
