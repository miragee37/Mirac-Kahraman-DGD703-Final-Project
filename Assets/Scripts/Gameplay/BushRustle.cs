// [POLISH] Çalılar içinden geçilebilir ama "yumuşak" tepki verir: yerel oyuncu çalıya girince kısa hışırtı (bush_rustle) ve
// 0.6 sn %15 yavaşlama. Collider yok (NavMesh ve ışın testleri etkilenmez); çalılar statik listeye kaydolur, tek bir örnek
// her 0.1 sn yerel oyuncuya en yakın çalıları yoklar.
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class BushRustle : MonoBehaviour
    {
        [Tooltip("Çalının etkili yarıçapı (m, yatay)")] public float radius = 0.8f;
        [Tooltip("Çalının etkili yüksekliği (m)")] public float height = 1.1f;

        static readonly List<BushRustle> s_All = new List<BushRustle>();
        static int s_Frame = -1;
        static float s_Timer;
        static BushRustle s_Inside;

        void OnEnable() { s_All.Add(this); }
        void OnDisable() { s_All.Remove(this); if (s_Inside == this) s_Inside = null; }

        void Update()
        {
            if (s_Frame == Time.frameCount) return;
            s_Frame = Time.frameCount;
            s_Timer -= Time.deltaTime;
            if (s_Timer > 0f) return;
            s_Timer = 0.1f;
            var lp = PlayerController.Local;
            if (lp == null || lp.IsGhost) { s_Inside = null; return; }
            Vector3 p = lp.transform.position;
            BushRustle hit = null;
            foreach (var b in s_All)
            {
                if (b == null) continue;
                Vector3 c = b.transform.position;
                float s = b.transform.lossyScale.x;
                float rr = b.radius * s + 0.3f;
                float dx = p.x - c.x, dz = p.z - c.z;
                if (dx * dx + dz * dz > rr * rr) continue;
                if (p.y > c.y + b.height * s || p.y < c.y - 0.6f) continue;
                hit = b; break;
            }
            if (hit != null && hit != s_Inside)
            {
                Sfx.Play("bush_rustle", p + Vector3.up * 0.5f, 0.9f);
                lp.TransientSlowUntil = Time.time + 0.6f;
            }
            else if (hit != null) lp.TransientSlowUntil = Mathf.Max(lp.TransientSlowUntil, Time.time + 0.15f);
            s_Inside = hit;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_All.Clear(); s_Frame = -1; s_Inside = null; }
    }
}
