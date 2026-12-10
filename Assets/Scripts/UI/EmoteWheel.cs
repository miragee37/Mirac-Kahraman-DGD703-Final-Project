// [İFADE ÇARKI] Orta fare tuşunu (tekerlek tıkı) basılı tut → kâğıt pusula kartı açılır; fareyi bir dilime doğru it, bırak → ifade oynar.
// Açıkken bakış / sol-sağ tık / tekerlek oyuna gitmez (GameInput.EmoteWheelOpen), hareket sürer. Hayaletken, özçekimde, menüde,
// yere serilmişken açılmaz. Görsel UIBuilder.BuildEmoteWheel'de kurulur; Z/X/C kısayolları aynen çalışır.
using Fener.Core;
using Fener.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public class EmoteWheel : UIWidget
    {
        /// <summary>Dilimler, üstten saat yönünde.</summary>
        public static readonly EmoteType[] Order = { EmoteType.Wave, EmoteType.Point, EmoteType.Dance, EmoteType.Clap, EmoteType.Shrug, EmoteType.Salute };

        [System.Serializable]
        public class Slice
        {
            public RectTransform root;
            public Text label;
            public Text key;
            public Image circle;
        }

        [Header("Builder atar")]
        public RectTransform wheel;
        public CanvasGroup group;
        public Image wedge;
        public RectTransform needle;
        public Slice[] slices;
        [Tooltip("Dilim seçimi için en az fare yolu (piksel)")] public float deadZone = 26f;
        [Tooltip("Sanal imlecin en uzak mesafesi (piksel)")] public float maxRadius = 200f;

        bool m_Open, m_Demo;
        Vector2 m_Cursor;
        int m_Selected = -1, m_LastSelected = -1;
        float m_Show;
        float m_WedgeAngle, m_NeedleAngle;
        float[] m_SliceHot;

        public bool IsOpen => m_Open;

        protected override void OnInit()
        {
            m_SliceHot = new float[slices != null ? slices.Length : 0];
            if (wheel != null) wheel.gameObject.SetActive(false);
            if (group != null) group.alpha = 0f;
        }

        protected override void Update()
        {
            if (!UIClock.Manual) PollInput();
            base.Update();
        }

        void OnDisable()
        {
            if (m_Open) { m_Open = false; GameInput.EmoteWheelOpen = false; }
        }

        static bool CanUse(out PlayerController lp)
        {
            lp = PlayerController.Local;
            if (lp == null || !lp.IsSpawned || lp.IsGhost || lp.Emotes == null) return false;
            if (lp.Ragdoll != null && lp.Ragdoll.IsDown) return false;
            if (PhotoMode.SelfieActive || InputBlocker.IsBlocked) return false;
            return true;
        }

        void PollInput()
        {
            if (m_Demo) return;
            bool can = CanUse(out var lp);
            if (!m_Open)
            {
                if (can && GameInput.WheelButtonPressed) SetOpen(true);
                return;
            }
            if (!can) { SetOpen(false); return; }
            m_Cursor = Vector2.ClampMagnitude(m_Cursor + GameInput.RawMouseDelta, maxRadius);
            m_Selected = m_Cursor.magnitude >= deadZone ? SliceAt(m_Cursor) : -1;
            if (m_Selected != m_LastSelected && m_Selected >= 0) UISound.Tick();
            m_LastSelected = m_Selected;
            if (!GameInput.WheelButtonHeld)
            {
                int sel = m_Selected;
                SetOpen(false);
                if (sel >= 0 && sel < Order.Length) { lp.Emotes.RequestEmote(Order[sel]); UISound.Click(); }
            }
        }

        void SetOpen(bool on)
        {
            EnsureInit();
            m_Open = on;
            GameInput.EmoteWheelOpen = on;
            if (on)
            {
                m_Cursor = Vector2.zero; m_Selected = m_LastSelected = -1;
                if (wheel != null) wheel.gameObject.SetActive(true);
                UISound.Paper();
            }
        }

        int SliceAt(Vector2 v)
        {
            int n = Order.Length;
            float ang = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg; // üstten saat yönünde
            float step = 360f / n;
            return Mathf.FloorToInt(Mathf.Repeat(ang + step * 0.5f, 360f) / step) % n;
        }

        /// <summary>Önizleme: çarkı açık, verilen dilim seçili göster.</summary>
        public void DemoShow(int selected)
        {
            EnsureInit();
            m_Demo = true; m_Open = true; m_Selected = selected;
            float a = selected * 360f / Order.Length;
            m_Cursor = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * 120f;
            if (wheel != null) wheel.gameObject.SetActive(true);
        }

        protected override void Step(float dt)
        {
            if (wheel == null) return;
            m_Show = Mathf.MoveTowards(m_Show, m_Open ? 1f : 0f, dt * (m_Open ? 7f : 9f));
            if (m_Show <= 0f && !m_Open) { if (wheel.gameObject.activeSelf) wheel.gameObject.SetActive(false); return; }
            float e = 1f - (1f - m_Show) * (1f - m_Show);
            if (group != null) group.alpha = e;
            wheel.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, e);

            int n = Order.Length;
            float step = 360f / n;
            float k = 1f - Mathf.Exp(-18f * dt);
            if (wedge != null)
            {
                bool any = m_Selected >= 0;
                if (any) m_WedgeAngle = Mathf.LerpAngle(m_WedgeAngle, m_Selected * step, wedge.color.a > 0.02f ? k : 1f);
                var c = wedge.color; c.a = Mathf.MoveTowards(c.a, any ? 0.42f : 0f, dt * 4f); wedge.color = c;
                wedge.fillAmount = 1f / n;
                wedge.rectTransform.localRotation = Quaternion.Euler(0f, 0f, step * 0.5f - m_WedgeAngle);
            }
            if (needle != null)
            {
                float target = m_Selected >= 0 ? Mathf.Atan2(m_Cursor.x, m_Cursor.y) * Mathf.Rad2Deg : m_NeedleAngle + Mathf.Sin(Time.unscaledTime * 3f) * 0.4f;
                m_NeedleAngle = Mathf.LerpAngle(m_NeedleAngle, target, k);
                needle.localRotation = Quaternion.Euler(0f, 0f, -m_NeedleAngle);
            }
            if (slices == null) return;
            for (int i = 0; i < slices.Length; i++)
            {
                var s = slices[i]; if (s == null) continue;
                bool hot = i == m_Selected;
                m_SliceHot[i] = Mathf.MoveTowards(m_SliceHot[i], hot ? 1f : 0f, dt * (hot ? 6f : 8f));
                float h = m_SliceHot[i];
                if (s.root != null) s.root.localScale = Vector3.one * (1f + 0.1f * h);
                if (s.label != null) s.label.color = Color.Lerp(UIColors.InkSoft, UIColors.StampRedDark, h);
                if (s.circle != null) { s.circle.fillAmount = h; s.circle.enabled = h > 0.01f; }
            }
        }
    }
}
