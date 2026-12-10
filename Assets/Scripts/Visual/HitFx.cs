// [v0.15.2 JUICE — birinci şahıs/eşya] Tek seferlik küçük vuruş/iniş parçacıkları: kıvılcım, kıymık (taş/odun), toz pufu.
// Sahnede her tür için TEK kalıcı dünya-uzayı ParticleSystem tutulur ve Emit(EmitParams) ile yayılır:
// her vuruşta GameObject yaratılmaz, kare başı GC yok. Yalnız yerel görsel (ağ durumu değişmez).
// (Kurulum "pop"/kutlama efektleri ayrı: JuiceFx.)
using UnityEngine;

namespace Fener.Visual
{
    public static class HitFx
    {
        public const byte KindDust = 0, KindRock = 1, KindWood = 2, KindSoft = 3, KindMetal = 4;

        // ---------------------------------------------------------------- ayarlanabilir değerler
        public static Color SparkColor = new Color(1f, 0.78f, 0.38f, 1f);
        public static Color StoneChipColor = new Color(0.56f, 0.55f, 0.57f, 1f);
        public static Color WoodChipColor = new Color(0.74f, 0.53f, 0.31f, 1f);
        public static Color DustColor = new Color(0.86f, 0.81f, 0.7f, 0.55f);

        static GameObject s_Root;
        static ParticleSystem s_Sparks, s_Chips, s_Dust;

        static bool Ensure()
        {
            if (s_Root != null && s_Sparks != null && s_Chips != null && s_Dust != null) return true;
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return false;
            if (s_Root != null) Object.Destroy(s_Root);
            s_Root = new GameObject("FX_HitFx");
            s_Root.hideFlags = HideFlags.DontSave;

            // kıvılcım: uzayan parlak çizgiler, yerçekimi, kısa ömür
            s_Sparks = Make("Sparks", ParticlePresets.MatSpark, 96);
            var m = s_Sparks.main; m.gravityModifier = 1.4f;
            var r = s_Sparks.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1.2f;
            Fade(s_Sparks, 0f, 0.6f);
            var sol = s_Sparks.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            // kıymık: dönen küçük parçalar, yere düşer
            s_Chips = Make("Chips", ParticlePresets.MatChunk, 96);
            m = s_Chips.main; m.gravityModifier = 1.7f;
            var rol = s_Chips.rotationOverLifetime; rol.enabled = true; rol.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            sol = s_Chips.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));
            Fade(s_Chips, 0f, 0.75f);

            // toz pufu: yavaş genişleyen yumuşak bulut
            s_Dust = Make("Dust", ParticlePresets.MatSmoke, 128);
            m = s_Dust.main; m.gravityModifier = -0.03f;
            sol = s_Dust.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.6f));
            var lim = s_Dust.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.25f; lim.dampen = 0.25f;
            Fade(s_Dust, 0.08f, 0.45f);
            return true;
        }

        static ParticleSystem Make(string name, string matKey, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(s_Root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startSpeed = 0f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticlePresets.ResolveMaterial(matKey);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            main.loop = true; // emisyon kapalı; sistem hep "oynuyor" kalsın ki Emit edilen parçacıklar simüle edilsin
            ps.Play();
            return ps;
        }

        static void Fade(ParticleSystem ps, float inT, float outT)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(inT > 0f ? 0f : 1f, 0f), new GradientAlphaKey(1f, Mathf.Max(0.01f, inT)), new GradientAlphaKey(1f, outT), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        static Vector3 Spray(Vector3 normal, float cone)
        {
            Vector3 d = normal + Random.insideUnitSphere * cone;
            return d.sqrMagnitude < 1e-4f ? Vector3.up : d.normalized;
        }

        /// <summary>Kıvılcım saçması (yüzey normali yönünde koni).</summary>
        public static void Sparks(Vector3 p, Vector3 normal, int count = 10, float speed = 5f)
        {
            if (!Ensure()) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = p + Random.insideUnitSphere * 0.03f;
                ep.velocity = Spray(normal, 0.9f) * speed * Random.Range(0.5f, 1.2f) + Vector3.up * 1f;
                ep.startSize = Random.Range(0.025f, 0.05f);
                ep.startColor = Color.Lerp(SparkColor, Color.white, Random.value * 0.4f);
                ep.startLifetime = Random.Range(0.18f, 0.42f);
                s_Sparks.Emit(ep, 1);
            }
        }

        /// <summary>Kıymık (taş/odun parçası) saçması.</summary>
        public static void Chips(Vector3 p, Vector3 normal, Color color, int count = 7, float speed = 3.5f)
        {
            if (!Ensure()) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = p + Random.insideUnitSphere * 0.05f;
                ep.velocity = Spray(normal, 1.1f) * speed * Random.Range(0.45f, 1.1f) + Vector3.up * 1.6f;
                ep.startSize = Random.Range(0.035f, 0.08f);
                ep.rotation = Random.Range(0f, 360f);
                ep.startColor = color * Random.Range(0.8f, 1.1f);
                ep.startLifetime = Random.Range(0.5f, 0.9f);
                s_Chips.Emit(ep, 1);
            }
        }

        /// <summary>Toz pufu: noktada küçük bulut; ground=true ise yere paralel halka gibi yayılır.</summary>
        public static void Dust(Vector3 p, float radius = 0.25f, int count = 6, bool ground = false)
        {
            if (!Ensure()) return;
            var ep = new ParticleSystem.EmitParams();
            radius = Mathf.Clamp(radius, 0.08f, 1.2f);
            for (int i = 0; i < count; i++)
            {
                Vector3 dir;
                if (ground) { float a = (i + Random.value * 0.6f) / Mathf.Max(1, count) * Mathf.PI * 2f; dir = new Vector3(Mathf.Cos(a), 0.12f, Mathf.Sin(a)); }
                else dir = Random.onUnitSphere;
                ep.position = p + dir * radius * 0.6f + Vector3.up * 0.03f;
                ep.velocity = dir * Random.Range(0.6f, 1.4f) * (0.6f + radius) + Vector3.up * 0.25f;
                ep.startSize = Random.Range(0.16f, 0.28f) * (0.6f + radius);
                ep.rotation = Random.Range(0f, 360f);
                ep.startColor = DustColor;
                ep.startLifetime = Random.Range(0.45f, 0.8f);
                s_Dust.Emit(ep, 1);
            }
        }

        /// <summary>Alet vuruşu: tür (KindRock/Wood/Soft/Metal/Dust) seçimiyle uygun karışım.</summary>
        public static void ToolImpact(Vector3 p, Vector3 normal, byte kind)
        {
            switch (kind)
            {
                case KindRock: Sparks(p, normal, 12, 5.5f); Chips(p, normal, StoneChipColor, 6); Dust(p, 0.15f, 3); break;
                case KindMetal: Sparks(p, normal, 16, 6f); break;
                case KindWood: Chips(p, normal, WoodChipColor, 9, 3.8f); Dust(p, 0.12f, 2); break;
                case KindSoft: Dust(p, 0.18f, 5); break;
                default: Dust(p, 0.15f, 4); Chips(p, normal, DustColor, 3, 2.5f); break;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Root = null; s_Sparks = s_Chips = s_Dust = null; }
    }
}
