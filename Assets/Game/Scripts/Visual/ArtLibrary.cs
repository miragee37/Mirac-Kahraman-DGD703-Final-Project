// Kodla üretilen tüm görsel varlıkların (mesh, malzeme, prefab) isimle bulunduğu katalog.
// Assets/Game/Settings/ArtLibrary.asset — Fener/Art/Build All komutu ile otomatik doldurulur.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Visual
{
    [CreateAssetMenu(menuName = "Fener/Art Library", fileName = "ArtLibrary")]
    public class ArtLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("Varlığın anahtar adı (ör. Player_Body, Mat_VertexLit, Prefab_PineTree_A)")]
            public string key;
            public UnityEngine.Object asset;
        }

        [Tooltip("Mesh varlıkları (anahtar = mesh adı)")]
        public List<Entry> meshes = new List<Entry>();
        [Tooltip("Malzemeler (anahtar = Mat_...)")]
        public List<Entry> materials = new List<Entry>();
        [Tooltip("Prefab'lar (anahtar = prefab adı, ör. PineTree_A, Lighthouse)")]
        public List<Entry> prefabs = new List<Entry>();
        [Tooltip("Dokular ve diğer varlıklar (VolumeProfile vb.)")]
        public List<Entry> misc = new List<Entry>();

        /// <summary>En son yüklenen kütüphane (bir sahne objesi ya da kod tarafından referanslandığında dolar).</summary>
        public static ArtLibrary Current { get; private set; }

        Dictionary<string, UnityEngine.Object> _lookup;

        void OnEnable()
        {
            Current = this;
            _lookup = null;
        }

        void BuildLookup()
        {
            _lookup = new Dictionary<string, UnityEngine.Object>(StringComparer.Ordinal);
            void AddAll(List<Entry> list)
            {
                if (list == null) return;
                foreach (var e in list)
                    if (e != null && !string.IsNullOrEmpty(e.key) && e.asset != null)
                        _lookup[e.key] = e.asset;
            }
            AddAll(meshes); AddAll(materials); AddAll(prefabs); AddAll(misc);
        }

        public UnityEngine.Object Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_lookup == null) BuildLookup();
            _lookup.TryGetValue(key, out var o);
            return o;
        }

        public T Get<T>(string key) where T : UnityEngine.Object => Get(key) as T;
        public Mesh GetMesh(string key) => Get<Mesh>(key);
        public Material GetMaterial(string key) => Get<Material>(key);
        public GameObject GetPrefab(string key) => Get<GameObject>(key);
        public bool Has(string key) => Get(key) != null;

        public IEnumerable<string> AllKeys()
        {
            if (_lookup == null) BuildLookup();
            return _lookup.Keys;
        }

#if UNITY_EDITOR
        /// <summary>Editör üreticisi tarafından kullanılır.</summary>
        public void EditorSet(List<Entry> list, string key, UnityEngine.Object asset)
        {
            var e = list.Find(x => x.key == key);
            if (e == null) list.Add(new Entry { key = key, asset = asset });
            else e.asset = asset;
            _lookup = null;
        }

        public void EditorClear()
        {
            meshes.Clear(); materials.Clear(); prefabs.Clear(); misc.Clear();
            _lookup = null;
        }
#endif
    }
}
