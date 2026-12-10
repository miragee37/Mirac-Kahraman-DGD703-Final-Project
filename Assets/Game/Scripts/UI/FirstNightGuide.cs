// [POLISH] İlk gece mini rehberi: koşunun 1. gecesinde adım adım "bekçi talimatı" fişi + hedef oku.
// [DEMO CİLA] Yeni döngü sırasıyla: 1) fener al + yak (hortlak ışıkta donar) → 2) yakıt bidonu kaldır → 3) yakıt ağzına dök →
// 4) değerli eşyayı Teslim Sandığı'na bırak → 5) kamp ateşine dal at → [bedava TEK kısa boru gelince (Gece 1 telgrafı, GDD 2b)]
// 6) sandığı aç → 7) boruyu kazığa tak → 8) büyük depoya yakıt dök (hat bitmeden de depo dolar; "kalanı şafakta katalogda")
// → 9) posta gemisi geçerken fener yanık olsun.
// Boru adımları sandık gelmeden görünmez (o arada fişte posta gemisi hatırlatması durur); hat zaten kuruluysa kendiliğinden geçilir.
// Her adım gerçek olayla tamamlanır; 2-9. adımlar takımdan biri yapınca da sayılır. Oyunu durdurmaz. F2 ile atlanır;
// Ayarlar → Kontrol → "İpuçları" kapalıysa hiç görünmez. Sonraki gecelerde (ve demo "Bir gece daha" tekrarında bittiyse) kapalı.
using System;
using Fener.Core;
using Fener.AI;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>HUD'daki talimat fişi (UIBuilder kurar).</summary>
    [Serializable]
    public class TutorialSlipView
    {
        public RectTransform root;
        public CanvasGroup group;
        public Text title, step, body, skip;
        public RectTransform stamp;
        public Text stampText;
        [NonSerialized] public bool Visible;
        [NonSerialized] public bool Done;
        float m_T, m_Pop, m_StampT;
        Vector2 m_Base; bool m_HasBase;

        /// <summary>titleText/skipText null → ilk gece rehberinin başlığı ve atlama yazısı ([EĞİTİM] kulübe eğitimi kendi metnini verir).</summary>
        public void Set(string stepText, string bodyText, bool done, string titleText = null, string skipText = null)
        {
            if (root == null) return;
            if (body != null && body.text != bodyText) { body.text = bodyText; m_Pop = 1f; }
            if (step != null) step.text = stepText ?? "";
            if (done && !Done) m_StampT = 0f;
            Done = done;
            if (stamp != null) UIUtil.SetActive(stamp, done);
            if (title != null) title.text = titleText ?? UIStrings.TutTitle;
            if (skip != null) { skip.text = skipText ?? UIStrings.TutSkip; UIUtil.SetActive(skip, !done); }
        }

        public void Step(float dt)
        {
            if (root == null) return;
            if (!m_HasBase) { m_Base = root.anchoredPosition; m_HasBase = true; }
            m_T = Mathf.MoveTowards(m_T, Visible ? 1f : 0f, dt * (Visible ? 2.6f : 3.5f));
            bool show = m_T > 0.001f;
            UIUtil.SetActive(root, show);
            if (!show) return;
            float e = Visible ? UIUtil.EaseOutBack(m_T, 1.2f) : UIUtil.EaseOutCubic(m_T);
            root.anchoredPosition = m_Base + new Vector2(Mathf.Lerp(-560f, 0f, e), 0f);
            if (group != null) group.alpha = Mathf.Clamp01(m_T * 1.4f);
            m_Pop = Mathf.MoveTowards(m_Pop, 0f, dt * 3f);
            if (body != null) body.rectTransform.localScale = Vector3.one * (1f + UIUtil.EaseInCubic(m_Pop) * 0.06f);
            if (stamp != null && Done)
            {
                m_StampT = Mathf.MoveTowards(m_StampT, 1f, dt * 3f);
                float k = Mathf.LerpUnclamped(2.2f, 1f, UIUtil.EaseOutBack(m_StampT, 2.2f));
                stamp.localScale = Vector3.one * k * 0.7f;
            }
        }
    }

    /// <summary>Rehberin mantığı (HudController her kare çağırır).</summary>
    public class FirstNightGuide
    {
        // adım sırası
        public const int SLantern = 0, SFuelGrab = 1, SPour = 2, SDeliver = 3, SCampfire = 4, SCrate = 5, SInstall = 6, SDepot = 7, SMail = 8;
        public const int StepCount = 9;
        readonly bool[] m_Done = new bool[StepCount];
        bool m_Hooked, m_Active, m_Skipped, m_Finished, m_KitSeen;
        int m_Night = -1;
        float m_FinishTimer, m_TargetTimer;
        Vector3? m_Target;
        int m_LastStep = -1;

        /// <summary>Boru adımları şu an gösterilebilir mi (bedava kısa boru sandığı geldi / hat yapımda).</summary>
        bool KitAvailable => m_KitSeen;

        bool Available(int i) => i < SCrate || i > SDepot || KitAvailable;

        public int CurrentStep
        {
            get
            {
                for (int i = 0; i < StepCount; i++) if (!m_Done[i] && Available(i)) return i;
                return StepCount;
            }
        }

        int DoneCount { get { int n = 0; foreach (var d in m_Done) if (d) n++; return n; } }

        void Hook()
        {
            if (m_Hooked) return;
            m_Hooked = true;
            GameplayEvents.OnLocalGrabbed += OnGrabbed;
            GameplayEvents.OnFuelPoured += OnPoured;
            GameplayEvents.OnDelivered += OnDelivered;
            GameplayEvents.OnLanternToggled += OnLantern;
            GameplayEvents.OnWraithFrozen += OnFrozen;
            Campfire.OnFed += OnFed;
            StationManager.OnPointInstalled += OnInstalled;
        }

        public void Unhook()
        {
            if (!m_Hooked) return;
            m_Hooked = false;
            GameplayEvents.OnLocalGrabbed -= OnGrabbed;
            GameplayEvents.OnFuelPoured -= OnPoured;
            GameplayEvents.OnDelivered -= OnDelivered;
            GameplayEvents.OnLanternToggled -= OnLantern;
            GameplayEvents.OnWraithFrozen -= OnFrozen;
            Campfire.OnFed -= OnFed;
            StationManager.OnPointInstalled -= OnInstalled;
        }

        void OnGrabbed(Grabbable g) { if (m_Active && g != null && g.GetComponent<FuelContainer>() != null) Complete(SFuelGrab); }
        void OnPoured() { if (m_Active) { Complete(SFuelGrab); Complete(SPour); } }
        void OnDelivered(Vector3 p, int v) { if (m_Active) Complete(SDeliver); }
        void OnLantern(Lantern l, bool on)
        {
            var lp = PlayerController.Local;
            if (m_Active && on && l != null && lp != null && l.IsHeld && l.HolderClientId == lp.OwnerClientId) Complete(SLantern);
        }
        void OnFrozen(Component w) { if (m_Active) Complete(SLantern); }
        void OnFed() { if (m_Active) Complete(SCampfire); }
        void OnInstalled(Installation inst, int point)
        {
            if (!m_Active || inst == null || inst.Id != StationCatalog.Pipeline) return;
            m_KitSeen = true; Complete(SCrate); Complete(SInstall);
        }

        void Complete(int i)
        {
            if (i < 0 || i >= StepCount || m_Done[i]) return;
            bool wasCurrent = CurrentStep == i;
            m_Done[i] = true;
            if (wasCurrent) UISound.Paper();
            Debug.Log($"[FENER] İlk gece rehberi: adım {i + 1}/{StepCount} tamam");
        }

        /// <summary>Her kare: görünürlük, metin, hedef iğnesi.</summary>
        /// <summary>Publisher 2026-12-03: "Bekçi Talimatı · İlk Gece" fişi kulübe eğitimi ve görevlerle karışıyordu → kapalı.
        /// Kulübe eğitimi (CabinTutorial) temelleri öğretiyor. Geri açmak için true yap.</summary>
        public static bool Enabled = false;

        public void Update(float dt, TutorialSlipView view, PingView pings, NightManager nm, PlayerController lp)
        {
            // [v0.15.5 FIX F2] rehber kapalıyken de fiş ADIMLANMALI: kulübe eğitimi bitince (F2 / çan) Visible=false yazılıyor ama
            // kapanma animasyonunu ilerleten view.Step hiçbir yolda çağrılmadığından "Adım 8/8" fişi ekranda donup kalıyordu.
            if (!Enabled) { if (view != null) { view.Visible = false; view.Step(dt); } return; }
            Hook();
            bool night = nm != null && nm.IsSpawned && nm.Phase == GamePhase.Night;
            int nightNo = nm != null && nm.IsSpawned ? nm.NightNumber : -1;
            if (night && nightNo != m_Night)
            {
                // yeni gece: yalnızca koşunun 1. gecesinde başlar
                m_Night = nightNo;
                Array.Clear(m_Done, 0, m_Done.Length);
                m_Skipped = false; m_Finished = false; m_KitSeen = false; m_FinishTimer = 0f; m_LastStep = -1;
                // [EĞİTİM] kulübe eğitimi sonuna kadar oynandıysa ateşi dalla besleme (şöminede öğretildi) tekrar sorulmaz
                if (nightNo == 1 && CabinTutorial.WasCompleted) m_Done[SCampfire] = true;
                if (nightNo == 1 && GameSettings.Hints) Debug.Log("[FENER] İlk gece rehberi başladı");
            }
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (m_Active && !m_Finished && kb != null && kb.f2Key.wasPressedThisFrame && !InputBlocker.IsBlocked) { m_Skipped = true; UISound.Paper(); }

            m_Active = night && nightNo == 1 && GameSettings.Hints && !Playground.IsActive && !m_Skipped && !m_Finished && lp != null && !lp.IsGhost
                       || (m_Finished && m_FinishTimer > 0f && night);
            if (m_Active && !m_Finished && lp != null) Poll(nm, lp);

            int cur = CurrentStep;
            if (m_Active && cur >= StepCount && !m_Finished) { m_Finished = true; m_FinishTimer = 6f; UISound.Stamp(); Debug.Log("[FENER] İlk gece rehberi bitti"); }
            if (m_Finished) { m_FinishTimer -= dt; if (m_FinishTimer <= 0f) m_Active = false; }

            if (view != null)
            {
                view.Visible = m_Active && (!m_Finished || m_FinishTimer > 0f);
                if (view.Visible)
                {
                    if (m_Finished) view.Set(Loc.F("tut.step", StepCount, StepCount), Loc.T("tut.done"), true);
                    else view.Set(Loc.F("tut.step", Mathf.Min(StepCount, DoneCount + 1), StepCount), StepText(cur, lp, nm), false);
                }
                view.Step(dt);
            }

            // hedef oku
            if (cur != m_LastStep) { m_LastStep = cur; m_TargetTimer = 0f; }
            m_TargetTimer -= dt;
            if (m_TargetTimer <= 0f) { m_TargetTimer = 0.4f; m_Target = m_Active && !m_Finished ? FindTarget(cur, lp) : null; }
            // [LEFTOVERS] yayıncı: harita iğnesi + mesafe fazla kolaylaştırıyordu → iğne kalktı; hedef, ince ok (DestinationMarker) ile
            // ve yalnız görüş hattı varken gösterilir (HudController GuideTarget'ı okur).
            if (pings != null) pings.Unpin();
        }

        /// <summary>Olay kaçarsa yedek yoklama (elde bidon, açık fener, sandık, depo, posta gemisi, kurulu hat).</summary>
        void Poll(NightManager nm, PlayerController lp)
        {
            var held = lp.Carry != null ? lp.Carry.HeldItem : null;
            if (held != null && held.GetComponent<FuelContainer>() != null) Complete(SFuelGrab);
            var lan = lp.Inventory != null ? lp.Inventory.FindTool<Lantern>() : null;
            if (lan != null && lan.IsOn) Complete(SLantern);

            var sm = StationManager.Instance;
            var pipe = sm != null ? sm.Get(StationCatalog.Pipeline) : null;
            if (pipe != null)
            {
                if (pipe.IsComplete) { m_KitSeen = true; Complete(SCrate); Complete(SInstall); }
                else if (pipe.InstalledCount > 0) { m_KitSeen = true; Complete(SCrate); Complete(SInstall); }
            }
            foreach (var c in KitCrate.All)
                if (c != null && c.IsSpawned && c.KitId == StationCatalog.Pipeline) { m_KitSeen = true; if (c.IsOpened) Complete(SCrate); }
            if (!m_KitSeen && AnyPipePart()) m_KitSeen = true;
            if (m_KitSeen && !m_Done[SCrate] && AnyPipePart()) Complete(SCrate); // parçalar ortada → sandık açılmış
            var depot = FuelDepot.Instance;
            if (depot != null && depot.IsSpawned && depot.IsPouring) Complete(SDepot);

            if (nm != null && (nm.Mail == MailState.Passed || nm.Mail == MailState.Crashed))
            {
                Complete(SMail);
                // gemi geçti ama kit hiç gelmediyse (ör. hat zaten kurulu / parçalar ortada değil) kit adımları atlanır
                if (!m_KitSeen) { m_Done[SCrate] = m_Done[SInstall] = m_Done[SDepot] = true; }
            }
        }

        static bool IsPipePart(StationPart p) => p == StationPart.PipeShort || p == StationPart.PipeLong;

        static bool AnyPipePart()
        {
            foreach (var it in StationPartItem.All)
                if (it != null && it.Grabbable != null && it.Grabbable.IsSpawned && IsPipePart(it.Part)) return true;
            return false;
        }

        /// <summary>Rehberin şimdiki hedefi (yoksa null).</summary>
        public Vector3? Target => m_Active && !m_Finished ? m_Target : null;

        static string StepText(int i, PlayerController lp, NightManager nm)
        {
            var held = lp != null && lp.Carry != null ? lp.Carry.HeldItem : null;
            switch (i)
            {
                case SLantern:
                    bool hasLantern = lp != null && lp.Inventory != null && lp.Inventory.FindTool<Lantern>() != null;
                    return Loc.T(hasLantern ? "tut.lanternOn" : "tut.lanternTake");
                case SFuelGrab: return Loc.T("tut.s1");
                case SPour: return Loc.T("tut.s2");
                case SDeliver: return Loc.T("tut.s3");
                case SCampfire:
                    return Loc.T(held != null && held.GetComponent<Firewood>() != null ? "tut.fireThrow" : "tut.fire");
                case SCrate: return Loc.T("tut.crate");
                case SInstall:
                    return Loc.T(held != null && held.GetComponent<StationPartItem>() != null ? "tut.pipeHold" : "tut.pipe");
                case SDepot: return Loc.T("tut.depot");
                default:
                    string clock = nm != null && nm.MailHour >= 0f ? nm.MailClockText : "04:25";
                    return Loc.F("tut.mail", clock);
            }
        }

        static Vector3? FindTarget(int i, PlayerController lp)
        {
            if (lp == null) return null;
            Vector3 me = lp.transform.position;
            var held = lp.Carry != null ? lp.Carry.HeldItem : null;
            switch (i)
            {
                case SLantern:
                    if (lp.Inventory != null && lp.Inventory.FindTool<Lantern>() == null)
                    {
                        Lantern best = null; float bd = float.MaxValue;
                        foreach (var t in ToolItem.All) if (t is Lantern l && !l.IsHeld) { float d = (l.transform.position - me).sqrMagnitude; if (d < bd) { bd = d; best = l; } }
                        return best != null ? best.transform.position + Vector3.up * 0.4f : (Vector3?)null;
                    }
                    FogWraith bw = null; float bwd = float.MaxValue;
                    foreach (var w in FogWraith.All) if (w != null && w.IsSpawned) { float d = (w.transform.position - me).sqrMagnitude; if (d < bwd) { bwd = d; bw = w; } }
                    return bw != null && bwd < 90f * 90f ? bw.transform.position + Vector3.up * 1.6f : (Vector3?)null;
                case SFuelGrab: return NearestGrabbable<FuelContainer>(me) + Vector3.up * 0.6f;
                case SPour:
                    if (Lighthouse.Instance != null) return Lighthouse.Instance.IntakePosition + Vector3.up * 0.8f;
                    return null;
                case SDeliver:
                    if (held != null && held.GetComponent<ValuableItem>() != null)
                        return DeliveryChest.Instance != null ? DeliveryChest.Instance.transform.position + Vector3.up * 1.2f : (Vector3?)null;
                    return NearestGrabbable<ValuableItem>(me) + Vector3.up * 0.6f;
                case SCampfire:
                    if (held != null && held.GetComponent<Firewood>() != null)
                        return Campfire.Instance != null ? Campfire.Instance.Center + Vector3.up * 0.6f : (Vector3?)null;
                    return NearestGrabbable<Firewood>(me) + Vector3.up * 0.4f;
                case SCrate:
                    KitCrate bc = null; float bcd = float.MaxValue;
                    foreach (var c in KitCrate.All) if (c != null && c.IsSpawned && !c.IsOpened) { float d = (c.transform.position - me).sqrMagnitude; if (d < bcd) { bcd = d; bc = c; } }
                    return bc != null ? bc.transform.position + Vector3.up * 1.0f : (Vector3?)null;
                case SInstall:
                    var part = held != null ? held.GetComponent<StationPartItem>() : null;
                    if (part != null)
                    {
                        var sm = StationManager.Instance; var pipe = sm != null ? sm.Get(StationCatalog.Pipeline) : null;
                        if (pipe == null) return null;
                        InstallPoint bp = null; float bpd = float.MaxValue;
                        foreach (var p in pipe.Points) if (p != null && !p.IsInstalled && p.Part == part.Part) { float d = (p.Center - me).sqrMagnitude; if (d < bpd) { bpd = d; bp = p; } }
                        return bp != null ? bp.Center + Vector3.up * 0.8f : (Vector3?)null;
                    }
                    StationPartItem bi = null; float bid = float.MaxValue;
                    foreach (var it in StationPartItem.All)
                        if (it != null && it.Grabbable != null && it.Grabbable.IsSpawned && !it.Grabbable.IsHeld && IsPipePart(it.Part)) { float d = (it.transform.position - me).sqrMagnitude; if (d < bid) { bid = d; bi = it; } }
                    return bi != null ? bi.transform.position + Vector3.up * 0.6f : (Vector3?)null;
                case SDepot:
                    if (held != null && held.GetComponent<FuelContainer>() != null)
                        return FuelDepot.Instance != null ? FuelDepot.Instance.FunnelPos + Vector3.up * 0.4f : (Vector3?)null;
                    return NearestGrabbable<FuelContainer>(me) + Vector3.up * 0.6f;
                default:
                    return null;
            }
        }

        static Vector3? NearestGrabbable<T>(Vector3 me) where T : Component
        {
            Grabbable best = null; float bd = float.MaxValue;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.GetComponent<T>() == null) continue;
                var fc = g.GetComponent<FuelContainer>(); if (fc != null && fc.IsEmpty) continue;
                float d = (g.transform.position - me).sqrMagnitude;
                if (d < bd) { bd = d; best = g; }
            }
            return best != null ? best.transform.position : (Vector3?)null;
        }
    }
}
