// [M3] Sis düdüğü kurulumları (StationSystems altında, PrefabFactory.BuildStationSystems'tan bir satırla çağrılır):
//  "autohorn" — Props/AutoHornInstall @ StationAnchors.AutoHornPos/Yaw (el düdüğüyle aynı kök): Clockwork (parça 1) → Bellows (parça 2) + AutoFogHorn.
//  "gullhorn" — Props/GullHornInstall @ StationAnchors.GullHornPos/Yaw: Hut (parça 1) → Horn (parça 2) + GullHorn + ağsız martı görseli (Seagull_Visual).
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Visual;
using UnityEngine;
using static Fener.EditorTools.Build.BuildUtil;

namespace Fener.EditorTools.Build
{
    public static class HornBuild
    {
        public static void BuildHorns(Transform stationRoot)
        {
            BuildAutoHorn(stationRoot);
            BuildGullHorn(stationRoot);
        }

        static BoxCollider Trigger(Transform parent, Vector3 localCenter, Vector3 size, string name)
        {
            var go = Child(parent, name, localCenter);
            go.layer = Layers.Interactable;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            return bc;
        }

        static Collider SignZone(Transform parent, Transform sign)
        {
            if (sign == null) return null;
            var st = new GameObject("SignZone"); st.transform.SetParent(parent, false);
            st.transform.SetPositionAndRotation(sign.position + Vector3.down * 0.25f, sign.rotation);
            st.layer = Layers.Interactable;
            var bc = st.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(0.7f, 0.9f, 0.35f);
            return bc;
        }

        static InstallPoint Point(Transform parent, string name, StationPart part, GameObject installed, GameObject empty, Transform sign, InstallPoint requires, Vector3 zoneC, Vector3 zoneS)
        {
            var go = Child(parent, name);
            var ip = go.AddComponent<InstallPoint>();
            Set(ip, "part", part);
            Set(ip, "installedRoot", installed);
            if (empty != null) Set(ip, "emptyRoot", empty);
            if (sign != null) { Set(ip, "signAnchor", sign); Set(ip, "signMaterial", PrefabFactory.SignPaintMaterial()); }
            if (requires != null) Set(ip, "requires", requires);
            var cols = new List<Collider> { Trigger(go.transform, zoneC, zoneS, "InstallZone") };
            var sz = SignZone(go.transform, sign); if (sz != null) cols.Add(sz);
            Set(ip, "interactColliders", cols.ToArray());
            return ip;
        }

        // ---------------------------------------------------------------- otomatik düdük
        static void BuildAutoHorn(Transform root)
        {
            var go = Child(root, "AutoHorn");
            var inst = go.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.AutoHorn);
            var site = ChildAtWorld(go.transform, "AutoHornSite", StationAnchors.AutoHornPos, StationAnchors.AutoHornYaw);
            var vis = Instance(Env("Props/AutoHornInstall"), site.transform, Vector3.zero, null, "Visual");
            var empty = vis.transform.Find("Empty");
            var installed = vis.transform.Find("Installed");
            var clock = vis.transform.Find("Installed/Clockwork");
            var bellows = vis.transform.Find("Installed/Bellows");
            var hand = vis.transform.Find("Installed/Clockwork/ClockHand");
            var gear = vis.transform.Find("Installed/Clockwork/ClockGear");
            var sign = vis.transform.Find("Empty/SignText");
            if (empty == null || installed == null || clock == null || bellows == null) { Debug.LogError("[FENER][Build] AutoHornInstall: Empty/Installed/Clockwork/Bellows eksik"); return; }
            installed.gameObject.SetActive(true); // parça parça açılır
            clock.gameObject.SetActive(false); bellows.gameObject.SetActive(false);
            Layers.SetColliderLayers(clock.gameObject, Layers.Environment);

            // saat kutusu yerel -X tarafında (merkez ≈ (-1.05, 0.7, 0)); el düdüğünün [E] tetiği x > -0.75
            var cp = Point(site.transform, "ClockworkPoint", StationPart.HornClockwork, clock.gameObject, empty.gameObject, sign, null,
                new Vector3(-1.1f, 0.5f, 0f), new Vector3(1.0f, 1.0f, 1.4f));
            var bp = Point(site.transform, "BellowsPoint", StationPart.HornBellows, bellows.gameObject, null, null, cp,
                new Vector3(-1.1f, 1.55f, 0f), new Vector3(0.9f, 0.9f, 1.2f));
            Set(inst, "points", new[] { cp, bp });

            var ah = site.AddComponent<AutoFogHorn>();
            Set(ah, "installation", inst);
            Set(ah, "clockPoint", cp);
            Set(ah, "clockHand", hand);
            Set(ah, "clockGear", gear);
            Set(ah, "bellows", bellows);
            // kurma tetiği: saat kutusunun önü/yanı (kurulmadan kapalı)
            var wz = Trigger(site.transform, new Vector3(-1.1f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 1.0f), "WindZone");
            wz.enabled = false;
            Set(ah, "windColliders", new Collider[] { wz });
        }

        // ---------------------------------------------------------------- martı düdüğü
        static void BuildGullHorn(Transform root)
        {
            var go = Child(root, "GullHorn");
            var inst = go.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.GullHorn);
            var site = ChildAtWorld(go.transform, "GullHornSite", StationAnchors.GullHornPos, StationAnchors.GullHornYaw);
            var vis = Instance(Env("Props/GullHornInstall"), site.transform, Vector3.zero, null, "Visual");
            var empty = vis.transform.Find("Empty");
            var installed = vis.transform.Find("Installed");
            var hut = vis.transform.Find("Installed/Hut");
            var horn = vis.transform.Find("Installed/Horn");
            var sign = vis.transform.Find("Empty/SignText");
            if (empty == null || installed == null || hut == null || horn == null) { Debug.LogError("[FENER][Build] GullHornInstall: Empty/Installed/Hut/Horn eksik"); return; }
            installed.gameObject.SetActive(true);
            hut.gameObject.SetActive(false); horn.gameObject.SetActive(false);
            Layers.SetColliderLayers(hut.gameObject, Layers.Environment);

            var hp = Point(site.transform, "HutPoint", StationPart.GullHut, hut.gameObject, empty.gameObject, sign, null,
                new Vector3(0f, 0.6f, 0.1f), new Vector3(1.8f, 1.2f, 1.8f));
            var kp = Point(site.transform, "HornPoint", StationPart.GullHorn, horn.gameObject, null, null, hp,
                new Vector3(0.2f, 1.45f, 0.3f), new Vector3(1.3f, 1.1f, 1.3f));
            Set(inst, "points", new[] { hp, kp });

            Transform F(string p) { var t = vis.transform.Find(p); if (t == null) Debug.LogError($"[FENER][Build] GullHornInstall: '{p}' yok"); return t; }
            var gh = site.AddComponent<GullHorn>();
            Set(gh, "installation", inst);
            var entry = F("Installed/Hut/GullEntry");
            Set(gh, "gullEntry", entry);
            Set(gh, "gullPerch", F("Installed/Hut/GullPerch"));
            Set(gh, "feedPoint", F("Installed/Hut/FeedPoint"));
            Set(gh, "peckTarget", F("Installed/Horn/PeckTarget"));
            Set(gh, "bulb", F("Installed/Horn/Bulb"));
            Set(gh, "hornMouth", F("Installed/Horn/HornMouth"));
            // ağsız martı görseli (sitenin çocuğu; kendi dünya konumunu GullHorn sürer)
            var gull = Instance(VisualPrefab("Seagull_Visual"), site.transform, entry != null ? site.transform.InverseTransformPoint(entry.position) : new Vector3(0f, 1.33f, 0.05f), null, "Gull");
            foreach (var c in gull.GetComponentsInChildren<Collider>(true)) c.enabled = false; // uçar; kimseye çarpmasın
            gull.transform.localScale = Vector3.one * 0.55f;
            gull.SetActive(false);
            Set(gh, "gull", gull.transform);
            var wl = gull.transform.Find("WingL"); var wr = gull.transform.Find("WingR");
            if (wl == null) wl = FindDeep(gull.transform, "WingL");
            if (wr == null) wr = FindDeep(gull.transform, "WingR");
            Set(gh, "wings", new[] { wl, wr });
            // yem tablası tetiği (kurulum bitmeden kapalı)
            var fp = F("Installed/Hut/FeedPoint");
            Vector3 fl = fp != null ? site.transform.InverseTransformPoint(fp.position) : new Vector3(-0.62f, 1.13f, 0.12f);
            var fz = Trigger(site.transform, fl + new Vector3(-0.05f, 0.05f, 0f), new Vector3(0.55f, 0.5f, 0.6f), "FeedZone");
            fz.enabled = false;
            Set(gh, "feedColliders", new Collider[] { fz });
        }

        static Transform FindDeep(Transform t, string n)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == n) return c;
            return null;
        }
    }
}
