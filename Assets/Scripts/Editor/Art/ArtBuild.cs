// Tüm sanat varlıklarını (dokular, malzemeler, post profilleri, mesh'ler, prefab'lar, ArtLibrary) idempotent olarak yeniden üretir.
// Batch: -executeMethod Fener.EditorTools.Art.ArtBuild.BuildAll (bitince editörden çıkar). Menü: Fener/Art/Build All.
using System;
using Fener.Visual;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class ArtBuild
    {
        [MenuItem("Fener/Art/Build All")]
        public static void BuildAllMenu() => Run();

        /// <summary>Batch modunda çağrılırsa iş bitince EditorApplication.Exit çağırır.</summary>
        public static void BuildAll()
        {
            int code = 0;
            try { Run(); }
            catch (Exception e) { Debug.LogError("[FENER] ArtBuild failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        public static void Run()
        {
            var t0 = DateTime.Now;
            Models.All.Clear();
            AssetDatabase.Refresh();
            ArtTextures.BuildAll();
            UITextures.BuildAll();
            ArtMaterials.BuildAll();
            ArtVolumes.BuildAll();
            TerrainGen.Build();
            LighthouseGen.Build();
            BuildingsGen.Build();
            DoorsGen.Build(); // [Kapılar] menteşeli kanatlar
            NatureGen.Build();
            PropsGen.Build();
            GameplayPropsGen.Build();
            StationGen.Build(); // [M2 sanat]
            M3Gen.Build();      // [M3 sanat]
            M4Gen.Build();      // [M4 sanat]
            M5Gen.Build();      // [M5 sanat] telsiz kulübesi, enkaz yığınları, değerli eşyalar
            M6Gen.Build();      // [M6 sanat] amiral gemisi + final süsü
            ItemsGen.Build();
            CharactersGen.Build();
            CreaturesGen.Build();
            VehiclesGen.Build();
            AssetDatabase.SaveAssets();
            ArtPrefabs.BuildAll();
            BuildLibrary();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[FENER] ArtBuild done: {Models.All.Count} meshes, {ArtMaterials.All.Count} materials, {ArtPrefabs.All.Count} prefabs in {(DateTime.Now - t0).TotalSeconds:F1}s");
        }

        static void BuildLibrary()
        {
            ArtIO.EnsureFolder(ArtIO.Root + "/Settings/Game");
            var lib = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtIO.ArtLibraryPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<ArtLibrary>(); AssetDatabase.CreateAsset(lib, ArtIO.ArtLibraryPath); }
            lib.EditorClear();
            foreach (var m in Models.All.Values)
            {
                lib.EditorSet(lib.meshes, m.name, m.mesh);
                if (m.collider != null) lib.EditorSet(lib.meshes, m.collider.name, m.collider);
            }
            foreach (var kv in ArtMaterials.All) lib.EditorSet(lib.materials, kv.Key, kv.Value);
            foreach (var kv in ArtPrefabs.All) lib.EditorSet(lib.prefabs, kv.Key, kv.Value);
            lib.EditorSet(lib.misc, "Volume_Night", ArtVolumes.Night);
            lib.EditorSet(lib.misc, "Volume_Dusk", ArtVolumes.Dusk);
            lib.EditorSet(lib.misc, "Tex_Noise", ArtTextures.Noise);
            foreach (var kv in UITextures.All) lib.EditorSet(lib.misc, kv.Key, kv.Value);
            EditorUtility.SetDirty(lib);
        }
    }
}
