// [M5 kod] Kör Gece ağ nesnesi (sanat yok): kök = NetworkObject + EclipseManager (tutulma eğrisi, hortlak istilası) + SosDirector
// (telsiz SOS → enkaz avı); çocuk "RadioInteract" = telsiz [E] tetiği (RadioSet), çalışma anında sanatın "RadioUse" noktasına taşınır.
// PrefabFactory.BuildAll → BuildEclipseSystems (ağ prefab listesine; SOS eşyaları PrefabFactory.BuildSosLoot), SceneFactory.BuildIsland → PlaceEclipseSystems.
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using static Fener.EditorTools.Build.BuildUtil;

namespace Fener.EditorTools.Build
{
    public static class EclipseBuild
    {
        public const string EclipseSysPath = "Assets/Game/Prefabs/Gameplay/EclipseSystems.prefab";

        public static GameObject BuildEclipseSystems(List<GameObject> sosLoot)
        {
            var root = new GameObject("EclipseSystems");
            root.AddComponent<NetworkObject>();
            root.AddComponent<EclipseManager>();
            var sos = root.AddComponent<SosDirector>();

            var radio = Child(root.transform, "RadioInteract", new Vector3(0f, -500f, 0f)); // RadioUse bulunana dek uzakta
            radio.layer = Layers.Interactable;
            var bc = radio.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(1.3f, 1.4f, 1.3f);
            radio.AddComponent<RadioSet>();

            Set(sos, "radioTrigger", radio.transform);
            var so = new SerializedObject(sos);
            var arr = so.FindProperty("lootPrefabs");
            arr.arraySize = sosLoot != null ? sosLoot.Count : 0;
            for (int i = 0; i < arr.arraySize; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = sosLoot[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            if (arr.arraySize == 0) Debug.LogError("[FENER][Build] EclipseSystems: SOS eşyası yok");

            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            return SavePrefab(root, EclipseSysPath);
        }

        public static void PlaceEclipseSystems(Transform gameplay)
        {
            var go = Instance(LoadPrefab(EclipseSysPath), gameplay, Vector3.zero, null, "EclipseSystems");
            if (go.GetComponent<EclipseManager>() == null || go.GetComponent<SosDirector>() == null) Debug.LogError("[FENER][Build] EclipseSystems: EclipseManager/SosDirector yok");
        }
    }
}
