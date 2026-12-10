// Prosedürel dokular: döşenebilir gürültü (su/ışın), yumuşak nokta, duman pufu, yağmur çizgisi, parıltı yıldızı, parça karesi.
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class ArtTextures
    {
        public static Texture2D Noise, SoftDot, Smoke, RainStreak, Sparkle, Chunk;

        public static void BuildAll()
        {
            Noise = ArtIO.SaveTexture(MakeTileNoise(256), "Tex_Noise", false, TextureWrapMode.Repeat, true);
            SoftDot = ArtIO.SaveTexture(MakeSoftDot(64), "Tex_SoftDot", true, TextureWrapMode.Clamp);
            Smoke = ArtIO.SaveTexture(MakeSmoke(128), "Tex_SmokePuff", true, TextureWrapMode.Clamp);
            RainStreak = ArtIO.SaveTexture(MakeRain(16, 64), "Tex_RainStreak", true, TextureWrapMode.Clamp);
            Sparkle = ArtIO.SaveTexture(MakeSparkle(64), "Tex_Sparkle", true, TextureWrapMode.Clamp);
            Chunk = ArtIO.SaveTexture(MakeChunk(16), "Tex_Chunk", true, TextureWrapMode.Clamp, false, false);
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        // Periyodik value noise (period hücre)
        static float PNoise(float x, float y, int period, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            float u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            int x0 = ((xi % period) + period) % period, y0 = ((yi % period) + period) % period;
            int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
            float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static float PFbm(float x, float y, int period, int seed, int oct)
        {
            float s = 0, a = 0.5f, norm = 0;
            for (int i = 0; i < oct; i++)
            {
                s += a * PNoise(x, y, period, seed + i * 17);
                norm += a;
                x *= 2; y *= 2; period *= 2; a *= 0.5f;
            }
            return s / norm;
        }

        static Texture2D MakeTileNoise(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float r = PFbm(u * 8, v * 8, 8, 1, 4);
                    float g = PFbm(u * 16, v * 16, 16, 7, 3);
                    float b = PFbm(u * 4, v * 4, 4, 13, 4);
                    float a = PNoise(u * 32, v * 32, 32, 21);
                    px[y * size + x] = new Color(r, g, b, a);
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        static Texture2D MakeSoftDot(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2 - 1, dy = (y + 0.5f) / size * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1 - d);
                    a = a * a * (3 - 2 * a);
                    px[y * size + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        static Texture2D MakeSmoke(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    float dx = u * 2 - 1, dy = v * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = PFbm(u * 6, v * 6, 6, 3, 4);
                    float a = Mathf.Clamp01(1.1f - d * 1.15f - (n - 0.5f) * 0.9f);
                    a = Mathf.SmoothStep(0, 1, a);
                    float shade = 0.82f + n * 0.25f;
                    px[y * size + x] = new Color(shade, shade, shade, a);
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        static Texture2D MakeRain(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / w * 2 - 1);
                    float vy = (y + 0.5f) / h;
                    float a = Mathf.Clamp01(1 - dx * 1.6f) * Mathf.Sin(vy * Mathf.PI);
                    px[y * w + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        static Texture2D MakeSparkle(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2 - 1, dy = (y + 0.5f) / size * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float star = Mathf.Max(Mathf.Clamp01(1 - Mathf.Abs(dx) * 14f) * Mathf.Clamp01(1 - Mathf.Abs(dy)),
                                           Mathf.Clamp01(1 - Mathf.Abs(dy) * 14f) * Mathf.Clamp01(1 - Mathf.Abs(dx)));
                    float core = Mathf.Clamp01(1 - d * 3f);
                    float a = Mathf.Clamp01(star * 0.9f + core * core);
                    px[y * size + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        static Texture2D MakeChunk(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            t.SetPixels(px); t.Apply();
            return t;
        }
    }
}
