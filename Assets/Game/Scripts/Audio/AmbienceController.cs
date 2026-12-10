// Ambiyans yöneticisi: oyun evresine (mood) göre ambiyans katmanlarını ve müziği yumuşakça değiştirir,
// yağmuru açar/kapar, dinleyici bir AudioZone içindeyse dış sesleri boğar ve iç mekân katmanı ekler.
// Kullanım: AmbienceController.SetMood(AudioMood.Night); AmbienceController.SetRain(true);
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Audio
{
    public enum AudioMood { Menu, Hub, Night, NightTense, Results, GameOver }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(MusicController))]
    public class AmbienceController : MonoBehaviour
    {
        [Serializable]
        public class LayerLevel
        {
            [Tooltip("Ambiyans id'si (ör. amb_ocean)")] public string id;
            [Tooltip("Ses seviyesi 0..1")] [Range(0f, 1f)] public float volume = 0.5f;
            public LayerLevel() { }
            public LayerLevel(string id, float v) { this.id = id; volume = v; }
        }

        [Serializable]
        public class MoodPreset
        {
            public AudioMood mood;
            [Tooltip("Müzik id'si (boş = müzik yok)")] public string music;
            [Tooltip("Müzik seviyesi 0..1")] [Range(0f, 1f)] public float musicVolume = 0.8f;
            [Tooltip("Bu evrede çalan ambiyans katmanları")] public LayerLevel[] layers = new LayerLevel[0];
        }

        public static AmbienceController Instance { get; private set; }

        [SerializeField, Tooltip("Evre ayarları")] List<MoodPreset> presets = DefaultPresets();
        [SerializeField, Tooltip("Ambiyans geçiş süresi (sn)")] float fadeSeconds = 3f;
        [SerializeField, Tooltip("Müzik geçiş süresi (sn)")] float musicFadeSeconds = 2.5f;
        [SerializeField, Tooltip("Yağmur katmanı id'si")] string rainId = "amb_rain";
        [SerializeField, Tooltip("Yağmur seviyesi")] [Range(0f, 1f)] float rainVolume = 0.6f;
        [SerializeField, Tooltip("Başlangıç evresi")] AudioMood startMood = AudioMood.Menu;

        sealed class Layer
        {
            public string id;
            public AudioSource src;
            public AudioLowPassFilter lpf;
            public float cur, target, entryVol = 1f;
            public bool indoorLayer;
        }

        readonly Dictionary<string, Layer> layers = new Dictionary<string, Layer>();
        readonly Dictionary<string, float> extraLayers = new Dictionary<string, float>();
        MusicController music;
        AudioListener listener;
        float listenerSearchTimer, zoneTimer;
        AudioZone zone;
        float cutoff = 22000f, outdoorMul = 1f, musicMul = 1f;

        static AudioMood mood = AudioMood.Menu;
        static bool moodSet, rain, dirty;

        public static AudioMood CurrentMood => mood;
        public static bool Raining => rain;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; mood = AudioMood.Menu; moodSet = false; rain = false; dirty = false; }

        /// <summary>Oyun evresine göre ambiyans + müziği değiştirir (her yerden güvenle çağrılabilir).</summary>
        public static void SetMood(AudioMood m)
        {
            if (moodSet && mood == m && !dirty) return;
            mood = m; moodSet = true; dirty = true;
            if (Instance != null) Instance.Apply();
        }

        /// <summary>Yağmur ambiyansını açar/kapatır.</summary>
        public static void SetRain(bool on)
        {
            rain = on; dirty = true;
            if (Instance != null) Instance.Apply();
        }

        /// <summary>Evreden bağımsız ek bir ambiyans katmanı (ör. fırtına sırasında "amb_wind" artışı). volume 0 = kaldır.</summary>
        public static void SetExtraLayer(string id, float volume)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (Instance == null) return;
            if (volume <= 0f) Instance.extraLayers.Remove(id); else Instance.extraLayers[id] = volume;
            Instance.Apply();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            music = GetComponent<MusicController>();
        }

        void Start()
        {
            if (!moodSet) { mood = startMood; moodSet = true; }
            Apply();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        MoodPreset GetPreset(AudioMood m)
        {
            if (presets != null) foreach (var p in presets) if (p != null && p.mood == m) return p;
            foreach (var p in DefaultPresets()) if (p.mood == m) return p;
            return null;
        }

        void Apply()
        {
            dirty = false;
            var p = GetPreset(mood);
            foreach (var l in layers.Values) if (!l.indoorLayer) l.target = 0f;
            if (p != null)
            {
                foreach (var ll in p.layers)
                    if (ll != null && !string.IsNullOrEmpty(ll.id)) SetTarget(ll.id, ll.volume, false);
                MusicController.PlayMusic(p.music, musicFadeSeconds, p.musicVolume);
            }
            foreach (var kv in extraLayers) SetTarget(kv.Key, kv.Value, false);
            if (rain) SetTarget(rainId, rainVolume, false);
        }

        void SetTarget(string id, float v, bool indoor)
        {
            var l = GetLayer(id);
            if (l == null) return;
            l.target = Mathf.Max(indoor == l.indoorLayer ? l.target : 0f, v);
            l.indoorLayer = indoor;
            if (!l.src.isPlaying && l.src.clip != null)
            {
                l.src.time = UnityEngine.Random.Range(0f, l.src.clip.length * 0.9f);
                l.src.Play();
            }
        }

        Layer GetLayer(string id)
        {
            if (layers.TryGetValue(id, out var l)) return l;
            var am = AudioManager.Instance;
            if (am == null || am.Library == null || !am.Library.TryGet(id, out var e)) return null;
            var go = new GameObject("Amb_" + id);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.priority = 10;
            s.clip = am.Library.PickClip(e);
            s.volume = 0f;
            var f = go.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = 22000f;
            l = new Layer { id = id, src = s, lpf = f, entryVol = e.volume };
            layers[id] = l;
            return l;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateZone(dt);
            float speed = 1f / Mathf.Max(0.05f, fadeSeconds);
            float catVol = AudioManager.GetVolume(SoundCategory.Ambience);
            foreach (var l in layers.Values)
            {
                l.cur = Mathf.MoveTowards(l.cur, l.target, speed * dt);
                float mul = l.indoorLayer ? 1f : outdoorMul;
                l.src.volume = Mathf.Clamp01(l.cur * l.entryVol * mul * catVol);
                l.lpf.cutoffFrequency = l.indoorLayer ? 22000f : cutoff;
                if (l.cur <= 0.0001f && l.target <= 0f) { if (l.src.isPlaying) l.src.Pause(); }
                else if (!l.src.isPlaying && l.src.clip != null) l.src.UnPause();
            }
            if (music != null) music.ZoneMul = musicMul;
        }

        void UpdateZone(float dt)
        {
            listenerSearchTimer -= dt;
            if ((listener == null || !listener.isActiveAndEnabled) && listenerSearchTimer <= 0f)
            {
                listener = FindFirstObjectByType<AudioListener>();
                listenerSearchTimer = 1f;
            }
            zoneTimer -= dt;
            if (zoneTimer <= 0f)
            {
                zoneTimer = 0.2f;
                var z = listener != null ? AudioZone.Find(listener.transform.position) : null;
                if (z != zone)
                {
                    if (zone != null && !string.IsNullOrEmpty(zone.ExtraLayerId) && layers.TryGetValue(zone.ExtraLayerId, out var old) && old.indoorLayer)
                        old.target = 0f;
                    zone = z;
                    if (zone != null && !string.IsNullOrEmpty(zone.ExtraLayerId)) SetTarget(zone.ExtraLayerId, zone.ExtraVolume, true);
                }
                else if (zone != null && !string.IsNullOrEmpty(zone.ExtraLayerId) && layers.TryGetValue(zone.ExtraLayerId, out var cur) && cur.indoorLayer)
                    cur.target = zone.ExtraVolume; // [M4] şömine sönünce/yanınca çıtırtı izler (AudioZone.ExtraScale)
            }
            float k = 1f - Mathf.Exp(-dt * 3f);
            float tc = zone != null ? zone.MuffleCutoff : 22000f;
            float tm = zone != null ? zone.OutdoorVolume : 1f;
            float tmu = zone != null ? zone.MusicVolume : 1f;
            // kesimi logaritmik uzayda yumuşat
            cutoff = Mathf.Exp(Mathf.Lerp(Mathf.Log(cutoff), Mathf.Log(Mathf.Max(50f, tc)), k));
            outdoorMul = Mathf.Lerp(outdoorMul, tm, k);
            musicMul = Mathf.Lerp(musicMul, tmu, k);
        }

        public static List<MoodPreset> DefaultPresets()
        {
            return new List<MoodPreset>
            {
                new MoodPreset { mood = AudioMood.Menu, music = "music_menu", musicVolume = 0.85f,
                    layers = new[] { new LayerLevel("amb_ocean", 0.45f), new LayerLevel("amb_wind", 0.25f) } },
                new MoodPreset { mood = AudioMood.Hub, music = "music_hub", musicVolume = 0.6f,
                    layers = new[] { new LayerLevel("amb_ocean", 0.5f), new LayerLevel("amb_wind", 0.25f) } },
                new MoodPreset { mood = AudioMood.Night, music = "music_night", musicVolume = 0.7f,
                    layers = new[] { new LayerLevel("amb_ocean", 0.55f), new LayerLevel("amb_wind", 0.45f), new LayerLevel("amb_crickets", 0.35f) } },
                new MoodPreset { mood = AudioMood.NightTense, music = "music_night", musicVolume = 1f,
                    layers = new[] { new LayerLevel("amb_ocean", 0.6f), new LayerLevel("amb_wind", 0.75f) } },
                new MoodPreset { mood = AudioMood.Results, music = "music_results", musicVolume = 0.75f,
                    layers = new[] { new LayerLevel("amb_ocean", 0.3f), new LayerLevel("amb_wind", 0.15f) } },
                new MoodPreset { mood = AudioMood.GameOver, music = "", musicVolume = 0f,
                    layers = new[] { new LayerLevel("amb_ocean", 0.35f), new LayerLevel("amb_wind", 0.5f) } },
            };
        }
    }
}
