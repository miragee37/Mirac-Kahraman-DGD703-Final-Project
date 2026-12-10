// Split from StationTypes.cs (one type per file).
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
}
