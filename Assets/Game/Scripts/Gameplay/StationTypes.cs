// [M2] İstasyon kurulumları (GDD "İSTASYON KURULUM NOKTALARI"): parça türleri + parça kataloğu (parça başı fiyat, ad anahtarları).
// Yeni kurulum (ör. mancınık) eklemek: StationPart'a tür ekle (sona!), StationCatalog.PartPrice'a fiyat, PrefabFactory'de parça prefab'ı
// (GameplayPrefabs.stationParts), StationSystems prefab'ında Installation + InstallPoint çocukları.
using Fener.Core;

namespace Fener.Gameplay
{
    /// <summary>Kurulum parçası türü (ağda byte olarak gider; yalnız SONA ekle).</summary>
    public enum StationPart : byte
    {
        None = 0,
        PipeShort = 1,     // kısa boru, 1 kişi
        PipeLong = 2,      // uzun boru, 2 kişi
        CatapultFrame = 3, // mancınık çerçevesi (mancınık agent'ı)
        CatapultArm = 4,
        CatchNet = 5,
        HornClockwork = 6, // [M3] otomatik düdük saat mekanizması, 1 kişi
        HornBellows = 7,   // [M3] otomatik düdük körüğü, 1 kişi
        GullHut = 8,       // [M3] martı düdüğü tünek kutusu, 1 kişi
        GullHorn = 9,      // [M3] martı düdüğü puarlı korna, 1 kişi
        OilerTank = 10,    // [M3] yağlayıcı haznesi, 1 kişi
        OilerPipe = 11,    // [M3] yağlayıcı damlatma borusu, 1 kişi
        CraneMast = 12,    // [M3] vinç direği, 2 kişi
        CraneBoom = 13,    // [M3] vinç bomu, 2 kişi
        CraneWinch = 14,   // [M3] vinç tamburu, 1 kişi (ağır)
        ZipPosts = 15,     // [M3] zipline direk demeti, 2 kişi
        ZipCable = 16,     // [M3] kablo makarası (+ makara arabası)
        SlingBand = 17,    // [M3] insan sapanı lastiği
        Generator = 18,    // [M4] jeneratör gövdesi, 2 kişi
        CableReel = 19,    // [M4] lamba hattı kablo makarası (bir kol = 4–5 direk)
        LampHead = 20,     // [M4] lamba başlıkları (bir kolun tüm direkleri)
        FlareRack = 21,    // [M4] fişek rampası rafı, 2 kişi
        FlareTubes = 22,   // [M4] fişek tüp demeti
        FlareCrate = 23,   // [M4] fişek sandığı
        RailSection = 24,  // [M4] ray parçası, 2 kişi
        BufferStop = 25,   // [M4] ray uç tamponu
        SledRunners = 26,  // [M4] yokuş kızağı (ayaklı kızak), 2 kişi
        GreaseBucket = 27, // [M4] gres kovası (kayma yolu)
    }

    public static class StationCatalog
    {
        public const string Pipeline = "pipeline";
        public const string Catapult = "catapult";
        public const string Oiler = "oiler";     // [M3] yağlayıcı (2 parça = 200)
        public const string Crane = "crane";     // [M3] kule vinci (170 + 150 + 130 = 450)
        public const string Zipline = "zipline"; // [M3] zipline + insan sapanı (120 + 100 + 80 = 300)
        public const string AutoHorn = "autohorn"; // [M3] otomatik sis düdüğü (170 + 130 = 300)
        public const string GullHorn = "gullhorn"; // [M3] martı düdüğü (90 + 70 = 160)
        public const string Generator = "generator"; // [M4] jeneratör + lamba hattı (300 + 3×55 + 3×45 = 600)
        public const string FlareRamp = "flareramp"; // [M4] fişek rampası (130 + 90 + 60 = 280)
        public const string Rail = "rail";           // [M4] araba rayı (5×75 + tampon 75 = 450)
        public const string Sled = "sled";           // [M4] yokuş kızağı (130 + 60 = 190)

        /// <summary>GDD ÇEKİRDEK DÖNGÜ v3 madde 2b (parça parça satın alma): parça başı fiyat (akçe).
        /// [EKONOMİ 0.15] Boru hattı 3 kısa + 2 uzun = 505; mancınık 170 + 140 + 110 = 420.</summary>
        public static int PartPrice(StationPart p)
        {
            switch (p)
            {
                // [EKONOMİ 0.15] ~×1.45 (11 kurulum 2610 → 3855; docs/progress/economy_0.15.md)
                case StationPart.PipeShort: return 75;
                case StationPart.PipeLong: return 140;
                case StationPart.CatapultFrame: return 170;
                case StationPart.CatapultArm: return 140;
                case StationPart.CatchNet: return 110;
                case StationPart.OilerTank: return 100;
                case StationPart.OilerPipe: return 100;
                case StationPart.CraneMast: return 170;
                case StationPart.CraneBoom: return 150;
                case StationPart.CraneWinch: return 130;
                case StationPart.ZipPosts: return 120;
                case StationPart.ZipCable: return 100;
                case StationPart.SlingBand: return 80;
                case StationPart.HornClockwork: return 170;
                case StationPart.HornBellows: return 130;
                case StationPart.GullHut: return 90;
                case StationPart.GullHorn: return 70;
                case StationPart.Generator: return 300;
                case StationPart.CableReel: return 55;
                case StationPart.LampHead: return 45;
                case StationPart.FlareRack: return 130;
                case StationPart.FlareTubes: return 90;
                case StationPart.FlareCrate: return 60;
                case StationPart.RailSection: return 75;
                case StationPart.BufferStop: return 75;
                case StationPart.SledRunners: return 130;
                case StationPart.GreaseBucket: return 60;
                default: return 100;
            }
        }
        /// <summary>[M4 UI] Kurulumların sabit sırası (bit indeksi; ResultData.stationsBuiltMask). YALNIZ SONA EKLE (en çok 32).</summary>
        public static readonly string[] AllIds = { Pipeline, Catapult, Oiler, Crane, Zipline, AutoHorn, GullHorn, Generator, FlareRamp, Rail, Sled };

        /// <summary>[M4 UI] id listesi → bit maskesi (bilinmeyen id atlanır + uyarı).</summary>
        public static uint MaskOf(System.Collections.Generic.IEnumerable<string> ids)
        {
            uint m = 0;
            if (ids == null) return 0;
            foreach (var id in ids)
            {
                int i = System.Array.IndexOf(AllIds, id);
                if (i >= 0 && i < 32) m |= 1u << i;
                else if (!string.IsNullOrEmpty(id)) UnityEngine.Debug.LogWarning("[FENER] StationCatalog.AllIds'te olmayan kurulum: " + id);
            }
            return m;
        }

        /// <summary>[M4 UI] bit maskesi → id listesi (AllIds sırasıyla).</summary>
        public static System.Collections.Generic.List<string> IdsOf(uint mask)
        {
            var l = new System.Collections.Generic.List<string>();
            for (int i = 0; i < AllIds.Length && i < 32; i++) if ((mask & (1u << i)) != 0) l.Add(AllIds[i]);
            return l;
        }

        /// <summary>[DEMO VİTRİNİ] Demoda yalnız boru hattı + mancınık satın alınır; diğerleri dünyada tebeşir taslak + "Tam sürümde"
        /// tabelası, dükkânda resim + açıklama + TAM SÜRÜMDE damgası (StationManager.PartBlockOf sunucuda reddeder).</summary>
        public static bool DemoLocked(string id) => Demo.IsDemo && !Playground.IsActive && id != Pipeline && id != Catapult; // [v0.15.1] Playground'da kilit yok

        /// <summary>Kurulumun yerelleştirme anahtarı (ad). "st.name.pipeline" vb.</summary>
        public static string NameKey(string id) => "st.name." + id;
        public static string Name(string id) => Loc.Has(NameKey(id)) ? Loc.T(NameKey(id)) : id;

        public static string PartKey(StationPart p) => "st.part." + (int)p;
        public static string PartName(StationPart p) => Loc.Has(PartKey(p)) ? Loc.T(PartKey(p)) : p.ToString();
    }
}
