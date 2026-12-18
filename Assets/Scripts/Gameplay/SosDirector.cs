// [M5 kod] Kör Gece: TELSİZ KULÜBESİ → SOS → ENKAZ AVI (SUNUCU yetkili; EclipseSystems ağ nesnesinde, EclipseManager'ın yanında).
// Akış: tutulmalı gecede gecenin ~%22 ve ~%55'inde telsiz ÇALAR (EventDirector BÜYÜK talep, EventKind.Sos) → telgraf + telsizde kırmızı
// lamba/cızırtı + HUD oku. Biri telsizde [E basılı tut] 2.5 sn dinlerse SOS alınır: oyuncu sayısına göre 1–2 ENKAZ NOKTASI açılır,
// her noktada değerli eşyalar (bazıları iki kişilik) + kırmızı işaret fişeği ışığı. Eşyalar Teslim Sandığı'na gidince değeri + eşya başı
// ikramiye; hepsi teslim edilirse tam set ikramiyesi. Telsiz 120 sn açılmazsa sinyal kesilir; av 300 sn sonra biter (eşyalar kalır, ikramiye yok).
// SANAT SÖZLEŞMESİ (sahnedeki adlar, isimle aranır; yoksa yedek konum): "RadioUse" (telsiz [E] noktası), "WreckSite_0..N" (enkaz noktaları),
// "LootSpot_*" (eşya noktaları: tercihen WreckSite'ın altında; yoksa 30 m içindeki genel LootSpot'lar; o da yoksa enkazın çevresinde halka).
// Test/Playground: DebugRingServer() (telsizi çaldır), DebugAnswerServer() (enkazı hemen aç) — yönetmeni atlar.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fener.Gameplay
{
    public class SosDirector : NetworkBehaviour
    {
        public static SosDirector Instance { get; private set; }

        [Header("Bağlantılar (builder doldurur)")]
        [Tooltip("Telsiz [E] tetiği (RadioSet; çalışma anında RadioUse noktasına taşınır)")] [SerializeField] Transform radioTrigger;
        [Tooltip("SOS enkaz eşyaları (NetworkObject + Grabbable + ValuableItem). Bazıları iki kişilik.")] [SerializeField] GameObject[] lootPrefabs;

        [Header("Zamanlama")]
        [Tooltip("Telsizin çaldığı anlar (gecenin oranı)")] [SerializeField] float[] callAt = { 0.22f, 0.55f };
        [Tooltip("Telsiz bu kadar sn açılmazsa sinyal kesilir")] [SerializeField] float ringSeconds = 120f;
        [Tooltip("Dinleme (basılı tutma) süresi (sn)")] [SerializeField] float answerHold = 2.5f;
        [Tooltip("Enkaz avı süresi (sn) — sonra ikramiye kalkar")] [SerializeField] float huntSeconds = 300f;
        [Tooltip("[Olay yönetmeni] talep kuyrukta en çok bekler (sn)")] [SerializeField] float queueWait = 240f;

        [Header("Enkaz")]
        [Tooltip("Açılan enkaz noktası (1,2,3,4 oyuncu)")] [SerializeField] int[] sitesByPlayers = { 1, 1, 2, 2 };
        [Tooltip("SOS başına toplam eşya (1,2,3,4 oyuncu)")] [SerializeField] int[] lootByPlayers = { 3, 4, 6, 7 }; // [EKONOMİ 0.15]
        [Tooltip("Eşya başı ikramiye (akçe)")] [SerializeField] int perItemBonus = 20;
        [Tooltip("Hepsi teslim edilince ikramiye (akçe; oyuncu başı +%20)")] [SerializeField] int fullSetBonus = 80;

        readonly NetworkVariable<SosPhase> m_Phase = new NetworkVariable<SosPhase>(SosPhase.Idle);
        readonly NetworkVariable<Vector3> m_RadioPos = new NetworkVariable<Vector3>(Vector3.zero);
        readonly NetworkVariable<Vector3> m_SiteA = new NetworkVariable<Vector3>(Vector3.zero);
        readonly NetworkVariable<Vector3> m_SiteB = new NetworkVariable<Vector3>(Vector3.zero);
        readonly NetworkVariable<byte> m_LeftA = new NetworkVariable<byte>(0);
        readonly NetworkVariable<byte> m_LeftB = new NetworkVariable<byte>(0);
        readonly NetworkVariable<double> m_Deadline = new NetworkVariable<double>(0);

        // sunucu
        bool m_Resolved;
        Vector3 m_RadioWorld;
        readonly List<Transform> m_Sites = new List<Transform>();
        readonly List<Transform> m_GlobalLoot = new List<Transform>();
        readonly List<Vector3> m_FallbackSites = new List<Vector3>();
        readonly Dictionary<ulong, int> m_Loot = new Dictionary<ulong, int>(); // ağ id → hangi enkaz (0/1)
        readonly bool[] m_CallDone = new bool[4];
        EventTicket m_Ticket;
        int m_LastSite = -1;
        float m_CheckT;
        // gece istatistikleri (rapor)
        int m_Calls, m_Answered, m_Total, m_Found, m_Bonus, m_HuntTotal, m_HuntFound;
        // istemci
        Light m_RadioLight; readonly Light[] m_SiteLights = new Light[2];
        float m_BeepT; int m_SosCount;
        Fener.Audio.SoundHandle m_StaticSnd;

        // ---------------------------------------------------------------- API
        public SosPhase Phase => IsSpawned ? m_Phase.Value : SosPhase.Idle;
        public bool IsRinging => Phase == SosPhase.Ringing;
        public bool IsHunting => Phase == SosPhase.Hunt;
        public Vector3 RadioPosition => m_RadioPos.Value;
        public float AnswerHold => answerHold;
        public float HuntSecondsLeft => IsSpawned && IsHunting ? Mathf.Max(0f, (float)(m_Deadline.Value - NetworkManager.ServerTime.Time)) : 0f;
        /// <summary>SUNUCU (rapor): bu gece telsiz kaç kez çaldı / açıldı, SOS eşyası toplam / teslim, verilen ikramiye.</summary>
        public int CallsServer => m_Calls;
        public int AnsweredServer => m_Answered;
        public int TotalServer => m_Total;
        public int FoundServer => m_Found;
        public int BonusServer => m_Bonus;

        /// <summary>HUD hedef oku: çalıyorsa telsiz, avdaysa en yakın açık enkaz.</summary>
        public static bool TryGetMarker(Vector3 from, out Vector3 pos, out string key, out Transform root)
        {
            pos = default; key = null; root = null;
            var s = Instance;
            if (s == null || !s.IsSpawned) return false;
            if (s.m_Phase.Value == SosPhase.Ringing) { pos = s.m_RadioPos.Value + Vector3.up * 0.9f; key = "sosRadio"; root = s.radioTrigger; return true; }
            if (s.m_Phase.Value != SosPhase.Hunt) return false;
            bool a = s.m_LeftA.Value > 0, b = s.m_LeftB.Value > 0;
            if (!a && !b) return false;
            Vector3 pa = s.m_SiteA.Value, pb = s.m_SiteB.Value;
            bool useB = b && (!a || (pb - from).sqrMagnitude < (pa - from).sqrMagnitude);
            pos = (useB ? pb : pa) + Vector3.up * 1.6f; key = useB ? "sosB" : "sosA";
            return true;
        }

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_RadioPos.OnValueChanged += HandleRadioPos;
            PlaceTrigger(m_RadioPos.Value);
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnNightEndedServer += HandleNightEnded;
                NightManager.OnRunResetServer += HandleRunReset;
                DeliveryChest.OnDepositedServer += HandleDeposited;
                ValuableItem.OnBrokenServer += HandleBroken;
            }
        }

        public override void OnNetworkDespawn()
        {
            m_RadioPos.OnValueChanged -= HandleRadioPos;
            Unsub();
            DestroyLights();
        }

        public override void OnDestroy()
        {
            Unsub();
            DestroyLights();
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        void Unsub()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            NightManager.OnRunResetServer -= HandleRunReset;
            DeliveryChest.OnDepositedServer -= HandleDeposited;
            ValuableItem.OnBrokenServer -= HandleBroken;
        }

        void HandleRadioPos(Vector3 a, Vector3 b) => PlaceTrigger(b);

        void PlaceTrigger(Vector3 p)
        {
            if (radioTrigger == null || p == Vector3.zero) return;
            radioTrigger.position = p + Vector3.up * 0.9f;
        }

        void HandleNightStarted()
        {
            ResetNight();
            m_Calls = m_Answered = m_Total = m_Found = m_Bonus = 0;
        }

        void HandleNightEnded(bool success) => ResetNight(); // rapor EndNightServer içinde (bu olaydan önce) okundu
        void HandleRunReset() => ResetNight();

        void ResetNight()
        {
            Array.Clear(m_CallDone, 0, m_CallDone.Length);
            if (m_Ticket != null && !m_Ticket.IsFinished) m_Ticket.End();
            m_Ticket = null;
            m_Loot.Clear();
            m_HuntTotal = m_HuntFound = 0;
            if (IsServer && IsSpawned) { m_Phase.Value = SosPhase.Idle; m_LeftA.Value = 0; m_LeftB.Value = 0; }
        }

        // ---------------------------------------------------------------- sanat noktaları (isimle)
        void ResolveAnchorsServer()
        {
            if (m_Resolved) return;
            m_Resolved = true;
            Transform radio = null;
            m_Sites.Clear(); m_GlobalLoot.Clear();
            var scene = gameObject.scene.IsValid() ? gameObject.scene : SceneManager.GetActiveScene();
            foreach (var rootGo in scene.GetRootGameObjects())
                foreach (var t in rootGo.GetComponentsInChildren<Transform>(true))
                {
                    if (t == null || t.IsChildOf(transform)) continue;
                    string n = t.name;
                    if (radio == null && n == "RadioUse") radio = t;
                    else if (n.StartsWith("WreckSite", StringComparison.Ordinal)) m_Sites.Add(t);
                    else if (n.StartsWith("LootSpot", StringComparison.Ordinal)) m_GlobalLoot.Add(t);
                }
            m_Sites.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            // yedek: [M5 sanat] StationAnchors tablosu (sahnede ad yoksa aynı noktalar)
            m_RadioWorld = radio != null ? radio.position : StationAnchors.RadioUsePos;
            m_FallbackSites.Clear();
            for (int i = 0; i < StationAnchors.WreckSiteCount; i++) m_FallbackSites.Add(StationAnchors.WreckSitePos(i));
            if (m_FallbackSites.Count == 0) m_FallbackSites.Add(IslandAnchors.WreckBeach);
            m_RadioPos.Value = m_RadioWorld;
            PlaceTrigger(m_RadioWorld);
            Debug.Log($"[FENER] SOS: telsiz {(radio != null ? "RadioUse (sahne)" : "StationAnchors.RadioUsePos (yedek)")}, enkaz noktası {m_Sites.Count} (sahne) / {m_FallbackSites.Count} (tablo), LootSpot {m_GlobalLoot.Count}");
        }

        int SiteCount => m_Sites.Count > 0 ? m_Sites.Count : m_FallbackSites.Count;
        Vector3 SitePos(int i) => m_Sites.Count > 0 ? (m_Sites[i] != null ? m_Sites[i].position : Vector3.zero) : m_FallbackSites[i];

        List<Vector3> LootSpotsFor(int site, int count, System.Random rng)
        {
            var l = new List<Vector3>();
            Vector3 c = SitePos(site);
            if (m_Sites.Count > 0 && m_Sites[site] != null)
                foreach (var t in m_Sites[site].GetComponentsInChildren<Transform>(true))
                    if (t != m_Sites[site] && t.name.StartsWith("LootSpot", StringComparison.Ordinal)) l.Add(t.position);
            if (l.Count == 0)
                foreach (var t in m_GlobalLoot)
                    if (t != null && (t.position - c).sqrMagnitude < 30f * 30f) l.Add(t.position);
            if (l.Count == 0 && m_Sites.Count == 0 && site < StationAnchors.WreckSiteCount)
                for (int k = 0; k < StationAnchors.LootSpotsPerSite; k++) l.Add(StationAnchors.LootSpotPos(site, k));
            // karıştır
            for (int i = l.Count - 1; i > 0; i--) { int j = rng.Next(0, i + 1); var x = l[i]; l[i] = l[j]; l[j] = x; }
            // nokta az: var olanların yanına (±0.9 m) — kuru kumda kalsın
            for (int i = 0, n0 = l.Count; l.Count < count && n0 > 0 && i < count * 2; i++)
            {
                Vector3 b = l[i % n0];
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 q = b + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.9f;
                if (Physics.Raycast(q + Vector3.up * 20f, Vector3.down, out var h2, 40f, Layers.GroundMask, QueryTriggerInteraction.Ignore) && h2.point.y > IslandAnchors.SeaLevel + 0.3f) l.Add(h2.point);
            }
            int guard = 0;
            while (l.Count < count && guard++ < count * 6)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 2.5f + (float)rng.NextDouble() * 3.5f;
                Vector3 q = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (Physics.Raycast(q + Vector3.up * 30f, Vector3.down, out var hit, 60f, Layers.GroundMask, QueryTriggerInteraction.Ignore) && hit.point.y > IslandAnchors.SeaLevel + 0.2f)
                    l.Add(hit.point);
            }
            while (l.Count < count) l.Add(c);
            return l;
        }

        // ---------------------------------------------------------------- sunucu
        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer) ServerTick(Time.deltaTime);
            ClientTick(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            ResolveAnchorsServer();
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;
            if (GamePause.IsPaused && m_Deadline.Value > 0) m_Deadline.Value += GamePause.FrozenDelta; // [UI/UX] solo pause
            double now = NetworkManager.ServerTime.Time;

            // zamanlama: yalnız tutulmalı gecede, olay yönetmeninden BÜYÜK talep
            if (EclipseManager.IsEclipseNight && !Playground.IsActive && m_Phase.Value == SosPhase.Idle && (m_Ticket == null || m_Ticket.IsFinished))
            {
                float frac = nm.TimeOfNight01;
                for (int i = 0; i < callAt.Length && i < m_CallDone.Length; i++)
                {
                    if (m_CallDone[i] || frac < callAt[i]) continue;
                    m_CallDone[i] = true;
                    m_Ticket = EventDirector.Request(EventKind.Sos, EventSize.Big, () => RingServer(), () => m_Phase.Value != SosPhase.Idle,
                        queueWait, 3, () => Debug.Log("[FENER] SOS talebi düştü (kuyrukta bekledi)"), false, ringSeconds + huntSeconds + 30f);
                    break;
                }
            }

            switch (m_Phase.Value)
            {
                case SosPhase.Ringing:
                    if (now >= m_Deadline.Value) { m_Phase.Value = SosPhase.Idle; Toast("ecl.toast.sosLost", ToastKind.Info); }
                    break;
                case SosPhase.Hunt:
                    m_CheckT -= dt;
                    if (m_CheckT <= 0f) { m_CheckT = 1f; PruneLoot(); }
                    if (m_Loot.Count == 0) { EndHunt(); break; }
                    if (now >= m_Deadline.Value) { Toast("ecl.toast.sosOver", ToastKind.Info); EndHunt(); }
                    break;
            }
        }

        /// <summary>SUNUCU: telsizi çaldır (talep başladı). false → başlayamadı.</summary>
        bool RingServer()
        {
            if (!IsServer || m_Phase.Value != SosPhase.Idle) return false;
            ResolveAnchorsServer();
            m_Phase.Value = SosPhase.Ringing;
            m_Deadline.Value = NetworkManager.ServerTime.Time + ringSeconds;
            m_Calls++;
            Telegraph("ecl.tg.radio");
            Toast("ecl.toast.radio", ToastKind.Warning);
            Debug.Log("[FENER] SOS: telsiz çalıyor");
            return true;
        }

        /// <summary>SUNUCU: telsiz dinlendi → SOS, enkaz noktaları + eşyalar.</summary>
        public void AnswerServer(ulong clientId)
        {
            if (!IsServer || m_Phase.Value != SosPhase.Ringing) return;
            var nm = NightManager.Instance;
            int pc = nm != null ? nm.PlayerCount : 1;
            var rng = new System.Random((nm != null ? nm.NightSeed : 1) * 13 + m_Calls * 101);
            int sites = Mathf.Clamp(Pick(sitesByPlayers, pc, 1), 1, Mathf.Min(2, SiteCount));
            int total = Mathf.Max(sites, Pick(lootByPlayers, pc, 4));

            // enkaz seçimi (bir önceki çağrıyla aynısı olmasın)
            var chosen = new List<int>();
            int guard = 0;
            while (chosen.Count < sites && guard++ < 20)
            {
                int s = rng.Next(0, SiteCount);
                if (chosen.Contains(s) || (s == m_LastSite && SiteCount > sites)) continue;
                chosen.Add(s);
            }
            for (int s = 0; chosen.Count < sites && s < SiteCount; s++) if (!chosen.Contains(s)) chosen.Add(s);
            m_LastSite = chosen[0];

            m_Loot.Clear();
            RevealNear(SitePos(chosen[0])); if (chosen.Count > 1) RevealNear(SitePos(chosen[1])); // host: enkaz eşyalardan önce görünsün (collider yerinde)
            int[] per = new int[2];
            for (int k = 0; k < chosen.Count; k++)
            {
                int n = total / chosen.Count + (k < total % chosen.Count ? 1 : 0);
                per[k] = SpawnLootAt(k, chosen[k], n, rng);
            }
            m_HuntTotal = per[0] + per[1]; m_HuntFound = 0;
            m_Total += m_HuntTotal;
            m_SiteA.Value = SitePos(chosen[0]);
            m_SiteB.Value = chosen.Count > 1 ? SitePos(chosen[1]) : Vector3.zero;            m_LeftA.Value = (byte)per[0]; m_LeftB.Value = (byte)per[1];
            m_Answered++;
            m_Phase.Value = SosPhase.Hunt;
            m_Deadline.Value = NetworkManager.ServerTime.Time + huntSeconds;
            var who = PlayerController.Get(clientId);
            Telegraph(chosen.Count > 1 ? "ecl.tg.sos2" : "ecl.tg.sos");
            if (nm != null) nm.BroadcastToast(Loc.Pack("ecl.toast.sos", who != null ? who.Nickname : "?", m_HuntTotal), ToastKind.Good);
            Sfx.PlayNet("radio_dial", m_RadioWorld); // [Ses M4–M6] istasyon yakalandı (telgraf şeridi kendi sesini çalar)
            Debug.Log($"[FENER] SOS alındı ({(who != null ? who.Nickname : "?")}): {chosen.Count} enkaz, {m_HuntTotal} eşya");
        }

        int SpawnLootAt(int slot, int site, int count, System.Random rng)
        {
            if (lootPrefabs == null || lootPrefabs.Length == 0 || count <= 0) { Debug.LogWarning("[FENER] SOS: enkaz eşyası prefab'ı yok"); return 0; }
            var heavy = new List<GameObject>(); var light = new List<GameObject>();
            foreach (var p in lootPrefabs)
            {
                if (p == null) continue;
                var g = p.GetComponent<Grabbable>();
                if (g != null && g.RequiresTwo) heavy.Add(p); else light.Add(p);
            }
            if (heavy.Count + light.Count == 0) return 0;
            var spots = LootSpotsFor(site, count, rng);
            int made = 0;
            for (int i = 0; i < count; i++)
            {
                // her enkazda bir ağır (iki kişilik) parça, kalanı hafif
                var list = (i == 0 && heavy.Count > 0) || light.Count == 0 ? heavy : light;
                var prefab = list[rng.Next(0, list.Count)];
                Vector3 p = spots[i % spots.Count] + Vector3.up * 0.5f;
                var no = SpawnDirector.SpawnNetworkPrefab(prefab, p, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                if (no == null) continue;
                m_Loot[no.NetworkObjectId] = slot;
                made++;
            }
            return made;
        }

        void HandleDeposited(ValuableItem v, ulong who, int amount)
        {
            if (!IsServer || v == null || !m_Loot.TryGetValue(v.NetworkObjectId, out int slot)) return;
            m_Loot.Remove(v.NetworkObjectId);
            DecSite(slot);
            m_Found++; m_HuntFound++;
            var nm = NightManager.Instance;
            if (nm == null) return;
            int pc = nm.PlayerCount;
            float scale = 1f + 0.2f * (Mathf.Clamp(pc, 1, 4) - 1);
            int bonus = Mathf.RoundToInt(perItemBonus * scale);
            bool full = m_Loot.Count == 0 && m_HuntFound >= m_HuntTotal && m_Phase.Value == SosPhase.Hunt;
            if (full) bonus += Mathf.RoundToInt(fullSetBonus * scale);
            nm.AddEarningsServer(bonus, who, false);
            m_Bonus += bonus;
            nm.BroadcastToast(full ? Loc.Pack("ecl.toast.sosAll", bonus) : Loc.Pack("ecl.toast.sosItem", bonus, m_HuntFound, m_HuntTotal), ToastKind.Good);
        }

        void HandleBroken(ValuableItem v, ulong who)
        {
            if (!IsServer || v == null || !m_Loot.TryGetValue(v.NetworkObjectId, out int slot)) return;
            m_Loot.Remove(v.NetworkObjectId);
            DecSite(slot);
        }

        void PruneLoot()
        {
            List<ulong> gone = null;
            foreach (var kv in m_Loot)
                if (!NetworkManager.SpawnManager.SpawnedObjects.ContainsKey(kv.Key)) (gone ??= new List<ulong>()).Add(kv.Key);
            if (gone == null) return;
            foreach (var id in gone) { DecSite(m_Loot[id]); m_Loot.Remove(id); }
        }

        void DecSite(int slot)
        {
            var nv = slot == 0 ? m_LeftA : m_LeftB;
            if (nv.Value > 0) nv.Value = (byte)(nv.Value - 1);
        }

        void EndHunt()
        {
            m_Loot.Clear(); // kalan eşyalar adada kalır (normal değerli eşya), ikramiye yok
            m_LeftA.Value = 0; m_LeftB.Value = 0;
            m_Phase.Value = SosPhase.Idle;
            Debug.Log($"[FENER] SOS avı bitti: {m_HuntFound}/{m_HuntTotal} teslim");
        }

        // ---------------------------------------------------------------- test / Playground (yönetmeni atlar)
        public void DebugRingServer()
        {
            if (!IsServer) return;
            if (m_Phase.Value == SosPhase.Hunt) EndHunt();
            if (m_Phase.Value == SosPhase.Idle) RingServer();
        }

        public void DebugAnswerServer()
        {
            if (!IsServer) return;
            if (m_Phase.Value == SosPhase.Hunt) EndHunt();
            if (m_Phase.Value == SosPhase.Idle) RingServer();
            AnswerServer(NetworkManager.ServerClientId);
        }

        static int Pick(int[] arr, int pc, int fallback) => arr != null && arr.Length > 0 ? arr[Mathf.Clamp(pc - 1, 0, arr.Length - 1)] : fallback;

        static void Telegraph(string key)
        {
            var sm = StationManager.Instance;
            if (sm != null && sm.IsSpawned) sm.TelegraphServer(Loc.Pack(key));
            else if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack(key), ToastKind.Info);
        }

        static void Toast(string key, ToastKind kind) { var nm = NightManager.Instance; if (nm != null) nm.BroadcastToast(Loc.Pack(key), kind); }

        // ---------------------------------------------------------------- istemci: telsiz lambası + enkaz işaret ışıkları
        void ClientTick(float dt)
        {
            var nm = NightManager.Instance;
            bool night = nm != null && nm.IsNight;
            var ph = m_Phase.Value;
            float t = Time.time;
            TickWrecks(night, ph);

            bool ring = night && ph == SosPhase.Ringing;
            TickRadioArt(ring, t);
            if (ring && m_RadioLight == null) m_RadioLight = MakeLight("SosRadioLamp", new Color(1f, 0.18f, 0.12f), 5f);
            if (m_RadioLight != null)
            {
                m_RadioLight.enabled = ring;
                if (ring)
                {
                    m_RadioLight.transform.position = m_RadioPos.Value + Vector3.up * 1.6f;
                    m_RadioLight.intensity = Mathf.Repeat(t, 0.8f) < 0.4f ? 3.2f : 0.3f;
                    // [Ses M4–M6] parazit döngüsü + aralıklı SOS mors (… --- …) + ara sıra kadran ıslığı
                    m_BeepT -= dt;
                    if (m_BeepT <= 0f)
                    {
                        m_BeepT = 4.2f; m_SosCount++;
                        if (m_SosCount % 3 == 0) Sfx.Play("radio_dial", m_RadioPos.Value + Vector3.up, 0.9f);
                        else Sfx.Play("radio_sos", m_RadioPos.Value + Vector3.up, 1f);
                    }
                }
            }
            if (ring && m_RadioLight != null)
            {
                if (!m_StaticSnd.IsValid || !m_StaticSnd.IsPlaying) m_StaticSnd = Fener.Audio.AudioManager.PlayAttached("radio_static", m_RadioLight.transform, true, 1f, 1f);
            }
            else if (m_StaticSnd.IsValid) { m_StaticSnd.Stop(0.3f); m_StaticSnd = Fener.Audio.SoundHandle.None; }

            for (int i = 0; i < 2; i++)
            {
                bool on = night && ph == SosPhase.Hunt && (i == 0 ? m_LeftA.Value : m_LeftB.Value) > 0;
                if (on && m_SiteLights[i] == null) m_SiteLights[i] = MakeLight("SosWreckFlare" + i, new Color(1f, 0.25f, 0.15f), 16f);
                var l = m_SiteLights[i];
                if (l == null) continue;
                l.enabled = on;
                if (on)
                {
                    l.transform.position = (i == 0 ? m_SiteA.Value : m_SiteB.Value) + Vector3.up * 5f;
                    l.intensity = 2.4f + Mathf.PerlinNoise(t * 3f, i * 7f) * 1.6f; // fişek titremesi
                }
            }
        }

        // ---- [M5 sanat] telsiz kulübesi: RadioHut/…/RadioDial (ibre, yerel Z ±70° tarar) ve RadioLight (ışık) çalarken canlanır
        Transform m_Dial; Light m_ArtLamp; Quaternion m_DialBase; float m_ArtLampBase; bool m_ArtSearched, m_ArtRinging;

        void TickRadioArt(bool ring, float t)
        {
            if (!m_ArtSearched)
            {
                m_ArtSearched = true;
                var scene = gameObject.scene.IsValid() ? gameObject.scene : SceneManager.GetActiveScene();
                foreach (var rootGo in scene.GetRootGameObjects())
                    foreach (var tr in rootGo.GetComponentsInChildren<Transform>(true))
                    {
                        if (tr == null || tr.IsChildOf(transform)) continue;
                        if (m_Dial == null && tr.name == "RadioDial") { m_Dial = tr; m_DialBase = tr.localRotation; }
                        else if (m_ArtLamp == null && tr.name == "RadioLight") { m_ArtLamp = tr.GetComponent<Light>(); if (m_ArtLamp != null) m_ArtLampBase = m_ArtLamp.intensity; }
                    }
            }
            if (ring)
            {
                if (m_Dial != null) m_Dial.localRotation = m_DialBase * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.3f) * 70f * (0.6f + 0.4f * Mathf.PerlinNoise(t, 0.3f)));
                if (m_ArtLamp != null) m_ArtLamp.intensity = Mathf.Max(0.5f, m_ArtLampBase) * (Mathf.Repeat(t, 0.8f) < 0.4f ? 2.5f : 0.2f);
            }
            else if (m_ArtRinging)
            {
                if (m_Dial != null) m_Dial.localRotation = m_DialBase;
                if (m_ArtLamp != null) m_ArtLamp.intensity = m_ArtLampBase;
            }
            m_ArtRinging = ring;
        }

        // ---- enkaz görünürlüğü (her istemcide yerel): sahnedeki WreckSite_i nesneleri SOS açana dek gizli, açılınca o gece boyunca görünür
        List<GameObject> m_WreckGos; readonly HashSet<GameObject> m_Revealed = new HashSet<GameObject>();
        bool m_WreckApplied;

        void EnsureWreckGos()
        {
            if (m_WreckGos != null) return;
            m_WreckGos = new List<GameObject>();
            var scene = gameObject.scene.IsValid() ? gameObject.scene : SceneManager.GetActiveScene();
            foreach (var rootGo in scene.GetRootGameObjects())
                foreach (var t in rootGo.GetComponentsInChildren<Transform>(true))
                    if (t != null && !t.IsChildOf(transform) && t.name.StartsWith("WreckSite", StringComparison.Ordinal)) m_WreckGos.Add(t.gameObject);
        }

        void RevealNear(Vector3 p)
        {
            if (p == Vector3.zero) return;
            EnsureWreckGos();
            GameObject best = null; float bd = 6f * 6f;
            foreach (var go in m_WreckGos) { if (go == null) continue; float d = (go.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; best = go; } }
            if (best != null && m_Revealed.Add(best)) { best.SetActive(true); m_WreckApplied = false; }
        }

        void TickWrecks(bool night, SosPhase ph)
        {
            EnsureWreckGos();
            if (m_WreckGos.Count == 0) return;
            if (night && ph == SosPhase.Hunt) { RevealNear(m_SiteA.Value); RevealNear(m_SiteB.Value); }
            if (!night && m_Revealed.Count > 0) { m_Revealed.Clear(); m_WreckApplied = false; }
            if (m_WreckApplied) return;
            m_WreckApplied = true;
            foreach (var go in m_WreckGos) if (go != null && go.activeSelf != m_Revealed.Contains(go)) go.SetActive(m_Revealed.Contains(go));
        }

        static Light MakeLight(string name, Color c, float range)
        {
            var go = new GameObject(name);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.shadows = LightShadows.None; l.intensity = 0f;
            return l; // LightSource YOK: hortlak dondurmaz, yalnız işaret
        }

        void DestroyLights()
        {
            if (m_RadioLight != null) Destroy(m_RadioLight.gameObject);
            m_RadioLight = null;
            for (int i = 0; i < 2; i++) { if (m_SiteLights[i] != null) Destroy(m_SiteLights[i].gameObject); m_SiteLights[i] = null; }
        }
    }
}
