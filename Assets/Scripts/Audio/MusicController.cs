// Müzik çalar: iki AudioSource arasında yumuşak geçiş (crossfade), sting'ler için kısma (duck).
// Genelde AmbienceController.SetMood tarafından yönetilir; doğrudan MusicController.PlayMusic de çağrılabilir.
using UnityEngine;

namespace Fener.Audio
{
    [DisallowMultipleComponent]
    public class MusicController : MonoBehaviour
    {
        public static MusicController Instance { get; private set; }

        [SerializeField, Tooltip("Varsayılan geçiş süresi (sn)")] float defaultFade = 2.5f;

        sealed class Deck
        {
            public AudioSource src;
            public string id;
            public float cur, target, speed, entryVol = 1f;
        }

        Deck a, b, active;
        float duck = 1f, duckTarget = 1f, duckUntil;
        static string pendingId; static float pendingVol = 1f; static bool pendingSet;

        public static string CurrentId => Instance != null && Instance.active != null ? Instance.active.id : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; pendingSet = false; pendingId = null; }

        void Awake()
        {
            // [BUILDER FIX] Destroy(this) başarısız olur (AmbienceController [RequireComponent] ile buna bağlı) → desteleri null
            // kalan kopya her karede NullReferenceException atıyordu (MainMenu → Island geçişinde ikinci AudioManager). Kapat yeter.
            if (Instance != null && Instance != this) { enabled = false; return; }
            Instance = this;
            a = MakeDeck("Music_A");
            b = MakeDeck("Music_B");
        }

        void Start()
        {
            if (pendingSet) { pendingSet = false; Play(pendingId, defaultFade, pendingVol); }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        Deck MakeDeck(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.priority = 0;
            return new Deck { src = s };
        }

        /// <summary>Müziği değiştirir (aynı id çalıyorsa yalnızca seviyeyi ayarlar). id null/boş = durdur.</summary>
        public static void PlayMusic(string id, float fade = -1f, float volume = 1f)
        {
            if (Instance == null) { pendingId = id; pendingVol = volume; pendingSet = true; return; }
            Instance.Play(id, fade < 0 ? Instance.defaultFade : fade, volume);
        }
        public static void StopMusic(float fade = -1f) => PlayMusic(null, fade);

        /// <summary>Müziği kısa süre kısar (ör. gece başlangıç sting'i çalarken). amount 0..1 (0.3 = %30'a in).</summary>
        public static void Duck(float amount, float seconds)
        {
            if (Instance == null) return;
            Instance.duckTarget = Mathf.Clamp01(amount);
            Instance.duckUntil = Time.unscaledTime + seconds;
        }

        void Play(string id, float fade, float volume)
        {
            fade = Mathf.Max(0.01f, fade);
            if (string.IsNullOrEmpty(id))
            {
                FadeOut(a, fade); FadeOut(b, fade); active = null; return;
            }
            if (active != null && active.id == id)
            {
                active.target = volume; active.speed = 1f / fade; return;
            }
            var am = AudioManager.Instance;
            if (am == null || am.Library == null || !am.Library.TryGet(id, out var e)) return;
            var next = active == a ? b : a;
            if (active != null) FadeOut(active, fade);
            next.src.Stop();
            next.src.clip = am.Library.PickClip(e);
            next.id = id;
            next.entryVol = e.volume;
            next.cur = 0f; next.target = volume; next.speed = 1f / fade;
            next.src.time = 0f;
            next.src.Play();
            active = next;
            Apply(next);
        }

        void FadeOut(Deck d, float fade) { d.target = 0f; d.speed = 1f / fade; }

        void Apply(Deck d)
        {
            d.src.volume = Mathf.Clamp01(d.cur * d.entryVol * duck * AudioManager.GetVolume(SoundCategory.Music) * ZoneMul);
        }

        /// <summary>AmbienceController tarafından iç mekân çarpanı olarak ayarlanır.</summary>
        public float ZoneMul { get; set; } = 1f;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Time.unscaledTime > duckUntil) duckTarget = 1f;
            duck = Mathf.MoveTowards(duck, duckTarget, dt * (duckTarget < duck ? 4f : 0.6f));
            Step(a, dt); Step(b, dt);
        }

        void Step(Deck d, float dt)
        {
            if (d == null || d.src == null || d.src.clip == null) return; // [BUILDER FIX] null koruması
            d.cur = Mathf.MoveTowards(d.cur, d.target, d.speed * dt);
            if (d.cur <= 0.0001f && d.target <= 0f && d.src.isPlaying) { d.src.Stop(); d.id = d == active ? d.id : null; }
            Apply(d);
        }
    }
}
