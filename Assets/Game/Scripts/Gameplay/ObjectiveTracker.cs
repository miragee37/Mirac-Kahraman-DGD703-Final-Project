// HUD'daki "yapılacaklar" listesi: ağ durumundan her istemcide yerel hesaplanır (yakıt azalıyor, dişli sıkıştı, gemi yaklaşıyor...).
// UI: ObjectiveTracker.Current listesini çizer, OnChanged ile yeniler. Metinler bekçi defteri dilinde, Türkçe.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum ObjectiveUrgency : byte { Info = 0, Warning = 1, Danger = 2, Done = 3 }

    public struct Objective : IEquatable<Objective>
    {
        public string id;
        public string text;
        public ObjectiveUrgency urgency;
        public bool hasPosition;
        public Vector3 position;     // dünya işareti (UI isterse ok/ikon çizer)

        public bool Equals(Objective o) => id == o.id && text == o.text && urgency == o.urgency && hasPosition == o.hasPosition;
    }

    public static class ObjectiveTracker
    {
        static readonly List<Objective> s_Current = new List<Objective>();
        static readonly List<Objective> s_Next = new List<Objective>();
        static float s_Timer;

        /// <summary>Önem sırasına göre güncel hedefler (en acil üstte).</summary>
        public static IReadOnlyList<Objective> Current => s_Current;
        /// <summary>Liste değişti.</summary>
        public static event Action OnChanged;
        /// <summary>En acil hedef metni ("" = yok).</summary>
        public static string Primary => s_Current.Count > 0 ? s_Current[0].text : "";

        internal static void Tick(NightManager nm, float dt)
        {
            s_Timer -= dt;
            if (s_Timer > 0f) return;
            s_Timer = 0.25f;
            Rebuild(nm);
        }

        /// <summary>Hemen yeniden hesapla.</summary>
        public static void ForceRefresh() { if (NightManager.Instance != null) Rebuild(NightManager.Instance); }

        static void Add(string id, string text, ObjectiveUrgency u, Vector3? pos = null)
        {
            s_Next.Add(new Objective { id = id, text = text, urgency = u, hasPosition = pos.HasValue, position = pos ?? Vector3.zero });
        }

        static void Rebuild(NightManager nm)
        {
            s_Next.Clear();
            var local = PlayerController.Local;
            bool ghost = local != null && local.IsGhost;
            switch (nm.Phase)
            {
                case GamePhase.Night: BuildNight(nm, local, ghost); break;
                case GamePhase.Hub: BuildHub(nm, local); break;
            }
            // Kararlı sıralama (aynı önemdekiler eklenme sırasını korur → liste titremez)
            for (int i = 1; i < s_Next.Count; i++)
            {
                var item = s_Next[i]; int j = i - 1;
                while (j >= 0 && Rank(s_Next[j].urgency) < Rank(item.urgency)) { s_Next[j + 1] = s_Next[j]; j--; }
                s_Next[j + 1] = item;
            }

            bool changed = s_Next.Count != s_Current.Count;
            if (!changed) for (int i = 0; i < s_Next.Count; i++) if (!s_Next[i].Equals(s_Current[i])) { changed = true; break; }
            if (!changed) return;
            s_Current.Clear();
            s_Current.AddRange(s_Next);
            try { OnChanged?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
        }

        static int Rank(ObjectiveUrgency u) => u == ObjectiveUrgency.Danger ? 3 : u == ObjectiveUrgency.Warning ? 2 : u == ObjectiveUrgency.Info ? 1 : 0;

        static void BuildNight(NightManager nm, PlayerController local, bool ghost)
        {
            Vector3 lampPos = nm.LighthousePosition;
            if (!nm.LampOn)
            {
                int left = Mathf.CeilToInt(Mathf.Max(0f, nm.OutFailSeconds - nm.OutTimer));
                Add("lamp_out", Loc.F("obj.lampOut", left), ObjectiveUrgency.Danger, Lighthouse.Instance != null ? Lighthouse.Instance.IntakePosition : lampPos);
            }
            else if (nm.IsFuelLow)
                Add("fuel_low", Loc.T("obj.fuelLow"), ObjectiveUrgency.Warning, Lighthouse.Instance != null ? Lighthouse.Instance.IntakePosition : lampPos);

            // [M2] Gece 1 öğretici: kamp ateşi sönüyor/söndü → kısa not
            var fire = Campfire.Instance;
            if (fire != null && nm.NightIndex == 0 && !ghost && fire.IsLow)
                Add("campfire", Loc.T("obj.campfireLow"), ObjectiveUrgency.Info, fire.Center);

            foreach (var b in Breakdown.All)
                if (b != null && b.IsActive)
                    Add("bd_" + (int)b.Type, b.ObjectiveText, ObjectiveUrgency.Warning, b.transform.position);

            // [POSTA] gecenin ana hedefi: posta gemisi (saat + yaklaşınca saniye geri sayımı)
            Ship mail = null;
            foreach (var s in Ship.All) if (s != null && s.IsMail && s.State == ShipState.Sailing && (mail == null || s.EtaSeconds < mail.EtaSeconds)) mail = s; // [M1] Gece 3: en yakın gemi
            bool flag = mail != null && mail.IsFlagship; // [M6] Büyük Final: sıradaki gemi amiral gemisiyse ayrı yazı
            if (nm.Mail == MailState.Scheduled && (mail == null || !mail.IsApproaching)) Add("mail", Loc.F(flag ? "obj.flag" : "obj.mail", nm.MailClockText), ObjectiveUrgency.Info);
            else if (mail != null && mail.IsApproaching) Add("mail", Loc.F(flag ? "obj.flagNear" : "obj.mailNear", Mathf.CeilToInt(mail.EtaSeconds)), ObjectiveUrgency.Warning, mail.transform.position);
            else if (nm.Mail == MailState.Passed) Add("mail", Loc.T("obj.mailDone"), ObjectiveUrgency.Done);

            // [M3] sis: gemi geçerken sis düdüğü çalınmalı
            if (FogManager.IsFoggy && !ghost && mail != null)
            {
                var horn = FogManager.Instance != null ? FogManager.Instance.Horn : null;
                Vector3? hp = horn != null ? horn.GripPosition : (Vector3?)null;
                if (mail.IsApproaching)
                {
                    if (FogManager.HornSoundedRecently) Add("foghorn", Loc.T("obj.fogHornOn"), ObjectiveUrgency.Info, hp);
                    else Add("foghorn", Loc.T("obj.fogHorn"), mail.EtaSeconds < GameBalance.Current.mailWindowSeconds * 0.5f + 5f ? ObjectiveUrgency.Danger : ObjectiveUrgency.Warning, hp);
                }
                else Add("foghorn", Loc.T("obj.fogNight"), ObjectiveUrgency.Info, hp);
            }
            if (FogManager.WaveLevel > 0.05f && !ghost) Add("fogwave", Loc.T("obj.fogWave"), ObjectiveUrgency.Warning);

            foreach (var s in Ship.All)
                if (s != null && !s.IsMail && s.IsApproaching)
                {
                    int eta = Mathf.CeilToInt(s.EtaSeconds);
                    Add("ship_" + s.NetworkObjectId, eta > 0 && eta < 600 ? Loc.F("obj.ship", eta) : Loc.T("obj.shipNear"), ObjectiveUrgency.Info, s.transform.position);
                }

            int ghosts = PlayerLife.GhostCount;
            if (ghost && nm.FaintPending) Add("ghost_self", Loc.T("obj.faintSelf"), ObjectiveUrgency.Warning); // [v0.15.1]
            else if (ghost)
                Add("ghost_self", Loc.T("obj.ghostSelf"), ObjectiveUrgency.Warning, ReviveBell.Instance != null ? ReviveBell.Instance.transform.position : lampPos);
            else if (ghosts > 0)
            {
                int waiting = ReviveBell.Instance != null ? ReviveBell.Instance.GhostsInRoomCount : 0;
                if (waiting > 0) Add("revive", Loc.F("obj.reviveWaiting", waiting), ObjectiveUrgency.Warning, ReviveBell.Instance.transform.position);
                else Add("revive", Loc.F("obj.reviveInfo", ghosts), ObjectiveUrgency.Info, ReviveBell.Instance != null ? ReviveBell.Instance.transform.position : lampPos);
            }

            // [TELGRAF+OMUZ] açık telgraflar (geri sayımlı)
            var td = TelegramDirector.Instance;
            if (td != null && !ghost)
                for (int i = 0; i < td.Count; i++)
                {
                    var t = td.Get(i);
                    if (t.IsActive) Add("tg_" + t.uid, td.ObjectiveText(t), ObjectiveUrgency.Info, t.pos);
                }

            if (nm.QuotaReached) Add("quota", Loc.F("obj.quotaDone", nm.NightEarnings, nm.Quota), ObjectiveUrgency.Done);
            else Add("quota", Loc.F("obj.quota", nm.NightEarnings, nm.Quota), ObjectiveUrgency.Info, DeliveryChest.Instance != null ? DeliveryChest.Instance.transform.position : (Vector3?)null);
        }

        static void BuildHub(NightManager nm, PlayerController local)
        {
            bool isHost = nm.IsSpawned && nm.IsServer;
            if (isHost)
            {
                if (nm.PlayerCount > 1 && !nm.AllReady) Add("bell", Loc.F("obj.bellWait", nm.ReadyCount, nm.PlayerCount), ObjectiveUrgency.Info, ShiftBell.Instance != null ? ShiftBell.Instance.transform.position : (Vector3?)null);
                else Add("bell", Loc.F("obj.bell", nm.NightNumber), ObjectiveUrgency.Info, ShiftBell.Instance != null ? ShiftBell.Instance.transform.position : (Vector3?)null);
            }
            else if (local != null)
            {
                if (nm.IsReady(local.OwnerClientId)) Add("ready", Loc.T("obj.ready"), ObjectiveUrgency.Done);
                else Add("ready", Loc.T("obj.readyBoard"), ObjectiveUrgency.Info, ReadyBoard.Instance != null ? ReadyBoard.Instance.transform.position : (Vector3?)null);
            }
            var ms = ModifierSystem.Instance;
            if (ms != null && ms.HasOffer && local != null && ms.GetVoteOf(local.OwnerClientId) < 0)
                Add("vote", Loc.T("obj.vote"), ObjectiveUrgency.Info);
            var shop = Shop.Instance;
            if (shop != null && shop.CheapestAffordable(nm.TeamMoney) >= 0)
                Add("shop", Loc.F("obj.shop", nm.TeamMoney), ObjectiveUrgency.Info, shop.transform.position);
            if (local != null && local.Inventory != null && local.Inventory.FindTool<Fener.Items.Lantern>() == null)
                Add("lantern", Loc.T("obj.lantern"), ObjectiveUrgency.Info);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Current.Clear(); s_Next.Clear(); s_Timer = 0f; OnChanged = null; }
    }
}
