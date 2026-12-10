// Ada arazisi mesh'i (IslandShape ile birebir aynı ızgara), yükseklik/eğime göre vertex renkleri (kum -> çimen -> kaya, patika),
// çarpışma mesh'i ve deniz yüzeyi ızgaraları.
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.EditorTools.Art
{
    public static class TerrainGen
    {
        /// <summary>Orman yoğunluğu (0..1) — ağaç yerleşimi ve orman zemini rengi için.</summary>
        public static float ForestDensity(float x, float z)
        {
            float n = Mathf.PerlinNoise(x * 0.028f + 40.3f, z * 0.028f + 11.9f);
            float n2 = Mathf.PerlinNoise(x * 0.09f + 3.3f, z * 0.09f + 71.1f);
            float d = Mathf.Clamp01((n - 0.38f) * 2.4f) * 0.8f + n2 * 0.25f;
            // merkez ve batı-kuzeybatı daha ormanlık
            float center = Mathf.Exp(-((x + 8f) * (x + 8f) + (z - 8f) * (z - 8f)) / (55f * 55f));
            d = Mathf.Clamp01(d * 0.7f + center * 0.55f);
            return d;
        }

        static float Sm(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        public static Color TerrainColor(float x, float z, float h, Vector3 n, float pathMask)
        {
            float nz = Mathf.PerlinNoise(x * 0.07f + 5.1f, z * 0.07f + 2.7f);
            float nz2 = Mathf.PerlinNoise(x * 0.23f + 9.4f, z * 0.23f + 4.2f);
            float sandLine = 1.35f + (nz - 0.5f) * 0.9f;
            Color c;
            if (h < -0.35f)
            {
                c = Color.Lerp(Pal.SandWet, Pal.SandDeep, Mathf.Clamp01(-h / 5f));
            }
            else if (h < sandLine)
            {
                c = Color.Lerp(Pal.SandWet, Pal.Sand, Sm(-0.35f, 0.55f, h));
                c = Color.Lerp(c, Pal.SandLight, (nz2 - 0.5f) * 0.5f);
                c = Color.Lerp(c, Pal.SandWet, 0.18f + (1f - nz) * 0.15f);
                // kumdan çimene geçiş: kuru çimen
                float tr = Sm(sandLine - 0.35f, sandLine, h);
                c = Color.Lerp(c, Color.Lerp(Pal.GrassDry, Pal.Sand, 0.4f), tr * 0.6f);
            }
            else
            {
                Color g = Color.Lerp(Pal.Grass, Pal.GrassDark, nz);
                g = Color.Lerp(g, Pal.GrassLight, Mathf.Clamp01((nz2 - 0.55f) * 2.2f));
                float dry = Mathf.Clamp01(1f - (h - sandLine) / 1.2f);
                g = Color.Lerp(g, Pal.GrassDry, dry * 0.55f);
                float forest = ForestDensity(x, z);
                g = Color.Lerp(g, Color.Lerp(Pal.GrassDark, Pal.Moss, 0.4f), forest * 0.55f);
                if (h > 9.5f) g = Color.Lerp(g, Color.Lerp(Pal.Moss, Pal.GrassDry, nz2), 0.35f);
                // düşük frekanslı lekeler: kuru çimen, yosun, toprak (tekdüze tarla görünmesin)
                float pDry = Mathf.PerlinNoise(x * 0.013f + 71f, z * 0.013f + 13f);
                float pMoss = Mathf.PerlinNoise(x * 0.021f + 5f, z * 0.021f + 97f);
                float pDirt = Mathf.PerlinNoise(x * 0.045f + 33f, z * 0.045f + 61f);
                g = Color.Lerp(g, Pal.Mix(Pal.GrassDry, Pal.Grass, 0.3f), Sm(0.55f, 0.75f, pDry) * 0.6f);
                g = Color.Lerp(g, Pal.Mix(Pal.Moss, Pal.PineDark, 0.3f), Sm(0.6f, 0.8f, pMoss) * 0.55f);
                g = Color.Lerp(g, Pal.Mix(Pal.Dirt, Pal.GrassDark, 0.35f), Sm(0.68f, 0.85f, pDirt) * 0.5f);
                c = g;
            }
            // patika
            if (pathMask > 0.02f && h > -0.2f)
            {
                Color p = Color.Lerp(Pal.Mul(Pal.Gravel, 0.82f), Pal.Dirt, 0.35f + nz2 * 0.5f);
                c = Color.Lerp(c, Color.Lerp(p, Pal.Dirt, 0.25f), Sm(0.0f, 0.35f, pathMask) * 0.6f);
                c = Color.Lerp(c, p, Sm(0.35f, 0.8f, pathMask));
            }
            // kaya (dik eğim)
            float rock = 1f - Sm(0.66f, 0.8f, n.y);
            if (rock > 0f)
            {
                Color r = Color.Lerp(Pal.RockBlue, Pal.RockBlueDark, nz);
                r = Color.Lerp(r, Pal.Stone, Mathf.Clamp01((nz2 - 0.6f) * 2f));
                if (h > 1.5f && n.y > 0.55f) r = Color.Lerp(r, Pal.Moss, 0.25f);
                if (h < 0.3f) r = Color.Lerp(r, Pal.RockBlueDark, 0.4f);
                c = Color.Lerp(c, r, rock);
            }
            return c;
        }

        /// <summary>Ada arazisini (görsel + çarpışma) üretir.</summary>
        public static void Build()
        {
            int N = IslandShape.GridCells;
            float min = IslandShape.GridMin, cell = IslandShape.Cell;
            var H = new float[N + 1, N + 1];
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                    H[i, j] = IslandShape.Height(min + i * cell, min + j * cell);

            var b = new MeshBuilder(77) { Jitter = 0.075f };
            b.SetSlot("Terrain");
            var col = new MeshBuilder(1);
            var rng = new System.Random(5);

            Vector3 P(int i, int j) => new Vector3(min + i * cell, H[i, j], min + j * cell);

            void Face(Vector3 a, Vector3 c1, Vector3 c2)
            {
                // a,c1,c2 ızgara sırası; Unity önyüzü yukarı bakacak şekilde
                Vector3 n = Vector3.Cross(c1 - a, c2 - a).normalized;
                if (n.y < 0) { var t = c1; c1 = c2; c2 = t; n = -n; }
                // tamamen derin denizdeki yüzleri atla (görünmez)
                if (a.y < -11.5f && c1.y < -11.5f && c2.y < -11.5f) return;
                Vector3 fc = (a + c1 + c2) / 3f;
                float pdist = IslandShape.PathDistance(fc.x, fc.z) + (Mathf.PerlinNoise(fc.x * 0.35f, fc.z * 0.35f) - 0.5f) * 1.4f + (Mathf.PerlinNoise(fc.x * 1.3f + 7f, fc.z * 1.3f) - 0.5f) * 0.6f;
                float pm = 1f - Mathf.Clamp01((pdist - IslandShape.PathHalfWidth * 0.55f) / 1.1f);
                b.Color = TerrainColor(fc.x, fc.z, fc.y, n, pm);
                b.Tri(a, c1, c2);
                col.Tri(a, c1, c2);
            }

            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    if (StationAnchors.TerrainHoleCell(min + i * cell, min + j * cell, cell)) continue; // [M3] bodrum kuyusu (kulübe temelinin içinde, görünmez)
                    Vector3 a = P(i, j), bb = P(i + 1, j), c = P(i, j + 1), d = P(i + 1, j + 1);
                    if (((i + j) & 1) == 0) { Face(a, c, d); Face(a, d, bb); }
                    else { Face(a, c, bb); Face(bb, c, d); }
                }

            var info = Models.Save(b, "Terrain_Island", "Environment");
            Models.SaveCollider(info, col);

            BuildWater();
        }

        static void BuildWater()
        {
            // Yakın deniz: 2.5 m ızgara, 440 m
            Models.All["Water_Near"] = SaveWaterGrid("Water_Near", 440f, 176, Vector2.zero, null);
            // Uzak deniz: iri ızgara, ortası boş
            Models.All["Water_Far"] = SaveWaterGrid("Water_Far", 2400f, 60, Vector2.zero, 215f);
        }

        static ModelInfo SaveWaterGrid(string name, float size, int cells, Vector2 center, float? holeHalf)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float step = size / cells, half = size * 0.5f;
            int[,] idx = new int[cells + 1, cells + 1];
            for (int i = 0; i <= cells; i++)
                for (int j = 0; j <= cells; j++)
                {
                    idx[i, j] = verts.Count;
                    verts.Add(new Vector3(center.x - half + i * step, 0f, center.y - half + j * step));
                }
            for (int i = 0; i < cells; i++)
                for (int j = 0; j < cells; j++)
                {
                    if (!holeHalf.HasValue && StationAnchors.WaterHoleCell(center.x - half + (i + 0.5f) * step, center.y - half + (j + 0.5f) * step, step)) continue; // [M3] bodrum (kulübe pedinin altı)
                    if (holeHalf.HasValue)
                    {
                        float cx = center.x - half + (i + 0.5f) * step, cz = center.y - half + (j + 0.5f) * step;
                        if (Mathf.Abs(cx) + step * 0.5f <= holeHalf.Value && Mathf.Abs(cz) + step * 0.5f <= holeHalf.Value) continue;
                    }
                    int a = idx[i, j], bq = idx[i + 1, j], c = idx[i, j + 1], d = idx[i + 1, j + 1];
                    if (((i + j) & 1) == 0) { tris.AddRange(new[] { a, c, d, a, d, bq }); }
                    else { tris.AddRange(new[] { a, c, bq, bq, c, d }); }
                }
            var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            var normals = new Vector3[verts.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            var bnd = mesh.bounds; bnd.Expand(new Vector3(0f, 3f, 0f)); mesh.bounds = bnd;
            mesh = ArtIO.SaveMesh(mesh, "Environment");
            return new ModelInfo { name = name, category = "Environment", mesh = mesh, slots = new List<string> { "Water" } };
        }
    }
}
