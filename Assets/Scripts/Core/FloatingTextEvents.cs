// Split from Layers.cs (one type per file).
using UnityEngine;

namespace Fener.Core
{
    /// <summary>Arayüz için uçan yazı olayı ("-12$" vb.). UI agent dinler. Yerel çağrılır (ağ RPC'leri kendi tarafında tetikler).</summary>
    public static class FloatingTextEvents
    {
        public static event System.Action<Vector3, string, Color> OnShow;
        public static void Show(Vector3 worldPos, string text, Color color) => OnShow?.Invoke(worldPos, Loc.Resolve(text), color); // [LEFTOVERS] ağdan anahtar gelebilir
    }
}
