// [POLISH] Bağlama duyarlı hedef işareti (her zaman açık, Ayarlar → Kontrol → "Hedef işaretleri"):
// elde değerli eşya → Teslim Sandığı; elde yakıt kabı → fenerin yakıt ağzı; eli boş → en yakın etkin arıza
// (bayılan arkadaş varsa ve Ruh Çanı'nda bekliyorsa → Ruh Çanı). İnce turuncu aşağı üçgen, küçük mesafe yazısı;
// ~1 sn sonra belirir, uzakta küçülür, ilk görünüşte bir kez nabız atar. Yalnızca görüş hattı varsa görünür
// (kameradan hedefe Environment/Default ışını, 0.35 sn histerezis); görüşte ama ekran dışındaysa kenara sıkışır.
using System;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class DestinationMarkerView
    {
        public RectTransform root;
        public Image arrow;
        [Tooltip("[LEFTOVERS] ince ok (chevron) ikinci kolu + ikisini taşıyan kap")] public Image arrow2;
        public RectTransform chevron;
        public Text distance;
        public float edgeMargin = 60f;
        public static readonly Color Orange = new Color(1f, 0.62f, 0.24f, 0.7f); // #FF9E3D, %70

        string m_Key; float m_HeldTime, m_Alpha, m_Pulse;
        bool m_Visible, m_LosRaw = true, m_Los = true; float m_LosTimer, m_LosCheck;

        /// <summary>Önizleme: sabit ekran konumunda göster.</summary>
        public void Demo(Vector2 local, float dist)
        {
            if (root == null) return;
            UIUtil.SetActive(root, true);
            root.anchoredPosition = local;
            if (arrow != null) { arrow.color = Orange; arrow.rectTransform.localScale = Vector3.one * Mathf.Clamp(9f / dist, 0.45f, 1f); }
            if (distance != null) distance.text = UIStrings.F(UIStrings.Meters, Mathf.RoundToInt(dist));
        }

        public delegate bool ProjectFn(Vector3 world, out Vector2 local, out bool behind);

        /// <summary>key: hedef türü (değişince belirme süresi baştan); target null → gizle.</summary>
        public void Step(float dt, string key, Vector3? target, Transform targetRoot, Camera cam, ProjectFn project, Vector2 halfSize)
        {
            if (root == null) return;
            if (key != m_Key) { m_Key = key; m_HeldTime = 0f; m_Visible = false; m_Los = true; m_LosRaw = true; m_LosTimer = 0f; }
            bool want = target.HasValue && cam != null && GameSettings.DestMarkers;
            if (want)
            {
                m_HeldTime += dt;
                // görüş hattı (histerezisli)
                m_LosCheck -= dt;
                if (m_LosCheck <= 0f)
                {
                    m_LosCheck = 0.12f;
                    Vector3 from = cam.transform.position, to = target.Value;
                    Vector3 d = to - from; float dist = d.magnitude;
                    bool clear = true;
                    if (dist > 1.5f && Physics.Raycast(from, d / dist, out var hit, dist - 1.2f, Layers.OcclusionMask, QueryTriggerInteraction.Ignore))
                        clear = targetRoot != null && hit.collider.transform.IsChildOf(targetRoot);
                    if (clear != m_LosRaw) { m_LosRaw = clear; m_LosTimer = 0f; }
                }
                m_LosTimer += dt;
                if (m_LosRaw != m_Los && m_LosTimer >= 0.35f) m_Los = m_LosRaw;
                bool far = (target.Value - cam.transform.position).sqrMagnitude > 3.5f * 3.5f; // hedefin dibindeyken gösterme
                want = m_HeldTime >= 1f && m_Los && far;
            }
            if (want && !m_Visible) m_Pulse = 1f;
            m_Visible = want;
            m_Alpha = Mathf.MoveTowards(m_Alpha, want ? 1f : 0f, dt * (want ? 2.5f : 5f));
            if (m_Alpha <= 0.001f || !target.HasValue || cam == null || project == null) { UIUtil.SetActive(root, false); return; }
            if (!project(target.Value, out var local, out bool behind) || behind) { UIUtil.SetActive(root, false); return; }
            // [LEFTOVERS] yayıncı: kenara sıkışan yönlendirme ve mesafe yazısı yok; yalnız hedef ekrandayken üstünde küçük ince ok
            Vector2 lim = halfSize - new Vector2(edgeMargin * 0.5f, edgeMargin * 0.5f);
            if (Mathf.Abs(local.x) > lim.x || Mathf.Abs(local.y) > lim.y) { UIUtil.SetActive(root, false); return; }
            UIUtil.SetActive(root, true);
            root.anchoredPosition = local;
            float distM = Vector3.Distance(cam.transform.position, target.Value);
            m_Pulse = Mathf.MoveTowards(m_Pulse, 0f, dt * 1.4f);
            float s = Mathf.Clamp(9f / Mathf.Max(1f, distM), 0.5f, 0.9f) * (1f + Mathf.Sin((1f - m_Pulse) * Mathf.PI * 2f) * m_Pulse * 0.2f);
            float bob = Mathf.Sin(Time.unscaledTime * 2.2f) * 2.5f;
            var c = UIColors.A(Orange, Orange.a * m_Alpha * 0.85f);
            var holder = chevron != null ? chevron : (arrow != null ? arrow.rectTransform : null);
            if (holder != null) { holder.localScale = Vector3.one * s; holder.anchoredPosition = new Vector2(0f, 10f + bob); }
            if (arrow != null) arrow.color = c;
            if (arrow2 != null) arrow2.color = c;
            if (distance != null) UIUtil.SetActive(distance, false);
        }
    }

    /// <summary>Yerel oyuncunun elindekine/durumuna göre hedefi seçer.</summary>
    public static class DestinationPicker
    {
        public static Vector3? Pick(PlayerController lp, NightManager nm, out string key, out Transform root)
        {
            key = null; root = null;
            if (lp == null || nm == null || !nm.IsSpawned || nm.Phase != GamePhase.Night) return null;
            if (lp.IsGhost) return null;
            var held = lp.Carry != null ? lp.Carry.HeldItem : null;
            var td = TelegramDirector.Instance;
            // [TELGRAF+OMUZ] elde telgraf anahtarı → enkaz sandığı
            if (held != null && td != null && td.IsTarget(held.NetworkObjectId, out var ht) && ht.Type == TelegramType.WreckChest
                && td.TryGetMarker(lp.transform.position, held, out var kp, out root, out key)) return kp;
            if (held != null)
            {
                if (held.GetComponent<ValuableItem>() != null && DeliveryChest.Instance != null)
                { key = "chest"; root = DeliveryChest.Instance.transform; return root.position + Vector3.up * 1.5f; }
                var fc = held.GetComponent<FuelContainer>();
                if (fc != null && !fc.IsEmpty && nm.Fuel < nm.MaxFuel - 0.5f)
                {
                    key = "fuel";
                    if (FuelIntake.Instance != null) root = FuelIntake.Instance.transform;
                    Vector3 p = Lighthouse.Instance != null ? Lighthouse.Instance.IntakePosition : (root != null ? root.position : nm.LighthousePosition);
                    return p + Vector3.up * 1.5f;
                }
                return null;
            }
            // eli boş: Ruh Çanı'nda bekleyen hayalet varsa önce o, yoksa en yakın etkin arıza
            var bell = ReviveBell.Instance;
            if (bell != null && bell.GhostsInRoomCount > 0) { key = "bell"; root = bell.transform; return root.position + Vector3.up * 1.6f; }
            Breakdown best = null; float bd = float.MaxValue;
            foreach (var b in Breakdown.All)
            {
                if (b == null || !b.IsActive) continue;
                float d = (b.transform.position - lp.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = b; }
            }
            if (best != null) { key = "bd" + best.GetInstanceID(); root = best.transform; return root.position + Vector3.up * 1.6f; }
            // [TELGRAF+OMUZ] arıza yoksa açık telgrafın hedefi (çan, çıkrık, anahtar, martının düşürdüğü eşya)
            if (td != null && td.TryGetMarker(lp.transform.position, null, out var tp, out root, out key)) return tp;
            // [M5] Kör Gece: çalan telsiz / açık SOS enkazı
            if (SosDirector.TryGetMarker(lp.transform.position, out var sp, out key, out root)) return sp;
            return null;
        }
    }
}
