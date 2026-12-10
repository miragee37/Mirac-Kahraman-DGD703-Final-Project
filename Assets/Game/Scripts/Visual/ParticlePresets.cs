// Prosedürel parçacık efektleri: yağmur, deniz serpintisi, baca dumanı, ateş böcekleri, ışın tozu, kırılma, hayalet izi,
// dalga köpüğü, fişek kıvılcımı, değerli eşya parıltısı. Malzemeler ArtLibrary'den (Mat_FX_*) alınır ya da parametre verilir.
using UnityEngine;

namespace Fener.Visual
{
    /// <summary>[TELGRAF+OMUZ] Yıldızcıkları hedefin baş hizasında tutar, süre dolunca siler.</summary>
    public class DizzyStarsFollow : MonoBehaviour
    {
        public Transform target; public float height = 1.95f, until;
        void LateUpdate()
        {
            if (target == null || Time.time > until) { Destroy(gameObject); return; }
            transform.SetPositionAndRotation(target.position + Vector3.up * height, Quaternion.identity);
        }
    }

    public static class ParticlePresets
    {
        public const string MatSmoke = "Mat_FX_Smoke";
        public const string MatSpray = "Mat_FX_Spray";
        public const string MatRain = "Mat_FX_Rain";
        public const string MatSparkle = "Mat_FX_Sparkle";
        public const string MatFirefly = "Mat_FX_Firefly";
        public const string MatDust = "Mat_FX_Dust";
        public const string MatSpark = "Mat_FX_Spark";
        public const string MatChunk = "Mat_FX_Chunk";
        public const string MatGhostTrail = "Mat_FX_GhostTrail";

        /// <summary>Malzeme çözümleyici (ArtLibrary yoksa düz parçacık malzemesi oluşturur).</summary>
        public static Material ResolveMaterial(string key, Material overrideMat = null)
        {
            if (overrideMat != null) return overrideMat;
            var lib = ArtLibrary.Current;
            if (lib != null)
            {
                var m = lib.GetMaterial(key);
                if (m != null) return m;
            }
            var sh = Shader.Find("Fener/Particle");
            return sh != null ? new Material(sh) { name = key + "_Fallback" } : null;
        }

        static ParticleSystem Create(string name, Transform parent, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var main = ps.main;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            return ps;
        }

        static ParticleSystem.MinMaxGradient Grad(Color a, Color b) => new ParticleSystem.MinMaxGradient(a, b);

        static Material s_StarMat;
        /// <summary>[TELGRAF+OMUZ] Beş köşeli yıldız dokusu (çalışma anında üretilir) + parçacık malzemesi.</summary>
        static Material StarMaterial()
        {
            if (s_StarMat != null) return s_StarMat;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "FX_Star", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u) + Mathf.PI * 0.5f;
                    float k = Mathf.Abs(Mathf.Repeat(a * 5f / (Mathf.PI * 2f), 1f) - 0.5f) * 2f; // 0 kol ucu .. 1 kol arası
                    float edge = Mathf.Lerp(0.95f, 0.42f, k);
                    float alpha = Mathf.Clamp01((edge - r) * 14f);
                    byte c = (byte)Mathf.RoundToInt(Mathf.Lerp(255f, 235f, r));
                    px[y * N + x] = new Color32(c, c, c, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            var sh = Shader.Find("Fener/Particle");
            var lib = ArtLibrary.Current;
            var baseMat = lib != null ? lib.GetMaterial(MatSparkle) : null;
            s_StarMat = baseMat != null ? new Material(baseMat) : (sh != null ? new Material(sh) : null);
            if (s_StarMat == null) return null;
            s_StarMat.name = "Mat_FX_DizzyStar";
            if (s_StarMat.HasProperty("_MainTex")) s_StarMat.SetTexture("_MainTex", tex);
            if (s_StarMat.HasProperty("_BaseColor")) s_StarMat.SetColor("_BaseColor", new Color(1.4f, 1.2f, 0.7f, 1f));
            if (s_StarMat.HasProperty("_SrcBlend")) s_StarMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (s_StarMat.HasProperty("_DstBlend")) s_StarMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (s_StarMat.HasProperty("_SoftDistance")) s_StarMat.SetFloat("_SoftDistance", 0.05f);
            s_StarMat.renderQueue = 3000;
            return s_StarMat;
        }

        /// <summary>[TELGRAF+OMUZ] Çizgi film "yıldız gördü": hedefin başı üstünde dönen sarı yıldızcıklar (seconds sonra kendini siler).
        /// Hedefin dönüşünü izlemez (yerde yuvarlanırken de baş hizasında dik kalır).</summary>
        public static ParticleSystem SpawnDizzyStars(Transform follow, float seconds, float height = 1.95f)
        {
            if (follow == null) return null;
            var root = new GameObject("FX_DizzyStars");
            var f = root.AddComponent<DizzyStarsFollow>();
            f.target = follow; f.height = height; f.until = Time.time + seconds;
            root.transform.position = follow.position + Vector3.up * height;
            var ps = Create("Stars", root.transform, StarMaterial(), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 1f; main.startLifetime = 0.9f; main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.18f);
            main.startColor = Grad(new Color(1f, 0.86f, 0.3f, 1f), new Color(1f, 0.95f, 0.6f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 24;
            var em = ps.emission; em.rateOverTime = 9f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.32f; sh.radiusThickness = 0f;
            sh.rotation = new Vector3(90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(5.5f); vel.x = vel.y = vel.z = new ParticleSystem.MinMaxCurve(0f);
            FadeInOut(ps, new Color(1f, 0.88f, 0.4f, 1f), 0.15f, 0.7f);
            ps.Play();
            return ps;
        }

        static void FadeInOut(ParticleSystem ps, Color c, float inT = 0.15f, float outT = 0.6f)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inT), new GradientAlphaKey(1f, outT), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        /// <summary>Yağmur: parent'ın üstünde area x area alana yağar (kameraya bağlamanız önerilir).</summary>
        public static ParticleSystem CreateRain(Transform parent, float area = 40f, float rate = 1800f, Material mat = null)
        {
            var ps = Create("FX_Rain", parent, ResolveMaterial(MatRain, mat), new Vector3(0f, 14f, 0f));
            var main = ps.main;
            main.loop = true; main.duration = 5f; main.startLifetime = 1.1f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(22f, 28f);
            main.startSize3D = true;
            main.startSizeX = 0.03f; main.startSizeY = 0.9f; main.startSizeZ = 0.03f;
            main.startColor = new Color(0.7f, 0.8f, 1f, 0.35f);
            main.maxParticles = 6000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.4f;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(area, area, 1f);
            sh.rotation = new Vector3(90f, 0f, 0f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-3f, -2f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(1f, 1.5f);
            var col = ps.collision; col.enabled = false;
            ps.Play();
            return ps;
        }

        /// <summary>Deniz serpintisi: kıyıda kayalara çarpan beyaz puflar.</summary>
        public static ParticleSystem CreateSeaSpray(Transform parent, float width = 6f, Material mat = null)
        {
            var ps = Create("FX_SeaSpray", parent, ResolveMaterial(MatSpray, mat), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 4f; main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startColor = new Color(0.85f, 0.92f, 1f, 0.55f);
            main.gravityModifier = 0.45f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18, 26, 1, 0.01f), new ParticleSystem.Burst(2.1f, 10, 16, 1, 0.01f) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, 0.3f, 1f);
            sh.rotation = new Vector3(-70f, 0f, 0f);
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
            FadeInOut(ps, Color.white, 0.1f, 0.4f);
            ps.Play();
            return ps;
        }

        /// <summary>Baca dumanı.</summary>
        public static ParticleSystem CreateChimneySmoke(Transform parent, Material mat = null)
        {
            var ps = Create("FX_ChimneySmoke", parent, ResolveMaterial(MatSmoke, mat), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 5f; main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Grad(new Color(0.55f, 0.55f, 0.6f, 0.45f), new Color(0.4f, 0.4f, 0.45f, 0.35f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 5f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.15f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 3.2f));
            var rol = ps.rotationOverLifetime; rol.enabled = true; rol.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.6f, 1.1f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0.2f); vel.z = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            FadeInOut(ps, Color.white, 0.12f, 0.5f);
            ps.Play();
            return ps;
        }

        /// <summary>[M2] Kamp ateşi: alev dilleri + yükselen kor kıvılcımları + ince duman. Hepsi parent ölçeğiyle büyür/küçülür
        /// (scalingMode = Hierarchy) → kod "Flames" objesini ölçekleyerek küçük/normal/büyük ateş yapar, kapatarak söndürür.</summary>
        public static ParticleSystem CreateCampfire(Transform parent, Material flameMat = null, Material smokeMat = null)
        {
            var ps = Create("FX_CampfireFlames", parent, ResolveMaterial(MatSpark, flameMat), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 2f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Grad(new Color(3.2f, 1.1f, 0.25f, 0.9f), new Color(3.6f, 1.9f, 0.5f, 0.9f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 80;
            var em = ps.emission; em.rateOverTime = 34f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.22f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.1f)));
            var rol = ps.rotationOverLifetime; rol.enabled = true; rol.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            FadeInOut(ps, Color.white, 0.1f, 0.55f);
            ps.Play();

            var emb = Create("FX_CampfireEmbers", ps.transform, ResolveMaterial(MatSpark, flameMat), Vector3.zero);
            var em2 = emb.main;
            em2.loop = true; em2.duration = 3f; em2.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            em2.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            em2.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.04f);
            em2.startColor = Grad(new Color(4f, 1.3f, 0.3f, 1f), new Color(4f, 2.2f, 0.6f, 1f));
            em2.simulationSpace = ParticleSystemSimulationSpace.World;
            em2.gravityModifier = -0.05f;
            var ee = emb.emission; ee.rateOverTime = 7f;
            var es = emb.shape; es.shapeType = ParticleSystemShapeType.Cone; es.angle = 18f; es.radius = 0.2f; es.rotation = new Vector3(-90f, 0f, 0f);
            var noise = emb.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.8f;
            FadeInOut(emb, Color.white, 0.05f, 0.6f);
            emb.Play();

            var smoke = Create("FX_CampfireSmoke", ps.transform, ResolveMaterial(MatSmoke, smokeMat), new Vector3(0f, 0.6f, 0f));
            var sm = smoke.main;
            sm.loop = true; sm.duration = 4f; sm.startLifetime = new ParticleSystem.MinMaxCurve(3f, 4.5f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); sm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sm.startColor = Grad(new Color(0.45f, 0.45f, 0.5f, 0.28f), new Color(0.35f, 0.35f, 0.4f, 0.22f));
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            var se = smoke.emission; se.rateOverTime = 3f;
            var ssh = smoke.shape; ssh.shapeType = ParticleSystemShapeType.Cone; ssh.angle = 8f; ssh.radius = 0.12f; ssh.rotation = new Vector3(-90f, 0f, 0f);
            var ssol = smoke.sizeOverLifetime; ssol.enabled = true; ssol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.8f));
            FadeInOut(smoke, Color.white, 0.15f, 0.5f);
            smoke.Play();
            return ps;
        }

        /// <summary>Ateş böcekleri (orman/mezarlık).</summary>
        public static ParticleSystem CreateFireflies(Transform parent, float radius = 10f, int count = 40, Material mat = null)
        {
            var ps = Create("FX_Fireflies", parent, ResolveMaterial(MatFirefly, mat), new Vector3(0f, 1.2f, 0f));
            var main = ps.main;
            main.loop = true; main.duration = 6f; main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = 0.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            main.startColor = Grad(new Color(1f, 0.95f, 0.45f, 1f), new Color(0.7f, 1f, 0.45f, 1f));
            main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = count / 5f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius; sh.scale = new Vector3(1f, 0.25f, 1f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.3f; noise.scrollSpeed = 0.2f;
            FadeInOut(ps, Color.white, 0.25f, 0.7f);
            ps.Play();
            return ps;
        }

        /// <summary>Fener ışınında / lamba odasında süzülen toz.</summary>
        public static ParticleSystem CreateBeamDust(Transform parent, Vector3 boxSize, Material mat = null)
        {
            var ps = Create("FX_Dust", parent, ResolveMaterial(MatDust, mat), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 5f; main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = 0.02f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = new Color(1f, 0.9f, 0.7f, 0.5f);
            main.maxParticles = 200;
            var em = ps.emission; em.rateOverTime = 25f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = boxSize;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.08f; noise.frequency = 0.4f;
            FadeInOut(ps, Color.white, 0.3f, 0.7f);
            ps.Play();
            return ps;
        }

        /// <summary>Eşya kırılma patlaması (tek seferlik, kendini yok eder).</summary>
        public static ParticleSystem SpawnBreakBurst(Vector3 position, Color color, int pieces = 24, Material chunkMat = null, Material puffMat = null)
        {
            var root = new GameObject("FX_BreakBurst");
            root.transform.position = position;
            var ps = Create("Chunks", root.transform, ResolveMaterial(MatChunk, chunkMat), Vector3.zero);
            var main = ps.main;
            main.loop = false; main.duration = 0.2f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Grad(color, color * 0.7f);
            main.gravityModifier = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.None;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)pieces) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.15f;
            var rol = ps.rotationOverLifetime; rol.enabled = true; rol.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            var coll = ps.collision; coll.enabled = true; coll.type = ParticleSystemCollisionType.World; coll.bounce = 0.35f; coll.dampen = 0.3f; coll.quality = ParticleSystemCollisionQuality.Low;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.2f));
            ps.Play();

            var puff = Create("Puff", root.transform, ResolveMaterial(MatSmoke, puffMat), Vector3.zero);
            var pm = puff.main;
            pm.loop = false; pm.duration = 0.2f; pm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f); pm.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            pm.startColor = new Color(0.9f, 0.88f, 0.85f, 0.5f);
            pm.simulationSpace = ParticleSystemSimulationSpace.World;
            var pe = puff.emission; pe.rateOverTime = 0f; pe.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
            var psh = puff.shape; psh.shapeType = ParticleSystemShapeType.Sphere; psh.radius = 0.2f;
            var psol = puff.sizeOverLifetime; psol.enabled = true; psol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
            FadeInOut(puff, Color.white, 0.05f, 0.4f);
            puff.Play();
            Object.Destroy(root, 2.5f);
            return ps;
        }

        /// <summary>Hayalet izi (kuyruk arkasında süzülen parıltılar).</summary>
        public static ParticleSystem CreateGhostTrail(Transform parent, Color color, Material mat = null)
        {
            var ps = Create("FX_GhostTrail", parent, ResolveMaterial(MatGhostTrail, mat), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 3f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = 0.1f; main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 14f; em.rateOverDistance = 6f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.18f;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0f));
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            FadeInOut(ps, Color.white, 0.1f, 0.5f);
            ps.Play();
            return ps;
        }

        /// <summary>Dev dalga köpük şeridi (genişlik boyunca).</summary>
        public static ParticleSystem CreateWaveFoam(Transform parent, float width = 30f, Material mat = null)
        {
            var ps = Create("FX_WaveFoam", parent, ResolveMaterial(MatSpray, mat), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 3f; main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.9f, 0.95f, 1f, 0.7f);
            main.gravityModifier = 0.25f;
            main.maxParticles = 800;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = width * 6f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, 0.5f, 1.5f);
            sh.rotation = new Vector3(-50f, 0f, 0f);
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.7f, 1, 1.5f));
            FadeInOut(ps, Color.white, 0.1f, 0.5f);
            ps.Play();
            return ps;
        }

        /// <summary>İşaret fişeği kıvılcım + duman.</summary>
        public static ParticleSystem CreateFlareSparks(Transform parent, Material sparkMat = null, Material smokeMat = null)
        {
            var ps = Create("FX_FlareSparks", parent, ResolveMaterial(MatSpark, sparkMat), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 2f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = Grad(new Color(4f, 1.2f, 0.6f, 1f), new Color(4f, 2.5f, 1f, 1f));
            main.gravityModifier = 0.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 60f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.02f; sh.rotation = new Vector3(-90f, 0f, 0f);
            ps.Play();

            var smoke = Create("FX_FlareSmoke", ps.transform, ResolveMaterial(MatSmoke, smokeMat), Vector3.zero);
            var sm = smoke.main;
            sm.loop = true; sm.duration = 3f; sm.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); sm.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            sm.startColor = new Color(0.9f, 0.45f, 0.4f, 0.35f);
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            var se = smoke.emission; se.rateOverTime = 8f;
            var ssh = smoke.shape; ssh.shapeType = ParticleSystemShapeType.Cone; ssh.angle = 10f; ssh.radius = 0.05f; ssh.rotation = new Vector3(-90f, 0f, 0f);
            var ssol = smoke.sizeOverLifetime; ssol.enabled = true; ssol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.5f));
            FadeInOut(smoke, Color.white, 0.1f, 0.5f);
            smoke.Play();
            return ps;
        }

        /// <summary>Değerli eşya parıltısı (küçük yıldızlar).</summary>
        public static ParticleSystem CreateSparkle(Transform parent, float radius = 0.35f, Material mat = null)
        {
            var ps = Create("FX_Sparkle", parent, ResolveMaterial(MatSparkle, mat), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 2f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI);
            main.startColor = new Color(2.5f, 2.2f, 1.4f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission; em.rateOverTime = 3f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.3f, 1), new Keyframe(1, 0));
            sol.size = new ParticleSystem.MinMaxCurve(1f, curve);
            ps.Play();
            return ps;
        }

        /// <summary>[POLISH] Boru sızıntısı: flanştan fışkıran ince buhar + aşağı damlayan yakıt damlaları. Kök = sızan ek yeri.</summary>
        public static ParticleSystem CreatePipeLeak(Transform parent, Material smokeMat = null, Material dropMat = null)
        {
            // buhar (öne ve hafif yukarı fısıltılı puflar)
            var ps = Create("FX_PipeSteam", parent, ResolveMaterial(MatSmoke, smokeMat), Vector3.zero);
            var main = ps.main;
            main.loop = true; main.duration = 3f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Grad(new Color(0.92f, 0.92f, 0.9f, 0.5f), new Color(0.8f, 0.82f, 0.85f, 0.35f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            var em = ps.emission; em.rateOverTime = 11f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18f; sh.radius = 0.02f;
            sh.rotation = new Vector3(0f, 180f, 0f); // -Z (dışarı, oyuncuya doğru)
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.4f));
            var rol = ps.rotationOverLifetime; rol.enabled = true; rol.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.5f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            FadeInOut(ps, Color.white, 0.1f, 0.45f);
            ps.Play();
            // damlalar (koyu kehribar yakıt, yerçekimiyle düşer)
            var drip = Create("FX_PipeDrips", ps.transform, ResolveMaterial(MatSpray, dropMat), new Vector3(0f, -0.06f, 0f));
            var dm = drip.main;
            dm.loop = true; dm.duration = 2f; dm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.75f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.15f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.04f);
            dm.startColor = Grad(new Color(0.55f, 0.36f, 0.12f, 0.9f), new Color(0.75f, 0.5f, 0.18f, 0.9f));
            dm.gravityModifier = 1f;
            dm.simulationSpace = ParticleSystemSimulationSpace.World;
            dm.maxParticles = 40;
            var dem = drip.emission; dem.rateOverTime = 5f;
            var dsh = drip.shape; dsh.shapeType = ParticleSystemShapeType.Sphere; dsh.radius = 0.02f;
            var dr = drip.GetComponent<ParticleSystemRenderer>();
            dr.renderMode = ParticleSystemRenderMode.Stretch; dr.velocityScale = 0.06f; dr.lengthScale = 1.4f;
            drip.Play();
            return ps;
        }
    }
}
