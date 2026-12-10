// Ses kütüphanesi: id -> klip varyasyonları + çalma ayarları. Fener/Audio/Generate All ile otomatik doldurulur.
// Değerleri Inspector'dan değiştirebilirsiniz (ses seviyesi, perde rastgeleliği, 3D mesafeler).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Audio
{
    public enum SoundCategory { Sfx, UI, Ambience, Music, Voice }

    [Serializable]
    public class SfxEntry
    {
        [Tooltip("Sesin kimliği (kod bu isimle çağırır)")] public string id;
        [Tooltip("Varyasyonlar; her çalışta rastgele biri seçilir")] public AudioClip[] variations = new AudioClip[0];
        [Tooltip("Temel ses seviyesi (0..1)")] [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Rastgele perde oranı (0.05 = ±%5)")] [Range(0f, 0.5f)] public float pitchRandom = 0.05f;
        [Tooltip("0 = 2D, 1 = tam 3D")] [Range(0f, 1f)] public float spatialBlend = 1f;
        [Tooltip("3D: bu mesafeye kadar tam ses")] public float minDistance = 2f;
        [Tooltip("3D: bu mesafeden sonra azalma durur")] public float maxDistance = 40f;
        [Tooltip("Ses kategorisi (seviye ayarı için)")] public SoundCategory category = SoundCategory.Sfx;
        [Tooltip("Döngülü ses mi (PlayAttached loop için önerilir)")] public bool loop;
        [Tooltip("Aynı anda en fazla kaç kopya (0 = sınırsız)")] public int maxInstances = 6;
    }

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
