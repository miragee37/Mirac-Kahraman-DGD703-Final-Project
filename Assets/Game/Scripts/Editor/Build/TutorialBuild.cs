// [EĞİTİM] Kulübe eğitimi ağ nesnesi (kök dünya orijininde): CabinTutorial + kulübenin DOĞU avlusunda (kulübe pedi üstü)
// tebeşir dairesi (adım 1), dal/varil/parça doğum noktaları, eğitim vanası (PipeValveRig sanatı + sızıntı efekti, adım 5),
// eğitim kazığı (tebeşir + bayraklı kazık / takılınca kısa boru; MeshBuilder ile burada üretilir, adım 6).
// "Props" kökü yalnız eğitim sürerken açık (CabinTutorial.ApplyProps).
// PrefabFactory.BuildAll → BuildTutorialSystems (ağ prefab listesine), SceneFactory.BuildIsland → PlaceTutorialSystems.
using System.Collections.Generic;
using System.Linq;
using Fener.Core;
using Fener.EditorTools.Art;
using Fener.Gameplay;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using static Fener.EditorTools.Build.BuildUtil;

namespace Fener.EditorTools.Build
{
    public static class TutorialBuild
    {
        public const string TutorialSysPath = "Assets/Game/Prefabs/Gameplay/TutorialSystems.prefab";

        // kulübe (0,-70) 9×7, kapı güneyde; pedin düz kısmı x ≤ 7.5. Doğu avlusu (kamp ateşi batıda, iskele güneyde).
        static readonly Vector2 YardXZ = new Vector2(7.6f, -71.0f);
        static readonly Vector2[] BranchXZ = { new Vector2(6.6f, -72.7f), new Vector2(7.3f, -73.3f) };
        static readonly Vector2 BarrelXZ = new Vector2(9.4f, -68.6f);
        static readonly Vector2 ValveXZ = new Vector2(10.0f, -73.4f);
        static readonly Vector2 StakeXZ = new Vector2(9.6f, -65.9f);
        static readonly Vector2 PartXZ = new Vector2(7.6f, -67.0f);

        static Vector3 W(Vector2 xz) => Ground(xz.x, xz.y);

        public static GameObject BuildTutorialSystems()
        {
            var root = new GameObject("TutorialSystems");
            root.AddComponent<NetworkObject>();
            var ct = root.AddComponent<CabinTutorial>();
            var props = Child(root.transform, "Props");

            // ---- adım 1: tebeşir dairesi + bayraklı kazık
            Vector3 yard = W(YardXZ);
            var yardGo = ChildAtWorld(root.transform, "YardPoint", yard + Vector3.up * 0.1f);
            var yardMark = ChildAtWorld(props.transform, "YardMark", yard);
            MeshObj(yardMark.transform, "Visual", "Tut_YardMark", 41, b =>
            {
                StationGen.ChalkCircle(b, yard, 0f, Vector2.zero, 1.35f, 20);
                StationGen.ChalkCircle(b, yard, 0f, Vector2.zero, 0.25f, 8);
                StationGen.Stake(b, yard, 0f, new Vector2(1.55f, 0.35f), 0.9f, 0.07f, true);
            });

            // ---- doğum noktaları
            var spots = new List<Transform>();
            for (int i = 0; i < BranchXZ.Length; i++) spots.Add(ChildAtWorld(root.transform, "BranchSpot_" + i, W(BranchXZ[i]) + Vector3.up * 0.1f).transform);
            var barrel = ChildAtWorld(root.transform, "BarrelSpot", W(BarrelXZ) + Vector3.up * 0.1f);
            var part = ChildAtWorld(root.transform, "PartSpot", W(PartXZ) + Vector3.up * 0.1f);

            // ---- adım 5: eğitim vanası (kule dibindeki vananın sanatı)
            Vector3 vp = W(ValveXZ);
            var valve = ChildAtWorld(props.transform, "TrainingValve", vp, YawTo(vp, yard));
            var vVis = Instance(Env("Props/PipeValveRig"), valve.transform, Vector3.zero, null, "Visual");
            if (vVis.GetComponentInChildren<MeshRenderer>(true) == null) Debug.LogWarning("[FENER][Build] Eğitim vanası: PipeValveRig sanatı yok");
            var vTrig = Child(valve.transform, "Interact", new Vector3(0f, 0.75f, 0f));
            vTrig.layer = Layers.Interactable;
            var vbc = vTrig.AddComponent<BoxCollider>(); vbc.isTrigger = true; vbc.size = new Vector3(1.6f, 1.6f, 1.6f);
            var leak = Instance(Env("FX/FX_PipeLeak"), valve.transform, new Vector3(0.21f, 1.0f, 0.02f), null, "LeakFx");
            leak.SetActive(false);
            var tv = valve.AddComponent<TrainingValve>();
            Set(tv, "brokenVisuals", new GameObject[] { leak });
            Set(tv, "interactCollider", vbc);

            // ---- adım 6: eğitim kazığı (boş: tebeşir + bayraklı kazık; kurulu: iki dayanak üstünde kısa boru)
            Vector3 sp = W(StakeXZ);
            float sy = YawTo(sp, yard) + 90f; // boru avluya yan dursun
            var stake = ChildAtWorld(props.transform, "TrainingStake", sp, sy);
            var empty = MeshObj(stake.transform, "Empty", "Tut_StakeEmpty", 42, b =>
            {
                StationGen.ChalkPoly(b, sp, sy, new[] { new Vector2(-0.85f, -0.25f), new Vector2(0.85f, -0.25f), new Vector2(0.85f, 0.25f), new Vector2(-0.85f, 0.25f) }, true);
                StationGen.ChalkLine(b, sp, sy, new Vector2(-0.6f, 0f), new Vector2(0.6f, 0f));
                StationGen.Stake(b, sp, sy, new Vector2(0f, 0.55f), 0.85f, 0.065f, true);
            });
            var installed = MeshObj(stake.transform, "Installed", "Tut_StakeInstalled", 43, b =>
            {
                Vector3 l = StationGen.Stake(b, sp, sy, new Vector2(-0.55f, 0f), 0.32f, 0.045f, false);
                Vector3 r = StationGen.Stake(b, sp, sy, new Vector2(0.55f, 0f), 0.32f, 0.045f, false);
                float y = Mathf.Max(l.y, r.y) + StationAnchors_PipeRadius;
                Vector3 a = new Vector3(-0.8f, y, 0f), c = new Vector3(0.8f, y, 0f);
                b.Color = StationGen.PipeCol; b.SetSlot("Metal");
                b.Rod(a, c, StationAnchors_PipeRadius, 10);
                StationGen.Flange(b, a, Vector3.right, StationAnchors_PipeRadius * 1.55f, 0.04f, 6, Pal.MetalDark);
                StationGen.Flange(b, c, Vector3.right, StationAnchors_PipeRadius * 1.55f, 0.04f, 6, Pal.MetalDark);
                b.SetSlot("Main");
                StationGen.Stake(b, sp, sy, new Vector2(0f, 0.55f), 0.85f, 0.065f, true);
            });
            installed.SetActive(false);
            var sTrig = Child(stake.transform, "Interact", new Vector3(0f, 0.6f, 0.1f));
            sTrig.layer = Layers.Interactable;
            var sbc = sTrig.AddComponent<BoxCollider>(); sbc.isTrigger = true; sbc.size = new Vector3(2.0f, 1.3f, 1.4f);
            var ts = stake.AddComponent<TrainingStake>();
            Set(ts, "emptyRoot", empty);
            Set(ts, "installedRoot", installed);
            Set(ts, "interactCollider", sbc);

            Set(ct, "yardPoint", yardGo.transform);
            Set(ct, "branchSpots", spots.ToArray());
            Set(ct, "barrelSpot", barrel.transform);
            Set(ct, "partSpot", part.transform);
            Set(ct, "valve", tv);
            Set(ct, "stake", ts);
            Set(ct, "propsRoot", props);
            props.SetActive(false);

            foreach (var c in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
            return SavePrefab(root, TutorialSysPath);
        }

        const float StationAnchors_PipeRadius = Fener.Visual.StationAnchors.PipeRadius;

        static GameObject MeshObj(Transform parent, string name, string meshName, int seed, System.Action<MeshBuilder> draw)
        {
            var go = Child(parent, name);
            var b = new MeshBuilder(seed);
            draw(b);
            var mesh = b.Build(meshName);
            var slots = new List<string>(b.BuiltSlots);
            mesh = ArtIO.SaveMesh(mesh, "Tutorial");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = slots.Select(ArtMaterials.ForSlot).ToArray();
            return go;
        }

        /// <summary>Sahneye koyar (kök orijinde; çocuklar dünya koordinatlı).</summary>
        public static void PlaceTutorialSystems(Transform gameplay)
        {
            var go = Instance(LoadPrefab(TutorialSysPath), gameplay, Vector3.zero, null, "TutorialSystems");
            if (go.GetComponent<CabinTutorial>() == null) Debug.LogError("[FENER][Build] TutorialSystems: CabinTutorial yok");
        }
    }
}
