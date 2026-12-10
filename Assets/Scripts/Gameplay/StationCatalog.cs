// Split from StationTypes.cs (one type per file).
using Fener.Core;

namespace Fener.Gameplay
{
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
