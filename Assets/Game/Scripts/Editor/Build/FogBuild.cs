// [M3] Sis sistemi ağ nesnesi: kök = el sis düdüğü (Props/FogHornCrank) kökü; FogManager (sis + sis dalgası) + FogHornCrank ([E] kol).
// PrefabFactory.BuildAll → BuildFogSystems (ağ prefab listesine), SceneFactory.BuildIsland → PlaceFogSystems (StationAnchors.FogHornCrankPos/Yaw).
using Fener.Core;
using Fener.Gameplay;
using Fener.Visual;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using static Fener.EditorTools.Build.BuildUtil;

namespace Fener.EditorTools.Build
{
    public static class FogBuild
    {
        public const string FogSysPath = "Assets/Game/Prefabs/Gameplay/FogSystems.prefab";

        public static GameObject BuildFogSystems()
        {
            var root = new GameObject("FogSystems");
            root.AddComponent<NetworkObject>();
            var vis = Instance(Env("Props/FogHornCrank"), root.transform, Vector3.zero, null, "Visual");
            Transform F(string n) { var t = vis.transform.Find(n); if (t == null) Debug.LogError($"[FENER][Build] FogHornCrank: '{n}' yok"); return t; }
            var crank = F("Crank"); var bellows = F("Bellows"); var mouth = F("HornMouth");
            var body = F("Body");
            if (body != null) Layers.SetColliderLayers(body.gameObject, Layers.Environment);
            // [E] tetiği: gövde + kol tarafı (kol yerel +X'te)
            var go = Child(root.transform, "Interact", new Vector3(0.25f, 0.85f, 0.25f));
            go.layer = Layers.Interactable;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(2.0f, 1.6f, 1.8f);
            var horn = root.AddComponent<FogHornCrank>();
            Set(horn, "crank", crank);
            Set(horn, "bellows", bellows);
            Set(horn, "hornMouth", mouth);
            root.AddComponent<FogManager>();
            root.AddComponent<StormManager>(); // [M4] fırtına + soğuk barı (hava durumu aynı ağ nesnesinde)
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            return SavePrefab(root, FogSysPath);
        }

        public static void PlaceFogSystems(Transform gameplay)
        {
            var go = Instance(LoadPrefab(FogSysPath), gameplay, Vector3.zero, null, "FogSystems");
            go.transform.SetPositionAndRotation(StationAnchors.FogHornCrankPos, Quaternion.Euler(0f, StationAnchors.FogHornCrankYaw, 0f));
        }
    }
}
