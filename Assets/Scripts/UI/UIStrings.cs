// Arayüzde oyuncuya görünen metinler. [POLISH] Artık yerelleştirilmiş: her özellik Loc tablosundaki "ui.<Ad>" anahtarını
// seçili dilde döndürür (tablolar Core/LocTable.cs). Dünya dili: fener idaresi evrakı, bekçi defteri, telgraf.
using System.Globalization;
using Fener.Core;

namespace Fener.UI
{
    public static class UIStrings
    {
        /// <summary>Seçili dilin kültürü (adı geriye uyumluluk için TR kaldı).</summary>
        public static CultureInfo TR => Loc.Culture;
        public static string Upper(string s) => Loc.Upper(s);
        static string L(string k) => Loc.T("ui." + k);

        // ---------------------------------------------------------------- ana menü
        public const string GameTitle = "BEACON KEEPERS";
        public static string GameSubtitle => L("GameSubtitle");
        public static string MenuSubtitle => L("MenuSubtitle");
        public static string MenuHost => L("MenuHost");
        public static string MenuJoin => L("MenuJoin");
        public static string MenuWardrobe => L("MenuWardrobe");
        public static string MenuSettings => L("MenuSettings");
        public static string MenuQuit => L("MenuQuit");
        public static string MenuKeeperLine => L("MenuKeeperLine");
        public static string MenuVersion => L("MenuVersion");
        /// <summary>[A-LİSTESİ] Oyuncu sayısı: "Mürettebat: 1–4 kişi".</summary>
        public static string MenuPlayers => L("MenuPlayers");
        /// <summary>[A-LİSTESİ] Davet kodu fişi / ev sahibi formu: "1–4 kişi".</summary>
        public static string PlayersRange => L("PlayersRange");
        public static readonly string[] MenuEntryNumbers = { "I.", "II.", "III.", "IV.", "V." };

        // ev sahibi formu
        public static string HostTitle => L("HostTitle");
        public static string HostLead => L("HostLead");
        public static string HostRelay => L("HostRelay");
        public static string HostRelayDesc => L("HostRelayDesc");
        public static string HostIP => L("HostIP");
        public static string HostIPDesc => L("HostIPDesc");
        public static string HostSolo => L("HostSolo");
        public static string HostSoloDesc => L("HostSoloDesc");

        // katılma formu
        public static string JoinTitle => L("JoinTitle");
        public static string JoinCodeLabel => L("JoinCodeLabel");
        public static string JoinCodeHint => L("JoinCodeHint");
        public static string JoinByCode => L("JoinByCode");
        public static string JoinOr => L("JoinOr");
        public static string JoinIPLabel => L("JoinIPLabel");
        public const string JoinIPPlaceholder = "192.168.1.20";
        public static string JoinByIP => L("JoinByIP");
        public static string NoNetManager => L("NoNetManager");
        public static string CodeMustBe6 => L("CodeMustBe6");

        public static string Back => L("Back");
        public static string Close => L("Close");
        public static string Cancel => L("Cancel");
        public static string Confirm => L("Confirm");
        public static string Copy => L("Copy");
        public static string Copied => L("Copied");
        public static string Continue => L("Continue");
        public static string Ok => L("Ok");

        // telgraf
        public static string TelegramPrefix => L("TelegramPrefix");
        public const string TelegramStop = "STOP";
        public static string MenuNoteTitle => L("MenuNoteTitle");

        // ---------------------------------------------------------------- dolap
        public static string WardrobeTitle => L("WardrobeTitle");
        public static string WardrobeCard => L("WardrobeCard");
        public static string WardrobeName => L("WardrobeName");
        public static string WardrobeColor => L("WardrobeColor");
        public static string WardrobeHat => L("WardrobeHat");
        public static string WardrobeNoHat => L("WardrobeNoHat");
        public static string WardrobeLocked => L("WardrobeLocked");
        public static string WardrobeIssued => L("WardrobeIssued");
        public static string WardrobeRotate => L("WardrobeRotate");
        public static string[] HatUnlockHints => new[]
        {
            "", "",
            L("HatHint2"), L("HatHint3"), L("HatHint4"), L("HatHint5"), L("HatHint6"), Loc.F("ui.HatHint7", 300),
        };

        // ---------------------------------------------------------------- ayarlar
        public static string SettingsTitle => L("SettingsTitle");
        public static string TabDisplay => L("TabDisplay");
        public static string TabControls => L("TabControls");
        public static string TabAudio => L("TabAudio");
        public static string TabMic => L("TabMic");
        public static string SetFullscreen => L("SetFullscreen");
        public static string SetResolution => L("SetResolution");
        public static string SetFov => L("SetFov");
        public static string SetUIScale => L("SetUIScale");
        public static string SetHideHud => L("SetHideHud");
        public static string SetLanguage => L("SetLanguage");
        public const string LangTurkish = "Türkçe";
        public const string LangEnglish = "English";
        public static string SetSensitivity => L("SetSensitivity");
        public static string SetInvertY => L("SetInvertY");
        public static string SetHeadBob => L("SetHeadBob");
        public static string SetHints => L("SetHints");
        public static string SetDestMarkers => L("SetDestMarkers");
        public static string SetMaster => L("SetMaster");
        public static string SetSfx => L("SetSfx");
        public static string SetMusic => L("SetMusic");
        public static string SetVoice => L("SetVoice");
        public static string SetUI => L("SetUI");
        public static string SetMicDevice => L("SetMicDevice");
        public static string SetMicMode => L("SetMicMode");
        public static string SetMicPtt => L("SetMicPtt");
        public static string SetMicOpen => L("SetMicOpen");
        public static string SetMicThreshold => L("SetMicThreshold");
        public static string SetMicLevel => L("SetMicLevel");
        public static string SetMicTest => L("SetMicTest");
        public static string SetMicTesting => L("SetMicTesting");
        public static string SetMicPlaying => L("SetMicPlaying");
        public static string SetMicDefault => L("SetMicDefault");
        public static string SetMicNone => L("SetMicNone");
        public static string SetDefaults => L("SetDefaults");
        public static string SetNativeRes => L("SetNativeRes");
        public static string On => L("On");
        public static string Off => L("Off");

        // ---------------------------------------------------------------- HUD
        public static string Fuel => L("Fuel");
        public static string LampOutShort => L("LampOutShort");
        public static string QuotaLine => L("QuotaLine");
        public static string QuotaDone => L("QuotaDone");
        public static string StrikesLabel => L("StrikesLabel");
        public static string MoneyLine => L("MoneyLine");
        public static string NightLabel => L("NightLabel");
        public static string EndlessNight => L("EndlessNight");
        public static string HoldTag => L("HoldTag");
        public static string GhostHeader => L("GhostHeader");
        public static string GhostHint => L("GhostHint");
        public static string GhostPush => L("GhostPush");
        public static string GhostPing => L("GhostPing");
        public static string GhostBoo => L("GhostBoo");
        public static string Ready => L("Ready");
        public static string HubTitle => L("HubTitle");
        public static string HubReady => L("HubReady");
        public static string HubHintHost => L("HubHintHost");
        public static string HubHintClient => L("HubHintClient");
        public static string HubLeading => L("HubLeading");
        public static string JoinCodeSlip => L("JoinCodeSlip");
        public static string ColdWater => L("ColdWater");
        public static string WaveIncoming => L("WaveIncoming");
        public static string LampOutBanner => L("LampOutBanner");
        public static string MicMuted => L("MicMuted");
        public static string MicPtt => L("MicPtt");
        public static string MicNone => L("MicNone");
        public static string Meters => L("Meters");
        public static string Talking => L("Talking");

        // toast etiketleri (telgraf şeridinin damgası)
        public static string ToastInfo => L("ToastInfo");
        public static string ToastGood => L("ToastGood");
        public static string ToastWarning => L("ToastWarning");
        public static string ToastDanger => L("ToastDanger");

        // ---------------------------------------------------------------- dükkân
        public static string ShopTitle => L("ShopTitle");
        public static string ShopSubtitle => L("ShopSubtitle");
        public static string ShopMoney => L("ShopMoney");
        public static string ShopOwned => L("ShopOwned");
        public static string ShopBuy => L("ShopBuy");
        public static string ShopClosedNight => L("ShopClosedNight");
        public static string ShopFooter => L("ShopFooter");

        // ---------------------------------------------------------------- oylama
        public static string VoteTitle => L("VoteTitle");
        public static string VoteLead => L("VoteLead");
        public static string VoteVotes => L("VoteVotes");
        public static string VoteYours => L("VoteYours");
        public static string VoteHostPick => L("VoteHostPick");
        public static string VoteHostPicked => L("VoteHostPicked");
        public static string VoteNotice => L("VoteNotice");

        // ---------------------------------------------------------------- sonuç
        public static string ResultsContinueHost => L("ResultsContinueHost");
        public static string ResultsWaitHost => L("ResultsWaitHost");
        public static string ResultsAuto => L("ResultsAuto");
        public static string ResultsAwards => L("ResultsAwards");
        public static string ResultsSigned => L("ResultsSigned");
        public static string ResultsOffice => L("ResultsOffice");

        // ---------------------------------------------------------------- mektuplar
        public static string FiredTitle => L("FiredTitle");
        public static string FiredLetterHead => L("FiredLetterHead");
        public static string FiredSubject => L("FiredSubject");
        public static string[] FiredBody => Loc.Lines("ui.FiredBody");
        public static string FiredSign => L("FiredSign");
        public static string FiredStamp => L("FiredStamp");
        public static string FiredRestart => L("FiredRestart");

        public static string SeasonTitle => L("SeasonTitle");
        public static string SeasonSubject => L("SeasonSubject");
        public static string[] SeasonBody => Loc.Lines("ui.SeasonBody");
        public static string SeasonStamp => L("SeasonStamp");

        // ---------------------------------------------------------------- duraklat
        public static string PauseTitle => L("PauseTitle");
        public static string PauseNote => L("PauseNote");
        // [UI/UX course] real pause (solo) + end-screen buttons — LocTableFinalScreens.cs
        public static string PauseNoteSolo => L("PauseNoteSolo");
        public static string PauseNoteOnline => L("PauseNoteOnline");
        public static string Restart => L("Restart");
        public static string MainMenu => L("MainMenu");
        public static string WaitHostRestart => L("WaitHostRestart");
        public static string PauseResume => L("PauseResume");
        public static string PauseSettings => L("PauseSettings");
        public static string PausePlayers => L("PausePlayers");
        public static string PauseLeave => L("PauseLeave");
        public static string LeaveConfirmClient => L("LeaveConfirmClient");
        public static string LeaveConfirmHost => L("LeaveConfirmHost");
        public static string PlayersTitle => L("PlayersTitle");
        public static string PlayersHost => L("PlayersHost");
        public static string PlayersYou => L("PlayersYou");
        public static string PlayersGhost => L("PlayersGhost");
        public static string PlayersMute => L("PlayersMute");
        public static string PlayersUnmute => L("PlayersUnmute");
        public static string PlayersKick => L("PlayersKick");
        public static string PlayersKickConfirm => L("PlayersKickConfirm");
        public const string PlayersPing = "{0} ms";
        public const string PlayersNoPing = "—";
        public static string PlayersHint => L("PlayersHint");

        // ---------------------------------------------------------------- geçiş perdesi
        public static string LoadToIsland => L("LoadToIsland");
        public static string LoadJoin => L("LoadJoin");
        public static string LoadToMenu => L("LoadToMenu");
        public static string LoadFooter => L("LoadFooter");

        // ---------------------------------------------------------------- küçük etiketler
        public static string ObjTitle => L("ObjTitle");
        public static string HostFormNo => L("HostFormNo");
        public static string JoinFormNo => L("JoinFormNo");
        public static string GaugeEmpty => L("GaugeEmpty");
        public static string GaugeFull => L("GaugeFull");
        public static string CurtainStamp => L("CurtainStamp");
        public static string PlayersColName => L("PlayersColName");
        public static string PlayersColState => L("PlayersColState");
        public static string PlayersColPing => L("PlayersColPing");
        public static string ShopCardFooter => L("ShopCardFooter");
        public static string SettingsFormNo => L("SettingsFormNo");
        public static string PauseFolder => L("PauseFolder");
        public static string LetterDate => L("LetterDate");
        public static string LetterSignTitle => L("LetterSignTitle");

        // ---------------------------------------------------------------- ilk gece rehberi
        public static string TutTitle => L("TutTitle");
        public static string TutSkip => L("TutSkip");

        public static string Akce(int v) => Loc.F("fx.amount", v.ToString("N0", Loc.Culture)); // [LEFTOVERS] EN: gold
        public static string F(string fmt, params object[] a) => Loc.Format(fmt, a);
    }
}
