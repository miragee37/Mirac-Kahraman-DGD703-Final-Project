// Arayüz için ek prosedürel sprite'lar (Assets/Art/UI/Gen): kâğıt/karton/telgraf şeridi, bant, raptiye, ataş, mürekkep çizgileri,
// pirinç cetvel + kol, alet yuvası, ikonlar, damga çerçevesi, mantar pano, mühür mumu... + gerçek modellerden render edilmiş ikonlar.
// Batch: -executeMethod Fener.EditorTools.UIBuild.UIGen.BuildBatch  (ikonlar için -Graphics gerekir)
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Fener.EditorTools.UIBuild.UIRaster;
using RCanvas = Fener.EditorTools.UIBuild.UIRaster.Canvas;
using Mask = Fener.EditorTools.UIBuild.UIRaster.Mask;

namespace Fener.EditorTools.UIBuild
{
    public static partial class UIGen
    {
        public const string Folder = "Assets/Art/UI/Gen";
        public const string ArtFolder = "Assets/Art/UI";
        const string VisualPrefabs = "Assets/Prefabs/Environment/Visual/";
        const string PropPrefabs = "Assets/Prefabs/Environment/Props/";

        static readonly Color Paper = Hex(0xE9DFC7), Ink = Hex(0x2A2620), Brass = Hex(0xB88A3E), BrassDark = Hex(0x6E5022), BrassLight = Hex(0xEBC97F);
        static readonly Color White = Color.white;

        [MenuItem("Fener/UI/Generate UI Textures")]
        public static void BuildMenu() { BuildAll(true); }

        public static void BuildBatch()
        {
            int code = 0;
            try { BuildAll(true); } catch (Exception e) { Debug.LogError("[FENER] UIGen failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        public static void BuildAll(bool icons)
        {
            PaperSheets(); Kraft(); Telegram(); Shadow(); Tape(); Pin(); Clip();
            InkMarks(); Ruler(); Slots(); Rings(); Icons(); StampBox(); Vignette(); Cork(); WaxSeal();
            Ruled(); Crease(); PhotoFrame(); Swatch(); Tab(); Mouse(); Coin(); Bell(); Battery(); KitIcons();
            if (icons)
            {
                try { RenderModelIcons(); }
                catch (Exception e) { Debug.LogWarning("[FENER] UIGen model icons failed (needs -Graphics?): " + e.Message); }
            }
            Debug.Log("[FENER] UIGen done: " + Saved.Count + " sprites");
        }

        static Sprite Emit(Texture2D t, string name, Vector4 border, Vector2? pivot = null, bool repeat = false) => Save(t, Folder, name, border, pivot, repeat);

        // ================================================================== kâğıtlar
        static void PaperSheets()
        {
            PaperSheet("UI_Panel_PaperSheet", 512, 64, false, 1);
            PaperSheet("UI_Panel_PaperTorn", 384, 56, true, 2);
        }

        static void PaperSheet(string name, int S, int border, bool torn, int seed)
        {
            var c = new RCanvas(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    float tear;
                    if (torn) tear = 3f + Fbm(x * 0.07f, y * 0.07f, seed) * 9f + (Hash(x, y, seed) - 0.5f) * 2.2f;
                    else
                    {
                        // düz kesik kenar, köşeler hafif yıpranmış/yuvarlanmış
                        float cx = Mathf.Min(x, S - 1 - x), cy = Mathf.Min(y, S - 1 - y);
                        float corner = (cx < 14 && cy < 14) ? (14f - Mathf.Sqrt((14 - cx) * (14 - cx) + (14 - cy) * (14 - cy)) < 0 ? 99f : 0f) : 0f;
                        tear = 2.2f + Fbm(x * 0.05f, y * 0.05f, seed) * 2.2f + (Hash(x, y, seed) < 0.02f ? 1.5f : 0f) + corner;
                    }
                    float alpha = Mathf.Clamp01(edge - tear + 1f);
                    if (alpha <= 0f) continue;
                    float n = Fbm(x * 0.011f, y * 0.011f, seed + 3, 4);
                    float fine = Fbm(x * 0.12f, y * 0.12f, seed + 9, 3);
                    float fiber = Mathf.PerlinNoise(x * 0.75f + seed, y * 0.06f) * 0.035f + Mathf.PerlinNoise(x * 0.05f, y * 0.8f + seed) * 0.02f;
                    Color col = Paper * (0.935f + n * 0.09f + (fine - 0.5f) * 0.035f - fiber);
                    col.a = 1f;
                    float inner = edge - tear;
                    float burn = 1f - Mathf.Clamp01(inner / (torn ? 26f : 34f));
                    col = Color.Lerp(col, Hex(0xA9875A), burn * burn * (torn ? 0.6f : 0.42f));
                    if (inner < 2.5f) col = Color.Lerp(col, Hex(0x7E6342), (1f - inner / 2.5f) * 0.45f);
                    // seyrek lekeler (merkezde az)
                    float stain = Fbm(x * 0.02f + 40f, y * 0.02f, seed + 5, 4);
                    float centerFade = Mathf.Clamp01(1f - inner / (S * 0.32f));
                    if (stain > 0.6f) col = Color.Lerp(col, Hex(0xBFA273), Mathf.Clamp01((stain - 0.6f) * 5f) * 0.28f * (0.4f + centerFade));
                    // küçük benekler
                    float h = Hash(x, y, seed + 77);
                    if (h < 0.0016f) col *= 0.82f;
                    else if (h > 0.9992f) col = Color.Lerp(col, Hex(0x6B5A44), 0.5f);
                    col.a = alpha;
                    c.Px[y * S + x] = col;
                }
            Emit(c.ToTex(), name, new Vector4(border, border, border, border));
        }

        static void Kraft()
        {
            int S = 512;
            var c = new RCanvas(S, S);
            Color k = Hex(0xB18E5E);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    float cut = 1.5f + Fbm(x * 0.08f, y * 0.08f, 21) * 1.6f;
                    float a = Mathf.Clamp01(edge - cut + 1f);
                    if (a <= 0) continue;
                    float n = Fbm(x * 0.014f, y * 0.014f, 22, 4);
                    float fib = Mathf.PerlinNoise(x * 0.5f, y * 0.04f + 9f) * 0.06f + Mathf.PerlinNoise(x * 0.03f + 3f, y * 0.6f) * 0.04f;
                    Color col = k * (0.9f + n * 0.14f - fib);
                    float hh = Hash(x, y, 23);
                    if (hh < 0.012f) col *= 0.78f; else if (hh > 0.993f) col = Color.Lerp(col, Hex(0xD9C29A), 0.6f);
                    float inner = edge - cut;
                    if (inner < 10f) col *= Mathf.Lerp(0.72f, 1f, inner / 10f);
                    col.a = a;
                    c.Px[y * S + x] = col;
                }
            Emit(c.ToTex(), "UI_Panel_Kraft", new Vector4(40, 40, 40, 40));
        }

        static void Telegram()
        {
            int W = 512, H = 80;
            var c = new RCanvas(W, H);
            Color t = Hex(0xEADDB0);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float ex = Mathf.Min(x, W - 1 - x);
                    float tearX = 4f + Fbm(y * 0.22f, x * 0.01f, 31) * 12f + (Hash(x, y, 3) - 0.5f) * 3f;
                    float ey = Mathf.Min(y, H - 1 - y);
                    float cutY = 1.2f + Mathf.PerlinNoise(x * 0.05f, y * 0.1f) * 1.2f;
                    float a = Mathf.Clamp01(Mathf.Min(ex - tearX, ey - cutY) + 1f);
                    if (a <= 0) continue;
                    float n = Fbm(x * 0.02f, y * 0.05f, 32, 4);
                    Color col = t * (0.93f + n * 0.1f - Mathf.PerlinNoise(x * 0.9f, y * 0.1f) * 0.03f);
                    float inX = ex - tearX;
                    if (inX < 14f) col = Color.Lerp(col, Hex(0xB89E6A), (1f - inX / 14f) * 0.35f);
                    // yapıştırma izi (zamk) hafif koyu bant
                    if (ey - cutY < 3f) col *= 0.93f;
                    col.a = a;
                    c.Px[y * W + x] = col;
                }
            Emit(c.ToTex(), "UI_Panel_Telegram", new Vector4(48, 6, 48, 6));
        }

        static void Shadow()
        {
            int S = 160;
            var m = new Mask(S, S);
            m.RoundRect(34, 34, S - 34, S - 34, 8);
            m.Blur(9); m.Blur(9);
            var t = m.ToTex(new Color(0.05f, 0.06f, 0.1f, 0.85f));
            Emit(t, "UI_Effect_Shadow", new Vector4(64, 64, 64, 64));
        }

        static void Tape()
        {
            int W = 192, H = 60;
            var c = new RCanvas(W, H);
            Color tc = Hex(0xDCCDA2);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float zig = 5f + Mathf.Abs(((y * 0.31f) % 2f) - 1f) * 6f + Hash(0, y, 41) * 3f;
                    float ex = Mathf.Min(x - zig, W - 1 - x - (5f + Mathf.Abs((((y + 3) * 0.37f) % 2f) - 1f) * 6f));
                    float ey = Mathf.Min(y - 6f, H - 7f - y);
                    float a = Mathf.Clamp01(Mathf.Min(ex, ey) + 1f);
                    if (a <= 0) continue;
                    float n = Fbm(x * 0.05f, y * 0.05f, 42, 3);
                    float wrinkle = Mathf.PerlinNoise(x * 0.03f, y * 0.4f + 2f);
                    Color col = tc * (0.92f + n * 0.12f + (wrinkle - 0.5f) * 0.08f);
                    col.a = a * (0.62f + n * 0.12f);
                    c.Px[y * W + x] = col;
                }
            Emit(c.ToTex(), "UI_Decor_Tape", Vector4.zero);
        }

        static void Pin()
        {
            int S = 64;
            var c = new RCanvas(S, S);
            var sh = new Mask(S, S); sh.Circle(35, 27, 16); sh.Blur(3);
            c.Composite(sh, new Color(0, 0, 0, 0.45f));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - 30, dy = y + 0.5f - 33;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 16.5f) continue;
                    float l = Mathf.Clamp01(0.55f + (-dx + dy) / 40f);
                    Color col = Color.Lerp(BrassDark, BrassLight, l);
                    if (d > 13.5f) col *= 0.72f;
                    float hl = Mathf.Clamp01(1f - ((dx + 6) * (dx + 6) + (dy - 6) * (dy - 6)) / 30f);
                    col = Color.Lerp(col, new Color(1f, 0.96f, 0.85f), hl * 0.7f);
                    col.a = Mathf.Clamp01(16.5f - d);
                    c.Blend(x, y, col, 1f);
                }
            Emit(c.ToTex(), "UI_Decor_Pin", Vector4.zero);
        }

        static List<Vector2> Arc(float cx, float cy, float r, float a0, float a1, int n = 10)
        {
            var l = new List<Vector2>();
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad; l.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r)); }
            return l;
        }

        static void Clip()
        {
            int W = 56, H = 150;
            var c = new RCanvas(W, H);
            var path = new List<Vector2>();
            path.Add(new Vector2(17, 46)); path.Add(new Vector2(17, 112));
            path.AddRange(Arc(28, 112, 11, 180, 0));
            path.Add(new Vector2(39, 112)); path.Add(new Vector2(39, 30));
            path.AddRange(Arc(26, 30, 13, 0, -180));
            path.Add(new Vector2(13, 30)); path.Add(new Vector2(13, 124));
            path.AddRange(Arc(28, 124, 15, 180, 0));
            path.Add(new Vector2(43, 124)); path.Add(new Vector2(43, 60));
            var sh = new Mask(W, H);
            var shp = new List<Vector2>(); foreach (var p in path) shp.Add(p + new Vector2(2.5f, -3f));
            DrawPolyline(sh, shp, 4.2f); sh.Blur(2);
            c.Composite(sh, new Color(0, 0, 0, 0.45f));
            var m = new Mask(W, H); DrawPolyline(m, path, 4.2f);
            var hl = new Mask(W, H); var hp = new List<Vector2>(); foreach (var p in path) hp.Add(p + new Vector2(-0.8f, 0.8f)); DrawPolyline(hl, hp, 1.3f);
            c.Composite(m, Hex(0x8C9198));
            c.Composite(hl, new Color(0.95f, 0.96f, 1f, 0.8f));
            Emit(c.ToTex(), "UI_Decor_PaperClip", Vector4.zero);
        }

        static void DrawPolyline(Mask m, List<Vector2> pts, float w) { for (int i = 0; i < pts.Count - 1; i++) m.Line(pts[i], pts[i + 1], w); }

        // ================================================================== mürekkep işaretleri (beyaz, renklendirilir)
        static void InkMarks()
        {
            { var m = new Mask(512, 40); Stroke(m, P(6, 18, 140, 21, 300, 19, 505, 23), 13f, 8f, 5, 0.9f, 0.22f, 0.06f); m.InkTexture(5, 0.5f); Emit(m.ToTex(White), "UI_Decor_Underline", Vector4.zero, new Vector2(0f, 0.5f)); }
            {
                var m = new Mask(320, 128); var pts = new List<Vector2>();
                for (int i = 0; i <= 26; i++) { float a = (205f + i * 15.5f) * Mathf.Deg2Rad; float r = 1f + Mathf.Sin(i * 1.3f) * 0.03f; pts.Add(new Vector2(160 + Mathf.Cos(a) * 146 * r, 64 + Mathf.Sin(a) * 50 * r + i * 0.25f)); }
                Stroke(m, pts, 6f, 3.5f, 9, 0.8f, 0.3f, 0.08f); m.InkTexture(9, 0.45f); Emit(m.ToTex(White), "UI_Decor_InkCircle", Vector4.zero);
            }
            {
                var m = new Mask(128, 128); var pts = new List<Vector2>();
                for (int i = 0; i <= 26; i++) { float a = (100f + i * 15f) * Mathf.Deg2Rad; float r = 52f + Mathf.Sin(i * 0.9f) * 2.5f - i * 0.15f; pts.Add(new Vector2(64 + Mathf.Cos(a) * r, 64 + Mathf.Sin(a) * r)); }
                Stroke(m, pts, 5f, 3f, 13, 0.7f, 0.3f, 0.06f); m.InkTexture(13, 0.4f); Emit(m.ToTex(White), "UI_Decor_InkRing", Vector4.zero);
            }
            { var m = new Mask(96, 96); Stroke(m, P(18, 79, 47, 49, 81, 14), 12f, 7f, 3, 0.8f); Stroke(m, P(21, 17, 52, 47, 79, 81), 11f, 8f, 4, 0.8f); m.InkTexture(3, 0.45f); Emit(m.ToTex(White), "UI_Icon_InkCross", Vector4.zero); }
            { var m = new Mask(96, 96); Stroke(m, P(12, 50, 26, 36, 37, 20, 58, 52, 86, 84), 11f, 6f, 6, 0.6f, 0.25f, 0.12f); m.InkTexture(6, 0.4f); Emit(m.ToTex(White), "UI_Icon_InkTick", Vector4.zero); }
            {
                var m = new Mask(64, 64);
                Stroke(m, P(7, 9, 57, 7), 4.2f, 3.4f, 21, 0.5f); Stroke(m, P(55, 4, 57, 58), 3.8f, 3.4f, 22, 0.5f);
                Stroke(m, P(60, 56, 8, 57), 4f, 3.6f, 23, 0.5f); Stroke(m, P(9, 60, 7, 6), 3.8f, 3f, 24, 0.5f);
                Emit(m.ToTex(White), "UI_Frame_InkCheckbox", Vector4.zero);
            }
            {
                var m = new Mask(64, 64);
                Stroke(m, P(8, 31, 30, 33, 52, 32), 5.5f, 4.5f, 31, 0.5f, 0.2f, 0.1f);
                Stroke(m, P(35, 47, 46, 39, 54, 32), 5f, 4f, 32, 0.4f); Stroke(m, P(54, 32, 45, 23, 36, 16), 4.5f, 4f, 33, 0.4f);
                var t = m.ToTex(White); Emit(t, "UI_Icon_ArrowRight", Vector4.zero);
                var m2 = new Mask(64, 64); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) m2.A[y * 64 + x] = m.A[y * 64 + (63 - x)];
                Emit(m2.ToTex(White), "UI_Icon_ArrowLeft", Vector4.zero);
            }
            { var m = new Mask(16, 512); var pts = new List<Vector2>(); for (int i = 0; i <= 8; i++) pts.Add(new Vector2(8 + Mathf.Sin(i * 1.7f) * 1.2f, 4 + i * 63f)); Stroke(m, pts, 2.6f, 2.2f, 41, 0.3f, 0.15f, 0.01f); Emit(m.ToTex(White), "UI_Decor_InkLineVertical", Vector4.zero); }
            { var m = new Mask(512, 24); var pts = new List<Vector2>(); for (int i = 0; i <= 16; i++) pts.Add(new Vector2(6 + i * 31.2f, 12 + Mathf.Sin(i * 1.1f) * 2.2f)); Stroke(m, pts, 3.2f, 2.4f, 51, 0.4f, 0.25f, 0.04f); Emit(m.ToTex(White), "UI_Decor_Divider", new Vector4(24, 0, 24, 0)); }
            {
                var m = new Mask(256, 16); m.RoundRect(3, 4, 253, 12, 4f); m.InkTexture(61, 0.3f);
                Emit(m.ToTex(White), "UI_Bar_Fill", new Vector4(8, 0, 8, 0));
            }
            { var m = new Mask(64, 12); m.RoundRect(1, 1, 63, 11, 5f); Emit(m.ToTex(White), "UI_Bar_Groove", new Vector4(6, 0, 6, 0)); }
            { var m = new Mask(8, 8); for (int i = 0; i < 64; i++) m.A[i] = 1f; Emit(m.ToTex(White), "UI_Shape_White", new Vector4(2, 2, 2, 2)); }
        }

        // ================================================================== pirinç cetvel ve kol
        static void Ruler()
        {
            int W = 448, H = 40;
            var c = new RCanvas(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = RoundRectDist(x + 0.5f, y + 0.5f, 2, 3, W - 2, H - 3, 7f);
                    if (d > 0.5f) continue;
                    float v = y / (float)(H - 1);
                    Color col = Color.Lerp(BrassDark, BrassLight, Mathf.SmoothStep(0f, 1f, 0.25f + v * 0.7f));
                    col = Color.Lerp(col, Brass, 0.4f);
                    col *= 0.93f + Mathf.PerlinNoise(x * 0.015f, y * 1.4f) * 0.12f;
                    float pat = Fbm(x * 0.03f, y * 0.06f, 71, 3);
                    if (pat > 0.68f) col = Color.Lerp(col, Hex(0x5E6E52), (pat - 0.68f) * 1.3f);
                    if (-d < 2f) col *= 0.62f;
                    else if (-d < 4f && y > H / 2) col *= 1.12f;
                    col.a = Mathf.Clamp01(0.5f - d);
                    c.Px[y * W + x] = col;
                }
            // oyuk kanal
            var groove = new Mask(W, H); groove.RoundRect(16, 16, W - 16, 24, 4f);
            c.Composite(groove, new Color(0.13f, 0.09f, 0.05f, 0.9f));
            var gl = new Mask(W, H); gl.Line(new Vector2(18, 15.2f), new Vector2(W - 18, 15.2f), 1.1f);
            c.Composite(gl, new Color(1f, 0.92f, 0.7f, 0.5f));
            // kazınmış çentikler
            var ticks = new Mask(W, H);
            for (int i = 0; i <= 20; i++)
            {
                float x = 20 + i * (W - 40) / 20f;
                float len = i % 10 == 0 ? 9f : (i % 5 == 0 ? 7f : 4f);
                ticks.Line(new Vector2(x, H - 6), new Vector2(x, H - 6 - len), i % 5 == 0 ? 1.8f : 1.2f);
                ticks.Line(new Vector2(x, 6), new Vector2(x, 6 + len * 0.6f), 1.2f);
            }
            c.Composite(ticks, new Color(0.18f, 0.12f, 0.06f, 0.85f));
            Emit(c.ToTex(), "UI_Slider_RulerTrack", new Vector4(20, 0, 20, 0));

            int LW = 40, LH = 64;
            var k = new RCanvas(LW, LH);
            var sh = new Mask(LW, LH); sh.RoundRect(7, 2, 37, 56, 7); sh.Blur(2);
            k.Composite(sh, new Color(0, 0, 0, 0.5f));
            for (int y = 0; y < LH; y++)
                for (int x = 0; x < LW; x++)
                {
                    float d = RoundRectDist(x + 0.5f, y + 0.5f, 5, 6, 35, 60, 7f);
                    if (d > 0.5f) continue;
                    float u = (x - 5) / 30f;
                    float cyl = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
                    Color col = Color.Lerp(BrassDark, BrassLight, 0.15f + cyl * 0.85f - Mathf.Clamp01(u - 0.7f) * 0.5f);
                    if (y > 22 && y < 44 && ((y - 22) % 5) < 2) col *= 0.68f;
                    if (-d < 1.6f) col *= 0.6f;
                    col.a = Mathf.Clamp01(0.5f - d);
                    k.Blend(x, y, col, 1f);
                }
            Emit(k.ToTex(), "UI_Slider_LeverHandle", Vector4.zero);
        }

        // ================================================================== alet yuvası
        static void Slots()
        {
            SlotSprite("UI_Frame_Slot", 1f, false);
            SlotSprite("UI_Frame_SlotSelected", 1.18f, true);
        }

        static void SlotSprite(string name, float bright, bool sel)
        {
            int S = 128;
            var c = new RCanvas(S, S);
            var sh = new Mask(S, S); sh.RoundRect(10, 4, S - 4, S - 10, 14); sh.Blur(4);
            c.Composite(sh, new Color(0, 0, 0, 0.55f));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = RoundRectDist(x + 0.5f, y + 0.5f, 6, 8, S - 7, S - 6, 14f);
                    if (d > 0.5f) continue;
                    Color col;
                    float a = Mathf.Clamp01(0.5f - d);
                    if (-d < 11f)
                    {
                        float v = (x + y) / (2f * S);
                        col = Color.Lerp(BrassDark, BrassLight, Mathf.SmoothStep(0f, 1f, 0.2f + v * 0.7f));
                        col = Color.Lerp(col, Brass, 0.3f) * (0.93f + Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.12f);
                        if (-d < 2f) col *= 0.6f;
                        if (-d > 9f) col *= 0.7f;
                        col *= bright;
                        if (sel) col = Color.Lerp(col, Hex(0xFFD98A), 0.25f);
                    }
                    else
                    {
                        float inner = -d - 11f;
                        col = Hex(0x171C2C) * (0.9f + Fbm(x * 0.05f, y * 0.05f, 81, 3) * 0.2f);
                        col = Color.Lerp(col * 0.55f, col, Mathf.Clamp01(inner / 10f));
                        col.a = sel ? 0.86f : 0.74f;
                        a *= col.a;
                    }
                    col.a = a;
                    c.Blend(x, y, col, 1f);
                }
            Emit(c.ToTex(), name, new Vector4(24, 24, 24, 24));
        }

        // ================================================================== halkalar / göstergeler
        static void Rings()
        {
            { var m = new Mask(128, 128); m.Ring(64, 64, 47, 58); m.InkTexture(91, 0.35f); Emit(m.ToTex(White), "UI_Shape_Ring", Vector4.zero); }
            { var m = new Mask(256, 256); m.Ring(128, 128, 107, 118); Emit(m.ToTex(White), "UI_Shape_Arc", Vector4.zero); }
            {
                var c = new RCanvas(32, 32);
                var o = new Mask(32, 32); o.Circle(16, 16, 7f); o.Blur(1);
                c.Composite(o, new Color(0.08f, 0.07f, 0.06f, 0.6f));
                var i = new Mask(32, 32); i.Circle(16, 16, 3.6f);
                c.Composite(i, Hex(0xF5ECD6));
                Emit(c.ToTex(), "UI_Shape_Dot", Vector4.zero);
            }
        }

        // ================================================================== ikonlar (beyaz)
        static void Icons()
        {
            {
                var m = new Mask(64, 64);
                m.Poly(P(8, 24, 18, 24, 32, 12, 32, 52, 18, 40, 8, 40));
                foreach (var r in new[] { 12f, 21f }) { var a = Arc(32, 32, r, -42, 42, 12); for (int i = 0; i < a.Count - 1; i++) m.Line(a[i], a[i + 1], 4.2f); }
                Emit(m.ToTex(White), "UI_Icon_Speaker", Vector4.zero);
            }
            {
                var m = new Mask(64, 64);
                m.RoundRect(23, 26, 41, 56, 9f);
                var a = Arc(32, 32, 15, 180, 360, 16); for (int i = 0; i < a.Count - 1; i++) m.Line(a[i], a[i + 1], 3.6f);
                m.Line(new Vector2(32, 17), new Vector2(32, 9), 3.6f); m.Line(new Vector2(22, 8), new Vector2(42, 8), 3.6f);
                Emit(m.ToTex(White), "UI_Icon_Mic", Vector4.zero);
            }
            {
                // ruh: yuvarlak kafa + kıvrılan, incelen kuyruk (oyundaki hayalet modeli gibi)
                var m = new Mask(64, 64);
                m.Circle(36, 40, 17f);
                Stroke(m, P(38, 30, 34, 20, 26, 13, 15, 12, 8, 17), 26f, 3f, 171, 0.2f, 0.05f, 0.02f);
                m.Circle(30, 42, 3.6f, 1f, true); m.Circle(42, 42, 3.6f, 1f, true);
                Emit(m.ToTex(White), "UI_Icon_Ghost", Vector4.zero);
            }
            {
                var m = new Mask(64, 64);
                m.Poly(P(14, 8, 50, 8, 46, 14, 18, 14));         // taban
                m.RoundRect(21, 15, 43, 40, 3f);                   // cam
                m.RoundRect(25, 19, 39, 36, 2f, 1f, true);
                m.Circle(32, 27, 4.5f);                            // alev
                m.Poly(P(17, 41, 47, 41, 32, 56));                 // kubbe
                m.Line(new Vector2(32, 55), new Vector2(32, 61), 3f);
                Emit(m.ToTex(White), "UI_Icon_Lamp", Vector4.zero);
            }
            {
                // harita iğnesi (damla)
                var fill = new Mask(64, 88); var drop = new List<Vector2>();
                drop.AddRange(Arc(32, 56, 24, -30, 210, 28)); drop.Add(new Vector2(32, 6));
                fill.Poly(drop); fill.Circle(32, 57, 9f, 1f, true);
                Emit(fill.ToTex(White), "UI_Icon_PingFill", Vector4.zero, new Vector2(0.5f, 6f / 88f));
                var line = new Mask(64, 88); var dl = new List<Vector2>(drop); dl.Add(drop[0]);
                Stroke(line, dl, 4.5f, 4f, 101, 0.5f, 0.2f, 0.01f);
                line.Ring(32, 57, 8f, 12f);
                Emit(line.ToTex(White), "UI_Icon_PingOutline", Vector4.zero, new Vector2(0.5f, 6f / 88f));
            }
            {
                var m = new Mask(48, 48);
                m.Circle(24, 32, 9f);
                var sh = new List<Vector2>(); sh.AddRange(Arc(24, 8, 17, 0, 180, 16)); m.Poly(sh);
                Emit(m.ToTex(White), "UI_Icon_Person", Vector4.zero);
            }
            {
                // [v0.10.1] posta gemisi silueti (mürekkep): gövde, iki direk, yelkenler, flama + altında el çizimi dalga
                var m = new Mask(96, 80);
                m.Poly(P(8, 24, 88, 26, 76, 12, 20, 11));                 // gövde (pruva sağda hafif kalkık)
                m.Line(new Vector2(40, 25), new Vector2(41, 70), 3f);       // ana direk
                m.Line(new Vector2(64, 26), new Vector2(64, 60), 2.6f);     // ön direk
                m.Poly(P(43, 66, 60, 64, 58, 46, 43, 31));                  // ana yelken
                m.Poly(P(38, 64, 38, 31, 18, 31));                          // arka yelken
                m.Poly(P(66, 57, 66, 30, 84, 30));                          // flok
                m.Poly(P(41, 70, 52, 73, 41, 76));                          // flama
                Stroke(m, P(4, 6, 16, 9, 28, 5, 40, 8, 52, 5, 64, 8, 76, 5, 90, 8), 3.4f, 2.6f, 191, 0.5f, 0.2f, 0.05f);
                m.InkTexture(191, 0.35f);
                Emit(m.ToTex(White), "UI_Icon_Ship", Vector4.zero);
            }
        }

        static void StampBox()
        {
            int W = 512, H = 176;
            var m = new Mask(W, H);
            m.RoundRect(8, 8, W - 8, H - 8, 10f);
            m.RoundRect(18, 18, W - 18, H - 18, 5f, 1f, true);
            m.RoundRect(26, 26, W - 26, H - 26, 4f);
            m.RoundRect(31, 31, W - 31, H - 31, 3f, 1f, true);
            m.Grunge(111, 0.7f, 0.03f);
            Emit(m.ToTex(White), "UI_Stamp_Box", new Vector4(48, 48, 48, 48));
        }

        static void Glow()
        {
            int S = 128;
            var m = new Mask(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    m.A[y * S + x] = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                }
            Emit(m.ToTex(White), "UI_Effect_Glow", Vector4.zero);
            var disc = new Mask(S, S); disc.Circle(64, 64, 60f);
            Emit(disc.ToTex(White), "UI_Shape_Disc", Vector4.zero);
        }

        static void Vignette()
        {
            Glow();
            int S = 256;
            var m = new Mask(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.9f + dy * dy * 1.1f);
                    float n = Fbm(x * 0.03f, y * 0.03f, 121, 3);
                    m.A[y * S + x] = Mathf.Pow(Mathf.Clamp01(Mathf.InverseLerp(0.45f, 1.25f, d + (n - 0.5f) * 0.18f)), 1.6f);
                }
            Emit(m.ToTex(White), "UI_Effect_Vignette", Vector4.zero);
        }

        static void Cork()
        {
            int S = 512, B = 34;
            var c = new RCanvas(S, S);
            Color wood = Hex(0x6E4A2C);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    Color col;
                    if (edge < B)
                    {
                        bool vertical = Mathf.Min(x, S - 1 - x) < Mathf.Min(y, S - 1 - y);
                        float g = vertical ? Mathf.PerlinNoise(x * 0.5f, y * 0.02f) : Mathf.PerlinNoise(x * 0.02f, y * 0.5f);
                        col = wood * (0.82f + g * 0.3f);
                        if (edge < 3f || edge > B - 4f) col *= 0.7f;
                        else if (edge < 8f) col *= 1.12f;
                    }
                    else
                    {
                        float n = Fbm(x * 0.05f, y * 0.05f, 131, 3);
                        float h = Hash(x, y, 132);
                        col = Hex(0xA87A4C) * (0.82f + n * 0.3f);
                        if (h < 0.18f) col *= 0.82f; else if (h > 0.9f) col = Color.Lerp(col, Hex(0xD3A874), 0.45f);
                        float inner = edge - B;
                        if (inner < 10f) col *= Mathf.Lerp(0.6f, 1f, inner / 10f);
                    }
                    col.a = Mathf.Clamp01(edge + 0.5f);
                    c.Px[y * S + x] = col;
                }
            Emit(c.ToTex(), "UI_Background_Cork", new Vector4(48, 48, 48, 48));
        }

        static void WaxSeal()
        {
            int S = 160; float cx = 80, cy = 80;
            var c = new RCanvas(S, S);
            var sh = new Mask(S, S); sh.Circle(cx + 4, cy - 5, 64); sh.Blur(5);
            c.Composite(sh, new Color(0, 0, 0, 0.45f));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float ang = Mathf.Atan2(dy, dx);
                    float r = 62f + Mathf.Sin(ang * 7f) * 2.5f + (Mathf.PerlinNoise(ang * 2f + 5f, 1f) - 0.5f) * 9f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r + 0.5f) continue;
                    float l = Mathf.Clamp01(0.5f + (-dx + dy) / 140f);
                    Color col = Color.Lerp(Hex(0x5C1512), Hex(0xB8352C), l);
                    float rim = Mathf.Clamp01((d - 44f) / 6f) * Mathf.Clamp01((r - d) / 6f);
                    col *= 1f + rim * 0.18f;
                    if (Mathf.Abs(d - 46f) < 2f) col *= 0.7f;
                    col.a = Mathf.Clamp01(r + 0.5f - d);
                    c.Blend(x, y, col, 1f);
                }
            var emb = new Mask(S, S);
            emb.Poly(P(cx - 11, cy - 26, cx + 11, cy - 26, cx + 7, cy + 12, cx - 7, cy + 12));
            emb.RoundRect(cx - 8, cy + 12, cx + 8, cy + 22, 2);
            emb.Poly(P(cx - 10, cy + 22, cx + 10, cy + 22, cx, cy + 31));
            for (int i = 0; i < 2; i++) emb.RoundRect(cx - 12, cy - 15 + i * 13, cx + 12, cy - 11 + i * 13, 1f, 1f, true);
            c.Composite(emb, new Color(0.25f, 0.04f, 0.03f, 0.75f));
            Emit(c.ToTex(), "UI_Stamp_WaxSeal", Vector4.zero);
        }

        static void Ruled()
        {
            var c = new RCanvas(64, 44);
            for (int x = 0; x < 64; x++) { c.Blend(x, 1, Hex(0x6F86A8), 0.36f); c.Blend(x, 2, Hex(0x6F86A8), 0.14f); }
            Emit(c.ToTex(), "UI_Background_Ruled", Vector4.zero, null, true);
        }

        static void Crease()
        {
            int S = 512;
            var c = new RCanvas(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float w = Mathf.PerlinNoise(x * 0.02f, 3f) * 3f;
                    float d = y - (S * 0.5f + w);
                    if (Mathf.Abs(d) < 5f)
                    {
                        if (d < 0 && d > -1.5f) c.Blend(x, y, new Color(0.25f, 0.18f, 0.1f), 0.16f);
                        else if (d >= 0) c.Blend(x, y, Color.white, 0.15f * (1f - d / 5f));
                    }
                    float d2 = x - (S * 0.34f + Mathf.PerlinNoise(y * 0.02f, 9f) * 3f);
                    if (Mathf.Abs(d2) < 4f)
                    {
                        if (d2 < 0 && d2 > -1.2f) c.Blend(x, y, new Color(0.25f, 0.18f, 0.1f), 0.1f);
                        else if (d2 >= 0) c.Blend(x, y, Color.white, 0.1f * (1f - d2 / 4f));
                    }
                }
            Emit(c.ToTex(), "UI_Overlay_Crease", Vector4.zero);
        }

        static void PhotoFrame()
        {
            int S = 256, B = 22;
            var c = new RCanvas(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    float inner = edge - B;
                    if (inner >= 0) { if (inner < 4f) c.Px[y * S + x] = new Color(0.1f, 0.08f, 0.06f, 0.35f * (1f - inner / 4f)); continue; }
                    Color col = Hex(0xF3EEE2) * (0.95f + Fbm(x * 0.05f, y * 0.05f, 141, 3) * 0.07f);
                    if (edge < 2f) col *= 0.85f;
                    col.a = Mathf.Clamp01(edge + 0.5f);
                    c.Px[y * S + x] = col;
                }
            Emit(c.ToTex(), "UI_Frame_Photo", new Vector4(28, 28, 28, 28));
        }

        static void Swatch()
        {
            int S = 96;
            var m = new Mask(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - 48, dy = y + 0.5f - 48;
                    float ang = Mathf.Atan2(dy, dx);
                    float r = 36f + Mathf.Sin(ang * 3f + 1f) * 3f + (Mathf.PerlinNoise(ang * 1.7f + 3f, 2f) - 0.5f) * 10f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    float brush = Mathf.PerlinNoise(x * 0.6f, y * 0.08f);
                    m.A[y * S + x] = a * (0.86f + brush * 0.14f);
                }
            Emit(m.ToTex(White), "UI_Shape_Swatch", Vector4.zero);
        }

        static void Tab()
        {
            int W = 240, H = 64;
            var c = new RCanvas(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float slant = 18f * (y / (float)H);
                    float ex = Mathf.Min(x - slant, W - 1 - x - slant);
                    float top = H - 1 - y;
                    float a = Mathf.Clamp01(Mathf.Min(ex, top) + 0.5f);
                    if (a <= 0) continue;
                    Color col = Paper * (0.92f + Fbm(x * 0.03f, y * 0.03f, 151, 3) * 0.1f);
                    if (Mathf.Min(ex, top) < 2f) col *= 0.82f;
                    col.a = a;
                    c.Px[y * W + x] = col;
                }
            Emit(c.ToTex(), "UI_Button_Tab", new Vector4(30, 0, 30, 8));
        }

        static void Mouse()
        {
            foreach (var right in new[] { false, true })
            {
                int W = 56, H = 72;
                var c = new RCanvas(W, H);
                var body = new Mask(W, H); body.RoundRect(6, 4, 50, 68, 20f);
                c.Composite(body, Hex(0xEFE6D2));
                var btn = new Mask(W, H);
                if (!right) btn.Poly(P(8, 44, 27, 44, 27, 66, 12, 62, 8, 54)); else btn.Poly(P(29, 44, 48, 44, 48, 54, 44, 62, 29, 66));
                var clip = new Mask(W, H); clip.RoundRect(9, 7, 47, 65, 17f);
                for (int i = 0; i < btn.A.Length; i++) btn.A[i] = Mathf.Min(btn.A[i], clip.A[i]);
                c.Composite(btn, Hex(0xB3362C));
                var outl = new Mask(W, H); outl.RoundRect(6, 4, 50, 68, 20f); outl.RoundRect(9, 7, 47, 65, 17f, 1f, true);
                outl.Line(new Vector2(28, 44), new Vector2(28, 67), 2.4f); outl.Line(new Vector2(7, 44), new Vector2(49, 44), 2.4f);
                c.Composite(outl, Ink);
                Emit(c.ToTex(), right ? "UI_Icon_MouseRight" : "UI_Icon_MouseLeft", Vector4.zero);
            }
        }

        static void Coin()
        {
            int S = 64;
            var c = new RCanvas(S, S);
            var sh = new Mask(S, S); sh.Circle(34, 30, 25); sh.Blur(2);
            c.Composite(sh, new Color(0, 0, 0, 0.35f));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - 31, dy = y + 0.5f - 33;
                    float ang = Mathf.Atan2(dy, dx);
                    float r = 25f + (Mathf.PerlinNoise(ang * 2f, 4f) - 0.5f) * 3f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r + 0.5f) continue;
                    float l = Mathf.Clamp01(0.5f + (-dx + dy) / 60f);
                    Color col = Color.Lerp(Hex(0x7E7A72), Hex(0xE6E1D6), l);
                    if (Mathf.Abs(d - (r - 4f)) < 1.2f) col *= 0.7f;
                    col.a = Mathf.Clamp01(r + 0.5f - d);
                    c.Blend(x, y, col, 1f);
                }
            var marks = new Mask(S, S);
            Stroke(marks, P(20, 38, 26, 34, 31, 39, 36, 33, 42, 37), 2.4f, 2f, 161, 0.4f);
            Stroke(marks, P(21, 28, 29, 29, 34, 26, 41, 28), 2.2f, 2f, 162, 0.4f);
            c.Composite(marks, new Color(0.3f, 0.28f, 0.24f, 0.75f));
            Emit(c.ToTex(), "UI_Icon_Coin", Vector4.zero);
        }

        static void Bell()
        {
            var m = new Mask(64, 64);
            var b = new List<Vector2> { new Vector2(10, 14), new Vector2(54, 14), new Vector2(48, 20) };
            b.AddRange(Arc(32, 38, 16, 0, 180, 16));
            b.Add(new Vector2(16, 20));
            m.Poly(b);
            m.Circle(32, 9, 5f);
            m.Ring(32, 56, 3f, 6f);
            Emit(m.ToTex(White), "UI_Icon_Bell", Vector4.zero);
        }

        static void Battery()
        {
            var m = new Mask(24, 48);
            m.RoundRect(2, 2, 22, 42, 3f); m.RoundRect(5, 5, 19, 39, 1.5f, 1f, true);
            m.RoundRect(8, 42, 16, 47, 1f);
            Emit(m.ToTex(White), "UI_Icon_Battery", Vector4.zero);
        }

        // ================================================================== [M2 UI] el çizimi kurulum kiti ikonları (dükkân)
        // Katalog kalemi hissi: sepya suluboya lekesi + mürekkep kontur, hafif titrek çizgi. 128 px tasarım ızgarası, 2x çözünürlük.
        public static void KitIcons()
        {
            KitPipeIcon();
            KitCatapultIcon();
            KitIconsM3(); // [M3 UI] UIGenKitsM3.cs
            KitIconsM4(); // [M4 UI] UIGenKitsM4.cs
        }

        const int KS = 256; const float KF = 2f; // tasarım ızgarası 128 → doku 256
        static Vector2 KV(float x, float y) => new Vector2(x * KF, y * KF);
        static List<Vector2> KP(params float[] v) { var r = P(v); for (int i = 0; i < r.Count; i++) r[i] *= KF; return r; }
        static List<Vector2> KScale(List<Vector2> l) { for (int i = 0; i < l.Count; i++) l[i] *= KF; return l; }

        static void KitPipeIcon()
        {
            var c = new RCanvas(KS, KS);
            Vector2 A = new Vector2(14, 50), B = new Vector2(112, 70);
            Vector2 d = (B - A).normalized, n = new Vector2(-d.y, d.x);
            Vector2 Ax(float t, float o) => (A + (B - A) * t + n * o) * KF;
            List<Vector2> Edge(float o, int seed) { var l = new List<Vector2>(); for (int i = 0; i <= 6; i++) l.Add(Ax(i / 6f, o + Mathf.Sin(i * 1.9f + seed) * 0.35f)); return l; }

            // zemin gölgesi + iki kazık
            var shadow = new Mask(KS, KS); shadow.Poly(new[] { Ax(0.02f, -12f) + KV(4, -8), Ax(0.98f, -12f) + KV(4, -8), Ax(0.98f, -12f) + KV(-6, -14), Ax(0.02f, -12f) + KV(-6, -14) }); shadow.Blur(5);
            c.Composite(shadow, new Color(0.2f, 0.16f, 0.1f, 0.22f));
            // gövde suluboya
            var wash = new Mask(KS, KS); wash.Poly(new[] { Ax(0, 10), Ax(1, 10), Ax(1, -10), Ax(0, -10) }); wash.InkTexture(301, 0.35f);
            c.Composite(wash, new Color(0.60f, 0.47f, 0.31f, 0.62f));
            var shine = new Mask(KS, KS); shine.Poly(new[] { Ax(0.03f, 6.5f), Ax(0.97f, 6.5f), Ax(0.97f, 3f), Ax(0.03f, 3f) }); shine.Blur(2);
            c.Composite(shine, new Color(0.96f, 0.9f, 0.76f, 0.55f));
            // flanşlar
            var fl = new Mask(KS, KS);
            foreach (float t in new[] { 0.2f, 0.8f }) fl.Poly(new[] { Ax(t - 0.035f, 15), Ax(t + 0.035f, 15), Ax(t + 0.035f, -15), Ax(t - 0.035f, -15) });
            c.Composite(fl, new Color(0.43f, 0.31f, 0.16f, 0.75f));

            var ink = new Mask(KS, KS);
            Stroke(ink, Edge(10f, 1), 3.4f * KF, 2.6f * KF, 311, 0.5f, 0.25f, 0.06f);
            Stroke(ink, Edge(-10f, 2), 3.8f * KF, 3f * KF, 312, 0.5f, 0.25f, 0.06f);
            // açık uçlar (elips)
            foreach (float t in new[] { 0f, 1f })
            {
                var e = new List<Vector2>();
                for (int i = 0; i <= 14; i++) { float a = i / 14f * Mathf.PI * 2f; e.Add(Ax(t, 0) + (d * Mathf.Cos(a) * 3.6f + n * Mathf.Sin(a) * 10f) * KF); }
                Stroke(ink, e, 2.6f * KF, 2.2f * KF, 313 + (int)t, 0.3f, 0.2f, 0.02f);
            }
            foreach (float t in new[] { 0.2f, 0.8f })
            {
                Stroke(ink, new List<Vector2> { Ax(t - 0.035f, 15), Ax(t - 0.035f, -15) }, 2.6f * KF, 2.2f * KF, 320, 0.3f);
                Stroke(ink, new List<Vector2> { Ax(t + 0.035f, 15), Ax(t + 0.035f, -15) }, 2.6f * KF, 2.2f * KF, 321, 0.3f);
                Stroke(ink, new List<Vector2> { Ax(t - 0.035f, 15), Ax(t + 0.035f, 15) }, 2.2f * KF, 2f * KF, 322, 0.2f);
                Stroke(ink, new List<Vector2> { Ax(t - 0.035f, -15), Ax(t + 0.035f, -15) }, 2.2f * KF, 2f * KF, 323, 0.2f);
                ink.Circle(Ax(t, 11.5f).x, Ax(t, 11.5f).y, 1.6f * KF); ink.Circle(Ax(t, -11.5f).x, Ax(t, -11.5f).y, 1.6f * KF);
            }
            // kazıklar (hat zemine kazıklarla tutturulur)
            foreach (float t in new[] { 0.36f, 0.64f })
                Stroke(ink, new List<Vector2> { Ax(t, -10f), Ax(t, -10f) + KV(-0.6f, -15f) }, 3.2f * KF, 2.4f * KF, 330, 0.4f, 0.2f, 0.25f);
            // vana: gövde + el çarkı
            Vector2 stem0 = Ax(0.5f, 10f), stem1 = Ax(0.5f, 24f), hub = Ax(0.5f, 31f);
            Stroke(ink, new List<Vector2> { stem0, stem1 }, 3.6f * KF, 3.2f * KF, 340, 0.2f);
            var wheel = new List<Vector2>(); for (int i = 0; i <= 18; i++) { float a = i / 18f * Mathf.PI * 2f + 0.3f; wheel.Add(hub + new Vector2(Mathf.Cos(a) * 12.5f, Mathf.Sin(a) * 5.2f) * KF); }
            Stroke(ink, wheel, 3f * KF, 2.6f * KF, 341, 0.35f, 0.2f, 0.02f);
            Stroke(ink, new List<Vector2> { hub + KV(-11.5f, -1.2f), hub + KV(11.5f, 1.2f) }, 2.2f * KF, 2f * KF, 342, 0.2f);
            Stroke(ink, new List<Vector2> { hub + KV(-3f, 4.6f), hub + KV(3f, -4.6f) }, 2.2f * KF, 2f * KF, 343, 0.2f);
            ink.Circle(hub.x, hub.y, 2.4f * KF);
            ink.InkTexture(351, 0.3f);
            c.Composite(ink, new Color(0.16f, 0.14f, 0.12f, 0.95f));
            // flanştan sızan yakıt damlası (amber)
            var drop = new Mask(KS, KS);
            Vector2 dp = Ax(0.8f, -16f) + KV(1f, -9f);
            drop.Circle(dp.x, dp.y, 3.4f * KF); drop.Poly(new[] { dp + KV(-2.9f, 1.6f), dp + KV(2.9f, 1.6f), dp + KV(0.2f, 8.5f) });
            c.Composite(drop, new Color(0.78f, 0.5f, 0.18f, 0.9f));
            var dl = new Mask(KS, KS); dl.Circle(dp.x - 1.1f * KF, dp.y + 0.6f * KF, 1f * KF); c.Composite(dl, new Color(1f, 0.93f, 0.75f, 0.8f));
            Emit(c.ToTex(), "UI_Icon_KitPipe", Vector4.zero);
        }

        static void KitCatapultIcon()
        {
            var c = new RCanvas(KS, KS);
            var ground = new Mask(KS, KS); ground.Poly(KP(10, 14, 118, 14, 112, 22, 16, 22)); ground.Blur(6);
            c.Composite(ground, new Color(0.2f, 0.16f, 0.1f, 0.2f));
            // ahşap suluboya: taban kirişi, A-çerçeve, kol
            var wood = new Mask(KS, KS);
            wood.Poly(KP(16, 22, 102, 22, 102, 31, 16, 31));
            wood.Poly(KP(42, 31, 48, 31, 64, 69, 60, 71)); wood.Poly(KP(78, 31, 84, 31, 64, 71, 60, 69));
            Vector2 back = new Vector2(22, 50), axle = new Vector2(62, 69), front = new Vector2(92, 83);
            Vector2 ad = (front - back).normalized, an = new Vector2(-ad.y, ad.x);
            wood.Poly(new[] { (back + an * 3.4f) * KF, (front + an * 3.4f) * KF, (front - an * 3.4f) * KF, (back - an * 3.4f) * KF });
            wood.InkTexture(401, 0.4f);
            c.Composite(wood, new Color(0.55f, 0.41f, 0.26f, 0.62f));
            // uçan varil (kırmızı boya)
            var barrel = new Mask(KS, KS); barrel.RoundRect(91 * KF, 95 * KF, 108 * KF, 116 * KF, 4f * KF);
            c.Composite(barrel, new Color(0.64f, 0.27f, 0.18f, 0.85f));

            var ink = new Mask(KS, KS);
            Stroke(ink, KP(6, 15, 40, 16.5f, 80, 15, 122, 16), 2f * KF, 1.6f * KF, 410, 0.6f, 0.25f, 0.1f); // zemin
            Stroke(ink, KP(16, 31, 60, 31.6f, 102, 31), 3f * KF, 2.6f * KF, 411, 0.4f);
            Stroke(ink, KP(16, 22, 60, 21.6f, 102, 22), 3.2f * KF, 2.8f * KF, 412, 0.4f);
            Stroke(ink, KP(16, 22, 16, 31), 2.6f * KF, 2.4f * KF, 413, 0.2f); Stroke(ink, KP(102, 22, 102, 31), 2.6f * KF, 2.4f * KF, 414, 0.2f);
            foreach (var wx in new[] { 30f, 88f })
            {
                var w = new List<Vector2>(); for (int i = 0; i <= 16; i++) { float a = i / 16f * Mathf.PI * 2f; w.Add(KV(wx + Mathf.Cos(a) * 9.5f, 20f + Mathf.Sin(a) * 9.5f)); }
                Stroke(ink, w, 3f * KF, 2.6f * KF, 420 + (int)wx, 0.35f, 0.2f, 0.02f);
                ink.Circle(wx * KF, 20f * KF, 2.4f * KF);
                Stroke(ink, KP(wx - 6.5f, 20, wx + 6.5f, 20), 1.6f * KF, 1.6f * KF, 425, 0.2f); Stroke(ink, KP(wx, 13.5f, wx, 26.5f), 1.6f * KF, 1.6f * KF, 426, 0.2f);
            }
            Stroke(ink, KP(43, 31, 61, 70), 3.4f * KF, 2.8f * KF, 430, 0.4f); Stroke(ink, KP(48, 31, 63.5f, 66), 2f * KF, 1.8f * KF, 431, 0.3f);
            Stroke(ink, KP(83, 31, 63, 70), 3.4f * KF, 2.8f * KF, 432, 0.4f); Stroke(ink, KP(78, 31, 60.5f, 66), 2f * KF, 1.8f * KF, 433, 0.3f);
            Stroke(ink, KP(50, 47, 76, 47.5f), 2.6f * KF, 2.4f * KF, 434, 0.3f); // çapraz kuşak
            // kol (iki kenar) + aks
            Stroke(ink, new List<Vector2> { (back + an * 3.4f) * KF, (front + an * 3.4f) * KF }, 2.8f * KF, 2.4f * KF, 440, 0.35f);
            Stroke(ink, new List<Vector2> { (back - an * 3.4f) * KF, (front - an * 3.4f) * KF }, 2.8f * KF, 2.4f * KF, 441, 0.35f);
            Stroke(ink, new List<Vector2> { (front + an * 3.4f) * KF, (front - an * 3.4f) * KF }, 2.4f * KF, 2.2f * KF, 442, 0.2f);
            ink.Circle(axle.x * KF, axle.y * KF, 4.4f * KF); ink.Circle(axle.x * KF, axle.y * KF, 1.7f * KF, 1f, true);
            // sepet (kolun arka ucunda kepçe)
            var cup = KScale(Arc(back.x, back.y + 3f, 10f, 190f, 350f, 12));
            Stroke(ink, cup, 3.4f * KF, 3f * KF, 450, 0.3f, 0.2f, 0.05f);
            Stroke(ink, KP(back.x - 10f, back.y + 1.5f, back.x + 10f, back.y + 4.5f), 2.4f * KF, 2.2f * KF, 451, 0.25f);
            // gergi ipi (kolun arkasından tabana, mandala)
            Stroke(ink, KP(33, 55, 29, 43, 24, 31), 1.5f * KF, 1.3f * KF, 452, 0.5f, 0.15f, 0.02f);
            // varil konturu + çemberler
            var bo = new Mask(KS, KS); bo.RoundRect(91 * KF, 95 * KF, 108 * KF, 116 * KF, 4f * KF); bo.RoundRect(93.6f * KF, 97.6f * KF, 105.4f * KF, 113.4f * KF, 2.4f * KF, 1f, true);
            for (int i = 0; i < bo.A.Length; i++) ink.A[i] = Mathf.Max(ink.A[i], bo.A[i]);
            Stroke(ink, KP(91.5f, 101, 107.5f, 101), 1.8f * KF, 1.8f * KF, 460, 0.2f); Stroke(ink, KP(91.5f, 110, 107.5f, 110), 1.8f * KF, 1.8f * KF, 461, 0.2f);
            // uçuş izi: kesik kesik yay (sepetten varile)
            Vector2 p0 = new Vector2(26, 64), cc = new Vector2(46, 116), p2 = new Vector2(87, 105);
            for (int i = 0; i < 7; i++)
            {
                float t0 = i / 7f, t1 = t0 + 0.075f;
                Vector2 Q(float t) => (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * cc + t * t * p2;
                Stroke(ink, new List<Vector2> { Q(t0) * KF, Q(t1) * KF }, 1.9f * KF, 1.5f * KF, 470 + i, 0.2f, 0.1f, 0.2f);
            }
            Stroke(ink, KP(110, 112, 118, 116), 1.6f * KF, 1.2f * KF, 480, 0.2f, 0.1f, 0.3f); Stroke(ink, KP(110, 104, 119, 105), 1.6f * KF, 1.2f * KF, 481, 0.2f, 0.1f, 0.3f);
            ink.InkTexture(491, 0.3f);
            c.Composite(ink, new Color(0.16f, 0.14f, 0.12f, 0.95f));
            Emit(c.ToTex(), "UI_Icon_KitCatapult", Vector4.zero);
        }

        // ================================================================== modellerden ikon
        static GameObject LoadPrefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        public static void RenderModelIcons()
        {
            var jobs = new List<(string name, string prefab, Vector3 euler, string child)>
            {
                ("UI_Icon_Lantern", VisualPrefabs + "Item_Lantern.prefab", new Vector3(8, 150, 0), null),
                ("UI_Icon_Flare", VisualPrefabs + "Item_Flare.prefab", new Vector3(10, 130, 38), null),
                ("UI_Icon_Wrench", VisualPrefabs + "Item_Wrench.prefab", new Vector3(70, 20, 35), null),
                ("UI_Icon_Barrel", VisualPrefabs + "Item_FuelBarrel.prefab", new Vector3(12, 150, 0), null),
                ("UI_Icon_Canister", VisualPrefabs + "Item_FuelCanister.prefab", new Vector3(10, 140, 0), null),
                ("UI_Icon_Bird", VisualPrefabs + "KeeperBird_Visual.prefab", new Vector3(8, 140, 0), null),
                ("UI_Icon_Gear", PropPrefabs + "GearCrank.prefab", new Vector3(14, 150, 0), null),
                ("UI_Icon_Boots", VisualPrefabs + "Player_Visual.prefab", new Vector3(16, 150, 0), "Foot"),
                ("UI_Icon_Keeper", VisualPrefabs + "Player_Visual.prefab", new Vector3(6, 160, 0), null),
            };
            for (int i = 0; i < 8; i++)
                jobs.Add(("UI_Icon_Hat" + i, VisualPrefabs + "Hat_" + Fener.Visual.PlayerModelInfo.HatKeys[i] + ".prefab", new Vector3(18, 150, 0), null));
            jobs.AddRange(SkewerIconJobs());
            jobs.AddRange(M3ToolIconJobs());
            jobs.AddRange(PocketIconJobs()); // [CEP]
            RenderIconJobs(jobs);
        }

        // [M3] kazma + balta ikonları (sap sol altta, kafa sağ üstte)
        static List<(string name, string prefab, Vector3 euler, string child)> M3ToolIconJobs() => new List<(string name, string prefab, Vector3 euler, string child)>
        {
            ("UI_Icon_Pickaxe", VisualPrefabs + "Item_Pickaxe.prefab", new Vector3(0, 12, 40), null),
            ("UI_Icon_Axe", VisualPrefabs + "Item_Axe.prefab", new Vector3(0, 12, 40), null),
        };

        // [CEP] envanter yuvasındaki küçük eşya ikonları: (sprite, görsel prefab adayları — ilk bulunan, Grabbable.PocketKey)
        public static readonly (string sprite, string[] visuals, string key)[] PocketIconDefs =
        {
            ("UI_Icon_Branch", new[] { "Item_Branch" }, "Dal"),
            ("UI_Icon_Log", new[] { "Item_Firewood" }, "Odun"),
            ("UI_Icon_ChestKey", new[] { "Item_ChestKey" }, "Sandık Anahtarı"),
            ("UI_Icon_Val_Bottle", new[] { "Item_MessageBottle" }, "Şişede Mektup"),
            ("UI_Icon_Val_Vase", new[] { "Item_Vase" }, "Porselen Vazo"),
            ("UI_Icon_Val_Compass", new[] { "Item_Compass" }, "Pirinç Pusula"),
            ("UI_Icon_Val_Clock", new[] { "Item_OldClock" }, "Eski Saat"),
            ("UI_Icon_Val_Crystal", new[] { "Item_CrystalBall" }, "Kristal Küre"),
            ("UI_Icon_Val_GoldenBell", new[] { "Item_GoldenBell" }, "Altın Çan"),
            ("UI_Icon_Val_ShipBell", new[] { "Item_ShipBell", "Item_GoldenBell" }, "Gemi Çanı"),
            ("UI_Icon_Val_SilverCompass", new[] { "Item_SilverCompass", "Item_Compass" }, "Gümüş Pusula"),
            ("UI_Icon_Val_Spyglass", new[] { "Item_SpyglassBrass", "Item_Compass" }, "Pirinç Dürbün"),
        };

        static List<(string name, string prefab, Vector3 euler, string child)> PocketIconJobs()
        {
            var l = new List<(string name, string prefab, Vector3 euler, string child)>();
            foreach (var d in PocketIconDefs)
            {
                string path = null;
                foreach (var v in d.visuals) { string p = VisualPrefabs + v + ".prefab"; if (LoadPrefab(p) != null) { path = p; break; } }
                if (path == null) { Debug.LogWarning("[FENER] cep ikonu: görsel yok " + string.Join("/", d.visuals)); continue; }
                bool longItem = d.sprite == "UI_Icon_Branch" || d.sprite == "UI_Icon_Log" || d.sprite == "UI_Icon_Val_Spyglass";
                l.Add((d.sprite, path, longItem ? new Vector3(0, 12, 40) : new Vector3(12, 150, 0), null));
            }
            return l;
        }

        /// <summary>[CEP] Batch (-Graphics): yalnız envanter küçük eşya ikonlarını üretir ve UISkin'i tazeler.</summary>
        public static void RenderPocketIconsBatch()
        {
            int code = 0;
            try
            {
                RenderIconJobs(PocketIconJobs());
                AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
                var skin = UIBuilder.EnsureSkin();
                int n = (skin.branch != null ? 1 : 0) + (skin.log != null ? 1 : 0) + (skin.chestKey != null ? 1 : 0) + (skin.canister != null ? 1 : 0);
                if (skin.itemIcons != null) foreach (var s in skin.itemIcons) if (s != null) n++;
                Debug.Log("[FENER] cep ikonları: " + n + "/" + (PocketIconDefs.Length + 1) + " skin'e bağlandı");
            }
            catch (Exception e) { Debug.LogError("[FENER] cep ikonları: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        /// <summary>Batch (-Graphics): yalnız [M3] kazma/balta ikonlarını üretir ve UISkin'i tazeler.</summary>
        public static void RenderM3ToolIconsBatch()
        {
            int code = 0;
            try
            {
                RenderIconJobs(M3ToolIconJobs());
                AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
                var skin = UIBuilder.EnsureSkin();
                int n = (skin.pickaxe != null ? 1 : 0) + (skin.axe != null ? 1 : 0);
                Debug.Log("[FENER] kazma/balta ikonları: " + n + "/2 skin'e bağlandı");
                if (n < 2) code = 1;
            }
            catch (Exception e) { Debug.LogError("[FENER] kazma/balta ikonları: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        // [v0.13] şiş ikonları: çubuk sol alttan sağ üste çapraz, yemek sağ üstte. child = gösterilecek hâl (Raw/Cooked/Burnt).
        static List<(string name, string prefab, Vector3 euler, string child)> SkewerIconJobs()
        {
            var l = new List<(string name, string prefab, Vector3 euler, string child)>();
            foreach (var kind in new[] { "Fish", "Sucuk" })
                foreach (var st in new[] { "Raw", "Cooked", "Burnt" })
                    l.Add(("UI_Icon_Skewer" + kind + "_" + st, VisualPrefabs + "Item_Skewer" + kind + ".prefab", new Vector3(-40, 100, 0), "Skewer:" + st));
            return l;
        }

        /// <summary>Batch (-Graphics): yalnız şiş ikonlarını üretir ve UISkin'i tazeler.</summary>
        public static void RenderSkewerIconsBatch()
        {
            int code = 0;
            try
            {
                RenderIconJobs(SkewerIconJobs());
                AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
                var skin = UIBuilder.EnsureSkin();
                int n = 0; foreach (var s in skin.skewerFish) if (s != null) n++; foreach (var s in skin.skewerSucuk) if (s != null) n++;
                Debug.Log("[FENER] şiş ikonları: " + n + "/6 skin'e bağlandı");
                if (n < 6) code = 1;
            }
            catch (Exception e) { Debug.LogError("[FENER] şiş ikonları: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void RenderIconJobs(List<(string name, string prefab, Vector3 euler, string child)> jobs)
        {
            var prevScene = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ShaderUtil.allowAsyncCompilation = false;
            var lightGo = new GameObject("IconKey"); var key = lightGo.AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.25f; key.color = new Color(1f, 0.95f, 0.86f); lightGo.transform.rotation = Quaternion.Euler(38, -40, 0);
            var fillGo = new GameObject("IconFill"); var fill = fillGo.AddComponent<Light>(); fill.type = LightType.Directional; fill.intensity = 0.45f; fill.color = new Color(0.65f, 0.72f, 0.95f); fillGo.transform.rotation = Quaternion.Euler(20, 140, 0);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.46f);
            RenderSettings.fog = false;

            var camGo = new GameObject("IconCam"); var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.orthographic = false; cam.fieldOfView = 22f; cam.nearClipPlane = 0.01f; cam.farClipPlane = 100f; cam.allowHDR = false; cam.allowMSAA = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None;

            int count = 0;
            foreach (var j in jobs)
            {
                var pf = LoadPrefab(j.prefab);
                if (pf == null) { Debug.LogWarning("[FENER] UIGen icon prefab missing: " + j.prefab); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.Euler(j.euler);
                // ışık, parçacık vb. kapat
                foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
                Renderer[] rs;
                if (j.child != null && j.child.StartsWith("Skewer:"))
                {
                    string st = j.child.Substring(7);
                    foreach (Transform ch in go.transform)
                        if (ch.name == "Raw" || ch.name == "Cooked" || ch.name == "Burnt") ch.gameObject.SetActive(ch.name == st);
                    rs = go.GetComponentsInChildren<Renderer>(false);
                }
                else if (!string.IsNullOrEmpty(j.child))
                {
                    var list = new List<Renderer>();
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        bool keep = r.name.IndexOf(j.child, StringComparison.OrdinalIgnoreCase) >= 0 || r.name.IndexOf("Boot", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (keep) list.Add(r); else r.enabled = false;
                    }
                    rs = list.ToArray();
                }
                else
                {
                    var list = new List<Renderer>();
                    foreach (var r in go.GetComponentsInChildren<Renderer>(false))
                    {
                        string n = r.name;
                        if (n.IndexOf("Cone", StringComparison.OrdinalIgnoreCase) >= 0 && !j.name.Contains("Hat") || n.IndexOf("Beam", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Glow", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Halo", StringComparison.OrdinalIgnoreCase) >= 0)
                        { r.enabled = false; continue; }
                        list.Add(r);
                    }
                    rs = list.ToArray();
                }
                if (rs.Length == 0) { UnityEngine.Object.DestroyImmediate(go); continue; }
                Bounds b = new Bounds(); bool first = true;
                foreach (var r in rs) { if (!r.enabled) continue; if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                if (j.child != null && j.child.StartsWith("Skewer:"))
                {
                    // yemek büyük görünsün: kadraj = yemek + çubuğun üst yarısı (sap ucu kadraj dışına taşar)
                    var food = go.transform.Find(j.child.Substring(7));
                    var fr = food != null ? food.GetComponentInChildren<Renderer>() : null;
                    if (fr != null) { b = fr.bounds; b.Encapsulate(go.transform.TransformPoint(new Vector3(0f, 0f, 0.36f))); b.Encapsulate(go.transform.TransformPoint(new Vector3(0f, 0f, 0.93f))); }
                }
                float radius = b.extents.magnitude;
                float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.02f;
                cam.transform.position = b.center + new Vector3(0, 0.18f, -1f).normalized * dist;
                cam.transform.LookAt(b.center);
                var tex = RenderCam(cam, 256);
                UnityEngine.Object.DestroyImmediate(go);
                PostIcon(tex);
                Emit(tex, j.name, Vector4.zero);
                count++;
            }
            Debug.Log("[FENER] UIGen rendered " + count + " model icons");
            if (!string.IsNullOrEmpty(prevScene)) { try { EditorSceneManager.OpenScene(prevScene); } catch { } }
        }

        static Color[] RenderRaw(Camera cam, int px, Color bg)
        {
            cam.backgroundColor = bg;
            var rt = new RenderTexture(px, px, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            bool done = false;
            try
            {
                var req = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, req)) { RenderPipeline.SubmitRenderRequest(cam, req); done = true; }
            }
            catch (Exception e) { Debug.LogWarning("[FENER] icon render request failed: " + e.Message); }
            if (!done) cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var big = new Texture2D(px, px, TextureFormat.RGBA32, false);
            big.ReadPixels(new Rect(0, 0, px, px), 0, 0); big.Apply();
            RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            var c = big.GetPixels();
            UnityEngine.Object.DestroyImmediate(big);
            return c;
        }

        /// <summary>Siyah ve beyaz zeminle iki kez render alıp gerçek alfa çıkarır (URP temizleme alfasına güvenmez).</summary>
        public static Texture2D RenderCam(Camera cam, int size)
        {
            int px = size * 2;
            var onBlack = RenderRaw(cam, px, new Color(0, 0, 0, 1));
            var onWhite = RenderRaw(cam, px, new Color(1, 1, 1, 1));
            var src = new Color[px * px];
            // Zemin farkı köşeden ölçülür (URP beyazı tam 1 basmayabilir)
            float bgDiff = Mathf.Max(0.05f, ((onWhite[0].r - onBlack[0].r) + (onWhite[0].g - onBlack[0].g) + (onWhite[0].b - onBlack[0].b)) / 3f);
            for (int i = 0; i < src.Length; i++)
            {
                Color a = onBlack[i], b = onWhite[i];
                float alpha = Mathf.Clamp01(1f - ((b.r - a.r) + (b.g - a.g) + (b.b - a.b)) / 3f / bgDiff);
                if (alpha < 0.03f) alpha = 0f;
                src[i] = alpha > 0.004f ? new Color(Mathf.Clamp01(a.r / alpha), Mathf.Clamp01(a.g / alpha), Mathf.Clamp01(a.b / alpha), alpha) : new Color(0, 0, 0, 0);
            }
            // 2x küçült (yumuşak kenar)
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var dst = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    Color a = src[(y * 2) * size * 2 + x * 2], b2 = src[(y * 2) * size * 2 + x * 2 + 1], c = src[(y * 2 + 1) * size * 2 + x * 2], d = src[(y * 2 + 1) * size * 2 + x * 2 + 1];
                    float al = (a.a + b2.a + c.a + d.a) * 0.25f;
                    Color sum = a * a.a + b2 * b2.a + c * c.a + d * d.a;
                    dst[y * size + x] = al > 0.001f ? new Color(sum.r / (al * 4f), sum.g / (al * 4f), sum.b / (al * 4f), al) : new Color(0, 0, 0, 0);
                }
            t.SetPixels(dst); t.Apply();
            return t;
        }

        /// <summary>Katalog illüstrasyonu hissi: hafif sepya, mürekkep kontur, alt gölge.</summary>
        static void PostIcon(Texture2D t)
        {
            int W = t.width, H = t.height;
            var px = t.GetPixels();
            var alpha = new float[W * H]; for (int i = 0; i < px.Length; i++) alpha[i] = px[i].a;
            var outline = new float[W * H];
            int r = 3;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float m = 0f;
                    for (int oy = -r; oy <= r; oy++) for (int ox = -r; ox <= r; ox++)
                        {
                            if (ox * ox + oy * oy > r * r) continue;
                            int xx = x + ox, yy = y + oy; if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                            m = Mathf.Max(m, alpha[yy * W + xx]);
                        }
                    outline[y * W + x] = m;
                }
            var outCol = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    Color c = px[i];
                    float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    Color sep = new Color(lum * 1.07f, lum * 0.95f, lum * 0.78f);
                    c = Color.Lerp(c, sep, 0.22f);
                    c.r = Mathf.Pow(c.r, 0.92f); c.g = Mathf.Pow(c.g, 0.92f); c.b = Mathf.Pow(c.b, 0.92f);
                    // gölge (sağ-alt)
                    int sx = Mathf.Clamp(x - 5, 0, W - 1), sy = Mathf.Clamp(y + 6, 0, H - 1);
                    float shadow = outline[sy * W + sx] * 0.35f;
                    Color o = new Color(0.16f, 0.14f, 0.12f, outline[i]);
                    Color res = o; res.a = Mathf.Max(o.a, shadow);
                    if (o.a < shadow) res = new Color(0.05f, 0.05f, 0.08f, shadow);
                    // gövde üstte
                    float a = c.a;
                    res = new Color(Mathf.Lerp(res.r, c.r, a), Mathf.Lerp(res.g, c.g, a), Mathf.Lerp(res.b, c.b, a), Mathf.Max(res.a, a));
                    outCol[i] = res;
                }
            t.SetPixels(outCol); t.Apply();
        }
    }
}
