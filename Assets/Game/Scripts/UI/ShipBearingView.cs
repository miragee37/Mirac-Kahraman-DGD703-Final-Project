// [M1] Posta gemisi yön işareti: ufuk hizasında küçük kâğıt etiket (mürekkep gemi silueti + "Posta gemisi 04:25") ve gemiye dönen ok.
// Gemi görüşteyse gemi üstünde (ok aşağı), değilse ekranın üst bandında sağ/sol kenara yaslanır, ok gemiye doğru döner.
// Kalabalık yapmasın diye yalnızca gerektiğinde görünür: duyurudan sonra ~10 sn ve son yaklaşmada (son 4 dk).
// [v0.10.1] Yayıncı "‹ 04:25"i anlayamadı → okunur etiket: gemi ikonu + "Posta gemisi" yazısı, büyük ok, koyu gökte kâğıt zemin.
using System;
using Fener.Core;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class ShipBearingView
    {
        public RectTransform root;
        public RectTransform chevron;
        public Image armL, armR;
        public Text label;
        [Tooltip("[v0.10.1] kâğıt etiket zemini ve gemi ikonu")] public Image tag, icon;
        [Tooltip("Etiketin yarı genişliği + ok boşluğu (kenar okunun yatay konumu)")] public float chevronOffset = 140f;
        public float edgeMargin = 170f;
        [Tooltip("Son yaklaşmada sürekli görünür (sn)")] public float finalSeconds = 240f;
        [Tooltip("Duyurudan sonra görünür kalma (sn)")] public float noticeSeconds = 10f;
        public static readonly Color Ink = new Color(0.96f, 0.92f, 0.82f, 0.95f); // ok: kâğıt rengi, mürekkep gölgeli (koyu gökte okunur)

        public const float BandY = 0.16f;
        float m_Alpha, m_NoticeTimer;
        Vector2 m_Pos; bool m_HasPos;
        Color m_TagColor = Color.white, m_IconColor = Color.white; bool m_ColorsCached;

        /// <summary>Bir duyuru geldi: işaret kısa süre görünsün.</summary>
        public void Nudge() { m_NoticeTimer = noticeSeconds; }

        /// <summary>Etiket metni: "Posta gemisi 04:25" / "Mail ship 04:25".</summary>
        public static string Text(string time) => Loc.F("hud.mailShipEta", time);

        /// <summary>Önizleme: sabit konumda göster. side: 0 = gemi görüşte (aşağı ok), -1/1 = kenar.</summary>
        public void Demo(Vector2 local, string time, int side)
        {
            if (root == null) return;
            UIUtil.SetActive(root, true);
            root.anchoredPosition = local;
            SetSide(side);
            SetAlpha(1f);
            if (label != null) label.text = Text(time);
        }

        void SetSide(int side)
        {
            if (chevron == null) return;
            chevron.localRotation = Quaternion.Euler(0f, 0f, side == 0 ? 0f : (side < 0 ? -90f : 90f));
            chevron.anchoredPosition = side == 0 ? new Vector2(0f, -36f) : new Vector2(side * chevronOffset, 0f);
        }

        void SetAlpha(float a)
        {
            if (!m_ColorsCached)
            {
                if (tag != null) m_TagColor = tag.color;
                if (icon != null) m_IconColor = icon.color;
                m_ColorsCached = true;
            }
            if (armL != null) { var c = Ink; c.a *= a; armL.color = c; }
            if (armR != null) { var c = Ink; c.a *= a; armR.color = c; }
            if (tag != null) { var c = m_TagColor; c.a *= a; tag.color = c; }
            if (icon != null) { var c = m_IconColor; c.a *= a; icon.color = c; }
            if (label != null) { var c = label.color; c.a = a; label.color = c; }
        }

        public delegate bool ProjectFn(Vector3 world, out Vector2 local, out bool behind);

        public void Step(float dt, bool allowed, Camera cam, ProjectFn project, Vector2 half)
        {
            if (root == null) return;
            m_NoticeTimer = Mathf.Max(0f, m_NoticeTimer - dt);
            var nm = NightManager.Instance;
            Ship ship = null;
            if (allowed && nm != null && nm.IsSpawned && nm.IsNight)
                foreach (var s in Ship.All)
                    if (s != null && s.IsSpawned && s.IsMail && s.State == ShipState.Sailing && (ship == null || s.EtaSeconds < ship.EtaSeconds)) ship = s;
            float eta = ship != null ? ship.EtaSeconds : 0f;
            bool want = ship != null && cam != null && GameSettings.DestMarkers && (m_NoticeTimer > 0f || eta <= finalSeconds);
            m_Alpha = Mathf.MoveTowards(m_Alpha, want ? 1f : 0f, dt * 2.5f);
            if (m_Alpha <= 0.001f) { UIUtil.SetActive(root, false); m_HasPos = false; return; }
            UIUtil.SetActive(root, true);
            if (ship == null || cam == null) { SetAlpha(m_Alpha); return; }

            Vector3 mast = ship.transform.position + Vector3.up * 14f;
            int side = 0; Vector2 target;
            bool ok = project(mast, out var local, out bool behind);
            float topY = half.y * BandY; // ufuk bandı: hedef notu / talimat fişi / bildirimlerin altında
            if (ok && !behind && Mathf.Abs(local.x) < half.x - edgeMargin && local.y < half.y - 60f && local.y > -half.y + 60f)
                target = new Vector2(local.x, Mathf.Min(local.y + 50f, half.y - 70f));
            else
            {
                Vector3 to = ship.transform.position - cam.transform.position; to.y = 0f;
                Vector3 right = cam.transform.right; right.y = 0f;
                side = Vector3.Dot(to, right) >= 0f ? 1 : -1;
                target = new Vector2(side * (half.x - edgeMargin), topY);
            }
            m_Pos = m_HasPos ? Vector2.Lerp(m_Pos, target, 1f - Mathf.Exp(-12f * dt)) : target; m_HasPos = true;
            root.anchoredPosition = m_Pos;
            SetSide(side);
            if (label != null)
            {
                float pe = ship.PassElapsed;
                label.text = Text(eta < 60f ? $"0:{Mathf.CeilToInt(eta):00}" : NightManager.ClockTextForHour(pe >= 0f ? nm.HourForElapsed(pe) : nm.MailHour));
            }
            SetAlpha(m_Alpha);
        }
    }
}
