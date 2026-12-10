// [PLAYGROUND] Deneme modu ağ nesnesi (NetworkObject + PlaygroundDirector, sanat yok). Island sahnesine konur; normal oyunda pasif.
// Karar: ayrı sahne/Island kopyası YERİNE Island + "hepsi kurulu" modu: bütün kurulumlar/anchor'lar Island sanatına bağlı
// (StationAnchors/IslandLayout), kopya sahne her yeni mekanikte iki yerde bakım ve iki kat build boyutu demek. Mod bayrağı:
// Core/Playground (FENER_PLAYGROUND tanımı ya da "-playground"). Exe: GameBuilder.BuildPlaygroundBatch.
// PrefabFactory.BuildAll → BuildPlaygroundSystems (ağ prefab listesine), SceneFactory.BuildIsland → PlacePlaygroundSystems.
using Fener.Gameplay;
using Unity.Netcode;
using UnityEngine;
using static Fener.EditorTools.Build.BuildUtil;

namespace Fener.EditorTools.Build
{
    public static class PlaygroundBuild
    {
        public const string PlaygroundSysPath = "Assets/Game/Prefabs/Gameplay/PlaygroundSystems.prefab";

        public static GameObject BuildPlaygroundSystems()
        {
            var root = new GameObject("PlaygroundSystems");
            root.AddComponent<NetworkObject>();
            root.AddComponent<PlaygroundDirector>();
            return SavePrefab(root, PlaygroundSysPath);
        }

        public static void PlacePlaygroundSystems(Transform gameplay)
        {
            var go = Instance(LoadPrefab(PlaygroundSysPath), gameplay, Vector3.zero, null, "PlaygroundSystems");
            if (go.GetComponent<PlaygroundDirector>() == null) Debug.LogError("[FENER][Build] PlaygroundSystems: PlaygroundDirector yok");
        }
    }
}
