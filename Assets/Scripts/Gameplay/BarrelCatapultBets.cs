// [İDDİA] MANCINIK İDDİASI (publisher kararı, hafif "iddia defteri"; gerçek para yok, zar/çip yok — kâğıt defter üslubu).
// Bir oyuncu sepete oturunca yakındaki DİĞER oyunculara 5 sn'lik iddia fişi çıkar (UI: Fener.UI.CatapultBetCard):
//   [1] Ağa düşer ×2   [2] Karaya iner (yer/ağaç/kaya) ×1.5   [3] Denize düşer ×2.5. Aynı tuşa tekrar → tutar 25 → 50 → 100 akçe.
// Akçe TAKIM KASASINDAN (kişisel cüzdan yok): yatırırken bekleyen iddialar dahil kasa yetmeli; kazanan kâr kasaya girer, kaybeden tutar
//   kasadan düşer (eksiye inmez). Bir gecede iddiadan kasaya giren kâr en çok BetNightProfitCap (iş birliğiyle "denize nişan al, ×3 topla"
//   istismarını sınırlar). Playground: kasaya dokunmaz (sınırsız akçe), gösteri aynı.
// SUNUCU yetkili; iddialar yalnız sunucuda. Solo'da açılmaz, varil atışında yok (yalnız oyuncu binince). Geç katılan etkilenmez (fiş yalnız
//   açılış anındaki RPC'yle; defter durumu sunucuda). Sonuç inişte (RiderLandedRpc) açıklanır: bildirim + ses + kazanana kâğıt konfeti.
//   Sepetten inerse / kurulum bozulursa / 20 sn içinde iniş gelmezse defter iptal (para hiç oynamaz: kesinti yalnız sonuçta).
// Rapor: PlayerNightStats.betNet → "Gecenin İddiacısı" (ResultData.GetAwards).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public partial class BarrelCatapult
    {
        // ---------------------------------------------------------------- kurallar (sabit, basit)
        public const int BetChoiceCount = 3;               // 0 ağ, 1 kara, 2 deniz
        public static readonly int[] BetAmounts = { 25, 50, 100 };
        public static readonly float[] BetOdds = { 2f, 1.5f, 2.5f }; // [EKONOMİ 0.15] deniz ×3 → ×2.5
        public const float BetWindow = 5f;
        public const int BetNightProfitCap = 100; // [EKONOMİ 0.15] 300 → 100 (para basma kapandı)
        public const float BetNearRange = 40f;
        const float BetResolveTimeout = 20f;

        /// <summary>İstemci: iddia fişi açıldı (tur, binici clientId, pencere sn).</summary>
        public static event Action<int, ulong, float> OnBetOpened;
        /// <summary>İstemci (yalnız iddiacı): yatırım onayı (tur, seçim, tutar; tutar 0 = kasa yetmedi).</summary>
        public static event Action<int, byte, int> OnBetAck;
        /// <summary>İstemci: defter kapandı (tur).</summary>
        public static event Action<int> OnBetClosed;
        /// <summary>İstemci (herkes): bir iddianın sonucu (iddiacı clientId, net akçe, çıkan sonuç 0/1/2).</summary>
        public static event Action<ulong, int, byte> OnBetResult;

        enum BetPhase : byte { None, Open, Closed, Flying }
        struct Wager { public byte choice, tier; }

        BetPhase m_BetPhase;
        ulong m_BetRider = ulong.MaxValue;
        float m_BetOpenAt, m_BetLockAt;
        int m_BetRound, m_BetProfitNight;
        bool m_BetBonk;
        readonly Dictionary<ulong, Wager> m_Wagers = new Dictionary<ulong, Wager>();

        public static string BetChoiceKey(int c) => c == 0 ? "cat.bet.net" : c == 2 ? "cat.bet.sea" : "cat.bet.ground";
        static int BetOutcome(byte landingKind) => landingKind == 1 ? 0 : landingKind == 3 ? 2 : 1;

        // ---------------------------------------------------------------- sunucu
        void BetOpenServer(PlayerController rider)
        {
            if (!IsServer || rider == null) return;
            BetResetServer();
            int others = 0;
            foreach (var p in PlayerController.All) if (p != null && p.IsSpawned && p.OwnerClientId != rider.OwnerClientId) others++;
            if (others == 0) return; // solo: defter yok
            m_BetRound++;
            m_BetPhase = BetPhase.Open;
            m_BetRider = rider.OwnerClientId;
            m_BetOpenAt = Time.time;
            m_BetBonk = false;
            BetOpenRpc(m_BetRound, m_BetRider, BetWindow);
            Debug.Log($"[FENER] İddia: defter açıldı (tur {m_BetRound}, binici {rider.Nickname})");
        }

        void BetTickServer()
        {
            if (m_BetPhase == BetPhase.Open && Time.time - m_BetOpenAt > BetWindow) BetCloseServer();
            else if (m_BetPhase == BetPhase.Flying && Time.time - m_BetLockAt > BetResolveTimeout) BetVoidServer("zaman aşımı");
        }

        /// <summary>Pencere kapandı: yatırımlar ilan edilir ("Mehmet: 100 akçesine Ahmet ağa düşer!").</summary>
        void BetCloseServer()
        {
            if (m_BetPhase != BetPhase.Open) return;
            BetClosedRpc(m_BetRound);
            if (m_Wagers.Count == 0) { m_BetPhase = BetPhase.None; return; }
            m_BetPhase = BetPhase.Closed;
            var nm = NightManager.Instance;
            string rider = PlayerController.Get(m_BetRider) is PlayerController rp && rp != null ? rp.Nickname : Loc.K("toast.someone");
            if (nm != null)
                foreach (var kv in m_Wagers)
                {
                    var bp = PlayerController.Get(kv.Key);
                    if (bp == null) continue;
                    nm.BroadcastToast(Loc.Pack("cat.bet.placed", bp.Nickname, BetAmounts[kv.Value.tier], rider, Loc.K(BetChoiceKey(kv.Value.choice))), ToastKind.Info);
                }
        }

        /// <summary>Oyuncu fırlatıldı (LaunchRiderServer).</summary>
        void BetLockServer(ulong rider)
        {
            if (!IsServer) return;
            if (m_BetPhase == BetPhase.Open) BetCloseServer();
            if (m_BetPhase != BetPhase.Closed || rider != m_BetRider) { if (m_BetPhase != BetPhase.None) BetResetServer(); return; }
            m_BetPhase = BetPhase.Flying;
            m_BetLockAt = Time.time;
        }

        void BetNoteBonkServer(ulong rider) { if (m_BetPhase == BetPhase.Flying && rider == m_BetRider) m_BetBonk = true; }

        /// <summary>Binici indi (1 ağ, 2 yer, 3 deniz) → hesap.</summary>
        void BetResolveServer(ulong rider, byte kind)
        {
            if (!IsServer || m_BetPhase != BetPhase.Flying || rider != m_BetRider) return;
            byte outcome = (byte)BetOutcome(kind);
            bool pg = Playground.IsActive;
            var nm = NightManager.Instance;
            if (nm != null && nm.IsNight && m_BetProfitNightNo != nm.NightNumber) { m_BetProfitNightNo = nm.NightNumber; m_BetProfitNight = 0; }
            int total = 0;
            foreach (var kv in m_Wagers)
            {
                int stake = BetAmounts[kv.Value.tier];
                int net;
                if (kv.Value.choice == outcome)
                {
                    int profit = Mathf.RoundToInt(stake * (BetOdds[kv.Value.choice] - 1f));
                    if (!pg) { profit = Mathf.Min(profit, Mathf.Max(0, BetNightProfitCap - m_BetProfitNight)); m_BetProfitNight += profit; }
                    net = profit;
                }
                else net = -stake;
                total += net;
                var bp = PlayerController.Get(kv.Key);
                string who = bp != null ? bp.Nickname : Loc.K("toast.someone");
                if (nm != null)
                {
                    nm.RecordBetServer(kv.Key, net);
                    if (net > 0) nm.BroadcastToast(Loc.Pack("cat.bet.won", who, net), ToastKind.Good);
                    else if (kv.Value.choice == outcome) nm.BroadcastToast(Loc.Pack("cat.bet.wonCapped", who), ToastKind.Info);
                    else nm.BroadcastToast(Loc.Pack("cat.bet.lost", who, stake), ToastKind.Info);
                }
                BetResultRpc(kv.Key, net, outcome);
            }
            if (!pg && nm != null) nm.ApplyBetServer(total);
            if (m_BetBonk && nm != null) nm.BroadcastToast(Loc.Pack("cat.bet.bonk"), ToastKind.Info);
            Debug.Log($"[FENER] İddia: sonuç {outcome} (iniş {kind}), {m_Wagers.Count} iddia, kasaya {total:+0;-0;0}{(pg ? " (playground: kasa oynamadı)" : "")}, gece kârı {m_BetProfitNight}/{BetNightProfitCap}");
            BetResetServer();
        }
        int m_BetProfitNightNo = -1;

        void BetVoidServer(string why)
        {
            if (m_BetPhase == BetPhase.None) return;
            bool had = m_Wagers.Count > 0 && m_BetPhase != BetPhase.Open;
            if (m_BetPhase == BetPhase.Open) BetClosedRpc(m_BetRound);
            if (had && NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("cat.bet.void"), ToastKind.Info);
            Debug.Log($"[FENER] İddia: defter iptal ({why})");
            BetResetServer();
        }

        /// <summary>SUNUCU: binici fırlatılmadan indi / sıfırlama → defter iptal (para oynamaz).</summary>
        void BetCancelServer() { if (IsServer) BetVoidServer("binici indi"); }

        void BetResetServer() { m_BetPhase = BetPhase.None; m_BetRider = ulong.MaxValue; m_Wagers.Clear(); m_BetBonk = false; }

        int PendingStakes(ulong except)
        {
            int s = 0;
            foreach (var kv in m_Wagers) if (kv.Key != except) s += BetAmounts[kv.Value.tier];
            return s;
        }

        // ---------------------------------------------------------------- istemci → sunucu
        /// <summary>İSTEMCİ: iddiaya gir (0 ağ, 1 kara, 2 deniz). Aynı seçime tekrar → tutar bir kademe artar.</summary>
        public void RequestBet(int round, int choice) { if (IsSpawned && choice >= 0 && choice < BetChoiceCount) BetPlaceRpc(round, (byte)choice); }

        [Rpc(SendTo.Server)]
        void BetPlaceRpc(int round, byte choice, RpcParams rp = default)
        {
            ulong id = rp.Receive.SenderClientId;
            if (m_BetPhase != BetPhase.Open || round != m_BetRound || id == m_BetRider || choice >= BetChoiceCount) return;
            if (Time.time - m_BetOpenAt > BetWindow + 0.4f) return;
            var p = PlayerController.Get(id);
            if (p == null) return;
            int tier = 0;
            if (m_Wagers.TryGetValue(id, out var w)) tier = w.choice == choice ? Mathf.Min(w.tier + 1, BetAmounts.Length - 1) : w.tier;
            if (!Playground.IsActive)
            {
                var nm = NightManager.Instance;
                int free = (nm != null ? nm.TeamMoney : 0) - PendingStakes(id);
                while (tier > 0 && BetAmounts[tier] > free) tier--;
                if (BetAmounts[tier] > free)
                {
                    BetAckRpc(round, choice, 0, RpcTarget.Single(id, RpcTargetUse.Temp));
                    return;
                }
            }
            m_Wagers[id] = new Wager { choice = choice, tier = (byte)tier };
            BetAckRpc(round, choice, BetAmounts[tier], RpcTarget.Single(id, RpcTargetUse.Temp));
        }

        // ---------------------------------------------------------------- sunucu → istemci
        [Rpc(SendTo.ClientsAndHost)]
        void BetOpenRpc(int round, ulong rider, float window)
        {
            var me = PlayerController.Local;
            if (me == null || me.OwnerClientId == rider) return;
            if (Vector3.Distance(me.transform.position, SeatPosition) > BetNearRange) return;
            try { OnBetOpened?.Invoke(round, rider, window); } catch (Exception e) { Debug.LogException(e); }
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void BetAckRpc(int round, byte choice, int amount, RpcParams rp)
        {
            try { OnBetAck?.Invoke(round, choice, amount); } catch (Exception e) { Debug.LogException(e); }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BetClosedRpc(int round)
        {
            try { OnBetClosed?.Invoke(round); } catch (Exception e) { Debug.LogException(e); }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BetResultRpc(ulong bettor, int net, byte outcome)
        {
            var pc = PlayerController.Get(bettor);
            if (net > 0 && pc != null)
            {
                // kazanana kâğıt konfeti (defter yaprakları) + kısa parıltı
                Vector3 head = pc.transform.position + Vector3.up * 2.1f;
                ParticlePresets.SpawnBreakBurst(head, new Color(0.96f, 0.9f, 0.62f), 26);
                ParticlePresets.SpawnBreakBurst(head, new Color(0.85f, 0.28f, 0.22f), 12);
                Sfx.Play("deposit", head);
            }
            try { OnBetResult?.Invoke(bettor, net, outcome); } catch (Exception e) { Debug.LogException(e); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetBetStatics() { OnBetOpened = null; OnBetAck = null; OnBetClosed = null; OnBetResult = null; }
    }
}
