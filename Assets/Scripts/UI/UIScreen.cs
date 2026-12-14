// Açılıp kapanan arayüz ekranı tabanı (dükkân, mola, ayarlar...). Açıkken oyun girdisini keser ve imleci serbest bırakır.
// Kök tam ekrandır (isteğe bağlı koyu perde); kâğıt panel kapanıp gizlenince kök de kapanır.
using System;
using Fener.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public abstract class UIScreen : UIWidget
    {
        [Tooltip("Ekranın kâğıt paneli (geliş/gidiş animasyonu)")] public PaperPanel panel;
        [Tooltip("Arkadaki yarı saydam lacivert perde (isteğe bağlı)")] public Image backdrop;
        [Tooltip("Perdenin açıkken opaklığı")] [Range(0f, 1f)] public float backdropAlpha = 0.45f;
        [Tooltip("Açıkken oyun girdisini kes ve imleci serbest bırak")] public bool blocksInput = true;

        bool m_Open;
        float m_Back;
        public bool IsOpen => m_Open;
        public event Action OnClosed;

        public void Open()
        {
            EnsureInit();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            bool was = m_Open;
            m_Open = true;
            if (Application.isPlaying) transform.SetAsLastSibling();
            if (panel != null) panel.Show();
            if (blocksInput && Application.isPlaying) InputBlocker.Add(this);
            if (!was) { PlayOpenFx(); OnOpened(); }
        }

        public void Close()
        {
            if (!m_Open) return;
            m_Open = false;
            PlayCloseFx(); // [UI/UX] DOTween close effect (faster than opening); OnDisable snaps back for the next open
            if (panel != null) panel.Hide();
            if (Application.isPlaying) InputBlocker.Remove(this);
            OnClosedInternal();
            OnClosed?.Invoke();
        }

        /// <summary>Önizleme: animasyonsuz açık göster.</summary>
        public void OpenImmediate()
        {
            Open();
            CompleteOpenFx();
            if (panel != null) panel.SetShown(true);
            m_Back = 1f; ApplyBackdrop();
        }

        // [UI/UX] Optional DOTween open effects on the screen root (PanelPopIn / PanelSlideIn).
        void PlayOpenFx()
        {
            if (!Application.isPlaying) return;
            if (TryGetComponent(out PanelPopIn pop)) pop.Play();
            if (TryGetComponent(out PanelSlideIn slide)) slide.Play();
        }

        void PlayCloseFx()
        {
            if (!Application.isPlaying) { CompleteOpenFx(); return; }
            if (TryGetComponent(out PanelPopIn pop)) pop.PlayOut();
            if (TryGetComponent(out PanelSlideIn slide)) slide.PlayOut();
        }

        void CompleteOpenFx()
        {
            if (TryGetComponent(out PanelPopIn pop)) pop.Complete();
            if (TryGetComponent(out PanelSlideIn slide)) slide.Complete();
        }

        protected override void OnInit()
        {
            if (Application.isPlaying && !m_Open) { m_Back = 0f; ApplyBackdrop(); }
        }

        protected override void PreStep(float dt)
        {
            m_Back = Mathf.MoveTowards(m_Back, m_Open ? 1f : 0f, dt * 5f);
            ApplyBackdrop();
            if (!m_Open && m_Back <= 0f && (panel == null || panel.IsFullyHidden) && Application.isPlaying) gameObject.SetActive(false);
        }

        void ApplyBackdrop()
        {
            if (backdrop == null) return;
            backdrop.color = UIColors.A(UIColors.Night, backdropAlpha * m_Back);
            backdrop.raycastTarget = m_Open;
        }

        protected virtual void OnOpened() { }
        protected virtual void OnClosedInternal() { }

        protected virtual void OnDestroy() { if (Application.isPlaying) InputBlocker.Remove(this); }
    }
}
