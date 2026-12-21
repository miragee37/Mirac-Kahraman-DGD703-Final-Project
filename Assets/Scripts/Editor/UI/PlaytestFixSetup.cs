// [UI/UX] Playtest fixes (class playtest, 17 December). Idempotent in-place patch of IslandUI.prefab (keeps scene prefab links and
// the earlier UIFxSetup patches); UIBuilder.BuildIslandRoot also calls Apply(), so a full rebuild keeps these changes.
//   1. MINIMAP (bottom-left): round brass-framed paper chart of the island + player arrow, lighthouse (DOTween pulse),
//      other keepers, delivery chest. Behaviour in MinimapView.
//   2. FUEL GAUGE: moved from bottom-left to the top (next to the pocket watch), ~64% of its old size.
//      The mic/voice row moves right of the minimap.
//   3. PLAYERS PANEL: brass "Back" button (PlayersBackButton) at the bottom-right of the roster sheet.
// Sprites (Assets/Art/UI): UI_Map_Island, UI_Frame_Minimap, UI_Icon_MapPlayer, UI_Icon_MapLighthouse, UI_Icon_MapChest —
// drawn by code here (the map is baked from IslandShape, so it matches the real island).
// Batch:   -executeMethod Fener.EditorTools.UIBuild.PlaytestFixSetup.ApplyBatch
// Preview: -executeMethod Fener.EditorTools.UIBuild.PlaytestFixSetup.PreviewBatch   (needs graphics, writes PNGs to PLAYTEST_PREVIEW_DIR)
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Fener.UI;
using Fener.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static Fener.EditorTools.UIBuild.K;

namespace Fener.EditorTools.UIBuild
{
    public static class PlaytestFixSetup
    {
        public const string MapSprite = "UI_Map_Island", FrameSprite = "UI_Frame_Minimap", PlayerSprite = "UI_Icon_MapPlayer",
            LighthouseSprite = "UI_Icon_MapLighthouse", ChestSprite = "UI_Icon_MapChest";

        // map area shown (must match MinimapView defaults)
        static readonly Vector2 MapCenter = new Vector2(0f, -6f);
        const float MapRadius = 116f;
        const float PanelSize = 260f, MapDiameter = 226f; // ring inner edge = 0.87 of the panel

        static readonly Color Paper = UIRaster.Hex(0xE9DFC7), Ink = UIRaster.Hex(0x2A2620), MapBrass = UIRaster.Hex(0xB88A3E),
            MapBrassDark = UIRaster.Hex(0x6E5022), MapBrassLight = UIRaster.Hex(0xEBC97F), Night = UIRaster.Hex(0x141A2E),
            Shallow = UIRaster.Hex(0x2E4166), Kraft = UIRaster.Hex(0xCDB88E), PathInk = UIRaster.Hex(0x8C6A3E);

        // ------------------------------------------------------------------ entry points
        [MenuItem("Fener/UI-UX/Playtest Fix: Minimap + Fuel + Players Back", priority = 52)]
        public static void Run()
        {
            BakeSprites(true);
            Patch(UIBuilder.IslandPrefab);
            AssetDatabase.SaveAssets();
        }

        public static void ApplyBatch()
        {
            int code = 0;
            try { Run(); } catch (Exception e) { Debug.LogError("[UIUX] PlaytestFixSetup failed: " + e); code = 1; }
            Debug.Log(code == 0 ? "[UIUX] Playtest fix patch done (OK)" : "[UIUX] Playtest fix patch done (ERROR)");
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void Patch(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("[UIUX] Missing " + path); return; }
            var root = PrefabUtility.LoadPrefabContents(path);
            try { Apply(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Debug.Log("[UIUX] Playtest fix patched: " + path);
        }

        /// <summary>Adds/refreshes all playtest fixes under root. Idempotent.</summary>
        public static void Apply(GameObject root)
        {
            if (root == null) return;
            BakeSprites(false);
            foreach (var hud in root.GetComponentsInChildren<HudController>(true))
            {
                MoveFuel(hud);
                MoveVoice(hud);
                EnsureMinimap(hud);
                EditorUtility.SetDirty(hud);
            }
            foreach (var pp in root.GetComponentsInChildren<PlayersPanel>(true)) EnsureBackButton(pp);
        }

        // ------------------------------------------------------------------ 2. fuel gauge + voice
        static void MoveFuel(HudController hud)
        {
            var g = hud.fuel.root;
            if (g == null) return;
            // top of the screen, left of the pocket watch (watch: TR -12,-8, ~155 px; quota slip starts at y -170)
            g.At(new Vector2(1f, 1f), new Vector2(1f, 1f), -176f, -2f, 250f, 300f);
            g.localScale = Vector3.one * 0.47f; // was 0.78 → 60 %; ends above the quota slip's paper clip
            if (hud.fuel.plateText != null) hud.fuel.plateText.fontSize = 28; // keeps "YAKIT %62" readable at the smaller size
            // draw after the quota slip so its paper clip can never cover the fuel plate
            var slip = hud.slip.root;
            if (slip != null && slip.parent == g.parent && g.GetSiblingIndex() < slip.GetSiblingIndex()) g.SetSiblingIndex(slip.GetSiblingIndex());
        }

        static void MoveVoice(HudController hud)
        {
            var v = hud.voice.root;
            if (v == null) return;
            v.BL(20f + PanelSize + 10f, 14f, 300f, 48f); // right of the minimap, bottom row (tool slots are centred)
        }

        // ------------------------------------------------------------------ 1. minimap
        static void EnsureMinimap(HudController hud)
        {
            Transform main = hud.mainGroup != null ? hud.mainGroup.transform : hud.transform;
            var old = main.Find("MinimapPanel");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); // rebuild cleanly (idempotent)

            var panel = R(main, "MinimapPanel"); panel.BL(20f, 16f, PanelSize, PanelSize);
            var grp = panel.gameObject.AddComponent<CanvasGroup>(); grp.interactable = false; grp.blocksRaycasts = false;
            var view = panel.gameObject.AddComponent<MinimapView>();

            var frame = R(panel, "MinimapFrame"); frame.Stretch();
            var shadow = Img(frame, "MinimapShadow", "UI_Shape_Disc", new Color(0.02f, 0.03f, 0.06f, 0.5f)); shadow.rectTransform.C(4f, -7f, PanelSize + 4f, PanelSize + 4f);
            var map = Img(frame, "MinimapMap", MapSprite); map.rectTransform.C(0f, 0f, MapDiameter, MapDiameter);

            var lh = R(map.transform, "LighthouseIcon"); lh.C(0f, 0f, 34f, 34f);
            var pulse = Img(lh, "LighthousePulse", "UI_Effect_Glow", UIColors.A(UIColors.Warm, 0.85f)); pulse.rectTransform.C(0f, 4f, 58f, 58f);
            var lhImg = Img(lh, "LighthouseImage", LighthouseSprite); lhImg.rectTransform.C(0f, 0f, 34f, 34f);

            var chest = Img(map.transform, "ChestIcon", ChestSprite); chest.rectTransform.C(0f, 0f, 18f, 18f);

            var dots = new Image[3];
            for (int i = 0; i < dots.Length; i++)
            {
                var d = Img(map.transform, "OtherPlayerDot" + i, "UI_Shape_Disc", Color.white); d.rectTransform.C(0f, 0f, 13f, 13f);
                d.Outlined(UIColors.A(UIColors.Ink, 0.9f), 1.6f);
                d.gameObject.SetActive(false);
                dots[i] = d;
            }
            var player = Img(map.transform, "PlayerIcon", PlayerSprite); player.rectTransform.C(0f, 0f, 28f, 28f);

            var ring = Img(frame, "MinimapRing", FrameSprite); ring.rectTransform.Stretch();

            view.frame = frame; view.mapArea = map.rectTransform; view.group = grp;
            view.playerIcon = player.rectTransform; view.lighthouseIcon = lh; view.lighthousePulse = pulse.rectTransform;
            view.chestIcon = chest.rectTransform; view.otherDots = dots;
            view.worldCenter = MapCenter; view.worldRadius = MapRadius;
            EditorUtility.SetDirty(view);
        }

        // ------------------------------------------------------------------ 3. players panel Back
        static void EnsureBackButton(PlayersPanel pp)
        {
            if (pp.panel == null) return;
            var sheet = pp.panel.transform;
            var old = sheet.Find("PlayersBackButton");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var bb = Brass(sheet, "PlayersBackButton", UIStrings.Back, 170f, 52f, 21);
            ((RectTransform)bb.transform).BR(-40f, 12f, 170f, 52f); // under the last roster row (rows end 66 px above the sheet bottom)
            bb.gameObject.AddComponent<ButtonPunch>(); // same DOTween click juice as the other course buttons
            pp.backButton = bb;
            EditorUtility.SetDirty(pp);
        }

        // ------------------------------------------------------------------ sprites
        static string SpritePath(string name) => UIGen.ArtFolder + "/" + name + ".png";

        public static void BakeSprites(bool force)
        {
            void Do(string name, Func<Texture2D> make, Vector4 border)
            {
                if (!force && AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath(name)) != null) return;
                UIRaster.Save(make(), UIGen.ArtFolder, name, border);
            }
            Do(MapSprite, BakeMap, Vector4.zero);
            Do(FrameSprite, BakeFrame, Vector4.zero);
            Do(PlayerSprite, BakePlayerArrow, Vector4.zero);
            Do(LighthouseSprite, BakeLighthouse, Vector4.zero);
            Do(ChestSprite, BakeChest, Vector4.zero);
        }

        static Texture2D NewTex(int n) => new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        static float Cov(float sd, float px) => Mathf.Clamp01(0.5f - sd / px);
        static Color Over(Color dst, Color src, float a)
        {
            a *= src.a;
            float oa = a + dst.a * (1f - a);
            if (oa <= 1e-5f) return new Color(0, 0, 0, 0);
            var c = (src * a + dst * dst.a * (1f - a)) / oa; c.a = oa; return c;
        }

        /// <summary>Paper chart of the island: night-blue sea, paper land with hill shading, contour lines, paths, coast ink, landmarks.</summary>
        static Texture2D BakeMap()
        {
            const int N = 512;
            float mpp = MapRadius * 2f / N; // metres per pixel
            var h = new float[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    h[y * N + x] = IslandShape.MeshHeight(MapCenter.x + ((x + 0.5f) / N * 2f - 1f) * MapRadius, MapCenter.y + ((y + 0.5f) / N * 2f - 1f) * MapRadius);
            bool Land(int x, int y) { x = Mathf.Clamp(x, 0, N - 1); y = Mathf.Clamp(y, 0, N - 1); return h[y * N + x] > 0.15f; }
            Vector3 L = new Vector3(-0.55f, 1f, 0.6f).normalized; // light from the north-west

            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, rr = Mathf.Sqrt(u * u + v * v);
                    float alpha = Mathf.Clamp01((1f - rr) * N * 0.5f);
                    if (alpha <= 0f) { px[y * N + x] = new Color(0, 0, 0, 0); continue; }
                    float wx = MapCenter.x + u * MapRadius, wz = MapCenter.y + v * MapRadius;
                    float hh = h[y * N + x];
                    float grain = 0.95f + 0.07f * UIRaster.Fbm(x * 0.045f, y * 0.045f, 7, 4);
                    Color c;
                    bool land = hh > 0.15f;
                    if (!land)
                    {
                        // sea: deep night blue, lighter shallows; faint chart graticule + wave hatching
                        float t = Mathf.Clamp01((hh + 7f) / 7f);
                        c = Color.Lerp(Night, Shallow, t * t);
                        bool near = false;
                        for (int k = 1; k <= 5 && !near; k++) near = Land(x + k, y) || Land(x - k, y) || Land(x, y + k) || Land(x, y - k);
                        if (near) c = Color.Lerp(c, Paper, 0.18f);
                        if (x % 64 == 0 || y % 64 == 0) c = Color.Lerp(c, Paper, 0.07f);
                        float wave = Mathf.Sin((y + Mathf.Sin(x * 0.11f) * 2.2f) * 0.7f);
                        if (wave > 0.93f && UIRaster.Hash(x / 9, y / 4, 3) > 0.55f) c = Color.Lerp(c, Paper, 0.12f);
                        c *= grain;
                    }
                    else
                    {
                        float hn = Mathf.Clamp01(hh / IslandShape.PlateauHeight);
                        c = Color.Lerp(Kraft, Paper, 0.35f + hn * 0.65f);
                        var n = IslandShape.Normal(wx, wz);
                        float s = Mathf.Clamp01(Vector3.Dot(n, L));
                        c *= Mathf.Lerp(0.8f, 1.06f, s);
                        // contour lines every 3 m (width from the local slope so they stay ~1 px)
                        float gx = Mathf.Abs(h[y * N + Mathf.Min(x + 1, N - 1)] - hh), gy = Mathf.Abs(h[Mathf.Min(y + 1, N - 1) * N + x] - hh);
                        float grad = Mathf.Max(0.02f, Mathf.Max(gx, gy));
                        float f = hh / 3f, dist = Mathf.Abs(f - Mathf.Round(f)) * 3f;
                        if (hh > 1f) c = Color.Lerp(c, Ink, 0.22f * Mathf.Clamp01(1f - dist / (grad * 0.9f)));
                        // footpaths
                        float pm = IslandShape.PathMask(wx, wz);
                        if (pm > 0.35f) c = Color.Lerp(c, PathInk, 0.55f * Mathf.Clamp01((pm - 0.35f) / 0.3f));
                        c *= grain;
                        // coast ink
                        if (!Land(x + 1, y) || !Land(x - 1, y) || !Land(x, y + 1) || !Land(x, y - 1) || !Land(x + 2, y) || !Land(x, y - 2)) c = Color.Lerp(c, Ink, 0.85f);
                    }
                    // rim shading towards the brass ring
                    if (rr > 0.86f) c = Color.Lerp(c, Ink, Mathf.Clamp01((rr - 0.86f) / 0.14f) * 0.45f);
                    c.a = alpha;
                    px[y * N + x] = c;
                }

            // landmarks (world rects / discs in ink)
            void WorldRect(Vector3 center, float halfX, float halfZ, Color col, float a)
            {
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float wx = MapCenter.x + ((x + 0.5f) / N * 2f - 1f) * MapRadius, wz = MapCenter.y + ((y + 0.5f) / N * 2f - 1f) * MapRadius;
                        float dx = Mathf.Abs(wx - center.x) - halfX, dz = Mathf.Abs(wz - center.z) - halfZ;
                        float sd = Mathf.Max(dx, dz);
                        float cov = Cov(sd, mpp);
                        if (cov > 0f && px[y * N + x].a > 0f) { var p = px[y * N + x]; float pa = p.a; p = Color.Lerp(p, col, cov * a); p.a = pa; px[y * N + x] = p; }
                    }
            }
            void WorldDisc(Vector3 center, float r, Color col, float a)
            {
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float wx = MapCenter.x + ((x + 0.5f) / N * 2f - 1f) * MapRadius, wz = MapCenter.y + ((y + 0.5f) / N * 2f - 1f) * MapRadius;
                        float sd = new Vector2(wx - center.x, wz - center.z).magnitude - r;
                        float cov = Cov(sd, mpp);
                        if (cov > 0f && px[y * N + x].a > 0f) { var p = px[y * N + x]; float pa = p.a; p = Color.Lerp(p, col, cov * a); p.a = pa; px[y * N + x] = p; }
                    }
            }
            // dock (planks) from the cabin shore out to sea
            Vector3 dockMid = (IslandAnchors.DockStart + IslandAnchors.DockEnd) * 0.5f;
            WorldRect(dockMid, 1.6f, Mathf.Abs(IslandAnchors.DockEnd.z - IslandAnchors.DockStart.z) * 0.5f + 0.5f, PathInk, 0.95f);
            WorldRect(IslandAnchors.CabinBase, CabinSpec.Width * 0.5f + 0.4f, CabinSpec.Depth * 0.5f + 0.4f, Ink, 0.85f);
            WorldRect(IslandAnchors.BarnBase, BarnSpec.Length * 0.5f + 0.4f, 4.6f, Ink, 0.85f);
            WorldDisc(IslandAnchors.LighthouseBase, 4.2f, Ink, 0.85f);
            WorldDisc(IslandAnchors.Well, 1.3f, Ink, 0.7f);

            var tex = NewTex(N); tex.SetPixels(px); tex.Apply();
            return tex;
        }

        /// <summary>Brass ring frame with ink edges, compass ticks and a red north marker. Inner edge at 0.87 of the radius.</summary>
        static Texture2D BakeFrame()
        {
            const int N = 512;
            const float inner = MapDiameter / PanelSize, outer = 1f;
            float ps = 2f / N;
            var px = new Color[N * N];
            Vector2 light = new Vector2(-0.6f, 0.8f).normalized;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, d = Mathf.Sqrt(u * u + v * v);
                    var c = new Color(0, 0, 0, 0);
                    // soft shadow the ring casts onto the map
                    if (d < inner) { float s = Mathf.Clamp01(1f - (inner - d) / 0.06f); c = new Color(Ink.r, Ink.g, Ink.b, s * s * 0.55f); }
                    float ringCov = Cov(d - outer + ps, ps) * Cov(inner - d, ps);
                    if (ringCov > 0f)
                    {
                        float p = Mathf.Clamp01((d - inner) / (outer - inner)); // 0 inner → 1 outer
                        Vector2 dir = d > 1e-4f ? new Vector2(u, v) / d : Vector2.up;
                        float bevel = Mathf.Cos(p * Mathf.PI); // +1 inner slope faces in, -1 outer slope faces out
                        float shade = Vector2.Dot(-dir * bevel, light);
                        Color b = shade >= 0f ? Color.Lerp(MapBrass, MapBrassLight, shade * 0.9f) : Color.Lerp(MapBrass, MapBrassDark, -shade * 0.9f);
                        b *= 0.96f + 0.06f * UIRaster.Fbm(x * 0.08f, y * 0.08f, 21, 3);
                        // engraved groove in the middle + ink outlines
                        float groove = Mathf.Abs(p - 0.5f);
                        if (groove < 0.035f) b = Color.Lerp(b, MapBrassDark, 0.6f);
                        float edgeIn = (d - inner) / ps, edgeOut = (outer - d) / ps;
                        float inkA = Mathf.Max(Mathf.Clamp01(2.6f - edgeIn), Mathf.Clamp01(3.2f - edgeOut));
                        b = Color.Lerp(b, Ink, inkA);
                        // compass ticks every 45°, longer on N/E/S/W
                        float ang = Mathf.Atan2(v, u) * Mathf.Rad2Deg; // 90 = north (up)
                        float k = Mathf.Repeat(ang + 22.5f, 45f) - 22.5f;
                        int idx = Mathf.RoundToInt(Mathf.Repeat(ang, 360f) / 45f) % 8;
                        bool cardinal = idx % 2 == 0;
                        float tickW = (cardinal ? 1.3f : 0.9f) / (d * N * 0.5f) * Mathf.Rad2Deg;
                        float tickCov = Mathf.Clamp01(tickW - Mathf.Abs(k) / 1f);
                        bool inBand = cardinal ? (p > 0.2f && p < 0.8f) : (p > 0.32f && p < 0.68f);
                        if (inBand && !(idx == 2)) b = Color.Lerp(b, Ink, Mathf.Clamp01(tickCov) * 0.9f);
                        b.a = 1f;
                        c = Over(c, b, ringCov);
                    }
                    // north marker: red triangle on the ring, apex pointing into the map
                    {
                        float ty = (v - inner) / (outer - inner); // 0 at inner edge (top), 1 at outer
                        if (u > -0.12f && u < 0.12f && ty > -0.15f && ty < 1.1f)
                        {
                            Vector2 a = new Vector2(0f, inner - 0.035f), b1 = new Vector2(-0.075f, outer - 0.03f), b2 = new Vector2(0.075f, outer - 0.03f);
                            float sd = TriSd(new Vector2(u, v), a, b1, b2);
                            float outline = Cov(sd - ps * 2.2f, ps), fill = Cov(sd, ps);
                            if (outline > 0f) { c = Over(c, Ink, outline); c = Over(c, UIColors.StampRed, fill); }
                        }
                    }
                    px[y * N + x] = c;
                }
            var tex = NewTex(N); tex.SetPixels(px); tex.Apply();
            return tex;
        }

        static float SegSd(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * t).magnitude;
        }

        /// <summary>Signed distance to a polygon (negative inside).</summary>
        static float PolySd(Vector2 p, IList<Vector2> poly)
        {
            float d = float.MaxValue; bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                d = Mathf.Min(d, SegSd(p, poly[j], poly[i]));
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) && (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)) inside = !inside;
            }
            return inside ? -d : d;
        }

        static float TriSd(Vector2 p, Vector2 a, Vector2 b, Vector2 c) => PolySd(p, new[] { a, b, c });

        /// <summary>Draws polygons with an ink outline; each layer = (polygon, fill colour).</summary>
        static Texture2D DrawIcon(int n, float outlineW, Color halo, params (Vector2[] poly, Color fill)[] layers)
        {
            float ps = 2f / n;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                    var c = new Color(0, 0, 0, 0);
                    foreach (var l in layers)
                    {
                        float sd = PolySd(p, l.poly);
                        if (halo.a > 0f) c = Over(c, halo, Cov(sd - outlineW * 2.4f, ps) * 0.75f);
                    }
                    foreach (var l in layers)
                    {
                        float sd = PolySd(p, l.poly);
                        c = Over(c, Ink, Cov(sd - outlineW, ps));
                        c = Over(c, l.fill, Cov(sd, ps));
                    }
                    px[y * n + x] = c;
                }
            var tex = NewTex(n); tex.SetPixels(px); tex.Apply();
            return tex;
        }

        /// <summary>"You are here" arrow (points up = north at rotation 0): red with ink outline and a paper halo.</summary>
        static Texture2D BakePlayerArrow() => DrawIcon(128, 0.09f, UIColors.A(Paper, 0.9f),
            (new[] { new Vector2(0f, 0.78f), new Vector2(0.56f, -0.66f), new Vector2(0f, -0.3f), new Vector2(-0.56f, -0.66f) }, UIColors.StampRed));

        /// <summary>Small lighthouse: paper tower with a red band, warm lamp room, ink roof.</summary>
        static Texture2D BakeLighthouse() => DrawIcon(128, 0.07f, UIColors.A(Paper, 0f),
            (new[] { new Vector2(-0.34f, -0.86f), new Vector2(0.34f, -0.86f), new Vector2(0.22f, 0.22f), new Vector2(-0.22f, 0.22f) }, Paper),
            (new[] { new Vector2(-0.29f, -0.42f), new Vector2(0.29f, -0.42f), new Vector2(0.26f, -0.16f), new Vector2(-0.26f, -0.16f) }, UIColors.StampRed),
            (new[] { new Vector2(-0.24f, 0.24f), new Vector2(0.24f, 0.24f), new Vector2(0.24f, 0.5f), new Vector2(-0.24f, 0.5f) }, UIColors.Warm),
            (new[] { new Vector2(-0.32f, 0.52f), new Vector2(0.32f, 0.52f), new Vector2(0f, 0.86f) }, Ink));

        /// <summary>Delivery chest: brass box with an ink band.</summary>
        static Texture2D BakeChest() => DrawIcon(64, 0.12f, UIColors.A(Paper, 0.8f),
            (new[] { new Vector2(-0.7f, -0.55f), new Vector2(0.7f, -0.55f), new Vector2(0.7f, 0.45f), new Vector2(-0.7f, 0.45f) }, MapBrass),
            (new[] { new Vector2(-0.7f, 0.02f), new Vector2(0.7f, 0.02f), new Vector2(0.7f, 0.14f), new Vector2(-0.7f, 0.14f) }, MapBrassDark));

        // ------------------------------------------------------------------ preview (needs graphics)
        public static void PreviewBatch()
        {
            int code = 0;
            try { Preview(Environment.GetEnvironmentVariable("PLAYTEST_PREVIEW_DIR")); }
            catch (Exception e) { Debug.LogError("[UIUX] Playtest preview failed: " + e); code = 1; }
            finally { UIClock.Manual = false; UISound.Muted = false; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static Camera s_Cam;
        static Dictionary<string, Texture2D> s_Bg;

        public static void Preview(string outDir)
        {
            if (string.IsNullOrEmpty(outDir)) outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/PlaytestPreview"));
            Directory.CreateDirectory(outDir);
            ShaderUtil.allowAsyncCompilation = false;
            UIClock.Manual = true; UISound.Muted = true;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // reuse UIPreview's island backgrounds (private) via reflection; fall back to a plain night colour
            try
            {
                var t = typeof(UIPreview);
                t.GetMethod("BuildBackgrounds", BindingFlags.NonPublic | BindingFlags.Static)?.Invoke(null, null);
                s_Bg = t.GetField("s_Bg", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as Dictionary<string, Texture2D>;
            }
            catch (Exception e) { Debug.LogWarning("[UIUX] preview backgrounds failed: " + e.Message); }

            var camGo = new GameObject("UICam");
            s_Cam = camGo.AddComponent<Camera>();
            s_Cam.clearFlags = CameraClearFlags.SolidColor; s_Cam.backgroundColor = new Color(0.08f, 0.1f, 0.18f, 1f);
            s_Cam.cullingMask = 1 << 5; s_Cam.orthographic = true; s_Cam.nearClipPlane = 0.1f; s_Cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(0, 5000, -10);
            var d = camGo.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = false; d.antialiasing = AntialiasingMode.None;

            var isl = AssetDatabase.LoadAssetAtPath<GameObject>(UIBuilder.IslandPrefab);
            void Hud(GameObject root, string s) { var c = root.GetComponent<IslandUIController>(); c.demoMode = true; c.hud.ApplyDemo(s); }
            Shot(outDir, "hud_night_1920x1080", isl, "night", 1920, 1080, r => Hud(r, "night"));
            Shot(outDir, "hud_night_1440x1080", isl, "night", 1440, 1080, r => Hud(r, "night"));
            Shot(outDir, "hud_hub_1920x1080", isl, "dusk", 1920, 1080, r => Hud(r, "hub"));
            Shot(outDir, "hud_hub_1440x1080", isl, "dusk", 1440, 1080, r => Hud(r, "hub"));
            Shot(outDir, "players_back_1920x1080", isl, "night", 1920, 1080, r =>
            {
                Hud(r, "night");
                var c = r.GetComponent<IslandUIController>();
                c.players.demo = new List<PlayersPanel.DemoPlayer>
                {
                    new PlayersPanel.DemoPlayer { name = "Taha", color = 0, host = true, you = true, ping = 0 },
                    new PlayersPanel.DemoPlayer { name = "Selman", color = 4, talking = true, ping = 38 },
                    new PlayersPanel.DemoPlayer { name = "Enes", color = 2, ghost = true, ping = 61 },
                    new PlayersPanel.DemoPlayer { name = "Deniz", color = 6, ping = 80 },
                    new PlayersPanel.DemoPlayer { name = "Ayşe", color = 1, ping = 44 },
                    new PlayersPanel.DemoPlayer { name = "Mehmet", color = 3, ping = 51 },
                    new PlayersPanel.DemoPlayer { name = "Rıza", color = 5, ping = 70 },
                    new PlayersPanel.DemoPlayer { name = "Mira", color = 7, muted = true, ping = 112 },
                };
                c.players.OpenImmediate();
            });
            Debug.Log("[UIUX] Playtest preview written to " + outDir);
        }

        static void Shot(string outDir, string name, GameObject prefab, string bg, int w, int h, Action<GameObject> setup)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var canvas = go.GetComponent<Canvas>();
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                rt.Create();
                s_Cam.targetTexture = rt; s_Cam.orthographicSize = h * 0.5f / 100f;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = s_Cam; canvas.planeDistance = 5f;
                var scaler = go.GetComponent<CanvasScaler>(); if (scaler != null) scaler.enabled = false;
                canvas.scaleFactor = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(w / 1920f, 2f), Mathf.Log(h / 1080f, 2f), 0.5f));
                if (s_Bg != null && s_Bg.TryGetValue(bg, out var tex) && tex != null)
                {
                    var bgR = R(go.transform, "PreviewBackground"); bgR.Stretch(); bgR.SetAsFirstSibling();
                    var bgc = bgR.gameObject.AddComponent<Canvas>(); bgc.overrideSorting = true; bgc.sortingOrder = -100;
                    var raw = bgR.gameObject.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false;
                    float ta = tex.width / (float)tex.height, sa = w / (float)h;
                    raw.uvRect = sa > ta ? new Rect(0, 0.5f - ta / sa * 0.5f, 1, ta / sa) : new Rect(0.5f - sa / ta * 0.5f, 0, sa / ta, 1);
                }
                foreach (var lc in go.GetComponentsInChildren<LoadingCurtain>(true)) if (lc.canvas != null) lc.canvas.enabled = false;
                FontProvider.ApplyAll(go); UIFont.RelocalizeAll(go);
                Canvas.ForceUpdateCanvases();
                setup(go);
                FontProvider.ApplyAll(go);
                UIClock.Advance(go, 1.5f);
                foreach (var t in go.GetComponentsInChildren<Text>(true)) t.SetAllDirty();
                Canvas.ForceUpdateCanvases();
                UIPreview.RenderCam(s_Cam, rt);
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var outTex = new Texture2D(w, h, TextureFormat.RGB24, false);
                outTex.ReadPixels(new Rect(0, 0, w, h), 0, 0); outTex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), outTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(outTex);
                s_Cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
                Debug.Log("[UIUX] preview shot " + name);
            }
            catch (Exception e) { Debug.LogError("[UIUX] preview shot " + name + " failed: " + e); }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
