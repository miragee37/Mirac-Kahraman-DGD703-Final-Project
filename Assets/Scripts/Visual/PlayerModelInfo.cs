// Bekçi karakter modelinin parça yerleşimi (Rayman tarzı ayrık el/ayak). Tüm ofsetler oyuncu kökünden (ayak tabanı, y=0) itibaren,
// karakter +Z yönüne bakar. Kod bu değerlerle parçaları yerleştirip canlandırabilir. Toplam boy ~1.7 m (şapkasız).
using Fener.Core;
using UnityEngine;

namespace Fener.Visual
{
    public static class PlayerModelInfo
    {
        public const float TotalHeight = 1.72f;

        // Gövde (pivot = gövdenin alt-orta noktası)
        public static readonly Vector3 BodyOffset = new Vector3(0f, 0.24f, 0f);
        public const float BodyHeight = 0.9f;
        public const float BodyRadius = 0.34f;

        // Kafa (pivot = boyun / kafanın alt-orta noktası)
        public static readonly Vector3 HeadOffset = new Vector3(0f, 1.12f, 0f);
        public const float HeadHeight = 0.6f;
        public const float HeadRadius = 0.31f;
        // Ağız (kafaya göre; pivot ağız merkezi, Y ölçeği 0.15 = kapalı, 1 = tam açık)
        public static readonly Vector3 MouthOffsetInHead = new Vector3(0f, 0.17f, 0.262f);
        public const float MouthClosedScaleY = 0.18f;
        // Şapka bağlantı noktası (kafaya göre; şapka pivotu = şapkanın alt-orta noktası)
        public static readonly Vector3 HatOffsetInHead = new Vector3(0f, 0.43f, 0f);
        // Kafa üstü isim etiketi
        public static readonly Vector3 NameplateOffset = new Vector3(0f, 2.15f, 0f);

        // Eller (pivot = eldivenin ortası). Sol = -X
        public static readonly Vector3 LeftHandOffset = new Vector3(-0.47f, 0.72f, 0.06f);
        public static readonly Vector3 RightHandOffset = new Vector3(0.47f, 0.72f, 0.06f);
        // Ayaklar (pivot = botun taban ortası)
        public static readonly Vector3 LeftFootOffset = new Vector3(-0.16f, 0f, 0.02f);
        public static readonly Vector3 RightFootOffset = new Vector3(0.16f, 0f, 0.02f);

        // Birinci şahıs kamera yüksekliği önerisi (gözler)
        public static readonly Vector3 EyeOffset = new Vector3(0f, 1.42f, 0.12f);

        // Malzeme slotları
        public const int BodyOverallsSubmesh = 0;   // _BaseColor ile boyanır (Mat_Player_Overalls)
        public const int BodyShirtSubmesh = 1;      // Mat_VertexLit
        public const int HeadSkinSubmesh = 0;       // Mat_Player_Skin (_BaseColor ile ten rengi)
        public const int HeadDetailSubmesh = 1;     // Mat_VertexLit (gözler, kaşlar, burun)

        /// <summary>8 tulum rengi (GDD kozmetikleri). Sıra = profil renk indeksi.</summary>
        public static readonly Color[] OverallColors =
        {
            new Color(0.20f, 0.42f, 0.78f), // Mavi
            new Color(0.85f, 0.25f, 0.22f), // Kırmızı
            new Color(0.27f, 0.64f, 0.33f), // Yeşil
            new Color(0.96f, 0.74f, 0.20f), // Sarı
            new Color(0.60f, 0.36f, 0.75f), // Mor
            new Color(0.96f, 0.50f, 0.18f), // Turuncu
            new Color(0.95f, 0.55f, 0.70f), // Pembe
            new Color(0.22f, 0.74f, 0.76f), // Turkuaz ([QA FIX] antrasit gece görünmüyordu)
        };
        // [POLISH] Yerelleştirildi ("color.N" / "hat.N").
        public static string[] OverallColorNames => new[] { Loc.T("color.0"), Loc.T("color.1"), Loc.T("color.2"), Loc.T("color.3"), Loc.T("color.4"), Loc.T("color.5"), Loc.T("color.6"), Loc.T("color.7") };

        /// <summary>Şapka anahtarları (ArtLibrary prefab/mesh adı: "Hat_" + key). Sıra = profil şapka indeksi; 0 = şapkasız değil, Kasket.</summary>
        public static readonly string[] HatKeys = { "Cap", "Beanie", "Cowboy", "Pirate", "BunnyEars", "TrafficCone", "Captain", "TopHat" };
        public static string[] HatNames => new[] { Loc.T("hat.0"), Loc.T("hat.1"), Loc.T("hats.2"), Loc.T("hats.3"), Loc.T("hat.4"), Loc.T("hat.5"), Loc.T("hats.6"), Loc.T("hat.7") };
    }
}
