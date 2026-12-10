// [M1] Posta gemisinin ufuk görünümü (tüm istemcilerde, yerel): direk feneri (sise rağmen seçilen sıcak bir ışık noktası,
// uzaktayken birkaç piksel kalacak şekilde büyür) + bacadan duman. Gece başında ufukta "gemi geliyor" okunabilsin diye.
using UnityEngine;

namespace Fener.Visual
{
    public class MailShipBeacon : MonoBehaviour
    {
        ParticleSystem m_Glow, m_Smoke;
        Transform m_Mast;
        Material m_GlowMat, m_SmokeMat;
        float m_Seed;
        Fener.Gameplay.Ship m_Ship;

        ParticleSystem m_Smoke2; // [M6] amiral gemisinin ikinci bacası
        bool m_Started;

        /// <summary>[M6] Görsel değiştiyse (amiral gemisi) fener/duman noktalarını yeniden hesapla.</summary>
        public void Relayout() { if (m_Started) Layout(); }

        static Transform Deep(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { if (!c.gameObject.activeInHierarchy) continue; var r = Deep(c, n); if (r != null) return r; }
            return null;
        }

        /// <summary>Gövdenin yerel sınırları (ölçek hariç); BowBeam (52 m ışık konisi) hariç.</summary>
        Bounds HullBounds()
        {
            var b = new Bounds(Vector3.zero, Vector3.zero); bool any = false;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (r == null || r.name == StationAnchors.FlagshipBeamName) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var lb = mf.sharedMesh.bounds;
                Vector3 c = transform.InverseTransformPoint(r.transform.TransformPoint(lb.center));
                Vector3 e = Vector3.Scale(lb.extents, r.transform.lossyScale); e = new Vector3(e.x / Mathf.Max(0.01f, transform.lossyScale.x), e.y / Mathf.Max(0.01f, transform.lossyScale.y), e.z / Mathf.Max(0.01f, transform.lossyScale.z));
                var bb = new Bounds(c, e * 2f);
                if (!any) { b = bb; any = true; } else b.Encapsulate(bb);
            }
            if (!any) b = new Bounds(new Vector3(0f, 3f, 0f), new Vector3(6f, 6f, 18f));
            return b;
        }

        void Layout()
        {
            if (m_Mast == null || m_Smoke == null) return;
            var b = HullBounds();
            // [M6] amiral gemisi: sanatın noktaları (SmokeFore/SmokeAft/MastTop_Main) varsa onlar
            var mastPt = Deep(transform, StationAnchors.FlagshipMastTopNames[1]);
            var smokeF = Deep(transform, StationAnchors.FlagshipSmokeForeName);
            var smokeA = Deep(transform, StationAnchors.FlagshipSmokeAftName);
            m_Mast.localPosition = mastPt != null ? transform.InverseTransformPoint(mastPt.position) + Vector3.up * 0.6f
                : new Vector3(b.center.x, b.max.y + 0.6f, b.center.z + b.extents.z * 0.25f);
            m_Smoke.transform.localPosition = smokeF != null ? transform.InverseTransformPoint(smokeF.position)
                : new Vector3(b.center.x, b.max.y - 0.4f, b.center.z - b.extents.z * 0.1f);
            if (smokeA != null)
            {
                if (m_Smoke2 == null)
                {
                    m_Smoke2 = Instantiate(m_Smoke, transform);
                    m_Smoke2.name = "FX_MailSmoke2";
                    m_Smoke2.Play();
                }
                m_Smoke2.transform.localPosition = transform.InverseTransformPoint(smokeA.position);
            }
        }

        void Start()
        {
            m_Seed = Random.value * 10f;
            m_Mast = new GameObject("FX_MastLight").transform;
            m_Mast.SetParent(transform, false);

            var baseGlow = ParticlePresets.ResolveMaterial(ParticlePresets.MatSparkle);
            if (baseGlow != null)
            {
                m_GlowMat = new Material(baseGlow) { name = "Mat_FX_MastLight" };
                if (m_GlowMat.HasProperty("_SrcBlend")) m_GlowMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                if (m_GlowMat.HasProperty("_DstBlend")) m_GlowMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                if (m_GlowMat.HasProperty("_BaseColor")) m_GlowMat.SetColor("_BaseColor", new Color(2.6f, 1.9f, 1.05f, 1f));
                if (m_GlowMat.HasProperty("_NoFog")) m_GlowMat.SetFloat("_NoFog", 0.9f);
                if (m_GlowMat.HasProperty("_SoftDistance")) m_GlowMat.SetFloat("_SoftDistance", 0.01f);
            }
            m_Glow = MakeSystem("Glow", m_Mast, m_GlowMat);
            var gm = m_Glow.main;
            gm.loop = true; gm.duration = 1f; gm.startLifetime = 0.45f; gm.startSpeed = 0f; gm.maxParticles = 4;
            gm.startColor = new Color(1f, 0.85f, 0.55f, 1f); gm.simulationSpace = ParticleSystemSimulationSpace.Local;
            var ge = m_Glow.emission; ge.rateOverTime = 6f;
            var gs = m_Glow.shape; gs.enabled = false;
            var gc = m_Glow.colorOverLifetime; gc.enabled = true;
            var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            gc.color = grad;
            m_Glow.Play();

            var baseSmoke = ParticlePresets.ResolveMaterial(ParticlePresets.MatSmoke);
            if (baseSmoke != null)
            {
                m_SmokeMat = new Material(baseSmoke) { name = "Mat_FX_ShipSmoke" };
                if (m_SmokeMat.HasProperty("_NoFog")) m_SmokeMat.SetFloat("_NoFog", 0.55f);
                if (m_SmokeMat.HasProperty("_BaseColor")) m_SmokeMat.SetColor("_BaseColor", new Color(0.42f, 0.42f, 0.46f, 0.55f));
            }
            m_Smoke = MakeSystem("Smoke", transform, m_SmokeMat);
            var sm = m_Smoke.main;
            sm.loop = true; sm.duration = 2f; sm.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f); sm.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            sm.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f); sm.maxParticles = 60; sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.startColor = new Color(0.8f, 0.8f, 0.82f, 0.5f);
            var se = m_Smoke.emission; se.rateOverTime = 5f;
            var ss = m_Smoke.shape; ss.shapeType = ParticleSystemShapeType.Cone; ss.angle = 8f; ss.radius = 0.4f; ss.rotation = new Vector3(-90f, 0f, 0f);
            var sz = m_Smoke.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.6f));
            var sc = m_Smoke.colorOverLifetime; sc.enabled = true;
            var g2 = new Gradient(); g2.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.15f), new GradientAlphaKey(0f, 1f) });
            sc.color = g2;
            var vel = m_Smoke.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(0.8f); vel.y = new ParticleSystem.MinMaxCurve(0.3f); vel.z = new ParticleSystem.MinMaxCurve(0.2f);
            m_Smoke.Play();
            m_Started = true;
            Layout();
        }

        static ParticleSystem MakeSystem(string name, Transform parent, Material mat)
        {
            var go = new GameObject("FX_Mail" + name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var main = ps.main; main.playOnAwake = true; main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            return ps;
        }

        void LateUpdate()
        {
            if (m_Glow == null) return;
            if (m_Ship == null) m_Ship = GetComponent<Fener.Gameplay.Ship>();
            if (m_Ship != null && m_Ship.State >= Fener.Gameplay.ShipState.Crashing) { if (m_Glow.isPlaying) m_Glow.Stop(true, ParticleSystemStopBehavior.StopEmitting); return; }
            var cam = Camera.main;
            float dist = cam != null ? Vector3.Distance(cam.transform.position, m_Mast.position) : 100f;
            // uzaktayken ~4–6 piksel kalsın, yakında gerçek bir fener boyunda
            float size = Mathf.Clamp(dist * 0.0075f, 0.9f, 9f) * (0.92f + 0.08f * Mathf.Sin(Time.time * 7.3f + m_Seed));
            var main = m_Glow.main; main.startSize = size / Mathf.Max(0.01f, transform.lossyScale.x);
        }

        void OnDestroy()
        {
            if (m_GlowMat != null) Destroy(m_GlowMat);
            if (m_SmokeMat != null) Destroy(m_SmokeMat);
        }
    }
}
