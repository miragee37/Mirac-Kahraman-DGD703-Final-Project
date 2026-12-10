// Katman sabitleri (GDD 10) ve çalışma anında fizik çarpışma matrisi kurulumu, küçük yardımcılar.
// Hayalet katmanı yalnızca duvar/zemin (Default, Environment) ile çarpışır.
using UnityEngine;

namespace Fener.Core
{
    public static class Layers
    {
        public const int Default = 0;
        public const int IgnoreRaycast = 2;
        public const int Player = 6;
        public const int Item = 7;
        public const int Enemy = 8;
        public const int Ghost = 9;
        public const int Interactable = 10;
        public const int Water = 11;
        public const int Environment = 12;

        public static int Mask(params int[] layers) { int m = 0; foreach (var l in layers) m |= 1 << l; return m; }

        /// <summary>Işık/ses engelleme için: duvar ve zemin.</summary>
        public static int OcclusionMask => (1 << Default) | (1 << Environment);
        /// <summary>[Kapılar] Üçüncü şahıs kamera engeli (emote/foto): duvar + zemin + katı etkileşim nesneleri (kapı kanatları; tetikler sorguda yok sayılır).</summary>
        public static int CameraObstacleMask => OcclusionMask | (1 << Interactable);
        /// <summary>Etkileşim raycast'i: hayalet ve su hariç her şey.</summary>
        public static int InteractMask => ~((1 << Ghost) | (1 << Water) | (1 << IgnoreRaycast));
        /// <summary>Zemin algılama: oyuncular, hayaletler, su hariç.</summary>
        public static int GroundMask => ~((1 << Player) | (1 << Ghost) | (1 << Water) | (1 << IgnoreRaycast));

        static bool s_Applied;

        /// <summary>Çarpışma matrisini kurar (idempotent). Hayalet: oyuncu/eşya/düşman/hayalet/etkileşim/su ile çarpışmaz.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void ApplyCollisionMatrix()
        {
            if (s_Applied) return;
            s_Applied = true;
            Physics.IgnoreLayerCollision(Ghost, Player, true);
            Physics.IgnoreLayerCollision(Ghost, Item, true);
            Physics.IgnoreLayerCollision(Ghost, Enemy, true);
            Physics.IgnoreLayerCollision(Ghost, Ghost, true);
            Physics.IgnoreLayerCollision(Ghost, Interactable, true);
            Physics.IgnoreLayerCollision(Ghost, Water, true);
        }

        /// <summary>Kök ve tüm çocuklardaki collider'ların katmanını değiştirir (renderer'lar dokunulmaz).</summary>
        public static void SetColliderLayers(GameObject root, int layer)
        {
            if (root == null) return;
            root.layer = layer;
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) c.gameObject.layer = layer;
        }

        public static void SetLayerRecursive(GameObject root, int layer)
        {
            if (root == null) return;
            root.layer = layer;
            foreach (Transform t in root.transform) SetLayerRecursive(t.gameObject, layer);
        }
    }

}
