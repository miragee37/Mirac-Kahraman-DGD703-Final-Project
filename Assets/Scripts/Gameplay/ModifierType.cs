// Split from GameplayTypes.cs (one type per file).
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Gece değiştiricisi (GDD 3). Başarılı gecenin sonunda 3'ü önerilir, sadece sonraki gece geçerlidir.</summary>
    public enum ModifierType : byte
    {
        None = 0,
        Moonlight = 1,      // Ay Işığı
        LowGravity = 2,     // Düşük Yerçekimi
        SlipperyRocks = 3,  // Kaygan Kayalar
        GullInvasion = 4,   // Martı İstilası
        GlassLike = 5,      // Cam Gibi
        ThickFog = 6,       // Kalın Sis
        Storm = 7,          // Fırtına
        PlentyFuel = 8,     // Bol Yakıt
    }
}
