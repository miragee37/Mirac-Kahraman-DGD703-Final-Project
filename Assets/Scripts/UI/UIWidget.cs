// Tüm arayüz bileşenlerinin tabanı: tembel başlatma + ölçeksiz zamanla ilerleyen Step(dt).
// UIClock.Manual açıkken (önizleme) kendi kendine ilerlemez; UIClock.Advance ile ilerletilir.
using UnityEngine;

namespace Fener.UI
{
    public abstract class UIWidget : MonoBehaviour
    {
        bool m_Init;

        protected void EnsureInit()
        {
            if (m_Init) return;
            m_Init = true;
            OnInit();
        }

        protected virtual void OnInit() { }
        protected virtual void Awake() { EnsureInit(); }
        protected virtual void Update() { if (!UIClock.Manual) Tick(Time.unscaledDeltaTime); }

        public void Tick(float dt)
        {
            EnsureInit();
            PreStep(dt);
            Step(dt);
        }

        /// <summary>Taban sınıfların ortak adımı (Step'ten önce).</summary>
        protected virtual void PreStep(float dt) { }
        protected virtual void Step(float dt) { }
    }
}
