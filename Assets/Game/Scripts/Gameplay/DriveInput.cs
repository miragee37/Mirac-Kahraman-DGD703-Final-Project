// [v0.15.4] Sapa bağlanıp sürülen araçların (ray vagonu, el arabası) ortak SAHİP tarafı girdi kodu:
// W/S (+ A/D) eksenini -1/0/+1'e indirger, değişince + düzenli aralıkla (0.5 sn) sunucuya yollanacağını söyler; [E] ile bırakma
// denetimi (sapa bakmıyorsa bırak) için oyuncunun baktığı etkileşimi verir. Oyuncuyu sapın arkasına kilitleme SeatRider/IRideHost'tadır.
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public struct DriveInput
    {
        int m_SentThr, m_SentStr; float m_Resend;

        /// <summary>Eksen → -1/0/+1 (ölü bölge 0.3).</summary>
        public static int Quant(float a) => a > 0.3f ? 1 : a < -0.3f ? -1 : 0;

        /// <summary>Yeni girdi yollanmalı mı? (değişti ya da basılıyken 0.5 sn geçti)</summary>
        public bool Tick(int thr, int str, float dt)
        {
            m_Resend -= dt;
            bool changed = thr != m_SentThr || str != m_SentStr;
            if (!changed && ((thr == 0 && str == 0) || m_Resend > 0f)) return false;
            m_SentThr = thr; m_SentStr = str; m_Resend = 0.5f;
            return true;
        }

        public void Reset() { m_SentThr = 0; m_SentStr = 0; m_Resend = 0f; }

        /// <summary>Yerel oyuncunun şu an baktığı etkileşim (yoksa null).</summary>
        public static Component Aimed(PlayerController me) => me != null && me.Interactor != null ? me.Interactor.CurrentInteractable as Component : null;
    }
}
