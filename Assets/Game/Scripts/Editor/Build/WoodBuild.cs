// [M4] Ağaç kesme + şömine ağ nesnesi (kök dünya orijininde): 5 kesilebilir ağaç (Props/FellTree_1..5, StationAnchors.FellTreeDefs)
// + TreeFelling; "Hearth" çocuğu (StationAnchors.HearthPos, yaw 90) + Hearth ([E] tetiği soba önünde).
// PrefabFactory.BuildAll → BuildWoodSystems (ağ prefab listesine), SceneFactory.BuildIsland → PlaceWoodSystems (soba/kulübe sanatını bağlar).
using Fener.Core;
using Fener.Gameplay;
using Fener.Visual;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using static Fener.EditorTools.Build.BuildUtil;

namespace Fener.EditorTools.Build
{
    public static class WoodBuild
    {
        public const string WoodSysPath = "Assets/Game/Prefabs/Gameplay/WoodSystems.prefab";

        public static GameObject BuildWoodSystems()
        {
            var root = new GameObject("WoodSystems");
            root.AddComponent<NetworkObject>();
            int n = StationAnchors.FellTreeDefs.Length;
            var arr = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                var d = StationAnchors.FellTreeDefs[i];
                var t = Instance(Env("Props/FellTree_" + (i + 1)), root.transform, StationAnchors.FellTreePos(i) + Vector3.down * 0.05f, Quaternion.Euler(0f, d.fallYaw, 0f), "FellTree_" + (i + 1));
                if (t == null) { Debug.LogError($"[FENER][Build] FellTree_{i + 1} sanat prefab'ı yok"); continue; }
                t.transform.localScale = Vector3.one * d.scale;
                Layers.SetColliderLayers(t, Layers.Environment);
                foreach (var nm in new[] { "Stump", "Standing", "Standing/Trunk", "Standing/Trunk/ChopNotch", "Fallen", "Fallen/Log", "Fallen/Log/WoodSpawn_0" })
                    if (t.transform.Find(nm) == null) Debug.LogError($"[FENER][Build] FellTree_{i + 1}: '{nm}' yok");
                var fallen = t.transform.Find("Fallen"); if (fallen != null) fallen.gameObject.SetActive(false);
                var notch = t.transform.Find("Standing/Trunk/ChopNotch"); if (notch != null) notch.gameObject.SetActive(false);
                t.AddComponent<FellTreeView>();
                arr[i] = t.transform;
            }
            var tf = root.AddComponent<TreeFelling>();
            Set(tf, "trees", arr);

            // şömine: soba ile aynı kök (yerel +Z doğu duvarı; soba kapağı yerel -Z tarafında)
            var hgo = Child(root.transform, "Hearth", StationAnchors.HearthPos, Quaternion.Euler(0f, StationAnchors.HearthYaw, 0f));
            var trig = Child(hgo.transform, "Interact", new Vector3(0f, 0.6f, -0.35f));
            trig.layer = Layers.Interactable;
            var bc = trig.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(1.0f, 1.2f, 1.0f);
            hgo.AddComponent<Hearth>();

            foreach (var c in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
            return SavePrefab(root, WoodSysPath);
        }

        /// <summary>Sahneye koyar ve şömine görsellerini (soba FireGlow/Fire, kulübe StoveGlow/ChimneySmoke) bağlar; statik bayrakları siler.</summary>
        public static void PlaceWoodSystems(Transform gameplay, Transform island)
        {
            var go = Instance(LoadPrefab(WoodSysPath), gameplay, Vector3.zero, null, "WoodSystems");
            var hearth = go.GetComponentInChildren<Hearth>(true);
            if (hearth == null) { Debug.LogError("[FENER][Build] WoodSystems: Hearth yok"); return; }
            var stove = island.Find("Props/CabinInterior/Stove");
            var cabin = island.Find("Buildings/Cabin");
            if (stove == null || cabin == null) { Debug.LogError("[FENER][Build] Şömine: Props/CabinInterior/Stove ya da Buildings/Cabin yok"); return; }
            var glow = stove.Find("FireGlow"); var fire = stove.Find("Fire");
            var room = cabin.Find("StoveGlow"); var smoke = cabin.Find("ChimneySmoke");
            if (glow == null || fire == null) Debug.LogError("[FENER][Build] Şömine: soba FireGlow/Fire yok (M4 sanatı yeniden üretilmeli)");
            if (room == null) Debug.LogWarning("[FENER][Build] Şömine: kulübe StoveGlow ışığı yok");
            foreach (var t in new[] { glow, fire, room })
                if (t != null) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            Set(hearth, "fireGlow", glow != null ? glow.gameObject : null);
            Set(hearth, "fireLight", fire != null ? fire.GetComponent<Light>() : null);
            Set(hearth, "roomGlow", room != null ? room.GetComponent<Light>() : null);
            Set(hearth, "chimneySmoke", smoke != null ? smoke.GetComponentInChildren<ParticleSystem>(true) : null);
        }
    }
}
