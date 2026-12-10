// Adayı prefab örnekleriyle doldurur: arazi, deniz, binalar, orman, kayalar, çalı/çimen, çitler, mezarlık, kuyu, lamba direkleri,
// enkaz, şamandıralar, efektler. Kullanım: Fener.EditorTools.Art.IslandLayout.Populate(root, seed[, includeGameplayProps]).
// Konumlar IslandAnchors / IslandShape ile tutarlıdır; aynı seed her zaman aynı yerleşimi üretir.
using System.Collections.Generic;
using Fener.Visual;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class IslandLayout
    {
        const string P = ArtIO.EnvPrefabRoot;

        static GameObject Load(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab");
            if (go == null) Debug.LogWarning("[FENER] Prefab yok: " + path);
            return go;
        }

        static Transform Group(Transform root, string path)
        {
            Transform cur = root;
            foreach (var part in path.Split('/'))
            {
                var c = cur.Find(part);
                if (c == null) { c = new GameObject(part).transform; c.SetParent(cur, false); }
                cur = c;
            }
            return cur;
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, float yaw, float scale = 1f, bool isStatic = true)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            // [A-liste] Rüzgârlı malzeme (çimen/yaprak) kullananlar statik BATCH'lenmez: statik batch köşeleri dünya uzayına çevirir,
            // shader'daki nesne-uzayı yükseklik ağırlığı (pozisyon.y) dünya yüksekliği olur → bütün öbek kökünden kayıyordu (yalnız build'de).
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, (UsesWind(go) ? (StaticEditorFlags)0 : StaticEditorFlags.BatchingStatic) | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        public static bool UsesWind(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.HasProperty("_Wind") && m.GetFloat("_Wind") > 0.0001f) return true;
            return false;
        }

        static Vector3 G(float x, float z, float sink = 0f) => new Vector3(x, IslandShape.MeshHeight(x, z) - sink, z);

        struct Excl { public Vector2 c; public float r; public Excl(float x, float z, float r) { c = new Vector2(x, z); this.r = r; } }

        static readonly Excl[] Exclusions =
        {
            new Excl(0f, 70f, 15f),      // fener
            new Excl(0f, -70f, 11f),     // kulübe
            new Excl(0f, -86f, 6f),      // iskele başı
            new Excl(62f, 4f, 11f),      // ambar
            new Excl(-84f, -9f, 13f),    // enkaz
            new Excl(-31f, 32f, 8f),     // mezarlık
            new Excl(-7f, -27f, 4.5f),   // kuyu
            new Excl(0f, -18f, 5f),      // kavşak
        };

        static bool Excluded(float x, float z, float pad = 0f)
        {
            foreach (var e in Exclusions) if ((new Vector2(x, z) - e.c).sqrMagnitude < (e.r + pad) * (e.r + pad)) return true;
            return false;
        }

        public static void Populate(Transform root, int seed) => Populate(root, seed, false);

        /// <summary>Adayı doldurur. includeGameplayProps = true ise oynanış objelerinin görselleri de (çanlar, dişli kolu, yakıt ağzı,
        /// sis düdüğü, teslim sandığı, dükkân panosu, gardırop, el arabası, defter) anchor noktalarına konur (önizleme için).</summary>
        public static void Populate(Transform root, int seed, bool includeGameplayProps)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            // --- arazi, deniz
            Place(Load(P + "/IslandTerrain"), Group(root, "Terrain"), Vector3.zero, 0f);
            Place(Load(P + "/Sea"), Group(root, "Water"), Vector3.zero, 0f, 1f, false);

            // --- binalar
            var buildings = Group(root, "Buildings");
            var lh = Place(Load(P + "/Lighthouse"), buildings, IslandAnchors.LighthouseBase, 0f);
            var beam = Place(Load(P + "/LighthouseBeam"), lh != null ? lh.transform : buildings, IslandAnchors.LighthouseBeamPivot, 0f, 1f, false);
            Place(Load(P + "/Cabin"), buildings, IslandAnchors.CabinBase, 0f);
            Place(Load(P + "/Dock"), buildings, IslandAnchors.DockStart, 0f);
            Place(Load(P + "/Barn"), buildings, IslandAnchors.BarnBase, 0f);

            // --- kulübe içi dekor
            var ci = Group(root, "Props/CabinInterior");
            Vector3 cb = IslandAnchors.CabinBase + Vector3.up * CabinSpec.FloorHeight;
            Place(Load(P + "/Props/Table"), ci, cb + new Vector3(-1.3f, 0, 0.2f), 0f);
            Place(Load(P + "/Props/Chair"), ci, cb + new Vector3(-1.3f, 0, -0.85f), 180f); // [A-liste] masadan çekildi: oturanın gövdesi masa kenarına girmesin
            Place(Load(P + "/Props/Chair"), ci, cb + new Vector3(-2.4f, 0, 0.3f), 100f);
            Place(Load(P + "/Props/Chair"), ci, cb + new Vector3(-0.2f, 0, 0.35f), -75f);
            Place(Load(P + "/Props/Bed"), ci, cb + new Vector3(-3.5f, 0, 2.15f), 0f);
            Place(Load(P + "/Props/Stove"), ci, IslandAnchors.CabinStove, 90f);
            Place(Load(P + "/Props/Hearth"), ci, StationAnchors.HearthPos, StationAnchors.HearthYaw); // [M4 sanat] şömine = soba + taş ocak yeri (her sahnede)
            Place(Load(P + "/Props/Shelf"), ci, IslandAnchors.CabinToolShelf, 0f);
            Place(Load(P + "/Props/Barrel"), ci, cb + new Vector3(3.7f, 0, 2.8f), 30f, 0.8f);
            Place(Load(P + "/Props/Crate_Small"), ci, cb + new Vector3(3.6f, 0, -0.4f), 12f);
            if (includeGameplayProps)
            {
                Place(Load(P + "/Props/ShopBoard"), ci, IslandAnchors.CabinShopBoard, 0f);
                Place(Load(P + "/Props/Wardrobe"), ci, IslandAnchors.CabinWardrobe, -90f);
                Place(Load(P + "/Props/ShiftBell"), ci, IslandAnchors.CabinShiftBell, -30f);
                Place(Load(P + "/Props/Logbook"), ci, IslandAnchors.CabinLogbook, 15f);
                // [Kapılar] önizleme/menü sahneleri: kapalı kanat görselleri (oyun sahnesinde ağ kapıları CabinSystems/LighthouseSystems'te)
                var doors = Group(root, "Props/Doors");
                foreach (var d in DoorsGen.Defs)
                {
                    var dg = Place(Load(P + "/Props/" + d.model), doors, DoorsGen.BaseOf(d.building) + d.hingeLocal, d.yaw, 1f, false);
                    if (dg != null) dg.name = d.name;
                }
            }

            // --- fener çevresi
            var lp = Group(root, "Props/Lighthouse");
            if (includeGameplayProps)
            {
                Place(Load(P + "/Props/FuelIntakeRig"), lp, IslandAnchors.FuelIntakePos, 90f);
                Place(Load(P + "/Props/PipeValveRig"), lp, IslandAnchors.PipeLeakPos, IslandAnchors.PipeLeakYaw);
                Vector3 c = IslandAnchors.LighthouseTop;
                var crank = IslandAnchors.GearCrankPos; Place(Load(P + "/Props/GearCrankRig"), lp, crank, YawTo(crank, c));
                var sb = IslandAnchors.SpiritBellPos; Place(Load(P + "/Props/SpiritBell"), lp, sb, YawTo(sb, c));
                Place(Load(P + "/Props/FogHorn"), lp, IslandAnchors.FogHornPos, 180f);
                Place(Load(P + "/Props/DeliveryChestRig"), lp, IslandAnchors.DeliveryChestPos, 180f);
                Place(Load(P + "/Props/Wheelbarrow"), lp, G(IslandAnchors.WheelbarrowPos.x, IslandAnchors.WheelbarrowPos.z), 35f);
            }
            Vector3 lb = IslandAnchors.LighthouseBase;
            Place(Load(P + "/Props/Barrel"), lp, lb + new Vector3(-4.2f, 0.4f, 1.4f), 10f); // [A-liste] kaide kenarından taşmasın
            Place(Load(P + "/Props/Barrel"), lp, lb + new Vector3(-3.9f, 0.4f, 2.25f), 70f, 0.9f);
            Place(Load(P + "/Props/Crate"), lp, lb + new Vector3(-4.3f, 0.4f, -1.2f), 25f);
            Place(Load(P + "/Props/Crate_Small"), lp, lb + new Vector3(-4.2f, 1.2f, -1.2f), 50f);
            Place(Load(P + "/Props/Bench"), lp, lb + new Vector3(3.2f, 0.0f, -7.5f), 200f);

            // --- iskele + kulübe önü dekor
            var dk = Group(root, "Props/Dock");
            Vector3 de = IslandAnchors.DockEnd;
            Place(Load(P + "/Props/LampPost"), dk, de + new Vector3(3.6f, 0f, 4.8f), 0f, 1f, false);
            Place(Load(P + "/Props/Crate"), dk, de + new Vector3(-3.4f, 0f, 4.3f), 8f);
            Place(Load(P + "/Props/Barrel"), dk, de + new Vector3(-3.6f, 0f, 3.4f), 40f, 0.85f);
            var boat = Place(Load(P + "/Props/Rowboat"), dk, IslandAnchors.RowboatPos + Vector3.down * 0.25f, 8f, 1f, false);
            if (boat != null) { var w = boat.AddComponent<Wobble>(); w.Amplitude = new Vector3(3f, 2f, 5f); w.Frequency = 0.25f; }
            Place(Load(P + "/Props/Buoy"), dk, new Vector3(9f, -0.4f, -106f), 0f, 1f, false);
            Place(Load(P + "/Props/Buoy"), dk, new Vector3(-12f, -0.4f, -100f), 0f, 1f, false);
            Place(Load(P + "/Props/Crate"), dk, G(4.5f, -77f), 20f);
            Place(Load(P + "/Props/Barrel"), dk, G(5.5f, -76.2f), 0f);
            Place(Load(P + "/Props/Bench"), dk, G(-4f, -77.5f), 170f);
            Place(Load(P + "/Props/Signpost"), dk, G(-2.2f, -78.5f), 160f);
            // [QA FIX] kulübe önü / iskele başı kumluğu boş kalmasın: halat, sepet, kova, kürek, ağ, sandık (yürüme yolu x≈0 açık kalır)
            Place(Load(P + "/Props/RopeCoil"), dk, G(2.5f, -79.3f), 30f);
            Place(Load(P + "/Props/LobsterTrap"), dk, G(3.6f, -78.5f), 25f);
            Place(Load(P + "/Props/LobsterTrap"), dk, G(-5.6f, -76.6f), -15f);
            Place(Load(P + "/Props/Bucket"), dk, G(5.1f, -78.0f), 0f);
            Place(Load(P + "/Props/Bucket"), dk, G(-3.0f, -76.4f), 40f, 0.9f);
            Place(Load(P + "/Props/Oars"), dk, G(-5.4f, -78.8f), 70f);
            Place(Load(P + "/Props/FishingNet"), dk, G(-3.7f, -79.8f, 0.03f), 10f);
            Place(Load(P + "/Props/Crate_Small"), dk, G(-6.3f, -75.4f), 18f);
            Place(Load(P + "/Props/Barrel"), dk, G(6.7f, -75.2f), 60f, 0.85f);
            Place(Load(P + "/Props/Crate_Small"), dk, G(4.6f, -77.0f) + Vector3.up * 0.8f, 40f);
            // iskele ucu platformu
            Place(Load(P + "/Props/RopeCoil"), dk, de + new Vector3(1.9f, 0f, 4.3f), 0f); // [A-liste] sis düdüğünün içindeydi
            Place(Load(P + "/Props/LobsterTrap"), dk, de + new Vector3(-2.9f, 0f, 1.6f), 80f);
            Place(Load(P + "/Props/Bucket"), dk, de + new Vector3(-2.7f, 0f, 4.9f), 0f);

            // --- ambar dekor
            var bn = Group(root, "Props/Barn");
            Vector3 bb = IslandAnchors.BarnBase + Vector3.up * BarnSpec.FloorHeight;
            Place(Load(P + "/Props/HayBale"), bn, bb + new Vector3(3.5f, 0, 2.6f), 0f);
            Place(Load(P + "/Props/HayBale"), bn, bb + new Vector3(3.5f, 0, 1.9f), 4f);
            Place(Load(P + "/Props/HayBale"), bn, bb + new Vector3(3.5f, 0.5f, 2.25f), 92f);
            Place(Load(P + "/Props/Crate"), bn, bb + new Vector3(2f, 0, -3f), 5f);
            Place(Load(P + "/Props/Crate"), bn, bb + new Vector3(3f, 0, -3.1f), -8f);
            Place(Load(P + "/Props/Crate_Small"), bn, bb + new Vector3(2.4f, 0.8f, -3f), 30f);
            Place(Load(P + "/Props/Barrel"), bn, G(56.0f, 0.6f), 0f); // [A-liste] el arabasının içindeydi
            Place(Load(P + "/Props/Barrel"), bn, G(55.8f, 1.5f), 50f, 0.9f);

            // --- çitler: ambar ağılı + uçurum kenarı
            var fences = Group(root, "Props/Fences");
            FenceLine(fences, rng, new[] { new Vector2(52f, -5f), new Vector2(52f, -10f), new Vector2(72f, -10f), new Vector2(72f, 14f), new Vector2(52f, 14f), new Vector2(52f, 9f) });
            var arc = new List<Vector2>();
            for (int a = 35; a <= 145; a += 6) { float r = 23f; arc.Add(new Vector2(Mathf.Cos(a * Mathf.Deg2Rad) * r, 70f + Mathf.Sin(a * Mathf.Deg2Rad) * r)); }
            FenceLine(fences, rng, arc.ToArray());

            // --- mezarlık
            var gy = Group(root, "Props/Graveyard");
            Vector3 gc = IslandAnchors.Graveyard;
            string[] stones = { "Gravestone_A", "Gravestone_B", "Gravestone_C" };
            for (int i = 0; i < 8; i++)
            {
                float x = gc.x - 3.5f + (i % 4) * 2.3f + R(-0.3f, 0.3f), z = gc.z - 1.6f + (i / 4) * 3f + R(-0.3f, 0.3f);
                Place(Load(P + "/Props/" + stones[rng.Next(3)]), gy, G(x, z, 0.05f), 200f + R(-12f, 12f));
            }
            var gfence = new List<Vector2>();
            for (int k = 0; k <= 12; k++) { float a = k * 30f * Mathf.Deg2Rad; gfence.Add(new Vector2(gc.x + Mathf.Cos(a) * 7f, gc.z + Mathf.Sin(a) * 5.5f)); }
            FenceLine(gy, rng, gfence.ToArray(), 0.35f, 8);
            Place(Load(P + "/Nature/DeadTree_A"), gy, G(gc.x + 5.5f, gc.z + 3f, 0.2f), 30f, 1.1f);
            Place(Load(P + "/Props/LampPost"), gy, G(gc.x + 4.5f, gc.z - 4.5f), 0f, 1f, false);

            // --- kuyu, tabela
            var misc = Group(root, "Props/Misc");
            Place(Load(P + "/Props/Well"), misc, G(IslandAnchors.Well.x, IslandAnchors.Well.z, 0.1f), 20f);
            Place(Load(P + "/Props/Signpost"), misc, G(3.2f, -16f), 200f);
            Place(Load(P + "/Props/Bench"), misc, G(-3.5f, -22f), 80f);

            // --- lamba direkleri (ana patika boyunca)
            var lamps = Group(root, "Props/Lamps");
            var main = IslandShape.GetPath(0);
            float acc = 0f; int side = 1;
            for (int i = 1; i < main.Length; i++)
            {
                Vector3 a = main[i - 1], b = main[i];
                float len = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                for (float d = 0; d < len; d += 1f)
                {
                    acc += 1f;
                    if (acc < 26f) continue;
                    acc = 0f;
                    Vector3 p = Vector3.Lerp(a, b, d / len);
                    Vector3 dir = (b - a); dir.y = 0; dir.Normalize();
                    Vector3 off = Vector3.Cross(Vector3.up, dir) * 2.6f * side;
                    side = -side;
                    Vector3 lpPos = G(p.x + off.x, p.z + off.z, 0.05f);
                    if (StationAnchors.PipeRouteDistance(lpPos.x, lpPos.z) < 1.6f) lpPos = G(p.x - off.x, p.z - off.z, 0.05f); // [M2] boru hattının üstüne düşmesin
                    if (Excluded(lpPos.x, lpPos.z, -3f)) continue;
                    Place(Load(P + "/Props/LampPost"), lamps, lpPos, R(0, 360), 1f, false);
                }
            }

            // --- enkaz kumsalı
            var wreck = Group(root, "Props/Wreck");
            var hull = Place(Load(P + "/Props/Shipwreck"), wreck, IslandAnchors.WreckHull + Vector3.down * 1.6f, 62f);
            if (hull != null) hull.transform.rotation = Quaternion.Euler(4f, 62f, -24f);
            Place(Load(P + "/Props/Anchor"), wreck, G(-77f, -14f, 0.1f), 140f);
            Place(Load(P + "/Props/Crate"), wreck, G(-78f, -2f, 0.25f), 33f).transform.rotation = Quaternion.Euler(8f, 33f, 12f);
            Place(Load(P + "/Props/Barrel"), wreck, G(-80.5f, 2f, 0.1f), 0f).transform.rotation = Quaternion.Euler(90f, 20f, 0f);
            Place(Load(P + "/Props/Fence_Broken"), wreck, G(-74f, -9f, 0.1f), 75f);

            // --- [M5 sanat] telsiz kulübesi + kıyı enkaz yığınları (her sahnede kalıcı; kod StationAnchors / adla bulur)
            var m5 = Group(root, "Props/M5");
            Place(Load(P + "/Visual/" + StationAnchors.RadioHutName), m5, StationAnchors.RadioHutPos, StationAnchors.RadioHutYaw);
            for (int i = 0; i < StationAnchors.WreckSiteCount; i++)
                Place(Load(P + "/Visual/" + StationAnchors.WreckSitePrefix + i), m5, StationAnchors.WreckSitePos(i), StationAnchors.WreckSiteYaw(i));

            // --- [M6 sanat] final gecesi süsü (iskele flamaları + fener çelengi). Varsayılan KAPALI; Gece 5'te kod açar (StationAnchors.FinalDecorPath).
            var m6 = Group(root, StationAnchors.M6GroupPath);
            var finalDecor = Place(Load(P + "/Visual/" + StationAnchors.FinalDecorName), m6, Vector3.zero, 0f, 1f, false);
            if (finalDecor != null) finalDecor.SetActive(false);

            // --- [M2 sanat] kamp ateşi oturakları, kurulum noktaları, depo, mancınık, ağ
            Stations(root, includeGameplayProps);

            // --- doğa
            Nature(root, rng);

            // --- efektler
            var fx = Group(root, "FX");
            Place(Load(P + "/FX/FX_Fireflies"), fx, G(gc.x, gc.z), 0f, 1f, false);
            Place(Load(P + "/FX/FX_Fireflies"), fx, G(-12f, 5f), 0f, 1f, false);
            foreach (var sp in new[] { new Vector2(-30f, 95f), new Vector2(35f, 92f), new Vector2(-62f, 100f), new Vector2(88f, 40f) })
                Place(Load(P + "/FX/FX_SeaSpray"), fx, new Vector3(sp.x, 0.3f, sp.y), Mathf.Atan2(-sp.x, -sp.y) * Mathf.Rad2Deg, 1f, false);
        }

        // ------------------------------------------------------------------ [M2 sanat] istasyonlar
        static Vector3[] s_Zones; static float[] s_ZoneR;
        static void EnsureZones()
        {
            if (s_Zones != null) return;
            s_Zones = new[] { StationAnchors.Campfire, StationAnchors.CatapultPos, StationAnchors.CatchNetPos, StationAnchors.DepotPos, StationAnchors.KitCrateSpots[0], StationAnchors.KitCrateSpots[1], StationAnchors.KitCrateSpots[2] };
            s_ZoneR = new[] { 3.6f, 3.4f, 2.2f, 2.0f, 0.9f, 0.9f, 0.9f };
        }
        /// <summary>Boru hattı koridoru / istasyon alanındaysa yerleştirilmiş doğa objesini siler (rng tüketimi aynı kalsın diye sonradan).</summary>
        static void Clear(GameObject go, float x, float z, float pipePad, float zoneScale)
        {
            if (go == null) return;
            EnsureZones();
            bool kill = StationAnchors.PipeRouteDistance(x, z) < pipePad || StationAnchors.M3ClearDistance(x, z) < pipePad * 0.5f // [M3] vinç/zipline hattı, düdükler, kayalar
                     || StationAnchors.M4ClearDistance(x, z) < pipePad * 0.5f // [M4] ray, lamba kabloları/direkleri, jeneratör, fişek rampası, kızak yolu, fırtına ağaçları
                     || StationAnchors.M5ClearDistance(x, z) < pipePad * 0.5f; // [M5] telsiz kulübesi + iz, enkaz yığınları
            for (int i = 0; !kill && i < s_Zones.Length; i++)
            {
                float r = s_ZoneR[i] * Mathf.Max(0.5f, zoneScale / 2.5f);
                if ((new Vector2(x - s_Zones[i].x, z - s_Zones[i].z)).sqrMagnitude < r * r) kill = true;
            }
            if (kill) Object.DestroyImmediate(go);
        }

        static void Stations(Transform root, bool gameplay)
        {
            var cf = Group(root, "Props/Campfire");
            for (int i = 0; i < StationAnchors.CampfireSeats.Length; i++)
                Place(Load(P + "/Props/" + StationAnchors.CampfireSeats[i].prefab), cf, StationAnchors.CampfireSeatPos(i) + Vector3.down * 0.03f, StationAnchors.CampfireSeatYaw(i));
            if (!gameplay) return; // oyun sahnesinde ateş/kurulumlar ağ objesi olarak kod tarafından konur (StationAnchors)
            Place(Load(P + "/Props/Campfire"), cf, StationAnchors.Campfire + Vector3.down * 0.02f, 20f, 1f, false);
            Place(Load(P + "/Props/SkewerBasket"), cf, StationAnchors.SkewerBasket + Vector3.down * 0.01f, StationAnchors.SkewerBasketYaw, 1f, false);
            var st = Group(root, "Props/Stations");
            Place(Load(P + "/Props/FuelDepot"), st, StationAnchors.DepotPos, StationAnchors.DepotYaw, 1f, false);
            for (int k = 0; k < StationAnchors.PipeSegments; k++)
                Place(Load(P + "/Props/PipeInstall_" + (k + 1)), st, StationAnchors.PipeStake(k), 0f, 1f, false);
            Place(Load(P + "/Props/KitCrate"), st, StationAnchors.KitCrateSpots[0], StationAnchors.KitCrateYaw, 1f, false);
            Place(Load(P + "/Props/CatapultInstall"), st, StationAnchors.CatapultPos, StationAnchors.CatapultYaw, 1f, false);
            Place(Load(P + "/Props/CatchNetInstall"), st, StationAnchors.CatchNetPos, StationAnchors.CatchNetYaw, 1f, false);
            // [M3 sanat] Gece 2 istasyonları (oyun sahnesinde kod ağ objesi olarak koyar; burada önizleme/menü)
            var m3 = Group(root, "Props/StationsM3");
            Place(Load(P + "/Props/FogHornCrank"), m3, StationAnchors.FogHornCrankPos, StationAnchors.FogHornCrankYaw, 1f, false);
            Place(Load(P + "/Props/AutoHornInstall"), m3, StationAnchors.AutoHornPos, StationAnchors.AutoHornYaw, 1f, false);
            Place(Load(P + "/Props/GullHornInstall"), m3, StationAnchors.GullHornPos, StationAnchors.GullHornYaw, 1f, false);
            Place(Load(P + "/Props/OilerInstall"), m3, StationAnchors.OilerPos, StationAnchors.OilerYaw, 1f, false);
            Place(Load(P + "/Props/CraneInstall"), m3, StationAnchors.CranePos, StationAnchors.CraneYaw, 1f, false);
            Place(Load(P + "/Props/ZiplineInstall"), m3, StationAnchors.ZipTopPos, StationAnchors.ZipYaw, 1f, false);
            for (int i = 0; i < StationAnchors.RockfallDefs.Length; i++)
                Place(Load(P + "/Props/Rockfall_" + (i + 1)), m3, StationAnchors.RockfallPos(i), StationAnchors.RockfallDefs[i].yaw, 1f, false);
            Vector3 cbase = IslandAnchors.CabinBase;
            var pick = Place(Load(P + "/Visual/Item_Pickaxe"), m3, cbase + M3Gen.ToolSlotPickaxe, 0f, 1f, false);
            if (pick != null) pick.transform.rotation = M3Gen.ToolSlotRot;
            var axe = Place(Load(P + "/Visual/Item_Axe"), m3, cbase + M3Gen.ToolSlotAxe, 0f, 1f, false);
            if (axe != null) axe.transform.rotation = M3Gen.ToolSlotRot;
            // [M4 sanat] Gece 3 istasyonları + fırtına ağaçları (oyun sahnesinde kod ağ objesi olarak koyar; burada önizleme/menü)
            var m4 = Group(root, "Props/StationsM4");
            Place(Load(P + "/Props/GeneratorInstall"), m4, StationAnchors.GeneratorPos, StationAnchors.GeneratorYaw, 1f, false);
            for (int i = 0; i < StationAnchors.LampPostCount; i++)
                Place(Load(P + "/Props/LampPostInstall_" + (i + 1)), m4, StationAnchors.LampPostPos(i), 0f, 1f, false);
            Place(Load(P + "/Props/FlareRampInstall"), m4, StationAnchors.FlareRampPos, StationAnchors.FlareRampYaw, 1f, false);
            for (int k = 0; k < StationAnchors.RailSegments; k++)
                Place(Load(P + "/Props/RailInstall_" + (k + 1)), m4, StationAnchors.RailStake(k), 0f, 1f, false);
            Place(Load(P + "/Props/RailBufferInstall"), m4, StationAnchors.RailBufferPos, StationAnchors.RailBufferYaw, 1f, false);
            Place(Load(P + "/Props/SledRackInstall"), m4, StationAnchors.SledRackPos, StationAnchors.SledRackYaw, 1f, false);
            for (int i = 0; i < StationAnchors.FellTreeDefs.Length; i++)
                Place(Load(P + "/Props/FellTree_" + (i + 1)), m4, StationAnchors.FellTreePos(i) + Vector3.down * 0.05f, StationAnchors.FellTreeDefs[i].fallYaw, StationAnchors.FellTreeDefs[i].scale, false);
            var fw = Group(root, "Props/Firewood");
            var spots = StationAnchors.FirewoodSpots;
            for (int i = 0; i < spots.Length; i += 3)
                Place(Load(P + "/Visual/" + (i % 2 == 0 ? "Item_Branch" : "Item_Firewood")), fw, spots[i] + Vector3.up * 0.05f, i * 47f, 1f, false);
        }

        static float YawTo(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; d.y = 0;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        /// <summary>Örnek başına hafif renk sapması (aynı ağaçlar kopya gibi görünmesin).</summary>
        static void Tint(GameObject go, float bright, float warm)
        {
            if (go == null) return;
            if (go.GetComponent<MeshRenderer>() == null) return;
            go.AddComponent<RendererTint>().Tint = new Color(bright * (1f + warm), bright, bright * (1f - warm), 1f);
        }

        static void FenceLine(Transform parent, System.Random rng, Vector2[] pts, float brokenChance = 0.12f, int skipIndex = -1)
        {
            var seg = AssetDatabase.LoadAssetAtPath<GameObject>(P + "/Props/Fence_Segment.prefab");
            var broken = AssetDatabase.LoadAssetAtPath<GameObject>(P + "/Props/Fence_Broken.prefab");
            int n = 0;
            for (int i = 1; i < pts.Length; i++)
            {
                Vector2 a = pts[i - 1], b = pts[i];
                float len = Vector2.Distance(a, b);
                int count = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
                for (int k = 0; k < count; k++)
                {
                    n++;
                    if (n == skipIndex || n == skipIndex + 1) continue; // giriş boşluğu
                    Vector2 p = Vector2.Lerp(a, b, (k + 0.5f) / count);
                    Vector2 d = (b - a).normalized;
                    float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg - 90f;
                    bool br = rng.NextDouble() < brokenChance;
                    // [A-liste] eğimde parça ortadaki yüksekliğe düz konuyordu: bir ucu 0.4–1.9 m havada kalıyordu.
                    // Şimdi uçlardaki zemine göre eğilir (yerel +X = çit yönü) ve hafif gömülür.
                    float half = len / count * 0.5f;
                    Vector2 e0 = p - d * half, e1 = p + d * half;
                    float h0 = IslandShape.MeshHeight(e0.x, e0.y), h1 = IslandShape.MeshHeight(e1.x, e1.y), hm = IslandShape.MeshHeight(p.x, p.y);
                    float tilt = Mathf.Atan2(h1 - h0, half * 2f) * Mathf.Rad2Deg;
                    float jitter = (float)(rng.NextDouble() * 6 - 3);
                    var go = Place(br ? broken : seg, parent, new Vector3(p.x, Mathf.Min(hm, (h0 + h1) * 0.5f) - 0.04f, p.y), yaw + jitter);
                    if (go != null)
                    {
                        go.transform.rotation = Quaternion.Euler(0f, yaw + jitter, 0f) * Quaternion.Euler(0f, 0f, tilt);
                        go.transform.localScale = new Vector3(len / count / 2f, 1f + (float)(rng.NextDouble() * 0.12 - 0.06), 1f);
                    }
                }
            }
        }

        static void Nature(Transform root, System.Random rng)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var trees = Group(root, "Nature/Trees");
            var rocks = Group(root, "Nature/Rocks");
            var bushes = Group(root, "Nature/Bushes");
            var grass = Group(root, "Nature/Grass");
            var misc = Group(root, "Nature/Misc");
            string N = P + "/Nature/";
            var pines = new[] { Load(N + "PineTree_A"), Load(N + "PineTree_B"), Load(N + "PineTree_E"), Load(N + "PineTree_D"), Load(N + "PineTree_C") };
            var dead = new[] { Load(N + "DeadTree_A"), Load(N + "DeadTree_B") };
            var rockP = new[] { Load(N + "Rock_A"), Load(N + "Rock_B"), Load(N + "Rock_C"), Load(N + "Rock_D"), Load(N + "Rock_E") };
            var placed = new List<Vector2>();

            bool Free(float x, float z, float minD)
            {
                foreach (var p in placed) if ((p - new Vector2(x, z)).sqrMagnitude < minD * minD) return false;
                return true;
            }

            // ağaçlar
            // [v0.8] ~%40 daha az ağaç: patikalar ve önemli noktalar çevresinde geniş açıklık, kümeler korunur
            var poi = new[]
            {
                new Vector3(IslandAnchors.LighthouseBase.x, 22f, IslandAnchors.LighthouseBase.z),  // fener platosu (yarıçap = y)
                new Vector3(IslandAnchors.CabinBase.x, 18f, IslandAnchors.CabinBase.z),            // kulübe + iskele başı
                new Vector3(IslandAnchors.DockStart.x, 14f, IslandAnchors.DockStart.z),
                new Vector3(IslandAnchors.BarnBase.x, 20f, IslandAnchors.BarnBase.z),              // ambar
                new Vector3(IslandAnchors.WreckBeach.x, 20f, IslandAnchors.WreckBeach.z),          // enkaz kumsalı
                new Vector3(IslandAnchors.WreckHull.x, 14f, IslandAnchors.WreckHull.z),
                new Vector3(IslandAnchors.Crossroads.x, 12f, IslandAnchors.Crossroads.z),
                new Vector3(IslandAnchors.Well.x, 10f, IslandAnchors.Well.z),
                new Vector3(IslandAnchors.Graveyard.x, 11f, IslandAnchors.Graveyard.z),
            };
            float PoiFade(float x, float z)
            {
                float f = 1f;
                foreach (var p in poi)
                {
                    float d = new Vector2(x - p.x, z - p.z).magnitude;
                    if (d < p.y) return 0f;
                    if (d < p.y * 1.6f) f = Mathf.Min(f, (d - p.y) / (p.y * 0.6f)); // kenarda seyrelerek geçiş
                }
                return f;
            }
            int tries = 0, count = 0;
            while (count < 180 && tries++ < 20000)
            {
                float x = R(-100f, 100f), z = R(-100f, 100f);
                float h = IslandShape.MeshHeight(x, z);
                if (h < 2.0f) continue;
                if (IslandShape.Normal(x, z).y < 0.82f) continue;
                float pd = IslandShape.PathDistance(x, z);
                if (pd < 6.5f) continue;
                if (pd < 10f && rng.NextDouble() < 0.6f) continue; // patika kenarı seyrek: ileriyi görmek için
                float pf = PoiFade(x, z);
                if (pf <= 0f || rng.NextDouble() > pf) continue;
                if (Excluded(x, z)) continue;
                if (x > 48f && x < 76f && z > -12f && z < 16f) continue; // ambar ağılı
                if (Mathf.Abs(x) < 8f && z < -60f) continue;
                float dens = TerrainGen.ForestDensity(x, z);
                if (h > 10f) dens *= 0.35f;
                if (rng.NextDouble() > dens * 0.95f) continue;
                if (!Free(x, z, 3.4f)) continue;
                placed.Add(new Vector2(x, z));
                bool isDead = rng.NextDouble() < 0.05f;
                var prefab = isDead ? dead[rng.Next(2)] : pines[dens > 0.6f ? rng.Next(4) : rng.Next(5)];
                var tree = Place(prefab, trees, new Vector3(x, h - 0.15f, z), R(0, 360), R(0.8f, 1.25f));
                Tint(tree, R(0.86f, 1.08f), R(-0.04f, 0.05f));
                Clear(tree, x, z, 3.0f, 3.5f); // [M2] rng sırası değişmesin diye yerleştirip siliyoruz
                count++;
            }
            Debug.Log("[FENER] ağaç sayısı: " + count + " (v0.8: eskiden 300)");
            // kıyı kayaları
            int rc = 0; tries = 0;
            while (rc < 80 && tries++ < 20000)
            {
                float a = R(0f, Mathf.PI * 2f);
                float r = IslandShape.CoastRadius(a) + R(-6f, 4f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float cd = IslandShape.CoastDistance(x, z);
                if (cd < -4f || cd > 7f) continue;
                if (Excluded(x, z, 2f)) continue;
                if (Mathf.Abs(x) < 9f && z < -75f) continue; // iskele + koy
                if (x < -70f && z > -22f && z < 12f && rng.NextDouble() < 0.7) continue; // enkaz kumsalı açık kalsın
                if (!Free(x, z, 2.5f)) continue;
                placed.Add(new Vector2(x, z));
                int v = rng.NextDouble() < 0.15 ? 4 : rng.Next(4);
                float s = v == 4 ? R(0.6f, 1.1f) : R(0.7f, 1.9f);
                var rk = Place(rockP[v], rocks, new Vector3(x, IslandShape.MeshHeight(x, z) - 0.2f, z), R(0, 360), s); Tint(rk, R(0.85f, 1.1f), R(-0.03f, 0.04f));
                Clear(rk, x, z, 2.2f, 2.5f);
                rc++;
            }
            // uçurum dibi + iç kayalar
            for (int i = 0; i < 45; i++)
            {
                float x = R(-90f, 90f), z = R(-90f, 90f);
                float h = IslandShape.MeshHeight(x, z);
                if (h < 1.5f || Excluded(x, z, 1f) || IslandShape.PathDistance(x, z) < 3f) continue;
                float ny = IslandShape.Normal(x, z).y;
                bool cliff = ny < 0.8f;
                if (!cliff && rng.NextDouble() < 0.6) continue;
                if (!Free(x, z, 2.5f)) continue;
                placed.Add(new Vector2(x, z));
                Clear(Place(rockP[cliff ? (rng.NextDouble() < 0.4 ? 4 : 2) : rng.Next(4)], rocks, new Vector3(x, h - 0.25f, z), R(0, 360), R(0.7f, 1.5f)), x, z, 2.2f, 2.5f);
            }
            // deniz kayalıkları (gemi kazası bölgesi)
            Vector3 sr = IslandAnchors.ShipRocks;
            for (int i = 0; i < 9; i++)
            {
                float x = sr.x + R(-14f, 14f), z = sr.z + R(-7f, 7f);
                Place(rockP[i % 3 == 0 ? 4 : 2], rocks, new Vector3(x, -3.2f, z), R(0, 360), R(1.8f, 3.6f));
            }
            // çalılar
            int bc = 0; tries = 0;
            var bushP = new[] { Load(N + "Bush_A"), Load(N + "Bush_B") };
            while (bc < 170 && tries++ < 20000)
            {
                float x = R(-95f, 95f), z = R(-95f, 95f);
                float h = IslandShape.MeshHeight(x, z);
                if (h < 1.7f || IslandShape.PathDistance(x, z) < 2.6f || Excluded(x, z, -2f)) continue;
                if (IslandShape.Normal(x, z).y < 0.8f) continue;
                if (!Free(x, z, 1.6f)) continue;
                placed.Add(new Vector2(x, z));
                Clear(Place(bushP[rng.NextDouble() < 0.3 ? 1 : 0], bushes, new Vector3(x, h, z), R(0, 360), R(0.7f, 1.4f)), x, z, 1.6f, 1.8f);
                bc++;
            }
            // çimen öbekleri
            var gA = Load(N + "Grass_A"); var gB = Load(N + "Grass_B"); var gBeach = Load(N + "Grass_Beach");
            int gcount = 0; tries = 0;
            while (gcount < 900 && tries++ < 30000)
            {
                float x = R(-98f, 98f), z = R(-98f, 98f);
                float h = IslandShape.MeshHeight(x, z);
                if (h < 0.6f) continue;
                float pd = IslandShape.PathDistance(x, z);
                if (pd < 1.4f) continue;
                if (Excluded(x, z, -4f)) continue;
                if (IslandShape.Normal(x, z).y < 0.75f) continue;
                bool beach = h < 1.6f;
                if (beach && rng.NextDouble() < 0.75) continue;
                var pf = beach ? gBeach : (rng.NextDouble() < 0.2 ? gB : gA);
                Clear(Place(pf, grass, new Vector3(x, h - 0.02f, z), R(0, 360), R(0.8f, 1.5f)), x, z, 0.5f, 1.0f);
                gcount++;
            }
            // patika kenarı çimen (yolu çerçeveler)
            for (int pi = 0; pi < IslandShape.PathCount; pi++)
            {
                var path = IslandShape.GetPath(pi);
                for (int i = 1; i < path.Length; i++)
                {
                    float len = Vector3.Distance(path[i - 1], path[i]);
                    for (float d = 0; d < len; d += 2.2f)
                    {
                        Vector3 p = Vector3.Lerp(path[i - 1], path[i], d / len);
                        Vector3 dir = (path[i] - path[i - 1]); dir.y = 0; dir.Normalize();
                        Vector3 o = Vector3.Cross(Vector3.up, dir) * (IslandShape.PathHalfWidth + R(0.4f, 1.1f)) * (rng.NextDouble() < 0.5 ? 1 : -1);
                        float x = p.x + o.x, z = p.z + o.z;
                        float h = IslandShape.MeshHeight(x, z);
                        if (h < 1.6f || Excluded(x, z, -3f)) continue;
                        Place(rng.NextDouble() < 0.25 ? gB : gA, grass, new Vector3(x, h - 0.02f, z), R(0, 360), R(0.7f, 1.2f));
                    }
                }
            }
            // mantar, kütük, devrik gövde
            var mush = Load(N + "Mushrooms"); var stump = Load(N + "Stump"); var log = Load(N + "Log_Fallen");
            for (int i = 0; i < 60; i++)
            {
                float x = R(-80f, 80f), z = R(-70f, 60f);
                float h = IslandShape.MeshHeight(x, z);
                if (h < 2f || TerrainGen.ForestDensity(x, z) < 0.45f || IslandShape.PathDistance(x, z) < 3f || Excluded(x, z)) continue;
                if (!Free(x, z, 2f)) continue;
                placed.Add(new Vector2(x, z));
                int k = i % 6;
                var pf = k < 3 ? mush : (k < 5 ? stump : log);
                Clear(Place(pf, misc, new Vector3(x, h - 0.05f, z), R(0, 360), R(0.9f, 1.2f)), x, z, 1.8f, 1.8f);
            }

            // ---- zemin süslemesi: kümeler halinde çimen, çiçek tarlaları, çakıllar, kumsal (deniz kabuğu, odun) ----
            var dress = Group(root, "Nature/GroundDressing");
            var pebbles = Load(N + "Pebbles_A"); var pebBeach = Load(N + "Pebbles_Beach");
            var flowers = Load(N + "Flowers_Patch"); var shells = Load(N + "Shells"); var drift = Load(N + "Driftwood");
            // çimen kümeleri (her küme 4-9 öbek)
            for (int c = 0; c < 140; c++)
            {
                float cx = R(-92f, 92f), cz = R(-92f, 92f);
                float ch = IslandShape.MeshHeight(cx, cz);
                if (ch < 1.7f || Excluded(cx, cz, -3f) || IslandShape.PathDistance(cx, cz) < 2.2f) continue;
                int n = rng.Next(4, 10);
                for (int k = 0; k < n; k++)
                {
                    float x = cx + R(-1.6f, 1.6f), z = cz + R(-1.6f, 1.6f);
                    float h = IslandShape.MeshHeight(x, z);
                    if (IslandShape.PathDistance(x, z) < 1.6f || IslandShape.Normal(x, z).y < 0.75f) continue;
                    Clear(Place(rng.NextDouble() < 0.15 ? gB : gA, dress, new Vector3(x, h - 0.02f, z), R(0, 360), R(0.8f, 1.6f)), x, z, 0.5f, 1.0f);
                }
            }
            // kır çiçeği tarlaları (soluk renkler)
            for (int c = 0; c < 45; c++)
            {
                float cx = R(-85f, 85f), cz = R(-85f, 85f);
                float ch = IslandShape.MeshHeight(cx, cz);
                if (ch < 2f || Excluded(cx, cz, -2f) || IslandShape.PathDistance(cx, cz) < 2.5f || TerrainGen.ForestDensity(cx, cz) > 0.7f) continue;
                for (int k = 0; k < rng.Next(2, 6); k++)
                {
                    float x = cx + R(-1.8f, 1.8f), z = cz + R(-1.8f, 1.8f);
                    if (IslandShape.PathDistance(x, z) < 1.6f) continue;
                    Clear(Place(flowers, dress, G(x, z, 0.02f), R(0, 360), R(0.8f, 1.4f)), x, z, 0.5f, 1.0f);
                }
            }
            // çakıllar: patika kenarları (ızgara basamaklarını gizler) + rastgele
            for (int pi = 0; pi < IslandShape.PathCount; pi++)
            {
                var path = IslandShape.GetPath(pi);
                for (int i = 1; i < path.Length; i++)
                {
                    float len = Vector3.Distance(path[i - 1], path[i]);
                    for (float d = 0; d < len; d += 1.3f)
                    {
                        Vector3 p = Vector3.Lerp(path[i - 1], path[i], d / len);
                        Vector3 dir = (path[i] - path[i - 1]); dir.y = 0; dir.Normalize();
                        float sgn = rng.NextDouble() < 0.5 ? 1 : -1;
                        Vector3 o = Vector3.Cross(Vector3.up, dir) * (IslandShape.PathHalfWidth + R(-0.5f, 0.6f)) * sgn;
                        float x = p.x + o.x, z = p.z + o.z;
                        if (Excluded(x, z, -4f) || IslandShape.MeshHeight(x, z) < 0.3f) continue;
                        Place(pebbles, dress, G(x, z, 0.03f), R(0, 360), R(0.6f, 1.3f));
                    }
                }
            }
            for (int i = 0; i < 70; i++)
            {
                float x = R(-90f, 90f), z = R(-90f, 90f);
                float h = IslandShape.MeshHeight(x, z);
                if (h < 1.5f || Excluded(x, z)) continue;
                Place(pebbles, dress, new Vector3(x, h - 0.03f, z), R(0, 360), R(0.7f, 1.5f));
            }
            // kumsal: kabuklar, çakıl, sürüklenmiş odun
            int beachCount = 0; tries = 0;
            while (beachCount < 110 && tries++ < 20000)
            {
                float a = R(0f, Mathf.PI * 2f);
                float r = IslandShape.CoastRadius(a) + R(-14f, 2f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float h = IslandShape.MeshHeight(x, z);
                if (h < 0.15f || h > 1.6f || Excluded(x, z, -3f)) continue;
                if (Mathf.Abs(x) < 3f && z < -78f) continue; // iskele altı
                double roll = rng.NextDouble();
                var pf = roll < 0.45 ? pebBeach : (roll < 0.8 ? shells : drift);
                Place(pf, dress, new Vector3(x, h - 0.04f, z), R(0, 360), pf == drift ? R(0.8f, 1.4f) : R(0.8f, 1.3f));
                beachCount++;
            }
        }
    }
}
