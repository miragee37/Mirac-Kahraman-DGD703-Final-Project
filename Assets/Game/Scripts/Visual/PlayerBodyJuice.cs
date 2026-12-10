// [v0.15.2 JUICE] Bekçi modelinin (arkadaşın gördüğü karakter) prosedürel canlılık katmanı. PlayerEmotes'un (yürüme sallanması,
// taşıma pozu, emote, oturma, yere serilme) ÜSTÜNE eklenir; onun hedeflerini bozmaz:
//   - her karenin başında (Update) bir önceki karede eklediği ofsetleri GERİ ALIR, PlayerEmotes (LateUpdate, sıra 100) temiz
//     pozdan çalışır, bu bileşen (LateUpdate, sıra 150) yeni ofsetleri ekler → birikme/kayma yok.
// Eklenenler: adım atan botlar (hıza bağlı adım + kaldırma), koşuda daha geniş kol salınımı + eldiven dönüşü, gövde öne eğilme
// (koşu + ivme), ağır yükte eğilme/titreme, havada toplanan ayaklar + kalkan kollar, zıplama/inişte squash-stretch (görsel kök ölçeği,
// ayak tabanı pivot), dönüşte gövde gecikmesi + sönümlü geri salınım (follow-through), boşta nefes alma.
// Ağ: yeni NetworkVariable YOK. Hız/zemin/taşıma/emote durumu PlayerController'ın zaten herkeste türettiği değerlerden okunur.
// Kare başı GC yok. Hayalet / yere serilmiş / oturmuşken ofsetler yumuşakça sıfırlanır (PlayerEmotes kendi pozunu yapar).
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Visual
{
    [DefaultExecutionOrder(150)]
    public class PlayerBodyJuice : MonoBehaviour
    {
        PlayerController m_C;
        PlayerEmotes m_E;
        Transform m_Vis, m_Body, m_Head, m_HL, m_HR, m_FL, m_FR;
        Vector3 m_VisScale0 = Vector3.one, m_BodyScale0 = Vector3.one;
        bool m_Ready;

        // bir önceki karede eklenen ofsetler (Update'te geri alınır)
        Vector3 m_ABodyP, m_AHLP, m_AHRP, m_AFLP, m_AFRP;
        Quaternion m_ABodyR = Quaternion.identity, m_AHeadR = Quaternion.identity, m_AHLR = Quaternion.identity, m_AHRR = Quaternion.identity,
                   m_AFLR = Quaternion.identity, m_AFRR = Quaternion.identity;
        bool m_Applied;

        float m_Phase;             // PlayerEmotes'un yürüme fazıyla aynı formül → kollar ve ayaklar senkron
        float m_W, m_ArmW, m_Air, m_Idle, m_Heavy, m_Carry2;
        float m_Sq, m_SqV;         // squash-stretch yayı (+ = dikine uzama)
        bool m_WasGrounded = true; float m_AirT, m_MinVy;
        float m_PrevYaw; bool m_HasYaw; float m_YawRate;
        float m_Lag, m_LagV;       // dönüş gecikmesi (derece, yaylı)
        Vector3 m_PrevVel; float m_AccF, m_AccR; // yerel ivme (ileri/sağ, yumuşatılmış)
        float m_Seed;

        void Awake()
        {
            m_C = GetComponent<PlayerController>();
            m_E = GetComponent<PlayerEmotes>();
            m_Vis = transform.Find("Visual");
            if (m_Vis != null)
            {
                m_Body = m_Vis.Find("Body"); m_Head = m_Vis.Find("Head");
                m_HL = m_Vis.Find("HandL"); m_HR = m_Vis.Find("HandR");
                m_FL = m_Vis.Find("FootL"); m_FR = m_Vis.Find("FootR");
                m_VisScale0 = m_Vis.localScale;
                if (m_Body != null) m_BodyScale0 = m_Body.localScale;
            }
            m_Ready = m_C != null && m_Vis != null && m_Body != null;
            m_Seed = (GetInstanceID() & 1023) * 0.37f;
        }

        void OnDisable() { Undo(); if (m_Ready) { m_Vis.localScale = m_VisScale0; m_Body.localScale = m_BodyScale0; } }

        void Update() { Undo(); }

        void Undo()
        {
            if (!m_Applied) return;
            m_Applied = false;
            if (m_Body) { m_Body.localPosition -= m_ABodyP; m_Body.localRotation = m_Body.localRotation * Quaternion.Inverse(m_ABodyR); }
            if (m_Head) m_Head.localRotation = m_Head.localRotation * Quaternion.Inverse(m_AHeadR);
            if (m_HL) { m_HL.localPosition -= m_AHLP; m_HL.localRotation = m_HL.localRotation * Quaternion.Inverse(m_AHLR); }
            if (m_HR) { m_HR.localPosition -= m_AHRP; m_HR.localRotation = m_HR.localRotation * Quaternion.Inverse(m_AHRR); }
            if (m_FL) { m_FL.localPosition -= m_AFLP; m_FL.localRotation = m_FL.localRotation * Quaternion.Inverse(m_AFLR); }
            if (m_FR) { m_FR.localPosition -= m_AFRP; m_FR.localRotation = m_FR.localRotation * Quaternion.Inverse(m_AFRR); }
        }

        void LateUpdate()
        {
            Undo(); // güvenlik: Update atlandıysa çift ekleme olmasın
            if (!m_Ready || !m_C.IsSpawned) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (!m_Vis.gameObject.activeInHierarchy) { m_Sq = m_SqV = 0f; m_Vis.localScale = m_VisScale0; return; }

            var b = GameBalance.Current;
            bool ghost = m_C.IsGhost;
            bool down = m_C.Ragdoll != null && m_C.Ragdoll.IsDown;
            bool seated = m_C.IsSeated;
            var emote = m_E != null ? m_E.CurrentEmote : EmoteType.None;
            var carry = m_C.Carry;
            var held = carry != null ? carry.HeldItem : null;
            bool carrying = held != null;
            bool handHeld = carrying && HeldItemView.IsHandHeld(held);
            bool grounded = m_C.IsGrounded;
            Vector3 vel = m_C.Velocity;
            float speed = m_C.PlanarSpeed;
            float t = Time.time;

            // ---- faz (PlayerEmotes ile birebir aynı formül: kol salınımı ile adımlar aynı ritimde)
            if (grounded) m_Phase += dt * Mathf.Lerp(0f, 9f, Mathf.Clamp01(speed / 6f) + 0.15f) * (speed > 0.3f ? 1f : 0f);
            float s = Mathf.Sin(m_Phase), c = Mathf.Cos(m_Phase);

            // ---- ağırlıklar
            bool locoOk = !ghost && !down && !seated;
            m_W = Mathf.MoveTowards(m_W, locoOk ? 1f : 0f, dt * 4f);
            m_ArmW = Mathf.MoveTowards(m_ArmW, locoOk && emote == EmoteType.None ? 1f : 0f, dt * 5f);
            float walk01 = Mathf.Clamp01(speed / Mathf.Max(0.1f, b.walkSpeed));
            float run01 = Mathf.Clamp01((speed - b.walkSpeed) / Mathf.Max(0.1f, b.sprintSpeed - b.walkSpeed));
            if (m_C.IsCrouching) { walk01 *= 0.6f; run01 = 0f; }
            m_Air = Mathf.MoveTowards(m_Air, !grounded && locoOk && m_AirT > 0.08f ? 1f : 0f, dt * (grounded ? 10f : 5f));
            m_Idle = Mathf.MoveTowards(m_Idle, speed < 0.4f && !down && !ghost ? 1f : 0f, dt * 2f);
            bool heavy = carrying && !handHeld && (held.RequiresTwo || held.Mass >= 8f);
            m_Heavy = Mathf.MoveTowards(m_Heavy, heavy && locoOk ? 1f : 0f, dt * 3f);
            m_Carry2 = Mathf.MoveTowards(m_Carry2, carrying && !handHeld && locoOk ? 1f : 0f, dt * 4f);

            // ---- ivme (yerel, yumuşatılmış) ve dönüş hızı
            Vector3 flat = new Vector3(vel.x, 0f, vel.z);
            Vector3 acc = (flat - m_PrevVel) / dt; m_PrevVel = flat;
            if (acc.sqrMagnitude > 2500f) acc = Vector3.zero; // ışınlanma / ani düzeltme
            float af = Vector3.Dot(acc, transform.forward), ar = Vector3.Dot(acc, transform.right);
            float ka = 1f - Mathf.Exp(-6f * dt);
            m_AccF = Mathf.Lerp(m_AccF, af, ka); m_AccR = Mathf.Lerp(m_AccR, ar, ka);
            float yaw = transform.eulerAngles.y;
            float yr = m_HasYaw ? Mathf.DeltaAngle(m_PrevYaw, yaw) / dt : 0f;
            m_PrevYaw = yaw; m_HasYaw = true;
            if (Mathf.Abs(yr) > 1500f) yr = 0f; // ışınlanma / anlık çevirme
            m_YawRate = Mathf.Lerp(m_YawRate, yr, 1f - Mathf.Exp(-10f * dt));
            // gecikme yayı: gövde dönüşün gerisinde kalır, durunca hafifçe öteye sallanıp oturur
            float lagTarget = Mathf.Clamp(-m_YawRate * 0.045f, -14f, 14f) * m_W;
            float w0 = 2f * Mathf.PI * 2.6f;
            m_LagV += (w0 * w0 * (lagTarget - m_Lag) - 2f * 0.32f * w0 * m_LagV) * Mathf.Min(dt, 0.05f);
            m_Lag += m_LagV * Mathf.Min(dt, 0.05f);
            m_Lag = Mathf.Clamp(m_Lag, -20f, 20f);

            // ---- zıplama / iniş (squash-stretch)
            float vy = vel.y;
            if (!grounded) { m_AirT += dt; m_MinVy = Mathf.Min(m_MinVy, vy); }
            if (grounded && !m_WasGrounded && m_AirT > 0.12f && locoOk)
            {
                float impact = Mathf.Clamp01(-m_MinVy / 10f);
                m_SqV -= 2.2f + 5.5f * impact; // iniş: basık
            }
            if (!grounded && m_WasGrounded && vy > 1.5f && locoOk) m_SqV += 2.6f; // kalkış: uzama
            if (grounded) { m_AirT = 0f; m_MinVy = 0f; }
            m_WasGrounded = grounded;
            float sqTarget = !grounded && locoOk ? Mathf.Clamp(Mathf.Abs(vy) * 0.01f, 0f, 0.07f) : 0f;
            float ws = 2f * Mathf.PI * 4.2f;
            float sdt = Mathf.Min(dt, 0.05f);
            m_SqV += (ws * ws * (sqTarget - m_Sq) - 2f * 0.28f * ws * m_SqV) * sdt;
            m_Sq += m_SqV * sdt;
            if (m_Sq > 0.2f) { m_Sq = 0.2f; if (m_SqV > 0f) m_SqV = 0f; }
            if (m_Sq < -0.22f) { m_Sq = -0.22f; if (m_SqV < 0f) m_SqV = 0f; }
            float sq = m_Sq * m_W;
            float xz = 1f - sq * 0.55f;
            m_Vis.localScale = new Vector3(m_VisScale0.x * xz, m_VisScale0.y * (1f + sq), m_VisScale0.z * xz);

            // ---- nefes (boşta; oturunca da)
            float br = Mathf.Sin(t * 2.2f + m_Seed);
            float breathW = m_Idle * (down || ghost ? 0f : 1f);
            m_Body.localScale = new Vector3(m_BodyScale0.x * (1f + 0.014f * br * breathW), m_BodyScale0.y * (1f + 0.009f * br * breathW), m_BodyScale0.z * (1f + 0.014f * br * breathW));

            // =============================================================== ofsetler
            // Gövde: koşu + ivme eğilmesi, ağır yük, dönüşte yatma + gecikme
            float lean = (run01 * 7f + Mathf.Clamp(m_AccF * 0.8f, -6f, 8f) + m_Heavy * 9f + m_Carry2 * 2f) * m_W;
            float roll = -Mathf.Clamp(m_YawRate * speed * 0.0035f, -7f, 7f) * m_W - Mathf.Clamp(m_AccR * 0.5f, -4f, 4f) * m_W;
            Quaternion bodyR = Quaternion.Euler(lean, m_Lag * 0.75f, roll);
            Vector3 bodyP = new Vector3(0f, br * 0.006f * breathW - m_Heavy * 0.03f * m_W, 0f);
            if (m_Heavy > 0.01f && held != null && held.IsSoloHeavyLift) bodyP.y += Mathf.Sin(t * 29f) * 0.006f * m_Heavy; // tek başına ağır: zorlanma titremesi

            // Kafa: dönüşe önden girer (gövdenin tersine), nefeste hafif kalkar, koşuda ileri bakar
            Quaternion headR = Quaternion.Euler(-br * 1.3f * breathW - lean * 0.35f, -m_Lag * 0.45f, 0f);

            // Eller
            Vector3 hlP = Vector3.zero, hrP = Vector3.zero;
            Quaternion hlR = Quaternion.identity, hrR = Quaternion.identity;
            float aw = m_ArmW;
            bool freeL = !carrying || handHeld, freeR = !carrying;
            if (aw > 0.001f)
            {
                // koşuda daha geniş salınım + eldiven dönüşü + dirsek içe
                float sw = 0.1f * run01;
                float rotA = 20f * walk01 + 14f * run01;
                if (freeL) { hlP += new Vector3(0.04f * run01, 0.06f * run01, s * sw) * aw; hlR = Quaternion.Euler(-s * rotA * aw, 0f, 0f); }
                if (freeR) { hrP += new Vector3(-0.04f * run01, 0.06f * run01, -s * sw) * aw; hrR = Quaternion.Euler(s * rotA * aw, 0f, 0f); }
                // havada kollar kalkar (denge)
                if (freeL) hlP += new Vector3(-0.08f, 0.2f, 0.02f) * m_Air * aw;
                if (freeR) hrP += new Vector3(0.08f, 0.2f, 0.02f) * m_Air * aw;
                // iki elle taşıma: adımla zıplayan yük, ağırsa kollar aşağı
                if (m_Carry2 > 0.01f)
                {
                    float bob = Mathf.Abs(c) * 0.028f * walk01 * m_Carry2;
                    Vector3 cp = new Vector3(0f, bob - 0.08f * m_Heavy, 0.03f * m_Heavy);
                    hlP += cp * aw; hrP += cp * aw;
                    if (held != null && held.IsSoloHeavyLift) { float tr = Mathf.Sin(t * 33f) * 0.007f * m_Heavy; hlP.y += tr; hrP.y -= tr; }
                }
                // boşta: nefesle eller hafif kalkıp iner
                hlP.y += br * 0.008f * breathW; if (freeR) hrP.y += br * 0.008f * breathW;
            }
            // follow-through: eller gövdeden biraz daha fazla geride kalır (gövde merkezi etrafında yatay dönüş)
            if (m_HL != null && Mathf.Abs(m_Lag) > 0.01f)
            {
                float k = (carrying && !handHeld ? 0.4f : 1.1f) * m_W;
                Quaternion q = Quaternion.Euler(0f, m_Lag * k, 0f);
                Vector3 pl = m_HL.localPosition, pr = m_HR != null ? m_HR.localPosition : Vector3.zero;
                Vector3 pivot = new Vector3(0f, pl.y, 0f);
                hlP += (q * (pl - pivot) + pivot) - pl;
                if (m_HR != null) { pivot.y = pr.y; hrP += (q * (pr - pivot) + pivot) - pr; }
            }

            // Ayaklar: adım (ileri-geri) + kaldırma + burun eğimi; havada toplanır
            Vector3 flP = Vector3.zero, frP = Vector3.zero;
            Quaternion flR = Quaternion.identity, frR = Quaternion.identity;
            if (m_W > 0.001f)
            {
                float g = grounded ? 1f : 0f;
                float step = (0.12f * walk01 + 0.07f * run01) * m_W * g * (1f - m_Air);
                float lift = (0.06f * walk01 + 0.06f * run01) * m_W * g * (1f - m_Air);
                if (m_Heavy > 0.01f) { step *= 1f - 0.35f * m_Heavy; lift *= 1f - 0.3f * m_Heavy; } // ağır yükte kısa adım
                float liftL = Mathf.Max(0f, -c), liftR = Mathf.Max(0f, c);
                flP = new Vector3(0f, liftL * lift, -s * step);
                frP = new Vector3(0f, liftR * lift, s * step);
                flR = Quaternion.Euler(-liftL * 25f * walk01 * m_W * g + s * 10f * walk01 * m_W * g, 0f, 0f);
                frR = Quaternion.Euler(-liftR * 25f * walk01 * m_W * g - s * 10f * walk01 * m_W * g, 0f, 0f);
                // havada: bir ayak önde yukarıda, diğeri geride (karikatür zıplama)
                flP += new Vector3(0.02f, 0.13f, 0.07f) * m_Air * m_W;
                frP += new Vector3(-0.02f, 0.05f, -0.07f) * m_Air * m_W;
                flR *= Quaternion.Euler(-25f * m_Air * m_W, 0f, 0f);
                frR *= Quaternion.Euler(18f * m_Air * m_W, 0f, 0f);
                // inişte basıklıkla botlar hafif yana açılır
                if (sq < 0f) { flP.x += sq * 0.18f; frP.x -= sq * 0.18f; }
            }

            // ---- uygula
            Apply(m_Body, bodyP, bodyR, ref m_ABodyP, ref m_ABodyR);
            if (m_Head) { m_Head.localRotation = m_Head.localRotation * headR; m_AHeadR = headR; }
            Apply(m_HL, hlP, hlR, ref m_AHLP, ref m_AHLR);
            Apply(m_HR, hrP, hrR, ref m_AHRP, ref m_AHRR);
            Apply(m_FL, flP, flR, ref m_AFLP, ref m_AFLR);
            Apply(m_FR, frP, frR, ref m_AFRP, ref m_AFRR);
            m_Applied = true;
        }

        static void Apply(Transform tr, Vector3 p, Quaternion r, ref Vector3 ap, ref Quaternion ar)
        {
            if (tr == null) { ap = Vector3.zero; ar = Quaternion.identity; return; }
            tr.localPosition += p;
            tr.localRotation = tr.localRotation * r;
            ap = p; ar = r;
        }
    }
}
