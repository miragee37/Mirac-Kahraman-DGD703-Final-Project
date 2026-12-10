// [M5 kod] Kör Gece kısa girişi (ilk gece rehberi gibi, aynı talimat fişini kullanır): tutulmalı gecenin başında 3 adım —
// 1) el fenerini yak, 2) karanlıkta ışıklı yerlerde kal (ay sönünce ya da 90 sn sonra geçer), 3) telsizi dinle (SOS alınınca ya da 75 sn sonra).
// Bitince 4 sn "ONAYLANDI". F2 atlar; Ayarlar → İpuçları kapalıysa ya da Playground'da görünmez. Bir oturumda gece numarası başına bir kez.
// HudController: kulübe eğitimi yoksa önce bu çağrılır; true dönerse ilk gece rehberi o kare fişe dokunmaz.
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using UnityEngine;

namespace Fener.UI
{
    public class EclipseIntroHud
    {
        const int StepCount = 3;
        int m_Night = -1, m_Step, m_StampStep = -1;
        float m_StepTime, m_StampTimer, m_FinishTimer;
        bool m_Running, m_Finished;
        static int s_ShownNight = -1;

        public bool Active => m_Running;

        /// <summary>Her kare. Fişi bu kare kullandıysa true.</summary>
        public bool Update(float dt, TutorialSlipView view, NightManager nm, PlayerController lp)
        {
            bool night = nm != null && nm.IsSpawned && nm.IsNight;
            int nightNo = night ? nm.NightNumber : -1;
            if (night && nightNo != m_Night)
            {
                m_Night = nightNo;
                m_Running = false; m_Finished = false; m_Step = 0; m_StepTime = 0f; m_StampTimer = 0f; m_StampStep = -1;
            }
            if (!night) { bool was = m_Running; m_Running = false; return was && HideOnce(view); }

            // başlat: tutulmalı gece, ipuçları açık, bu gece numarası için ilk kez
            if (!m_Running && !m_Finished && EclipseManager.IsEclipseNight && GameSettings.Hints && !Playground.IsActive && s_ShownNight != nightNo && lp != null && !lp.IsGhost)
            {
                s_ShownNight = nightNo; m_Running = true; m_Step = 0; m_StepTime = 0f;
                UISound.Paper();
            }
            if (!m_Running) return false;

            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (!m_Finished && kb != null && kb.f2Key.wasPressedThisFrame && !InputBlocker.IsBlocked) { Finish(0.01f); UISound.Paper(); }

            if (!m_Finished)
            {
                m_StepTime += dt;
                if (StepDone(m_Step, lp))
                {
                    m_StampStep = m_Step; m_StampTimer = 1.2f; UISound.Stamp();
                    m_Step++; m_StepTime = 0f;
                    if (m_Step >= StepCount) Finish(4f);
                }
            }
            else
            {
                m_FinishTimer -= dt;
                if (m_FinishTimer <= 0f) { m_Running = false; return HideOnce(view); }
            }

            if (view != null)
            {
                view.Visible = true;
                string title = Loc.T("ecl.guide.title");
                if (m_Finished) view.Set(Loc.F("tut.step", StepCount, StepCount), Loc.T("ecl.guide.done"), true, title, Loc.T("ecl.guide.skip"));
                else if (m_StampTimer > 0f) { m_StampTimer -= dt; view.Set(Loc.F("tut.step", m_StampStep + 1, StepCount), StepText(m_StampStep), true, title, Loc.T("ecl.guide.skip")); }
                else view.Set(Loc.F("tut.step", m_Step + 1, StepCount), StepText(m_Step), false, title, Loc.T("ecl.guide.skip"));
                view.Step(dt);
            }
            return true;
        }

        void Finish(float t) { m_Finished = true; m_FinishTimer = t; }

        static bool HideOnce(TutorialSlipView view)
        {
            if (view != null) { view.Visible = false; view.Step(Time.unscaledDeltaTime); }
            return true;
        }

        bool StepDone(int i, PlayerController lp)
        {
            switch (i)
            {
                case 0:
                    {
                        var lan = lp != null && lp.Inventory != null ? lp.Inventory.FindTool<Lantern>() : null;
                        return (lan != null && lan.IsOn) || m_StepTime > 60f;
                    }
                case 1: return EclipseManager.Amount >= 0.5f || m_StepTime > 90f;
                default:
                    {
                        var s = SosDirector.Instance;
                        return (s != null && s.IsHunting) || m_StepTime > 75f;
                    }
            }
        }

        static string StepText(int i)
        {
            switch (i)
            {
                case 0: return Loc.T("ecl.guide.lantern");
                case 1: return Loc.T("ecl.guide.light");
                default: return Loc.T("ecl.guide.radio");
            }
        }
    }
}
