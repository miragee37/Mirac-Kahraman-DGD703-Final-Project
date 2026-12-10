// Oyuncu ayarları (PlayerPrefs): fare hassasiyeti, FOV, ses seviyeleri, mikrofon, bas-konuş, kafa sallanması, ekran.
// Statik özellikler; değiştirildiğinde kaydedilir ve OnChanged tetiklenir. Apply() ekran/ana ses ayarlarını uygular.
using System;
using UnityEngine;

namespace Fener.Core
{
    public static class GameSettings
    {
        const string P = "fener.";
        public static event Action OnChanged;

        // [POLISH] Ses varsayılanları (AudioManager.DefaultSfx/DefaultMusic ile aynı): müzik efektlerin altında.
        public const float DefaultSfx = 0.85f, DefaultMusic = 0.55f;
        /// <summary>[DEMO CİLA] İlk açılış ana ses (AudioManager de bunu kullanır; eskiden orada 1.0, burada 0.9 idi).</summary>
        public const float DefaultMaster = 0.8f;

        static bool s_Loaded;
        static float s_MouseSensitivity, s_Fov, s_Master, s_Sfx, s_Voice, s_Music, s_MicThreshold, s_CamShake;
        static string s_MicDevice;
        static bool s_PushToTalk, s_HeadBob, s_Fullscreen, s_InvertY, s_Hints, s_DestMarkers;
        static int s_ResW, s_ResH;

        static void EnsureLoaded()
        {
            if (s_Loaded) return;
            s_Loaded = true;
            s_MouseSensitivity = PlayerPrefs.GetFloat(P + "mouseSens", 1f);
            s_InvertY = PlayerPrefs.GetInt(P + "invertY", 0) == 1;
            s_Fov = PlayerPrefs.GetFloat(P + "fov", 75f);
            s_Master = PlayerPrefs.GetFloat(P + "volMaster", DefaultMaster);
            s_Sfx = PlayerPrefs.GetFloat(P + "volSfx", DefaultSfx);
            s_Voice = PlayerPrefs.GetFloat(P + "volVoice", 1f);
            s_Music = PlayerPrefs.GetFloat(P + "volMusic", DefaultMusic);
            s_MicDevice = PlayerPrefs.GetString(P + "micDevice", "");
            s_PushToTalk = PlayerPrefs.GetInt(P + "ptt", 1) == 1;
            s_MicThreshold = PlayerPrefs.GetFloat(P + "micThreshold", 0.02f);
            s_HeadBob = PlayerPrefs.GetInt(P + "headBob", 1) == 1;
            s_CamShake = Mathf.Clamp01(PlayerPrefs.GetFloat(P + "camShake", 1f));
            s_Hints = PlayerPrefs.GetInt(P + "hints", 1) == 1;
            s_DestMarkers = PlayerPrefs.GetInt(P + "destMarkers", 1) == 1;
            s_Fullscreen = PlayerPrefs.GetInt(P + "fullscreen", 0) == 1; // [QA FIX] ilk açılış: pencere 1600x900 (PlayerSettings ile aynı)
            s_ResW = PlayerPrefs.GetInt(P + "resW", 0);
            s_ResH = PlayerPrefs.GetInt(P + "resH", 0);
        }

        static void SetF(ref float field, float v, string key) { EnsureLoaded(); if (Mathf.Approximately(field, v)) return; field = v; PlayerPrefs.SetFloat(P + key, v); Changed(); }
        static void SetB(ref bool field, bool v, string key) { EnsureLoaded(); if (field == v) return; field = v; PlayerPrefs.SetInt(P + key, v ? 1 : 0); Changed(); }
        static void Changed() { PlayerPrefs.Save(); OnChanged?.Invoke(); }

        /// <summary>Fare hassasiyeti çarpanı (0.1 – 5, varsayılan 1).</summary>
        public static float MouseSensitivity { get { EnsureLoaded(); return s_MouseSensitivity; } set => SetF(ref s_MouseSensitivity, Mathf.Clamp(value, 0.05f, 5f), "mouseSens"); }
        public static bool InvertY { get { EnsureLoaded(); return s_InvertY; } set => SetB(ref s_InvertY, value, "invertY"); }
        /// <summary>Görüş alanı (60 – 100).</summary>
        public static float Fov { get { EnsureLoaded(); return s_Fov; } set => SetF(ref s_Fov, Mathf.Clamp(value, 60f, 100f), "fov"); }
        /// <summary>Ana ses (0-1). AudioListener.volume'a uygulanır.</summary>
        public static float MasterVolume { get { EnsureLoaded(); return s_Master; } set { SetF(ref s_Master, Mathf.Clamp01(value), "volMaster"); AudioListener.volume = s_Master; } }
        public static float SfxVolume { get { EnsureLoaded(); return s_Sfx; } set => SetF(ref s_Sfx, Mathf.Clamp01(value), "volSfx"); }
        public static float VoiceVolume { get { EnsureLoaded(); return s_Voice; } set => SetF(ref s_Voice, Mathf.Clamp(value, 0f, 2f), "volVoice"); }
        public static float MusicVolume { get { EnsureLoaded(); return s_Music; } set => SetF(ref s_Music, Mathf.Clamp01(value), "volMusic"); }
        /// <summary>Mikrofon cihaz adı; "" = varsayılan cihaz.</summary>
        public static string MicDevice
        {
            get { EnsureLoaded(); return s_MicDevice; }
            set { EnsureLoaded(); value = value ?? ""; if (s_MicDevice == value) return; s_MicDevice = value; PlayerPrefs.SetString(P + "micDevice", value); Changed(); }
        }
        /// <summary>true = bas-konuş (V), false = açık mikrofon (eşik ile).</summary>
        public static bool PushToTalk { get { EnsureLoaded(); return s_PushToTalk; } set => SetB(ref s_PushToTalk, value, "ptt"); }
        /// <summary>Açık mikrofon eşiği (RMS, 0.001 – 0.3).</summary>
        public static float MicThreshold { get { EnsureLoaded(); return s_MicThreshold; } set => SetF(ref s_MicThreshold, Mathf.Clamp(value, 0.001f, 0.3f), "micThreshold"); }
        public static bool HeadBob { get { EnsureLoaded(); return s_HeadBob; } set => SetB(ref s_HeadBob, value, "headBob"); }
        /// <summary>[v0.15.2 JUICE] Kamera sarsıntısı şiddeti (0 = kapalı … 1 = tam, varsayılan 1). Mide bulantısı hassasiyeti için;
        /// CameraShake (travma), vuruş dürtmesi ve iniş çökmesi bununla çarpılır. UI: Ayarlar → "Kamera sarsıntısı" (kaydırıcı/aç-kapa).</summary>
        public static float CameraShake { get { EnsureLoaded(); return s_CamShake; } set => SetF(ref s_CamShake, Mathf.Clamp01(value), "camShake"); }
        /// <summary>[POLISH] İpuçları: ilk gece rehberi (Ayarlar → Kontrol). Varsayılan açık.</summary>
        public static bool Hints { get { EnsureLoaded(); return s_Hints; } set => SetB(ref s_Hints, value, "hints"); }
        /// <summary>[POLISH] Bağlama duyarlı hedef işaretleri (elde eşya → sandık, bidon → yakıt ağzı, boş → arıza). Varsayılan açık.</summary>
        public static bool DestMarkers { get { EnsureLoaded(); return s_DestMarkers; } set => SetB(ref s_DestMarkers, value, "destMarkers"); }
        public static bool Fullscreen { get { EnsureLoaded(); return s_Fullscreen; } set => SetB(ref s_Fullscreen, value, "fullscreen"); }
        /// <summary>0 = mevcut/yerel çözünürlük.</summary>
        public static int ResolutionWidth { get { EnsureLoaded(); return s_ResW; } }
        public static int ResolutionHeight { get { EnsureLoaded(); return s_ResH; } }

        public static void SetResolution(int width, int height)
        {
            EnsureLoaded();
            s_ResW = Mathf.Max(0, width); s_ResH = Mathf.Max(0, height);
            PlayerPrefs.SetInt(P + "resW", s_ResW); PlayerPrefs.SetInt(P + "resH", s_ResH);
            Changed();
            Apply();
        }

        /// <summary>Ekran modu/çözünürlük ve ana sesi uygular. Açılışta bir kez çağrılır.</summary>
        public static void Apply()
        {
            EnsureLoaded();
            AudioListener.volume = s_Master;
            if (Application.isBatchMode || Application.isEditor) return;
            var mode = s_Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            int w = s_ResW > 0 ? s_ResW : Screen.currentResolution.width;
            int h = s_ResH > 0 ? s_ResH : Screen.currentResolution.height;
            // Varsayılan pencere 1600x900; ekran küçükse ekranın %85'i
            if (!s_Fullscreen && s_ResW <= 0) { w = Mathf.Min(1600, Mathf.RoundToInt(w * 0.85f)); h = Mathf.Min(900, Mathf.RoundToInt(h * 0.85f)); }
            Screen.SetResolution(w, h, mode);
        }

        public static void ResetToDefaults()
        {
            foreach (var k in new[] { "mouseSens", "invertY", "fov", "volMaster", "volSfx", "volVoice", "volMusic", "micDevice", "ptt", "micThreshold", "headBob", "camShake", "hints", "destMarkers", "fullscreen", "resW", "resH" })
                PlayerPrefs.DeleteKey(P + k);
            s_Loaded = false;
            EnsureLoaded();
            Changed();
            Apply();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            s_Loaded = false;
            // [QA FIX] Komut satırı (-screen-width/-screen-height/-screen-fullscreen/-popupwindow/-window-mode) verildiyse ekranı ezme;
            // Unity oynatıcısı bu argümanları zaten uyguladı. Sadece ses uygulanır.
            if (HasScreenOverride()) { EnsureLoaded(); AudioListener.volume = s_Master; return; }
            Apply();
        }

        /// <summary>Ekran boyutu/modu komut satırından verildi mi?</summary>
        public static bool HasScreenOverride()
        {
            foreach (var a in Environment.GetCommandLineArgs())
            {
                string l = a.ToLowerInvariant();
                if (l == "-screen-width" || l == "-screen-height" || l == "-screen-fullscreen" || l == "-popupwindow" || l == "-window-mode") return true;
            }
            return false;
        }
    }
}
