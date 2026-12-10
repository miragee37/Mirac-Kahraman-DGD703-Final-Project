// [M2] İstasyon kurulumları merkezi kaydı (GDD ÇEKİRDEK DÖNGÜ v3 madde 2/5): kurulumlar listesi, "İstasyon: x/y", olaylar,
// "bu gece kurulanlar", PARÇA PARÇA satın alma (GDD 2b; her sipariş tek parçalı küçük KitCrate doğurur), Gece 1 öğretici (bedava TEK kısa boru), sezon sıfırlama.
// StationSystems ağ nesnesinin kökünde durur; Installation + InstallPoint + FuelDepot çocuklarıdır.
//
// UI / rapor / mancınık agent'ları için API:
//   StationManager.Instance, .Installations, .Get(id), .CompletedCount/.InstallationCount, .PointsInstalled/.PointsTotal, .HudText
//   static OnPointInstalled(Installation, int pointIndex)   — herkeste (sunucu+istemci), nokta ağdan "kurulu" olunca
//   static OnInstallationCompleted(Installation)            — herkeste, son nokta takılınca
//   static OnStationsChanged()                               — herkeste, her nokta değişiminde (sıfırlama dahil) → HUD yenile
//   .CompletedThisNight (List<string> id)                    — kulübe evresinden beri tamamlananlar (vardiya raporu "Bu gece kurulanlar")
//   CanBuyPart(id, part, out reason) / PartBlockOf(...), RequestBuyPart(id, part) (istemci→sunucu), static OnPartPurchaseResult(id, part, ok, message) (yalnız alıcıda)
//   PendingOf / OwnedOf / StillNeededOf(inst, part) — takılı + bekleyen (sandık/dünya) sayımı (herkeste)
//   BuyPartServer(id, part, buyer, free, out reason), DebugSpawnMissingPartsServer(id) (SUNUCU), DebugCompleteServer(id), DebugResetServer()
//   static OnTelegraph(string text) — herkeste: istasyon telgrafı (HUD telgraf şeridinde gösterir)
// Komut satırı (test): -stationkit pipeline[,catapult]  → ilk kulübe evresinde eksik TÜM parçalar tek büyük sandıkta (bedava).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Visual;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class StationManager : NetworkBehaviour
    {
        public static StationManager Instance { get; private set; }

        /// <summary>Herkeste: (kurulum, nokta indeksi) kuruldu.</summary>
        public static event Action<Installation, int> OnPointInstalled;
        /// <summary>Herkeste: kurulum tamamlandı.</summary>
        public static event Action<Installation> OnInstallationCompleted;
        /// <summary>Herkeste: herhangi bir nokta değişti (sıfırlama dahil).</summary>
        public static event Action OnStationsChanged;
        /// <summary>Alıcı istemcide: parça siparişi sonucu (kurulum id, parça, başarılı, mesaj).</summary>
        public static event Action<string, StationPart, bool, string> OnPartPurchaseResult;
        /// <summary>Herkeste: istasyon telgrafı (yerelleştirilmiş metin).</summary>
        public static event Action<string> OnTelegraph;

        [Header("Gece 1 öğretici")]
        [Tooltip("Gece 1'in bu oranında (boru hattında hiç takılı/bekleyen parça yoksa) bedava TEK kısa boru + telgraf")]
        [SerializeField] float tutorialKitAt01 = 0.45f;
        [Tooltip("Gece 1 öğretici açık mı")]
        [SerializeField] bool tutorialEnabled = true;

        Installation[] m_Installations = new Installation[0];
        NetworkList<FixedString32Bytes> m_CompletedThisNight;
        bool m_TutorialFiredThisNight;
        bool m_CmdKitDone;

        // ---------------------------------------------------------------- genel API
        public IReadOnlyList<Installation> Installations => m_Installations;
        public int InstallationCount => m_Installations.Length;
        public int CompletedCount { get { int n = 0; foreach (var i in m_Installations) if (i != null && i.IsComplete) n++; return n; } }
        public int PointsTotal { get { int n = 0; foreach (var i in m_Installations) if (i != null) n += i.Total; return n; } }
        public int PointsInstalled { get { int n = 0; foreach (var i in m_Installations) if (i != null) n += i.InstalledCount; return n; } }
        /// <summary>HUD kâğıdı: "İstasyon: 1/2 kurulum".</summary>
        public string HudText => Loc.F("st.hud", CompletedCount, InstallationCount);

        public Installation Get(string id)
        {
            foreach (var i in m_Installations) if (i != null && i.Id == id) return i;
            return null;
        }
        public static bool IsComplete(string id) { var sm = Instance; var i = sm != null ? sm.Get(id) : null; return i != null && i.IsComplete; }

        public List<string> CompletedThisNight
        {
            get
            {
                var l = new List<string>();
                if (m_CompletedThisNight != null && IsSpawned) foreach (var s in m_CompletedThisNight) l.Add(s.ToString());
                return l;
            }
        }

        void Awake()
        {
            Instance = this;
            m_CompletedThisNight = new NetworkList<FixedString32Bytes>();
            m_Installations = GetComponentsInChildren<Installation>(true);
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnHubStartedServer += HandleHub;
                NightManager.OnRunResetServer += HandleRunReset;
            }
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnHubStartedServer -= HandleHub;
            NightManager.OnRunResetServer -= HandleRunReset;
        }

        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        // ---------------------------------------------------------------- olaylar (Installation'dan)
        internal static void RaisePointChanged(Installation inst, InstallPoint p, bool was, bool now)
        {
            var sm = Instance;
            if (now && !was)
            {
                Safe(() => OnPointInstalled?.Invoke(inst, inst.IndexOf(p)));
                if (inst.IsComplete)
                {
                    Safe(() => OnInstallationCompleted?.Invoke(inst));
                    if (sm != null && sm.IsServer) sm.HandleCompletedServer(inst);
                }
            }
            Safe(() => OnStationsChanged?.Invoke());
        }

        static void Safe(Action a) { try { a(); } catch (Exception e) { Debug.LogException(e); } }

        void HandleCompletedServer(Installation inst)
        {
            if (m_Restoring) return; // [v0.15.1 SEZON KAYDI] kayıttan kurulan: "bu gece kuruldu" + kutlama yok
            var key = new FixedString32Bytes(inst.Id);
            if (!m_CompletedThisNight.Contains(key)) m_CompletedThisNight.Add(key);
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("st.toast.done." + inst.Id), ToastKind.Good);
            Sfx.PlayNet("lamp_on", inst.Points.Count > 0 && inst.Points[inst.Points.Count - 1] != null ? inst.Points[inst.Points.Count - 1].Center : transform.position);
            Debug.Log($"[FENER] Kurulum TAMAMLANDI: {inst.Id}");
        }

        // ---------------------------------------------------------------- gece akışı (SUNUCU)
        void HandleNightStarted() { m_TutorialFiredThisNight = false; }

        void HandleHub()
        {
            m_CompletedThisNight.Clear();
            // açılmış (boş) sandıklar ertesi gün kaldırılır
            foreach (var c in new List<KitCrate>(KitCrate.All)) if (c != null && c.IsSpawned && c.IsOpened) c.DespawnServer();
            TryCommandLineKit();
        }

        void HandleRunReset() { DebugResetServer(); }

        void Update()
        {
            if (!IsSpawned || !IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null) return;
            if (!m_CmdKitDone && nm.Phase == GamePhase.Hub) TryCommandLineKit();
            // Gece 1 öğretici (GDD 2b): gece ortasında bedava TEK kısa boru ("Ambarda bir boru parçası bulundu"); kalanı şafakta dükkândan
            if (tutorialEnabled && nm.IsNight && nm.NightIndex == 0 && !m_TutorialFiredThisNight && nm.TimeOfNight01 >= tutorialKitAt01)
            {
                m_TutorialFiredThisNight = true;
                var pipe = Get(StationCatalog.Pipeline);
                if (pipe != null && pipe.InstalledCount == 0 && !HasPendingParts(pipe))
                {
                    if (BuyPartServer(StationCatalog.Pipeline, StationPart.PipeShort, ulong.MaxValue, true, out _))
                    {
                        TelegraphServer(Loc.Pack("st.tg.pipeFound"));
                        Debug.Log("[FENER] Gece 1 öğretici: bedava tek kısa boru sandığı doğdu");
                    }
                }
            }
        }

        /// <summary>Bu kurulum için bekleyen (açılmamış sandık ya da yerde) parça var mı?</summary>
        public bool HasPendingParts(Installation inst)
        {
            if (inst == null) return false;
            foreach (var c in KitCrate.All) if (c != null && c.IsSpawned && !c.IsOpened && c.KitId == inst.Id) return true;
            var miss = inst.MissingParts();
            foreach (var it in StationPartItem.All) if (it != null && it.Grabbable != null && it.Grabbable.IsSpawned && miss.Contains(it.Part)) return true;
            return false;
        }

        void TryCommandLineKit()
        {
            if (m_CmdKitDone || !IsServer) return;
            m_CmdKitDone = true;
            try
            {
                var a = Environment.GetCommandLineArgs();
                for (int i = 0; i + 1 < a.Length; i++)
                    if (a[i] == "-stationkit")
                        foreach (var id in a[i + 1].Split(','))
                            if (!string.IsNullOrEmpty(id)) { var cr = DebugSpawnMissingPartsServer(id.Trim()); Debug.Log($"[FENER] -stationkit {id}: {(cr != null ? "eksik parça sandığı doğdu" : "doğmadı")}"); }
            }
            catch (Exception e) { Debug.LogWarning("[FENER] -stationkit: " + e.Message); }
        }

        // ---------------------------------------------------------------- telgraf
        /// <summary>SUNUCU: herkese istasyon telgrafı (Loc.Pack metni).</summary>
        public void TelegraphServer(string packed) { if (IsServer && IsSpawned) TelegraphRpc(packed); }

        [Rpc(SendTo.ClientsAndHost)]
        void TelegraphRpc(string packed)
        {
            string text = Loc.Resolve(packed);
            if (OnTelegraph == null) { GameplayEvents.RaiseToast(text, ToastKind.Info); return; }
            Safe(() => OnTelegraph?.Invoke(text));
        }

        // ---------------------------------------------------------------- parça parça satın alma (GDD 2b)
        /// <summary>Herkeste: bu kurulum için bu türden bekleyen parça (açılmamış sandıkta + dünyada duran) sayısı.</summary>
        public int PendingOf(Installation inst, StationPart part)
        {
            if (inst == null) return 0;
            int n = 0;
            foreach (var c in KitCrate.All) if (c != null && c.IsSpawned && c.KitId == inst.Id) n += c.CountOf(part);
            foreach (var it in StationPartItem.All) if (it != null && it.Part == part && it.Grabbable != null && it.Grabbable.IsSpawned) n++;
            return n;
        }

        /// <summary>Herkeste: bu türden sahip olunan (takılı + bekleyen) parça.</summary>
        public int OwnedOf(Installation inst, StationPart part) => inst == null ? 0 : inst.InstalledOf(part) + PendingOf(inst, part);

        /// <summary>Herkeste: bu türden daha kaç parça ısmarlanabilir (gerekli − takılı − bekleyen).</summary>
        public int StillNeededOf(Installation inst, StationPart part) => inst == null ? 0 : Mathf.Max(0, inst.NeededOf(part) - OwnedOf(inst, part));

        /// <summary>Dükkân satırının kısa engel sebebi.</summary>
        public enum PartBlock { None, Closed, Built, Enough, HubOnly, NoMoney, FullOnly }

        /// <summary>UI: bu parça şu an ısmarlanabilir mi? reason = yerelleştirilmiş (uzun) sebep.</summary>
        public bool CanBuyPart(string installId, StationPart part, out string reason) => PartBlockOf(installId, part, out reason) == PartBlock.None;

        public PartBlock PartBlockOf(string installId, StationPart part, out string reason)
        {
            var nm = NightManager.Instance;
            var inst = Get(installId);
            if (nm == null || inst == null || !inst.Uses(part)) { reason = Loc.T("shop.closed"); return PartBlock.Closed; }
            if (StationCatalog.DemoLocked(installId)) { reason = Loc.T("st.shop.fullOnlyLong"); return PartBlock.FullOnly; } // [DEMO VİTRİNİ] sunucu da reddeder
            if (inst.IsComplete) { reason = Loc.T("st.shop.built"); return PartBlock.Built; }
            if (StillNeededOf(inst, part) <= 0) { reason = Loc.T("st.shop.enough"); return PartBlock.Enough; }
            if (nm.Phase != GamePhase.Hub) { reason = Loc.T("shop.hubOnly"); return PartBlock.HubOnly; }
            int price = StationCatalog.PartPrice(part);
            if (nm.TeamMoney < price) { reason = Loc.F("shop.noMoney", nm.TeamMoney, price); return PartBlock.NoMoney; }
            reason = "";
            return PartBlock.None;
        }

        /// <summary>İstemci (UI): parça siparişi. Sonuç OnPartPurchaseResult ile gelir.</summary>
        public void RequestBuyPart(string installId, StationPart part) { if (IsSpawned) BuyPartRpc(installId, (byte)part); }

        [Rpc(SendTo.Server)]
        void BuyPartRpc(string installId, byte part, RpcParams rp = default)
        {
            ulong buyer = rp.Receive.SenderClientId;
            bool ok = BuyPartServer(installId, (StationPart)part, buyer, false, out string reason);
            PartResultRpc(installId, part, ok, reason ?? "", RpcTarget.Single(buyer, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void PartResultRpc(string installId, byte part, bool ok, string message, RpcParams rp)
        {
            Sfx.PlayUI(ok ? "purchase" : "ui_click");
            Safe(() => OnPartPurchaseResult?.Invoke(installId, (StationPart)part, ok, message));
        }

        /// <summary>SUNUCU: tek parça ısmarla → tek parçalı küçük sandık ambarın önündeki boş sandık noktasına doğar.
        /// free: bedava (öğretici/test) — evre/kasa kontrolü yok ama "gerekenden fazla" kuralı yine geçerli.</summary>
        public bool BuyPartServer(string installId, StationPart part, ulong buyer, bool free, out string reason)
        {
            reason = "";
            if (!IsServer) return false;
            var nm = NightManager.Instance;
            var inst = Get(installId);
            if (inst == null || !inst.Uses(part)) { reason = Loc.T("shop.closed"); Debug.LogWarning($"[FENER] Parça: bilinmeyen kurulum/parça {installId}/{part}"); return false; }
            if (!free && !CanBuyPart(installId, part, out reason)) return false;
            if (inst.IsComplete) { reason = Loc.T("st.shop.built"); return false; }
            if (StillNeededOf(inst, part) <= 0) { reason = Loc.T("st.shop.enough"); return false; }
            int price = StationCatalog.PartPrice(part);
            if (!free && (nm == null || !nm.TrySpendServer(price))) { reason = Loc.F("shop.noMoney", nm != null ? nm.TeamMoney : 0, price); return false; }
            var crate = SpawnCrateServer(installId, new List<StationPart> { part });
            if (crate == null) { reason = Loc.T("shop.closed"); if (!free && nm != null) nm.DebugAddMoneyServer(price); return false; }
            if (nm != null && !free)
            {
                var p = Fener.Player.PlayerController.Get(buyer);
                nm.BroadcastToast(Loc.Pack("st.toast.bought", p != null ? p.Nickname : Loc.K("toast.someone"), Loc.K(StationCatalog.PartKey(part))), ToastKind.Good);
                reason = Loc.F("st.shop.boughtSelf", StationCatalog.PartName(part));
            }
            Debug.Log($"[FENER] Parça sandığı doğdu: {installId}/{part} ({(free ? "bedava" : price + " akçe")}) @ {crate.transform.position}");
            return true;
        }

        /// <summary>SUNUCU (test / -stationkit): bu kurulumun hâlâ eksik (takılı + bekleyen dışı) tüm parçaları tek büyük sandıkta. Sandık ya da null.</summary>
        public KitCrate DebugSpawnMissingPartsServer(string installId)
        {
            if (!IsServer) return null;
            var inst = Get(installId);
            if (inst == null || inst.IsComplete) return null;
            var parts = new List<StationPart>();
            foreach (var t in inst.PartTypes) { int n = StillNeededOf(inst, t); for (int i = 0; i < n; i++) parts.Add(t); }
            if (parts.Count == 0) return null;
            var crate = SpawnCrateServer(installId, parts);
            Debug.Log($"[FENER] Test: eksik parça sandığı {installId} ({parts.Count} parça) {(crate != null ? "doğdu" : "DOĞMADI")}");
            return crate;
        }

        KitCrate SpawnCrateServer(string installId, List<StationPart> parts)
        {
            var pf = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            if (pf == null || pf.kitCrate == null) { Debug.LogWarning("[FENER] Parça sandığı prefab'ı yok"); return null; }
            int slot = FreeCrateSlot();
            Vector3 pos = SlotPos(slot);
            var no = SpawnDirector.SpawnNetworkPrefab(pf.kitCrate, pos, Quaternion.Euler(0f, StationAnchors.KitCrateYaw, 0f));
            var crate = no != null ? no.GetComponent<KitCrate>() : null;
            if (crate == null) return null;
            crate.SetupServer(installId, parts);
            return crate;
        }

        static Vector3 SlotPos(int s)
        {
            var spots = StationAnchors.KitCrateSpots;
            return spots[s % spots.Length] + (s >= spots.Length ? new Vector3(0f, 0f, 1.6f * (s / spots.Length)) : Vector3.zero);
        }
        int FreeCrateSlot()
        {
            var spots = StationAnchors.KitCrateSpots;
            for (int s = 0; s < spots.Length * 4; s++)
            {
                Vector3 p = SlotPos(s);
                bool used = false;
                foreach (var c in KitCrate.All) if (c != null && c.IsSpawned && Vector3.Distance(c.transform.position, p) < 1.0f) used = true;
                if (!used) return s;
            }
            return 0;
        }

        // ---------------------------------------------------------------- [v0.15.1] sezon kaydı (SUNUCU)
        bool m_Restoring;

        /// <summary>SUNUCU (sezon kaydı): bu kurulumun bekleyen (sandıkta + yerde) parçaları. Yerdeki parçalar türe göre havuzdan
        /// kurulumlara paylaştırılır (aynı parça iki kuruluma sayılmasın) → pool çağıran tarafından tutulur.</summary>
        public List<StationPart> CapturePendingServer(Installation inst, Dictionary<StationPart, int> loosePool)
        {
            var l = new List<StationPart>();
            if (inst == null) return l;
            foreach (var t in inst.PartTypes)
            {
                int room = Mathf.Max(0, inst.NeededOf(t) - inst.InstalledOf(t));
                int crate = 0;
                foreach (var c in KitCrate.All) if (c != null && c.IsSpawned && c.KitId == inst.Id) crate += c.CountOf(t);
                crate = Mathf.Min(crate, room);
                int loose = 0;
                if (loosePool != null && loosePool.TryGetValue(t, out int have) && have > 0) { loose = Mathf.Min(have, room - crate); loosePool[t] = have - loose; }
                for (int i = 0; i < crate + loose; i++) l.Add(t);
            }
            return l;
        }

        /// <summary>SUNUCU (sezon kaydı): kurulum noktalarını ("10110") ve bekleyen parçaları (tek sandıkta) geri kurar. Kutlama/telgraf yok.</summary>
        public void RestoreServer(string id, string points, List<StationPart> pending)
        {
            if (!IsServer) return;
            var inst = Get(id);
            if (inst == null) { Debug.LogWarning($"[FENER] Sezon kaydı: bilinmeyen kurulum '{id}' atlandı"); return; }
            m_Restoring = true;
            try
            {
                var pts = inst.Points;
                for (int i = 0; i < pts.Count; i++)
                    if (pts[i] != null) pts[i].SetInstalledServer(points != null && i < points.Length && points[i] == '1');
            }
            finally { m_Restoring = false; }
            m_CompletedThisNight.Clear();
            if (pending == null || pending.Count == 0 || inst.IsComplete || StationCatalog.DemoLocked(id)) return;
            var parts = new List<StationPart>();
            var room = new Dictionary<StationPart, int>();
            foreach (var p in pending)
            {
                if (!inst.Uses(p)) continue;
                if (!room.TryGetValue(p, out int r)) r = StillNeededOf(inst, p);
                if (r <= 0) continue;
                room[p] = r - 1;
                parts.Add(p);
            }
            if (parts.Count == 0) return;
            var crate = SpawnCrateServer(id, parts);
            Debug.Log($"[FENER] Sezon kaydı: {id} bekleyen {parts.Count} parça sandığı {(crate != null ? "doğdu" : "DOĞMADI")}");
        }

        // ---------------------------------------------------------------- test / sıfırlama (SUNUCU)
        /// <summary>SUNUCU: kurulumu parçasız tamamla (test kancası).</summary>
        public void DebugCompleteServer(string id) { var i = Get(id); if (IsServer && i != null) i.SetAllServer(true); }

        /// <summary>SUNUCU: tüm kurulumları boşalt, depo 0, sandık + parçaları sil (3 ihtar → yeni sezon).</summary>
        public void DebugResetServer()
        {
            if (!IsServer) return;
            foreach (var i in m_Installations) if (i != null) i.SetAllServer(false);
            foreach (var c in new List<KitCrate>(KitCrate.All)) if (c != null && c.IsSpawned) c.DespawnServer();
            foreach (var it in new List<StationPartItem>(StationPartItem.All))
            {
                if (it == null || it.Grabbable == null || !it.Grabbable.IsSpawned) continue;
                it.Grabbable.ReleaseAllServer();
                try { it.Grabbable.NetworkObject.Despawn(true); } catch (Exception e) { Debug.LogWarning("[FENER] Parça despawn: " + e.Message); }
            }
            foreach (var d in GetComponentsInChildren<FuelDepot>(true)) d.ResetServer();
            m_CompletedThisNight.Clear();
            Debug.Log("[FENER] İstasyon kurulumları sıfırlandı (yeni sezon)");
        }
    }
}
