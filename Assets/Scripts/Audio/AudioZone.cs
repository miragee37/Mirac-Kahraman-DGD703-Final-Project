// İç mekân ses bölgesi (ör. kulübe): dinleyici bu collider'ın içindeyken dış ambiyans boğuklaşır/kısılır
// ve isteğe bağlı ek bir katman (ör. soba çıtırtısı) çalar. Box/Sphere/Capsule collider (trigger) önerilir.
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Audio
{
    [RequireComponent(typeof(Collider))]
    public class AudioZone : MonoBehaviour
    {
        public static readonly List<AudioZone> All = new List<AudioZone>();

        [SerializeField, Tooltip("Dış seslerin alçak geçiren filtre frekansı (Hz). 22000 = boğma yok")] float muffleCutoff = 900f;
        [SerializeField, Tooltip("Dış ambiyansın ses çarpanı (0..1)")] [Range(0f, 1f)] float outdoorVolume = 0.45f;
        [SerializeField, Tooltip("Müziğin ses çarpanı (0..1)")] [Range(0f, 1f)] float musicVolume = 0.85f;
        [SerializeField, Tooltip("İçeride ek çalacak ambiyans id'si (boş = yok)")] string extraLayerId = "amb_stove_crackle";
        [SerializeField, Tooltip("Ek katmanın ses seviyesi")] [Range(0f, 1f)] float extraVolume = 0.5f;
        [SerializeField, Tooltip("Üst üste binen bölgelerde yüksek öncelik kazanır")] int priority;

        Collider col;

        public float MuffleCutoff => muffleCutoff;
        public float OutdoorVolume => outdoorVolume;
        public float MusicVolume => musicVolume;
        public string ExtraLayerId => extraLayerId;
        public float ExtraVolume => extraVolume * ExtraScale;
        /// <summary>[M4] Çalışma anı çarpanı (şömine: sönükken 0 → soba çıtırtısı susar).</summary>
        [System.NonSerialized] public float ExtraScale = 1f;
        public int Priority => priority;

        void Reset()
        {
            var c = GetComponent<Collider>();
            if (c != null) c.isTrigger = true;
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public bool Contains(Vector3 p)
        {
            if (col == null) col = GetComponent<Collider>();
            if (col == null || !col.enabled) return false;
            if (!col.bounds.Contains(p)) return false;
            if (col is MeshCollider mc && !mc.convex) return true;
            return (col.ClosestPoint(p) - p).sqrMagnitude < 1e-4f;
        }

        /// <summary>Verilen noktadaki en yüksek öncelikli bölge (yoksa null).</summary>
        public static AudioZone Find(Vector3 p)
        {
            AudioZone best = null;
            for (int i = 0; i < All.Count; i++)
            {
                var z = All[i];
                if (z == null || !z.isActiveAndEnabled) continue;
                if (!z.Contains(p)) continue;
                if (best == null || z.priority > best.priority) best = z;
            }
            return best;
        }

        void OnDrawGizmosSelected()
        {
            var c = GetComponent<Collider>();
            if (c == null) return;
            Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.25f);
            Gizmos.DrawCube(c.bounds.center, c.bounds.size);
        }
    }
}
