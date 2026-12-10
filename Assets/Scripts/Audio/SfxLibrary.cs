// Ses kütüphanesi: id -> klip varyasyonları + çalma ayarları. Fener/Audio/Generate All ile otomatik doldurulur.
// Değerleri Inspector'dan değiştirebilirsiniz (ses seviyesi, perde rastgeleliği, 3D mesafeler).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Audio
{
    [CreateAssetMenu(menuName = "Fener/Audio/Sfx Library", fileName = "SfxLibrary")]
    public class SfxLibrary : ScriptableObject
    {
        [Tooltip("Tüm ses girdileri")] public List<SfxEntry> entries = new List<SfxEntry>();

        Dictionary<string, SfxEntry> map;
        readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();

        void OnEnable() { map = null; }
        void OnValidate() { map = null; }

        void Build()
        {
            map = new Dictionary<string, SfxEntry>(StringComparer.Ordinal);
            foreach (var e in entries)
                if (e != null && !string.IsNullOrEmpty(e.id)) map[e.id] = e;
        }

        public bool TryGet(string id, out SfxEntry entry)
        {
            if (map == null) Build();
            entry = null;
            return id != null && map.TryGetValue(id, out entry) && entry.variations != null && entry.variations.Length > 0;
        }

        public bool Has(string id) => TryGet(id, out _);

        /// <summary>Rastgele bir varyasyon seçer (art arda aynısını vermemeye çalışır).</summary>
        public AudioClip PickClip(SfxEntry e)
        {
            if (e == null || e.variations == null || e.variations.Length == 0) return null;
            int n = e.variations.Length;
            if (n == 1) return e.variations[0];
            int k;
            if (!lastPick.TryGetValue(e.id, out int last)) k = UnityEngine.Random.Range(0, n);
            else { k = UnityEngine.Random.Range(0, n - 1); if (k >= last) k++; }
            lastPick[e.id] = k;
            return e.variations[k];
        }

        public AudioClip GetClip(string id) => TryGet(id, out var e) ? PickClip(e) : null;

        public void Invalidate() { map = null; }
    }
}
