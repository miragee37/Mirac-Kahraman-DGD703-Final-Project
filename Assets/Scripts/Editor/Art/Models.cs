// Split from ArtIO.cs (one type per file).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.Art
{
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
