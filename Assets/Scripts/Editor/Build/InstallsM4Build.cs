// [M4] Gece 3 kurulumları (StationSystems altında; PrefabFactory.BuildStationSystems'tan bir satırla çağrılır). Sanat: M4Gen + StationAnchors [M4 sanat].
//  "generator" — Props/GeneratorInstall @ GeneratorPos/Yaw (Jeneratör) + 13 Props/LampPostInstall_i @ LampPostPos(i) (3 kol × Kablo → Lamba) + Generator.
//  "flareramp" — Props/FlareRampInstall @ FlareRampPos/Yaw: Raf → Tüpler | Sandık + FlareRamp (sandık = doldur, fünye = ateş).
//  "rail"      — 5 Props/RailInstall_k @ RailStake(k) + Props/RailBufferInstall @ RailBufferPos/Yaw + RailCart (araba = Item_HandCart görseli).
//  "sled"      — Props/SledRackInstall @ SledRackPos/Yaw: Kızak → Gres + Sled (hareketli kızak = Visual/Sled).
//  Boru hattı arızası: mevcut "Pipeline" nesnesine PipelineBreak + eklem onarım tetiği.
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Visual;
using UnityEngine;
using static Fener.EditorTools.Build.BuildUtil;

namespace Fener.EditorTools.Build
{
    public static class InstallsM4Build
    {
        public static void BuildAll(Transform stationRoot)
        {
            BuildGenerator(stationRoot);
            BuildFlareRamp(stationRoot);
            BuildPipelineBreak(stationRoot);
            BuildRail(stationRoot);
            BuildSled(stationRoot);
        }

        static BoxCollider Trigger(Transform parent, Vector3 localCenter, Vector3 size, string name)
        {
            var go = Child(parent, name, localCenter);
            go.layer = Layers.Interactable;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            return bc;
        }

        static BoxCollider TriggerWorld(Transform parent, Vector3 worldCenter, Quaternion worldRot, Vector3 size, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(worldCenter, worldRot);
            go.layer = Layers.Interactable;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            return bc;
        }

        static void Control(Collider c, MonoBehaviour host, int role, bool startEnabled = false)
        {
            c.enabled = startEnabled;
            var sc = c.gameObject.AddComponent<StationControl>();
            Set(sc, "host", host); Set(sc, "role", role);
        }

        static Collider SignZone(Transform parent, Transform sign)
        {
            if (sign == null) return null;
            return TriggerWorld(parent, sign.position + Vector3.down * 0.25f, sign.rotation, new Vector3(0.7f, 0.9f, 0.35f), "SignZone");
        }

        /// <summary>Kurulum noktası: tetik kutusu (zone) DÜNYA konumunda.</summary>
        static InstallPoint Point(Transform parent, string name, StationPart part, GameObject installed, GameObject empty, Transform sign, InstallPoint requires,
            Vector3 zoneWorld, Quaternion zoneRot, Vector3 zoneSize, GameObject[] extraInstalled = null, GameObject[] extraEmpty = null)
        {
            var go = Child(parent, name);
            var ip = go.AddComponent<InstallPoint>();
            Set(ip, "part", part);
            if (installed != null) Set(ip, "installedRoot", installed);
            if (empty != null) Set(ip, "emptyRoot", empty);
            if (sign != null) { Set(ip, "signAnchor", sign); Set(ip, "signMaterial", PrefabFactory.SignPaintMaterial()); }
            if (requires != null) Set(ip, "requires", requires);
            if (extraInstalled != null && extraInstalled.Length > 0) Set(ip, "extraInstalled", extraInstalled);
            if (extraEmpty != null && extraEmpty.Length > 0) Set(ip, "extraEmpty", extraEmpty);
            var cols = new List<Collider> { TriggerWorld(go.transform, zoneWorld, zoneRot, zoneSize, "InstallZone") };
            var sz = SignZone(go.transform, sign); if (sz != null) cols.Add(sz);
            Set(ip, "interactColliders", cols.ToArray());
            return ip;
        }

        static bool Need(string what, params Object[] ts)
        {
            for (int i = 0; i < ts.Length; i++) if (ts[i] == null) { Debug.LogError($"[FENER][Build] {what}: sanat prefab'ında beklenen çocuk eksik (#{i})"); return false; }
            return true;
        }

        static Transform Off(Transform t) { if (t != null) t.gameObject.SetActive(false); return t; }
        static GameObject G(Transform t) => t != null ? t.gameObject : null;

        // ---------------------------------------------------------------- jeneratör + lamba hattı
        static readonly int[][] Branches = { new[] { 0, 1, 2, 3 }, new[] { 4, 5, 6, 7, 8 }, new[] { 9, 10, 11, 12 } };

        static void BuildGenerator(Transform root)
        {
            var go = Child(root, "Generator");
            var inst = go.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.Generator);
            var site = ChildAtWorld(go.transform, "GenSite", StationAnchors.GeneratorPos, StationAnchors.GeneratorYaw);
            var vis = Instance(Env("Props/GeneratorInstall"), site.transform, Vector3.zero, null, "Visual").transform;
            var empty = vis.Find("Empty"); var installed = vis.Find("Installed"); var body = vis.Find("Installed/Generator");
            var sign = vis.Find("Empty/SignText");
            var fly = vis.Find("Installed/Generator/Flywheel"); var pull = vis.Find("Installed/Generator/PullCord"); var cord = vis.Find("Installed/Generator/Cord");
            var funnel = vis.Find("Installed/Generator/FuelFunnel"); var level = vis.Find("Installed/Generator/FuelLevel"); var exhaust = vis.Find("Installed/Generator/ExhaustSmoke");
            var glow = vis.Find("Installed/Generator/StatusLamp/StatusGlow"); var slight = vis.Find("Installed/Generator/StatusLamp/StatusLight");
            if (!Need("GeneratorInstall", empty, installed, body, fly, pull, cord, funnel, level)) return;
            installed.gameObject.SetActive(false);
            var genPt = Point(site.transform, "GenPoint", StationPart.Generator, installed.gameObject, empty.gameObject, sign, null,
                site.transform.TransformPoint(new Vector3(0f, 0.6f, 0.2f)), site.transform.rotation, new Vector3(2.6f, 1.2f, 2.2f));

            // 13 direk
            var line = Child(go.transform, "LampLine");
            int n = StationAnchors.LampPostCount;
            var posts = new Transform[n];
            var glassOn = new GameObject[n]; var glassOff = new GameObject[n]; var lights = new LightSource[n]; var branchOf = new int[n];
            for (int i = 0; i < n; i++)
            {
                var pgo = ChildAtWorld(line.transform, "LampPost_" + (i + 1), StationAnchors.LampPostPos(i), 0f);
                var pv = Instance(Env("Props/LampPostInstall_" + (i + 1)), pgo.transform, Vector3.zero, null, "Visual").transform;
                posts[i] = pv;
                var pInst = pv.Find("Installed"); var cab = pv.Find("Cable");
                if (pInst != null) pInst.gameObject.SetActive(false);
                if (cab != null) cab.gameObject.SetActive(false);
                glassOn[i] = G(pv.Find("Installed/LampHead/GlassOn")); glassOff[i] = G(pv.Find("Installed/LampHead/GlassOff"));
                var la = pv.Find("Installed/LampHead/LightAnchor");
                if (la != null)
                {
                    var ls = la.gameObject.AddComponent<LightSource>();
                    Set(ls, "shape", LightSourceShape.Sphere); Set(ls, "range", StationAnchors.LampLightRadius);
                    Set(ls, "controlledLight", la.GetComponent<Light>()); Set(ls, "isOn", false); Set(ls, "freezesWraiths", true);
                    lights[i] = ls;
                }
                if (pInst == null || cab == null || la == null) Debug.LogError($"[FENER][Build] LampPostInstall_{i + 1}: Installed/Cable/LightAnchor eksik");
            }
            var cablePts = new InstallPoint[3]; var lampPts = new InstallPoint[3];
            for (int b = 0; b < 3; b++)
            {
                var idx = Branches[b];
                foreach (int i in idx) branchOf[i] = b;
                var first = posts[idx[0]];
                Vector3 zc = StationAnchors.LampPostPos(idx[0]) + Vector3.up * 1.1f; Vector3 zs = new Vector3(2.4f, 2.2f, 2.4f);
                var cabExtra = new List<GameObject>(); var lampExtra = new List<GameObject>(); var emptyExtra = new List<GameObject>();
                for (int k = 1; k < idx.Length; k++)
                {
                    cabExtra.Add(G(posts[idx[k]].Find("Cable"))); lampExtra.Add(G(posts[idx[k]].Find("Installed"))); emptyExtra.Add(G(posts[idx[k]].Find("Empty")));
                }
                var req = b == 0 ? genPt : cablePts[0];
                cablePts[b] = Point(go.transform, "CablePoint_" + "ABC"[b], StationPart.CableReel, G(first.Find("Cable")), null, null, req, zc, Quaternion.identity, zs, cabExtra.ToArray());
                lampPts[b] = Point(go.transform, "LampPoint_" + "ABC"[b], StationPart.LampHead, G(first.Find("Installed")), G(first.Find("Empty")), first.Find("Empty/SignText"), cablePts[b],
                    zc, Quaternion.identity, zs, lampExtra.ToArray(), emptyExtra.ToArray());
            }
            Set(inst, "points", new[] { genPt, cablePts[0], lampPts[0], cablePts[1], lampPts[1], cablePts[2], lampPts[2] });

            var gen = site.AddComponent<Generator>();
            Set(gen, "installation", inst); Set(gen, "genPoint", genPt);
            Set(gen, "cablePoints", cablePts); Set(gen, "lampPoints", lampPts); Set(gen, "lampBranch", branchOf);
            Set(gen, "glassOn", glassOn); Set(gen, "glassOff", glassOff); Set(gen, "lampLights", lights);
            Set(gen, "flywheel", fly); Set(gen, "pullCord", pull); Set(gen, "cord", cord); Set(gen, "fuelLevel", level); Set(gen, "exhaust", exhaust);
            Set(gen, "statusGlow", G(glow)); Set(gen, "statusLight", slight != null ? slight.GetComponent<Light>() : null);
            Control(Trigger(installed, installed.InverseTransformPoint(pull.position), new Vector3(0.7f, 0.8f, 0.7f), "CordControl"), gen, Generator.RoleCord, true);
            Control(Trigger(installed, installed.InverseTransformPoint(funnel.position), new Vector3(0.6f, 0.6f, 0.6f), "FunnelControl"), gen, Generator.RoleFunnel, true);
        }

        // ---------------------------------------------------------------- fişek rampası
        static void BuildFlareRamp(Transform root)
        {
            var go = Child(root, "FlareRamp");
            var inst = go.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.FlareRamp);
            var site = ChildAtWorld(go.transform, "FlareSite", StationAnchors.FlareRampPos, StationAnchors.FlareRampYaw);
            var vis = Instance(Env("Props/FlareRampInstall"), site.transform, Vector3.zero, null, "Visual").transform;
            var empty = vis.Find("Empty"); var installed = vis.Find("Installed"); var sign = vis.Find("Empty/SignText");
            var rack = vis.Find("Installed/Rack"); var tubes = vis.Find("Installed/Tubes"); var crate = vis.Find("Installed/FlareCrate");
            var plunger = vis.Find("Installed/Rack/Plunger"); var pick = vis.Find("Installed/FlareCrate/ShellPickup");
            if (!Need("FlareRampInstall", empty, installed, rack, tubes, crate, plunger)) return;
            installed.gameObject.SetActive(true); Off(rack); Off(tubes); Off(crate);
            var st = site.transform;
            var rp = Point(st, "RackPoint", StationPart.FlareRack, rack.gameObject, empty.gameObject, sign, null, st.TransformPoint(new Vector3(0f, 0.5f, 0f)), st.rotation, new Vector3(2.4f, 1.0f, 2.8f));
            var tp = Point(st, "TubesPoint", StationPart.FlareTubes, tubes.gameObject, null, null, rp, st.TransformPoint(new Vector3(0f, 1.5f, 0.2f)), st.rotation, new Vector3(1.6f, 1.0f, 1.6f));
            var cp = Point(st, "CratePoint", StationPart.FlareCrate, crate.gameObject, null, null, rp, crate.position + Vector3.up * 0.35f, crate.rotation, new Vector3(1.2f, 0.8f, 1.2f));
            Set(inst, "points", new[] { rp, tp, cp });
            var mz = new Transform[StationAnchors.FlareTubes]; var ss = new Transform[StationAnchors.FlareTubes];
            for (int i = 0; i < mz.Length; i++) { mz[i] = vis.Find($"Installed/Tubes/Tube_{i}/Muzzle"); ss[i] = vis.Find($"Installed/Tubes/Tube_{i}/ShellSpot"); }
            var fr = site.AddComponent<FlareRamp>();
            Set(fr, "installation", inst); Set(fr, "muzzles", mz); Set(fr, "shellSpots", ss); Set(fr, "plunger", plunger);
            Set(fr, "shellPrefab", VisualPrefab("FlareShell"));
            Control(TriggerWorld(crate, (pick != null ? pick.position : crate.position + Vector3.up * 0.3f), crate.rotation, new Vector3(0.9f, 0.7f, 0.8f), "LoadControl"), fr, FlareRamp.RoleCrate);
            Control(TriggerWorld(rack, plunger.position + Vector3.down * 0.25f, rack.rotation, new Vector3(0.6f, 0.9f, 0.6f), "FireControl"), fr, FlareRamp.RolePlunger);
        }

        // ---------------------------------------------------------------- boru hattı arızası
        static void BuildPipelineBreak(Transform root)
        {
            var line = root.Find("Pipeline");
            var inst = line != null ? line.GetComponent<Installation>() : null;
            if (inst == null) { Debug.LogError("[FENER][Build] PipelineBreak: Pipeline Installation yok"); return; }
            var pb = line.gameObject.AddComponent<PipelineBreak>();
            Set(pb, "installation", inst);
            var trig = TriggerWorld(line, PipelineBreak.JointPos(0), Quaternion.identity, new Vector3(1.6f, 1.4f, 1.6f), "JointRepair");
            Control(trig, pb, 0);
            Set(pb, "repairTrigger", trig.transform);
        }

        // ---------------------------------------------------------------- araba rayı
        static void BuildRail(Transform root)
        {
            var go = Child(root, "Rail");
            var inst = go.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.Rail);
            var samples = StationAnchors.RailSamples; int per = StationAnchors.RailSamplesPerSegment;
            var pts = new List<InstallPoint>();
            for (int k = 0; k < StationAnchors.RailSegments; k++)
            {
                var pgo = ChildAtWorld(go.transform, "RailInstall_" + (k + 1), StationAnchors.RailStake(k), 0f);
                var vis = Instance(Env("Props/RailInstall_" + (k + 1)), pgo.transform, Vector3.zero, null, "Visual").transform;
                var empty = vis.Find("Empty"); var installed = vis.Find("Installed"); var sign = vis.Find("Empty/SignText");
                if (!Need("RailInstall_" + (k + 1), empty, installed)) return;
                installed.gameObject.SetActive(false);
                Vector3 a = samples[k * per], b = samples[(k + 1) * per], d = b - a;
                var ip = Point(pgo.transform, "Point", StationPart.RailSection, installed.gameObject, empty.gameObject, sign, null,
                    (a + b) * 0.5f + Vector3.up * 0.2f, Quaternion.LookRotation(d.normalized, Vector3.up), new Vector3(1.8f, 0.9f, d.magnitude + 0.4f));
                pts.Add(ip);
            }
            var bgo = ChildAtWorld(go.transform, "RailBuffer", StationAnchors.RailBufferPos, StationAnchors.RailBufferYaw);
            var bv = Instance(Env("Props/RailBufferInstall"), bgo.transform, Vector3.zero, null, "Visual").transform;
            var bEmpty = bv.Find("Empty"); var bInst = bv.Find("Installed");
            if (!Need("RailBufferInstall", bEmpty, bInst)) return;
            bInst.gameObject.SetActive(false);
            var bp = Point(bgo.transform, "Point", StationPart.BufferStop, bInst.gameObject, bEmpty.gameObject, bv.Find("Empty/SignText"), null,
                bgo.transform.TransformPoint(new Vector3(0f, 0.6f, 0.4f)), bgo.transform.rotation, new Vector3(1.8f, 1.2f, 1.6f));
            var all = new List<InstallPoint>(pts) { bp };
            Set(inst, "points", all.ToArray());

            // ray arabası (yük arabası gövdesi, kinematik, raya oturur)
            var p0 = StationAnchors.RailPoint(0f);
            var cart = Child(go.transform, "RailCart", p0, Quaternion.LookRotation(StationAnchors.RailTangent(0.003f), Vector3.up));
            var rb = cart.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.None;
            Instance(VisualPrefab("Item_HandCart"), cart.transform, Vector3.zero, null, "Visual");
            void Box(string nm, Vector3 c, Vector3 s) { var b = Child(cart.transform, nm, c); var bc = b.AddComponent<BoxCollider>(); bc.size = s; }
            Box("Bed", new Vector3(0f, 0.52f, 0f), new Vector3(1.05f, 0.08f, 1.45f));
            Box("SideL", new Vector3(-0.53f, 0.69f, 0f), new Vector3(0.06f, 0.3f, 1.45f));
            Box("SideR", new Vector3(0.53f, 0.69f, 0f), new Vector3(0.06f, 0.3f, 1.45f));
            Box("Front", new Vector3(0f, 0.69f, 0.71f), new Vector3(1.05f, 0.3f, 0.06f));
            Box("Back", new Vector3(0f, 0.69f, -0.71f), new Vector3(1.05f, 0.3f, 0.06f));
            var rc = go.AddComponent<RailCart>();
            Set(rc, "installation", inst); Set(rc, "railPoints", pts.ToArray()); Set(rc, "bufferPoint", bp); Set(rc, "cart", cart.transform);
            Control(Trigger(cart.transform, new Vector3(0f, 0.95f, -1.6f), new Vector3(1.2f, 1.2f, 0.9f), "PushOut"), rc, RailCart.RolePushOut);
            Control(Trigger(cart.transform, new Vector3(0f, 0.9f, 1.05f), new Vector3(1.2f, 1.0f, 0.6f), "PushBack"), rc, RailCart.RolePushBack);
        }

        // ---------------------------------------------------------------- yokuş kızağı
        static void BuildSled(Transform root)
        {
            var go = Child(root, "Sled");
            var inst = go.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.Sled);
            var site = ChildAtWorld(go.transform, "SledSite", StationAnchors.SledRackPos, StationAnchors.SledRackYaw);
            var vis = Instance(Env("Props/SledRackInstall"), site.transform, Vector3.zero, null, "Visual").transform;
            var empty = vis.Find("Empty"); var installed = vis.Find("Installed"); var sign = vis.Find("Empty/SignText");
            var onRack = vis.Find("Installed/SledOnRack"); var grease = vis.Find("Installed/Grease");
            var lever = vis.Find("Rack/ReleaseLever"); var spot = vis.Find("Rack/SledSpot"); var start = vis.Find("Rack/SlideStart"); var end = vis.Find("Rack/SlideEnd");
            if (!Need("SledRackInstall", empty, installed, onRack, grease, lever, spot, start, end)) return;
            installed.gameObject.SetActive(true); Off(onRack); Off(grease);
            Vector3 zc = spot.position + Vector3.up * 0.4f;
            var rp = Point(site.transform, "RunnersPoint", StationPart.SledRunners, onRack.gameObject, empty.gameObject, sign, null, zc, spot.rotation, new Vector3(1.8f, 1.2f, 3.0f));
            var gp = Point(site.transform, "GreasePoint", StationPart.GreaseBucket, grease.gameObject, null, null, rp, zc, spot.rotation, new Vector3(1.8f, 1.2f, 3.0f));
            Set(inst, "points", new[] { rp, gp });

            var sledGo = Instance(VisualPrefab("Sled"), site.transform, Vector3.zero, null, "SledBody");
            sledGo.transform.SetPositionAndRotation(spot.position, spot.rotation);
            var rb = sledGo.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var seats = new Transform[4];
            for (int i = 0; i < 4; i++) seats[i] = sledGo.transform.Find("Seat_" + i);
            if (!Need("Sled", seats[0], seats[1], seats[2], seats[3])) return;
            sledGo.SetActive(false);
            var sl = go.AddComponent<Sled>();
            Set(sl, "installation", inst); Set(sl, "runnersPoint", rp); Set(sl, "sledOnRack", onRack.gameObject);
            Set(sl, "sled", sledGo.transform); Set(sl, "lever", lever); Set(sl, "sledSpot", spot); Set(sl, "slideStart", start); Set(sl, "slideEnd", end);
            Set(sl, "seats", seats);
            Control(Trigger(sledGo.transform, new Vector3(0f, 0.7f, 0f), new Vector3(1.2f, 1.0f, 2.6f), "SeatZone"), sl, Sled.RoleSeat);
            Control(TriggerWorld(lever.parent, lever.position + Vector3.up * 0.3f, lever.rotation, new Vector3(0.7f, 1.0f, 0.7f), "LeverControl"), sl, Sled.RoleLever);
        }
    }
}
