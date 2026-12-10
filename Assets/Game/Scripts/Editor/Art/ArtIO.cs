// Üretilen varlıkları diske kaydetme yardımcıları (GUID korunarak üzerine yazma = idempotent) ve model kaydı.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class ArtIO
    {
        public const string Root = "Assets/Game";
        public const string ModelsRoot = Root + "/Models";
        public const string MaterialsRoot = Root + "/Materials";
        public const string TexturesRoot = Root + "/Textures";
        public const string ShadersRoot = Root + "/Shaders";
        public const string EnvPrefabRoot = Root + "/Prefabs/Environment";
        public const string ArtLibraryPath = Root + "/Settings/ArtLibrary.asset";
        public const string VolumesRoot = Root + "/Settings/Volumes";

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        /// <summary>Mesh'i Models/category/name.asset olarak kaydeder (varsa içeriği değiştirilir, GUID korunur).</summary>
        public static Mesh SaveMesh(Mesh mesh, string category)
        {
            string folder = ModelsRoot + "/" + category;
            EnsureFolder(folder);
            string path = folder + "/" + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = mesh.name;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static Material GetOrCreateMaterial(string name, Shader shader)
        {
            EnsureFolder(MaterialsRoot);
            string path = MaterialsRoot + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Texture2D'yi PNG olarak kaydeder ve içe aktarma ayarlarını yapar.</summary>
        public static Texture2D SaveTexture(Texture2D tex, string name, bool alphaIsTransparency, TextureWrapMode wrap, bool linear = false, bool mipmaps = true)
        {
            EnsureFolder(TexturesRoot);
            string path = TexturesRoot + "/" + name + ".png";
            File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = alphaIsTransparency;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.wrapMode = wrap;
            imp.sRGBTexture = !linear;
            imp.mipmapEnabled = mipmaps;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.filterMode = FilterMode.Bilinear;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Sahne objesini prefab olarak kaydeder ve geçici objeyi siler.</summary>
        public static GameObject SavePrefab(GameObject go, string folder, string name = null)
        {
            EnsureFolder(folder);
            string path = folder + "/" + (name ?? go.name) + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }

    /// <summary>Üretilmiş bir modelin bilgisi: mesh, alt-mesh slot adları, opsiyonel çarpışma mesh'i.</summary>
    public class ModelInfo
    {
        public string name;
        public string category;
        public Mesh mesh;
        public List<string> slots;
        public Mesh collider;
    }

    /// <summary>Bu oturumda üretilen tüm modellerin kaydı (prefab kurucu ve ArtLibrary bunu kullanır).</summary>
    public static class Models
    {
        public static readonly Dictionary<string, ModelInfo> All = new Dictionary<string, ModelInfo>();

        public static ModelInfo Save(MeshBuilder b, string name, string category, bool smooth = false, float smoothAngle = 180f, float aoHeight = -1f)
        {
            if (category != "Environment")
            {
                var bnd = b.ComputeBounds();
                float h = aoHeight > 0f ? aoHeight : Mathf.Clamp(bnd.size.y * 0.35f, 0.05f, 1.2f);
                b.ApplyFakeAO(h, category.StartsWith("Characters") ? 0.15f : 0.3f);
            }
            var mesh = b.Build(name, smooth, smoothAngle);
            var slots = new List<string>(b.BuiltSlots);
            mesh = ArtIO.SaveMesh(mesh, category);
            var info = new ModelInfo { name = name, category = category, mesh = mesh, slots = slots };
            All[name] = info;
            return info;
        }

        /// <summary>Kayıtlı modele çarpışma mesh'i ekler (ad: name + "_Col").</summary>
        public static Mesh SaveCollider(ModelInfo info, MeshBuilder colBuilder)
        {
            var col = colBuilder.BuildCollider(info.name + "_Col");
            col = ArtIO.SaveMesh(col, info.category + "/Colliders");
            info.collider = col;
            return col;
        }

        public static ModelInfo Get(string name)
        {
            if (!All.TryGetValue(name, out var m)) throw new KeyNotFoundException("Model not generated: " + name);
            return m;
        }

        public static Material[] MaterialsFor(ModelInfo info)
        {
            var mats = new Material[info.slots.Count];
            for (int i = 0; i < mats.Length; i++) mats[i] = ArtMaterials.ForSlot(info.slots[i]);
            return mats;
        }
    }
}
