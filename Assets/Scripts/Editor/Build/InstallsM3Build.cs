// [M3] Yağlayıcı + kule vinci + zipline/insan sapanı kurulumları (StationSystems altında; PrefabFactory.BuildStationSystems'tan bir satırla çağrılır).
//  "oiler"   — Props/OilerInstall @ StationAnchors.OilerPos/Yaw (dişli kolu rig'iyle aynı kök): Tank (parça 1) → Pipe (parça 2) + Oiler + OilerControl.
//  "crane"   — Props/CraneInstall @ CranePos/CraneYaw: Mast (+kumsal platformu) → Boom (+halat/kanca/sepet) | Winch (direkten sonra) + TowerCrane + CraneControl.
//  "zipline" — Props/ZiplineInstall @ ZipTopPos/ZipYaw: TopTower (+alt istasyon) → Cable (+makara) | Slingshot (+saman yığını) + Zipline + ZiplineControl.
// Dişli tetiğini (lamba odası, GearJam) gölgelememek için yağlayıcının kurulum tetiği dişli kutusunun DIŞINDA (yerel -X) + tabelada.
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Visual;
using UnityEngine;
using static Fener.EditorTools.Build.BuildUtil;

namespace Fener.EditorTools.Build
{
    public static class InstallsM3Build
    {
        public static void BuildAll(Transform stationRoot)
        {
            BuildOiler(stationRoot);
            BuildCrane(stationRoot);
            BuildZipline(stationRoot);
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

        static InstallPoint Point(Transform parent, string name, StationPart part, Transform installed, Transform empty, Transform sign, InstallPoint requires,
            Vector3 zoneC, Vector3 zoneS, params Transform[] extra)
        {
            var go = Child(parent, name);
            var ip = go.AddComponent<InstallPoint>();
            Set(ip, "part", part);
            Set(ip, "installedRoot", installed != null ? installed.gameObject : null);
            if (empty != null) Set(ip, "emptyRoot", empty.gameObject);
            if (sign != null) { Set(ip, "signAnchor", sign); Set(ip, "signMaterial", PrefabFactory.SignPaintMaterial()); }
            if (requires != null) Set(ip, "requires", requires);
            var ex = new List<GameObject>();
            foreach (var t in extra) if (t != null) ex.Add(t.gameObject);
            if (ex.Count > 0) Set(ip, "extraInstalled", ex.ToArray());
            var cols = new List<Collider> { Trigger(go.transform, zoneC, zoneS, "InstallZone") };
            var sz = SignZone(go.transform, sign); if (sz != null) cols.Add(sz);
            Set(ip, "interactColliders", cols.ToArray());
            return ip;
        }

        static bool Need(string what, params Transform[] ts)
        {
            foreach (var t in ts) if (t == null) { Debug.LogError($"[FENER][Build] {what}: sanat prefab'ında beklenen çocuk eksik"); return false; }
            return true;
        }

        static Transform Off(Transform t) { if (t != null) t.gameObject.SetActive(false); return t; }

        // ---------------------------------------------------------------- yağlayıcı
        static void BuildOiler(Transform root)
        {
            var go = Child(root, "Oiler");
            var inst = go.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.Oiler);
            var site = ChildAtWorld(go.transform, "OilerSite", StationAnchors.OilerPos, StationAnchors.OilerYaw);
            var vis = Instance(Env("Props/OilerInstall"), site.transform, Vector3.zero, null, "Visual").transform;
            var empty = vis.Find("Empty"); var installed = vis.Find("Installed");
            var tank = vis.Find("Installed/Tank"); var pipe = vis.Find("Installed/Pipe");
            var level = vis.Find("Installed/Tank/OilLevel"); var drip = vis.Find("Installed/Pipe/DripPoint");
            var sign = vis.Find("Empty/SignText");
            if (!Need("OilerInstall", empty, installed, tank, pipe, level)) return;
            installed.gameObject.SetActive(true); Off(tank); Off(pipe);
            Vector3 zc = new Vector3(-0.88f, 1.0f, 0.25f), zs = new Vector3(0.5f, 1.1f, 0.7f); // dişli tetiği (x ±0.6) dışında
            var tp = Point(site.transform, "TankPoint", StationPart.OilerTank, tank, empty, sign, null, zc, zs);
            var pp = Point(site.transform, "PipePoint", StationPart.OilerPipe, pipe, null, null, tp, zc, zs);
            Set(inst, "points", new[] { tp, pp });
            var oil = site.AddComponent<Oiler>();
            Set(oil, "installation", inst);
            Set(oil, "oilLevel", level);
            Set(oil, "dripPoint", drip);
            var ct = Trigger(installed, installed.InverseTransformPoint(level.position) + new Vector3(-0.1f, 0.15f, 0f), new Vector3(0.5f, 0.6f, 0.5f), "RefillZone");
            ct.enabled = false;
            var oc = ct.gameObject.AddComponent<OilerControl>();
            Set(oc, "oiler", oil);
        }

        // ---------------------------------------------------------------- kule vinci
        static void BuildCrane(Transform root)
        {
            var go = Child(root, "Crane");
            var inst = go.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.Crane);
            var site = ChildAtWorld(go.transform, "CraneSite", StationAnchors.CranePos, StationAnchors.CraneYaw);
            var vis = Instance(Env("Props/CraneInstall"), site.transform, Vector3.zero, null, "Visual").transform;
            var empty = vis.Find("Empty"); var installed = vis.Find("Installed");
            var mast = vis.Find("Installed/Mast"); var boom = vis.Find("Installed/Boom"); var pulley = vis.Find("Installed/Boom/Pulley");
            var rope = vis.Find("Installed/Rope"); var hook = vis.Find("Installed/Hook"); var winch = vis.Find("Installed/Winch");
            var bottom = vis.Find("Installed/BottomPlatform"); var bell = vis.Find("Installed/BottomPlatform/SignalBell");
            var top = vis.Find("Installed/TopLoadPoint"); var sign = vis.Find("Empty/SignText");
            var slewWheel = vis.Find("Installed/Mast/SlewWheel"); var landDeck = vis.Find("Installed/LandDeck"); // [0.15.2]
            if (!Need("CraneInstall", empty, installed, mast, boom, rope, hook, winch, bottom, bell, slewWheel, landDeck)) return;
            installed.gameObject.SetActive(true);
            Off(mast); Off(boom); Off(rope); Off(hook); Off(winch); Off(bottom); Off(landDeck);
            Vector3 wp = installed.InverseTransformPoint(winch.position);
            var mp = Point(site.transform, "MastPoint", StationPart.CraneMast, mast, empty, sign, null, new Vector3(0f, 0.6f, 0f), new Vector3(2.6f, 1.2f, 2.6f), bottom, landDeck);
            var bp = Point(site.transform, "BoomPoint", StationPart.CraneBoom, boom, null, null, mp, new Vector3(0f, 2.6f, 0f), new Vector3(2.4f, 5.2f, 2.0f), rope, hook);
            var wpp = Point(site.transform, "WinchPoint", StationPart.CraneWinch, winch, null, null, mp, new Vector3(0f, wp.y, wp.z - 0.1f), new Vector3(1.9f, 1.4f, 1.15f));
            Set(inst, "points", new[] { mp, bp, wpp });

            var crane = site.AddComponent<TowerCrane>();
            Set(crane, "installation", inst);
            Set(crane, "rope", rope); Set(crane, "hook", hook); Set(crane, "drum", winch); Set(crane, "pulley", pulley);
            Set(crane, "bell", bell); Set(crane, "topPoint", top);
            Set(crane, "boom", boom); Set(crane, "slewWheel", slewWheel); // [0.15.2] döndürme
            var ctl = new List<Collider>();
            void Ctl(string n, Vector3 c, Vector3 s, CraneControl.Role r)
            {
                var t = Trigger(installed, c, s, n);
                t.enabled = false;
                var cc = t.gameObject.AddComponent<CraneControl>();
                Set(cc, "role", r); Set(cc, "crane", crane);
                ctl.Add(t);
            }
            Ctl("WinchRaise", wp + new Vector3(0.45f, 0f, 0f), new Vector3(0.9f, 1.4f, 1.3f), CraneControl.Role.Raise);
            Ctl("WinchLower", wp + new Vector3(-0.45f, 0f, 0f), new Vector3(0.9f, 1.4f, 1.3f), CraneControl.Role.Lower);
            Ctl("SignalBell", installed.InverseTransformPoint(bell.position), new Vector3(0.7f, 0.9f, 0.7f), CraneControl.Role.Bell);
            // [0.15.2] döndürme çarkı: sağ yarı = bomu karaya (+açı), sol yarı = kumsala
            Vector3 sw = installed.InverseTransformPoint(slewWheel.position);
            Ctl("SlewLand", sw + new Vector3(0.36f, 0f, -0.05f), new Vector3(0.72f, 1.4f, 0.7f), CraneControl.Role.SlewLand);
            Ctl("SlewSea", sw + new Vector3(-0.36f, 0f, -0.05f), new Vector3(0.72f, 1.4f, 0.7f), CraneControl.Role.SlewSea);
            Set(crane, "controlColliders", ctl.ToArray());
        }

        // ---------------------------------------------------------------- zipline + insan sapanı
        static void BuildZipline(Transform root)
        {
            var go = Child(root, "Zipline");
            var inst = go.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.Zipline);
            var site = ChildAtWorld(go.transform, "ZipSite", StationAnchors.ZipTopPos, StationAnchors.ZipYaw);
            var vis = Instance(Env("Props/ZiplineInstall"), site.transform, Vector3.zero, null, "Visual").transform;
            var empty = vis.Find("Empty"); var installed = vis.Find("Installed");
            var tower = vis.Find("Installed/TopTower"); var cable = vis.Find("Installed/Cable"); var bottomSt = vis.Find("Installed/BottomStation");
            var trolley = vis.Find("Installed/Trolley"); var sling = vis.Find("Installed/Slingshot");
            var frame = vis.Find("Installed/Slingshot/Frame"); var pouch = vis.Find("Installed/Slingshot/Pouch"); var seat = vis.Find("Installed/Slingshot/Pouch/Seat");
            var bandL = vis.Find("Installed/Slingshot/BandL"); var bandR = vis.Find("Installed/Slingshot/BandR"); var launch = vis.Find("Installed/Slingshot/LaunchDir");
            var hay = vis.Find("Installed/SlingLanding"); var landing = vis.Find("Installed/SlingLanding/LandingPoint");
            var sign = vis.Find("Empty/SignText");
            if (!Need("ZiplineInstall", empty, installed, tower, cable, bottomSt, trolley, sling, frame, pouch, bandL, bandR, launch, hay, landing)) return;
            installed.gameObject.SetActive(true);
            Off(tower); Off(cable); Off(bottomSt); Off(trolley); Off(sling); Off(hay);
            var postsPt = Point(site.transform, "PostsPoint", StationPart.ZipPosts, tower, empty, sign, null, new Vector3(0f, 0.8f, -0.6f), new Vector3(2.4f, 1.6f, 3.0f), bottomSt);
            Vector3 dock = site.transform.InverseTransformPoint(StationAnchors.ZipCablePoint(Zipline.TDock));
            var cablePt = Point(site.transform, "CablePoint", StationPart.ZipCable, cable, null, null, postsPt, new Vector3(0f, 2.3f, -0.1f), new Vector3(2.2f, 3.0f, 2.2f), trolley);
            Vector3 sl = site.transform.InverseTransformPoint(sling.position);
            var bandPt = Point(site.transform, "BandPoint", StationPart.SlingBand, sling, null, null, postsPt, sl + new Vector3(0f, 1.0f, 0f), new Vector3(2.6f, 2.0f, 2.6f), hay);
            Set(inst, "points", new[] { postsPt, cablePt, bandPt });

            var zip = site.AddComponent<Zipline>();
            Set(zip, "installation", inst);
            Set(zip, "trolley", trolley); Set(zip, "pouch", pouch); Set(zip, "pouchSeat", seat);
            Set(zip, "bandL", bandL); Set(zip, "bandR", bandR); Set(zip, "launchDir", launch);
            Set(zip, "landingPoint", landing); Set(zip, "landingHay", hay); Set(zip, "bottomStation", bottomSt);
            Set(zip, "tipL", bandL.localPosition); Set(zip, "tipR", bandR.localPosition);
            Set(zip, "ownColliders", frame.GetComponentsInChildren<Collider>(true));
            var ctl = new List<Collider>();
            void Ctl(Transform parent, string n, Vector3 c, Vector3 s, ZiplineControl.Role r)
            {
                var t = Trigger(parent, c, s, n);
                t.enabled = false;
                var cc = t.gameObject.AddComponent<ZiplineControl>();
                Set(cc, "role", r); Set(cc, "zip", zip);
                ctl.Add(t);
            }
            Vector3 dockI = installed.InverseTransformPoint(StationAnchors.ZipCablePoint(Zipline.TDock));
            Ctl(installed, "ZipBoard", dockI + new Vector3(0f, -1.1f, 0f), new Vector3(1.4f, 2.2f, 1.4f), ZiplineControl.Role.Board);
            Ctl(sling, "SlingSeat", pouch.localPosition + new Vector3(0f, 0.1f, 0f), new Vector3(1.1f, 1.1f, 1.0f), ZiplineControl.Role.Seat);
            Ctl(sling, "SlingPull", new Vector3(0f, 1.3f, -1.45f), new Vector3(1.6f, 2.2f, 1.0f), ZiplineControl.Role.Pull);
            Set(zip, "controlColliders", ctl.ToArray());
            _ = dock;
        }
    }
}
