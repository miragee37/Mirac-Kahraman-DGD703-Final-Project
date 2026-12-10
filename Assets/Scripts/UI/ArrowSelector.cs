// Mürekkep oklu seçici: "◄ 1920 × 1080 ►". Açılır liste yerine (varsayılan Unity Dropdown görünümünden kaçınmak için).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fener.UI
{
    public class ArrowSelector : UIWidget
    {
        public Button left;
        public Button right;
        public Text value;
        [Tooltip("Uçlarda başa sarsın mı?")] public bool wrap = true;

        readonly List<string> m_Options = new List<string>();
        int m_Index;
        public int Index => m_Index;
        public int Count => m_Options.Count;
        public event Action<int> OnChanged;

        protected override void OnInit()
        {
            if (left != null) { left.transition = Selectable.Transition.None; left.onClick.AddListener(() => Move(-1)); AddHover(left); }
            if (right != null) { right.transition = Selectable.Transition.None; right.onClick.AddListener(() => Move(1)); AddHover(right); }
        }

        static void AddHover(Button b)
        {
            var t = b.gameObject.GetComponent<EventTrigger>() ?? b.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { b.transform.localScale = Vector3.one * 1.18f; UISound.Hover(); });
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => b.transform.localScale = Vector3.one);
            t.triggers.Add(enter); t.triggers.Add(exit);
        }

        public void SetOptions(IList<string> options, int index)
        {
            EnsureInit();
            m_Options.Clear();
            if (options != null) m_Options.AddRange(options);
            m_Index = Mathf.Clamp(index, 0, Mathf.Max(0, m_Options.Count - 1));
            Refresh();
        }

        public void SetIndex(int i, bool notify = false)
        {
            EnsureInit();
            if (m_Options.Count == 0) return;
            m_Index = Mathf.Clamp(i, 0, m_Options.Count - 1);
            Refresh();
            if (notify) OnChanged?.Invoke(m_Index);
        }

        void Move(int d)
        {
            if (m_Options.Count == 0) return;
            int n = m_Index + d;
            if (wrap) n = (n + m_Options.Count) % m_Options.Count; else n = Mathf.Clamp(n, 0, m_Options.Count - 1);
            if (n == m_Index) return;
            m_Index = n;
            UISound.Click();
            Refresh();
            OnChanged?.Invoke(m_Index);
        }

        void Refresh()
        {
            if (value != null) value.text = m_Options.Count > 0 ? m_Options[m_Index] : "—";
            bool many = m_Options.Count > 1;
            if (left != null) left.interactable = many && (wrap || m_Index > 0);
            if (right != null) right.interactable = many && (wrap || m_Index < m_Options.Count - 1);
            if (left != null) { var g = left.targetGraphic; if (g != null) UIUtil.SetAlpha(g, left.interactable ? 0.9f : 0.25f); }
            if (right != null) { var g = right.targetGraphic; if (g != null) UIUtil.SetAlpha(g, right.interactable ? 0.9f : 0.25f); }
        }
    }
}
