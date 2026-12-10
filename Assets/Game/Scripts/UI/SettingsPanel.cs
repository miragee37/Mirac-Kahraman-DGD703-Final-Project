// Ayarlar formu (menü ve mola): Görüntü / Kontrol / Ses / Mikrofon sekmeleri. Değişiklikler anında uygulanır ve kaydedilir.
// Mikrofon: cihaz seçimi, bas-konuş/açık mikrofon, eşik + canlı seviye göstergesi, "Sesimi Dinle" (3 sn kayıt → çal).
using System;
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Voice;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class SettingsTab
    {
        public Button button;
        public Image tabImage;
        public Text label;
        public RectTransform page;
    }

    public class SettingsPanel : UIScreen
    {
        public SettingsTab[] tabs;
        [Header("Görüntü")]
        public InkToggle fullscreen;
        public ArrowSelector resolution;
        public BrassSlider fov;
        [Tooltip("Arayüz (HUD) boyutu %70–120")] public BrassSlider uiScale;
        [Tooltip("Arayüzü gizle (F1)")] public InkToggle hideHud;
        [Tooltip("[POLISH] Dil: Türkçe / English (anında uygulanır)")] public ArrowSelector language;
        [Header("Kontrol")]
        public BrassSlider sensitivity;
        public InkToggle invertY;
        public InkToggle headBob;
        [Tooltip("[POLISH] İpuçları (ilk gece rehberi)")] public InkToggle hints;
        [Tooltip("[POLISH] Hedef işaretleri")] public InkToggle destMarkers;
        [Tooltip("[v0.15.2 JUICE] Kamera sarsıntısı (GameSettings.CameraShake: açık = 1, kapalı = 0)")] public InkToggle cameraShake;
        [Tooltip("[EĞİTİM] Yeni koşuda kulübe eğitimini göster (PlayerPrefs)")] public InkToggle tutorialAuto;
        [Tooltip("[EĞİTİM] Menüde: eğitimi tekrar oyna (tek başına vardiya açar); oyunda kaptan: kulübede yeniden başlat / sürerken atla")] public BrassButton tutorialButton;
        [Header("Ses")]
        public BrassSlider master, sfx, music, voiceVol, ui;
        [Header("Mikrofon")]
        public ArrowSelector micDevice;
        public ArrowSelector micMode;
        public BrassSlider threshold;
        public Image levelFill;
        public RectTransform thresholdMark;
        public BrassButton testButton;
        public Text micStatus;
        [Header("Alt")]
        public Button defaultsButton;
        public BrassButton closeButton;

        int m_Tab;
        readonly List<Vector2Int> m_Resolutions = new List<Vector2Int>();
        readonly List<string> m_Devices = new List<string>();
        bool m_Loading;
        float m_Level;
        public float demoLevel = -1f;

        protected override void OnInit()
        {
            if (tabs != null) for (int i = 0; i < tabs.Length; i++) { int idx = i; if (tabs[i].button != null) tabs[i].button.onClick.AddListener(() => { UISound.Paper(); SelectTab(idx); }); }
            if (fullscreen != null) fullscreen.OnChanged += v => { if (m_Loading) return; GameSettings.Fullscreen = v; GameSettings.Apply(); };
            if (resolution != null) resolution.OnChanged += i => { if (m_Loading || i < 0 || i >= m_Resolutions.Count) return; GameSettings.SetResolution(m_Resolutions[i].x, m_Resolutions[i].y); };
            Bind(fov, v => GameSettings.Fov = v);
            Bind(sensitivity, v => GameSettings.MouseSensitivity = v);
            if (sensitivity != null) sensitivity.Formatter = v => v.ToString("0.00", Loc.Culture) + "×";
            if (fov != null) fov.Formatter = v => Mathf.RoundToInt(v) + "°";
            Bind(uiScale, v => UIPrefs.HudScale = v);
            if (uiScale != null) uiScale.Formatter = v => Loc.IsTurkish ? "%" + Mathf.RoundToInt(v * 100f) : Mathf.RoundToInt(v * 100f) + "%";
            if (hideHud != null) hideHud.OnChanged += v => { if (!m_Loading) UIPrefs.HideHud = v; };
            if (invertY != null) invertY.OnChanged += v => { if (!m_Loading) GameSettings.InvertY = v; };
            if (headBob != null) headBob.OnChanged += v => { if (!m_Loading) GameSettings.HeadBob = v; };
            if (hints != null) hints.OnChanged += v => { if (!m_Loading) GameSettings.Hints = v; };
            if (destMarkers != null) destMarkers.OnChanged += v => { if (!m_Loading) GameSettings.DestMarkers = v; };
            if (cameraShake != null) cameraShake.OnChanged += v => { if (!m_Loading) GameSettings.CameraShake = v ? 1f : 0f; };
            if (tutorialAuto != null) tutorialAuto.OnChanged += v => { if (!m_Loading) Fener.Gameplay.CabinTutorial.AutoEnabled = v; };
            if (tutorialButton != null) tutorialButton.AddListener(TutorialButton);
            if (language != null) language.OnChanged += i => { if (!m_Loading) Loc.Language = i == 1 ? GameLanguage.English : GameLanguage.Turkish; };
            Loc.OnChanged += HandleLanguage;
            Bind(master, v => { GameSettings.MasterVolume = v; AudioManager.SetMasterVolume(v); });
            Bind(sfx, v => { GameSettings.SfxVolume = v; AudioManager.SetSfxVolume(v); });
            Bind(music, v => { GameSettings.MusicVolume = v; AudioManager.SetMusicVolume(v); });
            Bind(voiceVol, v => { GameSettings.VoiceVolume = v; AudioManager.SetVoiceVolume(v); });
            Bind(ui, v => AudioManager.SetUIVolume(v));
            if (micDevice != null) micDevice.OnChanged += i => { if (!m_Loading && i >= 0 && i < m_Devices.Count) { GameSettings.MicDevice = m_Devices[i]; MicTester.Restart(); } };
            if (micMode != null) micMode.OnChanged += i => { if (!m_Loading) GameSettings.PushToTalk = i == 0; };
            Bind(threshold, v => GameSettings.MicThreshold = v);
            if (threshold != null) threshold.Formatter = v => Mathf.RoundToInt(Mathf.InverseLerp(threshold.Slider.minValue, threshold.Slider.maxValue, v) * 100f).ToString();
            if (testButton != null) testButton.AddListener(() => MicTester.RecordAndPlay(GameSettings.MicDevice));
            if (defaultsButton != null) defaultsButton.onClick.AddListener(() =>
            {
                UISound.Click();
                GameSettings.ResetToDefaults(); UIPrefs.ResetToDefaults();
                AudioManager.SetMasterVolume(GameSettings.MasterVolume); AudioManager.SetSfxVolume(AudioManager.DefaultSfx); AudioManager.SetMusicVolume(AudioManager.DefaultMusic); AudioManager.SetVoiceVolume(1f); GameSettings.VoiceVolume = 1f; AudioManager.SetUIVolume(1f);
                LoadValues();
            });
            if (closeButton != null) closeButton.AddListener(Close);
        }

        void Bind(BrassSlider s, Action<float> set)
        {
            if (s == null) return;
            s.OnChanged += v => { if (!m_Loading) set(v); };
        }

        protected override void OnDestroy() { base.OnDestroy(); Loc.OnChanged -= HandleLanguage; }

        /// <summary>[POLISH] Dil değişti: seçici seçenekleri ve durum metinleri yeni dilde yeniden doldurulsun.</summary>
        void HandleLanguage()
        {
            if (this == null) return;
            UIFont.RelocalizeAll(gameObject);
            if (IsOpen) { LoadValues(); SelectTab(m_Tab); }
        }

        protected override void OnOpened() { LoadValues(); SelectTab(m_Tab); }
        protected override void OnClosedInternal() { MicTester.StopMonitor(); }

        public void SelectTab(int i)
        {
            EnsureInit();
            m_Tab = Mathf.Clamp(i, 0, tabs != null ? tabs.Length - 1 : 0);
            if (tabs == null) return;
            for (int k = 0; k < tabs.Length; k++)
            {
                var t = tabs[k]; bool on = k == m_Tab;
                if (t.page != null) UIUtil.SetActive(t.page, on);
                if (t.tabImage != null) { t.tabImage.color = on ? Color.white : new Color(0.84f, 0.79f, 0.68f, 1f); t.tabImage.rectTransform.anchoredPosition = new Vector2(t.tabImage.rectTransform.anchoredPosition.x, on ? 6f : 0f); }
                if (t.label != null) t.label.color = on ? UIColors.Ink : UIColors.InkFaded;
            }
            if (m_Tab == 3 && Application.isPlaying && VoiceCapture.Local == null) MicTester.StartMonitor(GameSettings.MicDevice);
            else MicTester.StopMonitor();
        }

        public void LoadValues()
        {
            EnsureInit();
            m_Loading = true;
            try
            {
                if (fullscreen != null) fullscreen.SetOn(GameSettings.Fullscreen);
                m_Resolutions.Clear();
                var opts = new List<string>();
                m_Resolutions.Add(Vector2Int.zero); opts.Add(UIStrings.SetNativeRes);
                try
                {
                    foreach (var r in Screen.resolutions)
                    {
                        var v = new Vector2Int(r.width, r.height);
                        if (v.x < 1024 || m_Resolutions.Contains(v)) continue;
                        m_Resolutions.Add(v); opts.Add(v.x + " × " + v.y);
                    }
                }
                catch { }
                if (m_Resolutions.Count == 1) foreach (var v in new[] { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080), new Vector2Int(2560, 1440) }) { m_Resolutions.Add(v); opts.Add(v.x + " × " + v.y); }
                int ri = m_Resolutions.IndexOf(new Vector2Int(GameSettings.ResolutionWidth, GameSettings.ResolutionHeight));
                if (resolution != null) resolution.SetOptions(opts, ri < 0 ? 0 : ri);
                if (fov != null) fov.Value = GameSettings.Fov;
                if (uiScale != null) uiScale.Value = UIPrefs.HudScale;
                if (hideHud != null) hideHud.SetOn(UIPrefs.HideHud);
                if (sensitivity != null) sensitivity.Value = GameSettings.MouseSensitivity;
                if (invertY != null) invertY.SetOn(GameSettings.InvertY);
                if (headBob != null) headBob.SetOn(GameSettings.HeadBob);
                if (hints != null) hints.SetOn(GameSettings.Hints);
                if (destMarkers != null) destMarkers.SetOn(GameSettings.DestMarkers);
                if (cameraShake != null) cameraShake.SetOn(GameSettings.CameraShake > 0.01f);
                if (tutorialAuto != null) tutorialAuto.SetOn(Fener.Gameplay.CabinTutorial.AutoEnabled);
                if (language != null) language.SetOptions(new[] { UIStrings.LangTurkish, UIStrings.LangEnglish }, Loc.IsTurkish ? 0 : 1);
                if (master != null) master.Value = AudioManager.MasterVolume;
                if (sfx != null) sfx.Value = AudioManager.GetVolume(SoundCategory.Sfx);
                if (music != null) music.Value = AudioManager.GetVolume(SoundCategory.Music);
                if (voiceVol != null) voiceVol.Value = Mathf.Clamp01(GameSettings.VoiceVolume); // VoicePlayback bunu okur → kaynak tek
                if (ui != null) ui.Value = AudioManager.GetVolume(SoundCategory.UI);
                m_Devices.Clear();
                var dn = new List<string>();
                m_Devices.Add(""); dn.Add(UIStrings.SetMicDefault);
                foreach (var d in VoiceCapture.Devices) { m_Devices.Add(d); dn.Add(Shorten(d)); }
                int di = Mathf.Max(0, m_Devices.IndexOf(GameSettings.MicDevice));
                if (micDevice != null) micDevice.SetOptions(dn, di);
                if (micMode != null) micMode.SetOptions(new[] { UIStrings.SetMicPtt, UIStrings.SetMicOpen }, GameSettings.PushToTalk ? 0 : 1);
                if (threshold != null) threshold.Value = GameSettings.MicThreshold;
            }
            finally { m_Loading = false; }
        }

        static string Shorten(string s) => string.IsNullOrEmpty(s) ? s : (s.Length > 34 ? s.Substring(0, 32) + "…" : s);

        // ---------------------------------------------------------------- [EĞİTİM]
        static bool InGame { get { var cm = Fener.Network.ConnectionManager.Instance; return cm != null && cm.IsInGame; } }

        void TutorialButton()
        {
            var tut = Fener.Gameplay.CabinTutorial.Instance;
            if (!InGame)
            {
                // ana menü: eğitimi tek başına vardiyada aç
                var cm = Fener.Network.ConnectionManager.Instance;
                if (cm == null || cm.IsBusy) return;
                Fener.Gameplay.CabinTutorial.ForceNextSession();
                Close();
                cm.StartSolo();
                return;
            }
            var nm = Fener.Gameplay.NightManager.Instance;
            if (tut == null || !tut.IsSpawned || nm == null) return;
            if (!tut.IsServer) { Fener.Gameplay.GameplayEvents.RaiseToast(Loc.T("ctut.set.hostOnly")); return; }
            if (tut.Running) { tut.RequestSkip(); Close(); return; }
            if (nm.Phase != GamePhase.Hub) { Fener.Gameplay.GameplayEvents.RaiseToast(Loc.T("ctut.set.hubOnly")); return; }
            tut.RequestRestart();
            Fener.Gameplay.GameplayEvents.RaiseToast(Loc.T("ctut.set.replayQueued"));
            Close();
        }

        void RefreshTutorialButton()
        {
            if (tutorialButton == null || !Application.isPlaying) return;
            var tut = Fener.Gameplay.CabinTutorial.Instance;
            bool skip = InGame && tut != null && tut.IsSpawned && tut.Running;
            string want = Loc.T(skip ? "ctut.set.skip" : "ctut.set.replay");
            if (tutorialButton.label != null && tutorialButton.label.text != want) tutorialButton.SetLabel(want);
            var cm = Fener.Network.ConnectionManager.Instance;
            bool on = InGame ? (tut != null && tut.IsSpawned && tut.IsServer) : (cm != null && !cm.IsBusy);
            if (tutorialButton.Interactable != on) tutorialButton.Interactable = on;
        }

        protected override void Step(float dt)
        {
            RefreshTutorialButton();
            if (m_Tab != 3) return;
            float lvl = demoLevel >= 0f ? demoLevel : (VoiceCapture.Local != null ? VoiceCapture.Local.Level : MicTester.Level);
            m_Level = Mathf.Max(lvl, Mathf.MoveTowards(m_Level, lvl, dt * 0.5f));
            float max = threshold != null ? threshold.Slider.maxValue : 0.1f;
            float min = threshold != null ? threshold.Slider.minValue : 0f;
            if (levelFill != null)
            {
                levelFill.fillAmount = Mathf.Clamp01(Mathf.InverseLerp(min, max, m_Level));
                bool over = m_Level >= GameSettings.MicThreshold;
                levelFill.color = over ? UIColors.Warm : UIColors.A(UIColors.Ink, 0.55f);
            }
            if (micStatus != null)
            {
                string s;
                if (MicTester.IsRecording) s = UIStrings.SetMicTesting;
                else if (MicTester.IsPlaying) s = UIStrings.SetMicPlaying;
                else if (VoiceCapture.Devices.Length == 0 && demoLevel < 0f) s = UIStrings.SetMicNone;
                else s = "";
                micStatus.text = s;
            }
            // [A-LİSTESİ] Oyun içinde (VoiceCapture mikrofonu tutarken) "Sesimi Dinle" kapalı: aynı cihazı ikinci kez açmak
            // canlı yakalamayı keser ve oyuncu kendi sesini hoparlörden duyar (geri dönüş sanılıyordu).
            if (testButton != null) testButton.Interactable = !MicTester.IsRecording && !MicTester.IsPlaying && (VoiceCapture.Devices.Length > 0 || demoLevel >= 0f)
                && (demoLevel >= 0f || VoiceCapture.Local == null || !VoiceCapture.Local.IsRunning);
        }
    }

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
