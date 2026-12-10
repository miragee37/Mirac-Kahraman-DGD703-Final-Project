// [v0.15.2 JUICE] Tek seferlik küçük efektler (kurulum parçası "pop" kıvılcım/toz, kurulum tamam kutlaması) + ölçek "pop" sürücüsü.
// Hepsi yerel/görsel: ağ olaylarına (NetworkVariable değişimi) tepki olarak herkeste ayrı ayrı oynar. Olay başına küçük ayırma,
// kare başı GC yok. Malzemeler ArtLibrary'den (Mat_FX_*) — ParticlePresets ile aynı çözümleyici.
using UnityEngine;

namespace Fener.Visual
{
    public static class JuiceFx
    {
        static ParticleSystem Make(string name, Transform parent, string matKey)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticlePresets.ResolveMaterial(matKey);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var m = ps.main;
            m.playOnAwake = false; m.loop = false; m.duration = 0.2f;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            return ps;
        }

        static void Fade(ParticleSystem ps, float outStart)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, outStart), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        /// <summary>Parça yerine oturdu: turuncu kıvılcım fışkırması + yerden toz halkası.</summary>
        public static void InstallBurst(Vector3 pos, float scale = 1f)
        {
            var root = new GameObject("FX_InstallPop");
            root.transform.position = pos;

            var sp = Make("Sparks", root.transform, ParticlePresets.MatSpark);
            var m = sp.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2.5f * scale, 5.5f * scale);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(4f, 1.6f, 0.5f, 1f), new Color(4f, 2.8f, 1.2f, 1f));
            m.gravityModifier = 1.3f;
            var em = sp.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.RoundToInt(22 * scale)) });
            var sh = sp.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.15f * scale; sh.rotation = new Vector3(-90f, 0f, 0f);
            var sol = sp.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.1f));
            sp.Play();

            var du = Make("Dust", root.transform, ParticlePresets.MatSmoke);
            var dm = du.main;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.8f * scale);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.25f * scale, 0.55f * scale);
            dm.startColor = new Color(0.86f, 0.8f, 0.68f, 0.45f);
            dm.gravityModifier = -0.05f;
            var de = du.emission; de.rateOverTime = 0f; de.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)10) });
            var dsh = du.shape; dsh.shapeType = ParticleSystemShapeType.Circle; dsh.radius = 0.35f * scale; dsh.rotation = new Vector3(-90f, 0f, 0f);
            var dl = du.limitVelocityOverLifetime; dl.enabled = true; dl.limit = 0.4f; dl.dampen = 0.15f;
            var dsol = du.sizeOverLifetime; dsol.enabled = true; dsol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.7f));
            Fade(du, 0.3f);
            du.Play();
            Object.Destroy(root, 2.2f);
        }

        static readonly Color[] s_Confetti =
        {
            new Color(0.85f, 0.25f, 0.22f), new Color(0.96f, 0.74f, 0.20f), new Color(0.20f, 0.42f, 0.78f),
            new Color(0.27f, 0.64f, 0.33f), new Color(0.95f, 0.55f, 0.70f), new Color(0.96f, 0.92f, 0.80f),
        };

        /// <summary>Kurulum tamamlandı: renkli konfeti + sıcak parıltı yıldızları (yukarı fışkırır, yavaş süzülür).</summary>
        public static void Celebrate(Vector3 pos)
        {
            var root = new GameObject("FX_InstallDone");
            root.transform.position = pos;

            var cf = Make("Confetti", root.transform, ParticlePresets.MatChunk);
            var m = cf.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7.5f);
            m.startSize3D = true;
            m.startSizeX = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
            m.startSizeY = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
            m.startSizeZ = new ParticleSystem.MinMaxCurve(0.01f, 0.01f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var grad = new Gradient();
            var keys = new GradientColorKey[s_Confetti.Length > 8 ? 8 : s_Confetti.Length];
            for (int i = 0; i < keys.Length; i++) keys[i] = new GradientColorKey(s_Confetti[i], i / (float)(keys.Length - 1));
            grad.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            grad.mode = GradientMode.Fixed;
            m.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
            m.gravityModifier = 0.55f;
            m.maxParticles = 120;
            var em = cf.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)70) });
            var sh = cf.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 32f; sh.radius = 0.3f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var lv = cf.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 1.6f; lv.dampen = 0.08f; // havada süzülür
            var rol = cf.rotationOverLifetime; rol.enabled = true; rol.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            var noise = cf.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.8f;
            Fade(cf, 0.75f);
            cf.Play();

            var st = Make("Glints", root.transform, ParticlePresets.MatSparkle);
            var sm = st.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 2.4f, 1.2f, 1f), new Color(2.4f, 2.2f, 1.6f, 1f));
            var se = st.emission; se.rateOverTime = 0f; se.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)16), new ParticleSystem.Burst(0.25f, (short)10) });
            var ssh = st.shape; ssh.shapeType = ParticleSystemShapeType.Sphere; ssh.radius = 0.6f;
            var ssol = st.sizeOverLifetime; ssol.enabled = true; ssol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.2f, 1, 0f));
            st.Play();
            Object.Destroy(root, 4f);
        }

        /// <summary>Ölçek "pop" eğrisi: t=0'da küçük, hızla taşar, sönümlü yerine oturur (0..~0.6 sn). t &lt; 0 → 1.</summary>
        public static float PopCurve(float t, float amp = 0.32f)
        {
            if (t < 0f) return 1f;
            return 1f - amp * Mathf.Exp(-8f * t) * Mathf.Cos(t * 21f);
        }
    }
}
