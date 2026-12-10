// [v0.15.2 JUICE] Asılı görsellerde (vinç sepeti/kancası, zipline makarası) hareket/duruşta sönümlü sallanma.
// YALNIZ GÖRSEL: hedefin MeshRenderer'ı kapatılır, aynı mesh salınan bir çocuk kopyada çizilir. Hedefin kendisi, collider'ları,
// çapaları (Grip, LoadPoint, Basket) ve onu taşıyan oyun mantığı hiç değişmez. Salınım, hedefin dünya ivmesinden türetilir
// (sarkaç dengesi atan(a/g)) → zaten herkeste aynı görünen konumdan çalışır, ağ verisi gerekmez. Kare başı GC yok.
using UnityEngine;

namespace Fener.Visual
{
    [DisallowMultipleComponent]
    public class PendulumSway : MonoBehaviour
    {
        Transform m_Proxy;
        MeshRenderer m_Src;
        float m_MaxDeg = 8f, m_Freq = 0.6f, m_Damp = 0.12f, m_Gain = 1.4f;
        Vector3 m_PrevPos, m_Vel, m_PrevVel;
        bool m_Has;
        float m_P, m_PV, m_R, m_RV; // pitch / roll (derece) + hızları

        /// <summary>Hedefin görselini salınan kopyaya taşır (bir kez). Pivot = hedefin orijini (askı noktası).</summary>
        public static PendulumSway Attach(Transform target, float maxDeg, float freqHz, float damping, float gain)
        {
            if (target == null) return null;
            var ex = target.GetComponent<PendulumSway>();
            if (ex != null) return ex;
            var mr = target.GetComponent<MeshRenderer>();
            var mf = target.GetComponent<MeshFilter>();
            if (mr == null || mf == null || mf.sharedMesh == null) return null;
            var go = new GameObject(target.name + "_Sway");
            go.layer = target.gameObject.layer;
            go.transform.SetParent(target, false);
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var copy = go.AddComponent<MeshRenderer>();
            copy.sharedMaterials = mr.sharedMaterials;
            copy.shadowCastingMode = mr.shadowCastingMode;
            copy.receiveShadows = mr.receiveShadows;
            copy.lightProbeUsage = mr.lightProbeUsage;
            copy.reflectionProbeUsage = mr.reflectionProbeUsage;
            mr.enabled = false;
            var s = target.gameObject.AddComponent<PendulumSway>();
            s.m_Proxy = go.transform; s.m_Src = mr;
            s.m_MaxDeg = maxDeg; s.m_Freq = freqHz; s.m_Damp = damping; s.m_Gain = gain;
            return s;
        }

        /// <summary>Elle dürtme (ör. sepete bir şey düştü): derece/sn cinsinden açısal hız ekler.</summary>
        public void Kick(float pitchVel, float rollVel) { m_PV += pitchVel; m_RV += rollVel; }

        void OnDisable() { m_Has = false; m_P = m_PV = m_R = m_RV = 0f; if (m_Proxy != null) m_Proxy.localRotation = Quaternion.identity; }

        void LateUpdate()
        {
            if (m_Proxy == null) return;
            // başka bir sistem asıl renderer'ı yeniden açtıysa çift çizim olmasın
            if (m_Src != null && m_Src.enabled) m_Src.enabled = false;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 p = transform.position;
            if (!m_Has) { m_Has = true; m_PrevPos = p; m_Vel = m_PrevVel = Vector3.zero; return; }
            Vector3 v = (p - m_PrevPos) / dt; m_PrevPos = p;
            if (v.sqrMagnitude > 900f) v = m_Vel; // ışınlanma
            // FixedUpdate'te kademeli hareket eden kökler için hız yumuşatılır
            m_Vel = Vector3.Lerp(m_Vel, v, 1f - Mathf.Exp(-10f * dt));
            Vector3 a = (m_Vel - m_PrevVel) / dt; m_PrevVel = m_Vel;
            Vector3 la = transform.InverseTransformDirection(a);
            float lim = m_MaxDeg * 1.5f;
            // + pitch: alt uç -Z'ye (ileri ivmede geride kalır); + roll: alt uç +X'e
            float tp = Mathf.Clamp(Mathf.Atan2(la.z * m_Gain, 9.81f) * Mathf.Rad2Deg, -lim, lim);
            float tr = Mathf.Clamp(-Mathf.Atan2(la.x * m_Gain, 9.81f) * Mathf.Rad2Deg, -lim, lim);
            float h = Mathf.Min(dt, 0.04f);
            float w = 2f * Mathf.PI * m_Freq;
            m_PV += (w * w * (tp - m_P) - 2f * m_Damp * w * m_PV) * h; m_P += m_PV * h;
            m_RV += (w * w * (tr - m_R) - 2f * m_Damp * w * m_RV) * h; m_R += m_RV * h;
            if (Mathf.Abs(m_P) > m_MaxDeg) { m_P = Mathf.Sign(m_P) * m_MaxDeg; m_PV *= -0.3f; }
            if (Mathf.Abs(m_R) > m_MaxDeg) { m_R = Mathf.Sign(m_R) * m_MaxDeg; m_RV *= -0.3f; }
            m_Proxy.localRotation = Quaternion.Euler(m_P, 0f, m_R);
        }
    }
}
