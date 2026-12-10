// Zemin türü işareti: collider'a (veya ebeveynine) ekleyin; adım sesi buna göre seçilir (kum/ahşap/taş).
// Bileşen yoksa fizik malzemesi adına bakılır, o da yoksa kum varsayılır.
using UnityEngine;

namespace Fener.Audio
{
    public enum SurfaceType { Sand, Wood, Stone }

    [DisallowMultipleComponent]
    public class FootstepSurface : MonoBehaviour
    {
        [SerializeField, Tooltip("Bu zeminin türü (adım sesi seçimi)")] SurfaceType surface = SurfaceType.Sand;
        public SurfaceType Surface { get => surface; set => surface = value; }

        public static SurfaceType GetSurface(Collider c, SurfaceType fallback = SurfaceType.Sand)
        {
            if (c == null) return fallback;
            var fs = c.GetComponentInParent<FootstepSurface>();
            if (fs != null) return fs.surface;
            if (c is TerrainCollider) return SurfaceType.Sand;
            var pm = c.sharedMaterial;
            if (pm != null)
            {
                string n = pm.name.ToLowerInvariant();
                if (n.Contains("wood") || n.Contains("plank") || n.Contains("ahsap")) return SurfaceType.Wood;
                if (n.Contains("stone") || n.Contains("rock") || n.Contains("metal") || n.Contains("tas") || n.Contains("concrete")) return SurfaceType.Stone;
                if (n.Contains("sand") || n.Contains("kum") || n.Contains("grass")) return SurfaceType.Sand;
            }
            return fallback;
        }

        public static string IdFor(SurfaceType s)
        {
            switch (s)
            {
                case SurfaceType.Wood: return "footstep_wood";
                case SurfaceType.Stone: return "footstep_stone";
                default: return "footstep_sand";
            }
        }

        public static string GetFootstepId(Collider c) => IdFor(GetSurface(c));
    }
}
