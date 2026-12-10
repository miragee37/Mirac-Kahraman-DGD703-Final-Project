// Üretilen varlıkları diske kaydetme yardımcıları (GUID korunarak üzerine yazma = idempotent) ve model kaydı.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class ArtIO
    {
        // [UI/UX] Assets/Game kaldırıldı: Art/, Prefabs/, Settings/Game/ altına dağıtıldı.
        public const string Root = "Assets";
        public const string ModelsRoot = Root + "/Art/Models";
        public const string MaterialsRoot = Root + "/Art/Materials";
        public const string TexturesRoot = Root + "/Art/Textures";
        public const string ShadersRoot = Root + "/Art/Shaders";
        public const string EnvPrefabRoot = Root + "/Prefabs/Environment";
        public const string ArtLibraryPath = Root + "/Settings/Game/ArtLibrary.asset";
        public const string VolumesRoot = Root + "/Settings/Game/Volumes";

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

}
