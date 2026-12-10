// [EĞİTİM] Kulübe eğitiminin HUD sunumu (HudController her kare çağırır): mevcut talimat fişini (TutorialSlipView) kullanır —
// başlık "EĞİTİM · KULÜBE", "Adım x / 8", düz emir kipinde kısa talimat, adım bitince 1.3 sn "ONAYLANDI" damgası (tik) + kâğıt sesi.
// Hedef: ince ok (DestinationMarker) için dünya noktası. F2: kaptan atlar (diğerlerine "kaptan atlar" notu).
// İlk gece rehberiyle (FirstNightGuide) çakışmaz: eğitim yalnız kulübe evresinde, rehber yalnız gece çalışır.
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using UnityEngine;

namespace Fener.UI
{
    public class CabinTutorialHud
    {
        int m_ShownStep = -1;
        float m_StampTimer, m_TargetTimer, m_NoteTimer;
        int m_StampStep = -1;
        Vector3? m_Target;
        bool m_WasRunning;
        bool m_LocalHidden; // [v0.15.5] son adımda yerel kapatma (F2 / istemci hazır)

        /// <summary>Eğitim fişi şu an ekranda mı (HUD rehberi çağırmasın).</summary>
        public bool Active { get; private set; }
        /// <summary>Eğitimin şimdiki hedefi (yoksa null).</summary>
        public Vector3? Target => Active && m_StampTimer <= 0f ? m_Target : null;
        /// <summary>Hedef türü anahtarı (değişince ok yeniden belirir; hareketli hedefte sabit kalır).</summary>
        public int TargetKey { get; private set; }

        public void Update(float dt, TutorialSlipView view, PlayerController lp)
        {
            var tut = CabinTutorial.Instance;
            bool running = tut != null && tut.IsSpawned && tut.Running;
            if (!running)
            {
                // [v0.15.5] fişi kapatma isteği; kapanış animasyonu (view.Step) HudController'da rehber yolunda her kare ilerler
                if (m_WasRunning && view != null) { view.Visible = false; }
                m_WasRunning = false; Active = false; m_ShownStep = -1; m_StampTimer = 0f; m_LocalHidden = false;
                return;
            }
            int step = tut.Step;
            if (!m_WasRunning) { m_WasRunning = true; m_ShownStep = step; m_LocalHidden = false; UISound.Paper(); }

            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool isHost = tut.IsServer;
            bool f2 = kb != null && kb.f2Key.wasPressedThisFrame && !InputBlocker.IsBlocked;
            // [v0.15.5] son adım (çan): eğitim zaten bitti → F2 herkeste fişi kapatır (kaptan ayrıca eğitimi sunucuda kapatır);
            // istemci çanı çalıp "hazırım" dediyse fiş de kendiliğinden kapanır (kaptan çalınca gece başlar → eğitim biter → fiş kapanır).
            if (step != CabinTutorial.SBell) m_LocalHidden = false; // eğitim baştan açıldıysa
            else
            {
                if (f2) { m_LocalHidden = true; f2 = isHost; if (!isHost) UISound.Paper(); }
                var nmr = NightManager.Instance;
                if (!isHost && lp != null && nmr != null && nmr.IsSpawned && nmr.IsReady(lp.OwnerClientId)) m_LocalHidden = true;
            }
            if (m_LocalHidden)
            {
                if (f2) { tut.RequestSkip(); UISound.Paper(); }
                if (view != null) view.Visible = false;
                Active = false; m_StampTimer = 0f;
                return; // fişin kapanma adımı HudController'da (rehber yolu) ilerler
            }
            Active = true;

            // adım ilerledi → önceki adıma damga (tik)
            if (step != m_ShownStep)
            {
                if (step > m_ShownStep && m_ShownStep >= 0) { m_StampStep = m_ShownStep; m_StampTimer = 1.3f; UISound.Stamp(); }
                m_ShownStep = step; m_TargetTimer = 0f;
            }

            // F2: atla (kaptan, herkes için); diğerlerine kısa not
            if (f2)
            {
                if (isHost) { tut.RequestSkip(); UISound.Paper(); }
                else { m_NoteTimer = 3f; UISound.Click(); }
            }
            m_NoteTimer -= dt;

            if (view != null)
            {
                view.Visible = true;
                string title = Loc.T("ctut.title");
                string skip = m_NoteTimer > 0f ? Loc.T("ctut.skipClient") : Loc.T(isHost || step == CabinTutorial.SBell ? "ctut.skipHost" : "ctut.skipClientHint");
                if (m_StampTimer > 0f)
                {
                    m_StampTimer -= dt;
                    view.Set(Loc.F("tut.step", m_StampStep + 1, CabinTutorial.StepCount), StepText(m_StampStep, tut, lp), true, title, skip);
                }
                else view.Set(Loc.F("tut.step", step + 1, CabinTutorial.StepCount), StepText(step, tut, lp), false, title, skip);
                view.Step(dt);
            }

            m_TargetTimer -= dt;
            if (m_TargetTimer <= 0f) { m_TargetTimer = 0.3f; m_Target = FindTarget(step, tut, lp); TargetKey = step * 10 + (Held(lp) != null ? 1 : 0); }
        }

        static Grabbable Held(PlayerController lp) => lp != null && lp.Carry != null ? lp.Carry.HeldItem : null;

        /// <summary>Adım metni (yerelleştirilmiş, elde tutulana göre ince ayarlı).</summary>
        public static string StepText(int i, CabinTutorial tut, PlayerController lp)
        {
            var held = Held(lp);
            switch (i)
            {
                case CabinTutorial.SMove: return Loc.T("ctut.move");
                case CabinTutorial.SThrow:
                    if (held == null && lp != null && lp.Inventory != null && lp.Inventory.HasPocketed<Firewood>()) return Loc.T("ctut.pocketed"); // [CEP]
                    return Loc.T(held != null ? "ctut.throwHeld" : "ctut.throw");
                case CabinTutorial.SHeavy:
                    if (held != null && held.RequiresTwo) return Loc.T(held.IsSoloHeavyLift ? "ctut.heavySoloHeld" : held.HolderCount >= 2 ? "ctut.heavyPairHeld" : "ctut.heavyDrag");
                    return Loc.T(Grabbable.NoHelperAvailable ? "ctut.heavySolo" : "ctut.heavyPair");
                case CabinTutorial.SHearth:
                    return Loc.T(held != null && held.GetComponent<Firewood>() != null ? "ctut.hearthHeld" : "ctut.hearth");
                case CabinTutorial.SRepair: return Loc.T("ctut.repair");
                case CabinTutorial.SInstall:
                    return Loc.T(held != null && held.GetComponent<StationPartItem>() != null ? "ctut.installHeld" : "ctut.install");
                case CabinTutorial.SCatapult: return Loc.T("ctut.catapult");
                default:
                    return Loc.T(tut != null && tut.IsServer ? "ctut.bellHost" : "ctut.bellClient");
            }
        }

        static Vector3? FindTarget(int i, CabinTutorial tut, PlayerController lp)
        {
            if (lp == null || tut == null || lp.IsGhost) return null;
            Vector3 me = lp.transform.position;
            var held = Held(lp);
            switch (i)
            {
                case CabinTutorial.SMove: return tut.YardPoint + Vector3.up * 0.6f;
                case CabinTutorial.SThrow:
                    if (held != null) return null;
                    return NearestFirewood(me);
                case CabinTutorial.SHeavy:
                    {
                        var b = tut.Barrel;
                        if (b == null || (held == b)) return null;
                        return b.transform.position + Vector3.up * 0.9f;
                    }
                case CabinTutorial.SHearth:
                    if (held != null && held.GetComponent<Firewood>() != null)
                        return Hearth.Instance != null ? Hearth.Instance.Firebox + Vector3.up * 0.5f : (Vector3?)null;
                    return NearestFirewood(me);
                case CabinTutorial.SRepair:
                    return tut.Valve != null ? tut.Valve.transform.position + Vector3.up * 1.4f : (Vector3?)null;
                case CabinTutorial.SInstall:
                    if (held != null && held.GetComponent<StationPartItem>() != null)
                        return tut.Stake != null ? tut.Stake.transform.position + Vector3.up * 1.1f : (Vector3?)null;
                    { var p = tut.TrainingPartItem; return p != null && !p.IsHeld ? p.transform.position + Vector3.up * 0.6f : (Vector3?)null; }
                case CabinTutorial.SBell:
                    return ShiftBell.Instance != null ? ShiftBell.Instance.transform.position + Vector3.up * 0.4f : (Vector3?)null;
                default: return null;
            }
        }

        static Vector3? NearestFirewood(Vector3 me)
        {
            Firewood best = null; float bd = float.MaxValue;
            foreach (var w in Firewood.All)
            {
                if (w == null || w.Grabbable == null || !w.Grabbable.IsSpawned || w.Grabbable.IsHeld || w.Grabbable.IsPocketed) continue;
                float d = (w.transform.position - me).sqrMagnitude;
                if (d < bd) { bd = d; best = w; }
            }
            return best != null && bd < 40f * 40f ? best.transform.position + Vector3.up * 0.5f : (Vector3?)null;
        }
    }
}
