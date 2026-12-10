// [TELGRAF+OMUZ] Müdürlük telgraf görevleri: gece boyunca 2–4 isteğe bağlı, süreli yan görev (cezasız, akçe ödüllü, nadiren şapka).
// SUNUCU yetkili: zamanlama, nesne doğurma (çan, çıkrık, enkaz sandığı + anahtar), ilerleme ve ödül burada. Durum NetworkList ile
// herkese (gece ortası katılanlar dahil) eşitlenir; HUD şeridi/hedef notu/hedef işareti bu listeden okur. Gece bitince sıfırlanır.
// Türler: Eski Çan (mezarlık → sandık), Kırılgan Teslimat (N kırılgan eşya), Kuyu Kovası (çıkrık, 2+ kişide iki el),
// Enkaz Sandığı (anahtar lamba odasında), Hortlak Işığı (toplam N sn ışıkta), Martı Ganimeti (martının kaptığı eşyayı geri al; tepkisel).
// [OLAY YÖNETMENİ] Planlı ve Martı Ganimeti telgrafları EventDirector'a KÜÇÜK talep olarak sorulur ([TEMPO 0.15.5]; eskiden BÜYÜK); IssueServer (test) yönetmeni atlar.
using System;
using System.Collections.Generic;
using Fener.AI;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum TelegramType : byte { OldBell = 0, Fragile = 1, WellBucket = 2, WreckChest = 3, WraithLight = 4, GullLoot = 5, CartBarrels = 6 }
    public enum TelegramStatus : byte { Active = 0, Done = 1, Failed = 2 }

    public struct TelegramState : INetworkSerializable, IEquatable<TelegramState>
    {
        public byte uid, type, status;
        public bool hat;
        public int reward;
        public float progress, goal;
        public double deadline;     // sunucu zamanı (NetworkManager.ServerTime.Time)
        public ulong objId, objId2; // hedef nesneler (çan / çıkrık / sandık + anahtar / çalınan eşya)
        public Vector3 pos;         // nesne yoksa hedef konum

        public TelegramType Type => (TelegramType)type;
        public TelegramStatus Status => (TelegramStatus)status;
        public bool IsActive => status == (byte)TelegramStatus.Active;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref uid); s.SerializeValue(ref type); s.SerializeValue(ref status); s.SerializeValue(ref hat);
            s.SerializeValue(ref reward); s.SerializeValue(ref progress); s.SerializeValue(ref goal); s.SerializeValue(ref deadline);
            s.SerializeValue(ref objId); s.SerializeValue(ref objId2); s.SerializeValue(ref pos);
        }

        public bool Equals(TelegramState o) => uid == o.uid && type == o.type && status == o.status && hat == o.hat && reward == o.reward
            && progress == o.progress && goal == o.goal && deadline == o.deadline && objId == o.objId && objId2 == o.objId2 && pos == o.pos;
    }

    public class TelegramDirector : NetworkBehaviour
    {
        public static TelegramDirector Instance { get; private set; }
        /// <summary>İstemcide: yeni telgraf geldi (HUD şeridi + ses).</summary>
        public static event Action<TelegramState> OnTelegramReceived;
        /// <summary>İstemcide: telgraf kapandı (tamam / zaman aşımı).</summary>
        public static event Action<TelegramState> OnTelegramClosed;

        NetworkList<TelegramState> m_List;
        readonly NetworkVariable<int> m_Issued = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Done = new NetworkVariable<int>(0);
        readonly List<float> m_Schedule = new List<float>();
        readonly List<NetworkObject> m_Spawned = new List<NetworkObject>();
        readonly HashSet<byte> m_UsedTypes = new HashSet<byte>();
        System.Random m_Rng = new System.Random(7);
        byte m_NextUid = 1;
        float m_ProgressSync;

        public int Count => m_List != null && IsSpawned ? m_List.Count : 0;
        public TelegramState Get(int i) => m_List[i];
        public int IssuedCount => IsSpawned ? m_Issued.Value : 0;
        public int DoneCount => IsSpawned ? m_Done.Value : 0;

        void Awake() { m_List = new NetworkList<TelegramState>(); Instance = this; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_List.OnListChanged += HandleListChanged;
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnNightEndedServer += HandleNightEnded;
                DeliveryChest.OnDepositedServer += HandleDeposited;
                Seagull.OnSnatchedServer += HandleSnatched;
            }
        }

        public override void OnNetworkDespawn()
        {
            m_List.OnListChanged -= HandleListChanged;
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            DeliveryChest.OnDepositedServer -= HandleDeposited;
            Seagull.OnSnatchedServer -= HandleSnatched;
        }

        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        // ================================================================== istemci
        void HandleListChanged(NetworkListEvent<TelegramState> e)
        {
            try
            {
                if (e.Type == NetworkListEvent<TelegramState>.EventType.Add)
                {
                    Sfx.PlayUI("telegraph");
                    OnTelegramReceived?.Invoke(e.Value);
                }
                else if (e.Type == NetworkListEvent<TelegramState>.EventType.Value && e.PreviousValue.IsActive && !e.Value.IsActive)
                    OnTelegramClosed?.Invoke(e.Value);
            }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        /// <summary>Geri sayım "m:ss".</summary>
        /// <summary>[v0.8] Kalan süre (sn, kesirli) — HUD son 10 sn vuruşu için.</summary>
        public float SecondsLeft(TelegramState t) => IsSpawned ? Mathf.Max(0f, (float)(t.deadline - NetworkManager.ServerTime.Time)) : 0f;

        /// <summary>[v0.8] uid ile açık telgrafın kalan süresi; yoksa -1.</summary>
        public float SecondsLeftByUid(int uid)
        {
            for (int i = 0; i < Count; i++) { var t = Get(i); if (t.IsActive && t.uid == uid) return SecondsLeft(t); }
            return -1f;
        }

        public string TimeLeftText(TelegramState t)
        {
            double left = IsSpawned ? t.deadline - NetworkManager.ServerTime.Time : 0;
            int s = Mathf.Max(0, Mathf.CeilToInt((float)left));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        public static string NameText(TelegramState t) => Loc.T("tg.name." + t.type);
        public static string StripText(TelegramState t)
        {
            string s = Loc.F("tg.strip." + t.type, t.reward, Mathf.RoundToInt(t.goal));
            return t.hat ? s + " " + Loc.T("tg.hat") : s;
        }
        public string ObjectiveText(TelegramState t) => Loc.F("tg.obj." + t.type, TimeLeftText(t), Mathf.FloorToInt(t.progress), Mathf.RoundToInt(t.goal));

        static NetworkObject Obj(ulong id)
        {
            var nm = NetworkManager.Singleton;
            if (id == 0 || nm == null || nm.SpawnManager == null) return null;
            return nm.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) ? no : null;
        }

        /// <summary>Bu nesne açık bir telgrafın hedefi mi?</summary>
        public bool IsTarget(ulong netId, out TelegramState t)
        {
            t = default;
            for (int i = 0; i < Count; i++) { var s = m_List[i]; if (s.IsActive && (s.objId == netId || s.objId2 == netId)) { t = s; return true; } }
            return false;
        }

        /// <summary>Hedef işareti için: açık telgrafın şimdi gidilecek yeri (en yakın). held = yerel oyuncunun elindeki eşya.</summary>
        public bool TryGetMarker(Vector3 from, Grabbable held, out Vector3 pos, out Transform root, out string key)
        {
            pos = default; root = null; key = null; float bd = float.MaxValue; bool found = false;
            for (int i = 0; i < Count; i++)
            {
                var t = m_List[i];
                if (!t.IsActive) continue;
                Vector3 p; Transform r = null;
                switch (t.Type)
                {
                    case TelegramType.WreckChest:
                        {
                            var key2 = Obj(t.objId2); var chest = Obj(t.objId);
                            bool holdingKey = held != null && key2 != null && held.NetworkObject == key2;
                            var target = holdingKey ? chest : key2;
                            if (target == null) continue;
                            r = target.transform; p = r.position + Vector3.up * (holdingKey ? 1.4f : 0.8f);
                            break;
                        }
                    case TelegramType.OldBell: case TelegramType.WellBucket: case TelegramType.GullLoot:
                        {
                            var o = Obj(t.objId);
                            if (o == null) continue;
                            if (held != null && held.NetworkObject == o) continue; // elde: sandık işareti (DestinationPicker) devralır
                            var g = o.GetComponent<Grabbable>();
                            if (g != null && (g.IsHeld || g.IsPocketed)) continue; // [CEP] çantadaki eşyaya işaret yok
                            r = o.transform; p = r.position + Vector3.up * 1.0f;
                            break;
                        }
                    case TelegramType.CartBarrels:
                        {
                            // varilleri istemci bilmez (liste sunucuda): ambarın kapısı, varil fenere vardıkça not ilerler
                            if (held != null && held.GetComponent<FuelContainer>() != null) continue; // elde varil: yakıt ağzı işareti devralır
                            p = IslandAnchors.BarnDoor + Vector3.up * 2.2f;
                            break;
                        }
                    default: continue;
                }
                float d = (p - from).sqrMagnitude;
                if (d < bd) { bd = d; pos = p; root = r; key = "tg" + t.uid + (r != null ? r.GetInstanceID().ToString() : ""); found = true; }
            }
            return found;
        }

        // ================================================================== sunucu
        void HandleNightStarted()
        {
            var nm = NightManager.Instance;
            var b = GameBalance.Current;
            ClearServer();
            m_Rng = new System.Random(nm != null ? nm.NightSeed ^ 0x5eed : 7);
            m_Issued.Value = 0; m_Done.Value = 0;
            int pc = nm != null ? nm.PlayerCount : 1;
            int n = m_Rng.Next(Mathf.Max(0, b.telegramsMin), Mathf.Max(b.telegramsMin, b.telegramsMax) + 1) + b.TelegramExtra(pc); // [TEMPO 0.15.5] 3P +1, 4P +2 (tür başına gecede bir kez → en çok 6)
            float dur = nm != null ? nm.NightDuration : 480f;
            n = Mathf.RoundToInt(n * Mathf.Lerp(1f, b.SpawnDurationFactor(dur), 0.5f)); // [M1] 20 dk gece: ~×1.5 telgraf (yığılma olmasın diye yarı oranda)
            float first = b.telegramFirstDelay + (float)m_Rng.NextDouble() * Mathf.Max(0f, b.telegramFirstJitter); // [TEMPO 0.15.5] 15–27 sn
            float span = Mathf.Max(30f, dur * 0.8f - first);
            float step = n > 0 ? span / n : span;
            for (int i = 0; i < n; i++) m_Schedule.Add(i == 0 ? first : first + i * step + (float)m_Rng.NextDouble() * step * 0.4f); // [TEMPO 0.15.5] ilk telgraf tam "first"te
            Debug.Log($"[FENER] Telgraf planı: {n} telgraf ({string.Join(", ", m_Schedule.ConvertAll(x => x.ToString("0")))} sn)");
        }

        void HandleNightEnded(bool success)
        {
            m_Schedule.Clear();
            for (int i = 0; i < m_List.Count; i++)
            {
                var t = m_List[i];
                if (!t.IsActive) continue;
                t.status = (byte)TelegramStatus.Failed;
                m_List[i] = t;
            }
            DespawnHelpers();
        }

        void ClearServer()
        {
            m_Schedule.Clear(); m_UsedTypes.Clear();
            if (m_List.Count > 0) m_List.Clear();
            DespawnHelpers();
        }

        void DespawnHelpers()
        {
            foreach (var no in m_Spawned)
                if (no != null && no.IsSpawned)
                {
                    var g = no.GetComponent<Grabbable>(); if (g != null) g.ReleaseAllServer();
                    try { no.Despawn(true); } catch (Exception e) { Debug.LogWarning("[FENER] Telgraf despawn: " + e.Message); }
                }
            m_Spawned.Clear();
        }

        int ActiveCount { get { int n = 0; for (int i = 0; i < m_List.Count; i++) if (m_List[i].IsActive) n++; return n; } }

        void Update()
        {
            if (!IsSpawned || !IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;
            var b = GameBalance.Current;
            if (m_Schedule.Count > 0 && nm.NightElapsed >= m_Schedule[0] && ActiveCount < Mathf.Max(1, b.telegramMaxActive)
                && (m_Ticket == null || !m_Ticket.IsQueued))
            {
                // [OLAY YÖNETMENİ] [TEMPO 0.15.5] telgraf = KÜÇÜK talep (büyük olayla birlikte gelebilir); sığmazsa sırada bekler (planın sonraki telgrafları da onun arkasında)
                m_Schedule.RemoveAt(0);
                byte uid = 0;
                m_Ticket = EventDirector.Request(EventKind.Telegram, EventSize.Small,
                    () => { if (!IssueRandomServer()) return false; uid = m_LastIssuedUid; return true; },
                    () => HasActiveUid(uid), queueWait, 0, null, false, 320f);
            }
            double now = NetworkManager.ServerTime.Time;
            float dt = Time.deltaTime;
            m_ProgressSync -= dt;
            bool sync = m_ProgressSync <= 0f;
            if (sync) m_ProgressSync = 0.25f;
            for (int i = 0; i < m_List.Count; i++)
            {
                var t = m_List[i];
                if (!t.IsActive) continue;
                if (now >= t.deadline) { FailServer(i); continue; }
                switch (t.Type)
                {
                    case TelegramType.OldBell:
                        if (Obj(t.objId) == null) FailServer(i); // kırıldı / kayboldu
                        break;
                    case TelegramType.WraithLight:
                        {
                            bool lit = false;
                            foreach (var w in FogWraith.All) if (w != null && w.IsSpawned && w.IsFrozen) { lit = true; break; }
                            if (!lit) break;
                            float prog = (m_PendingProgress.TryGetValue(t.uid, out var pp) ? pp : t.progress) + dt;
                            m_PendingProgress[t.uid] = prog;
                            if (prog >= t.goal) { t.progress = prog; m_List[i] = t; CompleteServer(i); }
                            else if (sync) { t.progress = prog; m_List[i] = t; }
                            break;
                        }
                    case TelegramType.GullLoot:
                        {
                            var o = Obj(t.objId);
                            if (o == null) { FailServer(i); break; }
                            var g = o.GetComponent<Grabbable>();
                            if (g != null && ((g.IsHeld && !g.IsExternallyControlled) || g.IsPocketed)) CompleteServer(i); // [CEP] çantaya alınan da sayılır
                            break;
                        }
                    case TelegramType.WreckChest:
                        if (Obj(t.objId) == null || (Obj(t.objId2) == null && !IsChestOpen(t.objId))) FailServer(i);
                        break;
                    case TelegramType.CartBarrels:
                        if (sync && m_Barrels.TryGetValue(t.uid, out var ids))
                        {
                            Vector3 intake = Lighthouse.Instance != null ? Lighthouse.Instance.IntakePosition : IslandAnchors.FuelIntakePos;
                            int done = 0;
                            foreach (var id in ids)
                            {
                                var o = Obj(id);
                                var fc = o != null ? o.GetComponent<FuelContainer>() : null;
                                if (o == null || (fc != null && fc.IsEmpty) || FenerUtil.Flat(o.transform.position - intake).magnitude < 9f) done++;
                            }
                            if (done != Mathf.RoundToInt(t.progress)) { t.progress = done; m_List[i] = t; }
                            if (done >= ids.Count) CompleteServer(i);
                        }
                        break;
                }
            }
        }

        readonly Dictionary<byte, List<ulong>> m_Barrels = new Dictionary<byte, List<ulong>>();
        // Hortlak ışığı ilerlemesi her kare ağa yazılmasın: yerel birikim (sync'te yazılır)
        readonly Dictionary<byte, float> m_PendingProgress = new Dictionary<byte, float>();

        static bool IsChestOpen(ulong chestId) { var o = Obj(chestId); var c = o != null ? o.GetComponent<WreckChest>() : null; return c != null && c.IsOpen; }

        /// <summary>SUNUCU: rastgele uygun bir telgraf yayınla.</summary>
        public bool IssueRandomServer()
        {
            var cands = new List<TelegramType>();
            var gp = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            foreach (TelegramType ty in Enum.GetValues(typeof(TelegramType)))
            {
                if (ty == TelegramType.GullLoot || m_UsedTypes.Contains((byte)ty) || HasActive(ty)) continue;
                if (ty == TelegramType.OldBell && (gp == null || gp.telegramBell == null)) continue;
                if (ty == TelegramType.WellBucket && (gp == null || gp.wellWinch == null)) continue;
                if (ty == TelegramType.WreckChest && (gp == null || gp.wreckChest == null || gp.chestKey == null)) continue;
                if (ty == TelegramType.WraithLight && FogWraith.All.Count == 0) continue;
                if (ty == TelegramType.CartBarrels && (gp == null || gp.fuelBarrel == null || HandCart.All.Count == 0)) continue;
                cands.Add(ty);
            }
            if (cands.Count == 0) return false;
            return IssueServer(cands[m_Rng.Next(cands.Count)]);
        }

        // [OLAY YÖNETMENİ]
        [Tooltip("[Olay yönetmeni] Planlı telgraf kuyrukta en çok bu kadar bekler (sn)")]
        [SerializeField] float queueWait = 240f;
        [Tooltip("[Olay yönetmeni] Martı Ganimeti telgrafı kuyrukta en çok bu kadar bekler (sn)")]
        [SerializeField] float gullQueueWait = 30f;
        EventTicket m_Ticket;
        byte m_LastIssuedUid;
        bool HasActiveUid(byte uid) { if (uid == 0) return false; for (int i = 0; i < m_List.Count; i++) if (m_List[i].uid == uid) return m_List[i].IsActive; return false; }

        bool HasActive(TelegramType ty) { for (int i = 0; i < m_List.Count; i++) if (m_List[i].IsActive && m_List[i].type == (byte)ty) return true; return false; }

        /// <summary>SUNUCU: belirli türde telgraf yayınla (test de kullanır). target: Martı Ganimeti için çalınan eşya.</summary>
        public bool IssueServer(TelegramType ty, Grabbable target = null)
        {
            if (!IsServer || !IsSpawned) return false;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return false;
            var b = GameBalance.Current;
            var gp = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            int ti = (int)ty;
            int pc = nm.PlayerCount;
            float dur = b.telegramDurations != null && ti < b.telegramDurations.Length ? b.telegramDurations[ti] : 150f;
            dur = Mathf.Min(dur, nm.SecondsUntilDawn - 5f);
            if (dur < 40f) return false;
            int baseReward = b.telegramRewards != null && ti < b.telegramRewards.Length ? b.telegramRewards[ti] : 60;
            var t = new TelegramState
            {
                uid = m_NextUid++, type = (byte)ty, status = (byte)TelegramStatus.Active,
                hat = m_Rng.NextDouble() < b.telegramHatChance,
                reward = Mathf.RoundToInt(baseReward * (1f + b.telegramRewardPerExtraPlayer * Mathf.Max(0, pc - 1))),
                deadline = NetworkManager.ServerTime.Time + dur, goal = 1f,
            };
            if (m_NextUid == 0) m_NextUid = 1;
            switch (ty)
            {
                case TelegramType.OldBell:
                    {
                        Vector3 p = IslandAnchors.Graveyard + new Vector3((float)m_Rng.NextDouble() * 3f - 1.5f, 0f, (float)m_Rng.NextDouble() * 3f - 1.5f);
                        p = IslandAnchors.Ground(p.x, p.z) + Vector3.up * 0.4f;
                        var no = SpawnDirector.SpawnNetworkPrefab(gp.telegramBell, p, Quaternion.Euler(0f, m_Rng.Next(360), 0f));
                        if (no == null) return false;
                        t.objId = no.NetworkObjectId; t.pos = p;
                        break;
                    }
                case TelegramType.Fragile:
                    t.goal = Mathf.Max(1, b.telegramFragileCount + (pc >= 3 ? 1 : 0));
                    t.pos = DeliveryChest.Instance != null ? DeliveryChest.Instance.transform.position : IslandAnchors.DockStart;
                    break;
                case TelegramType.WellBucket:
                    {
                        var no = SpawnHelper(gp.wellWinch, IslandAnchors.Well, Quaternion.identity);
                        if (no == null) return false;
                        var w = no.GetComponent<WellWinch>(); if (w != null) w.SetupServer(pc >= 2 ? 2 : 1, b.telegramWinchSeconds);
                        t.objId = no.NetworkObjectId; t.pos = IslandAnchors.Well;
                        break;
                    }
                case TelegramType.WreckChest:
                    {
                        Vector3 cp = IslandAnchors.WreckBeach + new Vector3(3f, 0f, 4f);
                        cp = IslandAnchors.Ground(cp.x, cp.z);
                        Vector3 toCenter = FenerUtil.Flat(-cp).normalized;
                        var chest = SpawnHelper(gp.wreckChest, cp, Quaternion.LookRotation(toCenter.sqrMagnitude > 0.01f ? toCenter : Vector3.forward));
                        if (chest == null) return false;
                        // lamba odası zemini: merdiven boşluğunun (≈ -66°..120°) dışında, mercek korkuluğunun (r 1.12) dışında
                        Vector3 kp = IslandAnchors.LighthouseTop + new Vector3(Mathf.Cos(250f * Mathf.Deg2Rad) * 1.9f, 0.25f, Mathf.Sin(250f * Mathf.Deg2Rad) * 1.9f);
                        var key = SpawnHelper(gp.chestKey, kp, Quaternion.identity);
                        if (key == null) return false;
                        t.objId = chest.NetworkObjectId; t.objId2 = key.NetworkObjectId; t.pos = cp;
                        break;
                    }
                case TelegramType.WraithLight:
                    t.goal = Mathf.Max(1f, b.telegramWraithLitSeconds);
                    break;
                case TelegramType.GullLoot:
                    if (target == null || !target.IsSpawned) return false;
                    t.objId = target.NetworkObjectId; t.pos = target.transform.position;
                    break;
                case TelegramType.CartBarrels:
                    {
                        // [LEFTOVERS] ambara 3 varil; yük arabasıyla (ya da iki kişi taşıyarak) fenere
                        var ids = new List<ulong>();
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 bp = IslandAnchors.BarnCenter + new Vector3(-1.2f + i * 1.2f, 0.6f, -1.6f);
                            var no = SpawnHelper(gp.fuelBarrel, bp, Quaternion.identity);
                            if (no != null) ids.Add(no.NetworkObjectId);
                        }
                        if (ids.Count == 0) return false;
                        t.goal = ids.Count; t.pos = IslandAnchors.BarnCenter; t.objId = ids[0];
                        m_Barrels[t.uid] = ids;
                        break;
                    }
            }
            m_UsedTypes.Add((byte)ty);
            m_LastIssuedUid = t.uid;
            m_List.Add(t);
            m_Issued.Value++;
            Debug.Log($"[FENER] Telgraf yayınlandı: {ty} (ödül {t.reward}, süre {dur:F0} sn, şapka {t.hat})");
            return true;
        }

        NetworkObject SpawnHelper(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, pos, rot);
            if (no != null) m_Spawned.Add(no);
            return no;
        }

        int IndexOfUid(byte uid) { for (int i = 0; i < m_List.Count; i++) if (m_List[i].uid == uid) return i; return -1; }

        /// <summary>SUNUCU: hedef nesnesi bu olan açık telgrafı tamamla (çıkrık / sandık çağırır).</summary>
        public void CompleteByObjectServer(ulong netId)
        {
            if (!IsServer) return;
            for (int i = 0; i < m_List.Count; i++) if (m_List[i].IsActive && (m_List[i].objId == netId || m_List[i].objId2 == netId)) { CompleteServer(i); return; }
        }

        void CompleteServer(int i)
        {
            var t = m_List[i];
            if (!t.IsActive) return;
            if (m_PendingProgress.TryGetValue(t.uid, out var pp)) { t.progress = Mathf.Max(t.progress, pp); m_PendingProgress.Remove(t.uid); }
            t.status = (byte)TelegramStatus.Done;
            t.progress = Mathf.Max(t.progress, t.goal);
            m_List[i] = t;
            m_Done.Value++;
            var nm = NightManager.Instance;
            if (nm != null)
            {
                nm.AddEarningsServer(t.reward, ulong.MaxValue, false);
                nm.BroadcastToast(Loc.Pack("tg.done", Loc.K("tg.name." + t.type), t.reward), ToastKind.Good);
            }
            Sfx.PlayNet("coin", t.pos);
            if (t.hat) HatRpc();
            if (t.Type == TelegramType.WellBucket) DespawnLater(t.objId, 1.5f);
            Debug.Log($"[FENER] Telgraf TAMAM: {t.Type} (+{t.reward} akçe)");
        }

        void FailServer(int i)
        {
            var t = m_List[i];
            if (!t.IsActive) return;
            t.status = (byte)TelegramStatus.Failed;
            m_List[i] = t;
            m_PendingProgress.Remove(t.uid);
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("tg.fail", Loc.K("tg.name." + t.type)), ToastKind.Info);
            if (t.Type == TelegramType.WellBucket) DespawnLater(t.objId, 0.5f);
            if (t.Type == TelegramType.WreckChest) DespawnLater(t.objId2, 0.5f);
            Debug.Log($"[FENER] Telgraf zaman aşımı/başarısız: {t.Type}");
        }

        void DespawnLater(ulong netId, float delay) { if (netId != 0) StartCoroutine(DespawnRoutine(netId, delay)); }
        System.Collections.IEnumerator DespawnRoutine(ulong netId, float delay)
        {
            yield return new WaitForSeconds(delay);
            var no = Obj(netId);
            if (no != null && no.IsSpawned) { m_Spawned.Remove(no); var g = no.GetComponent<Grabbable>(); if (g != null) g.ReleaseAllServer(); no.Despawn(true); }
        }

        void HandleDeposited(ValuableItem v, ulong who, int amount)
        {
            if (v == null) return;
            ulong id = v.NetworkObjectId;
            for (int i = 0; i < m_List.Count; i++)
            {
                var t = m_List[i];
                if (!t.IsActive) continue;
                if (t.Type == TelegramType.OldBell && t.objId == id) { CompleteServer(i); return; }
                if (t.Type == TelegramType.GullLoot && t.objId == id) { CompleteServer(i); return; }
                if (t.Type == TelegramType.Fragile && v.Fragility >= GameBalance.Current.telegramFragileMin)
                {
                    t.progress += 1f;
                    m_List[i] = t;
                    if (t.progress >= t.goal) CompleteServer(i);
                }
            }
        }

        void HandleSnatched(Grabbable item)
        {
            if (item == null || !IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight || HasActive(TelegramType.GullLoot) || ActiveCount >= GameBalance.Current.telegramMaxActive + 1) return;
            if (m_GullTicket != null && !m_GullTicket.IsFinished) return;
            // [OLAY YÖNETMENİ] tepkisel telgraf da KÜÇÜK talep ([TEMPO 0.15.5]); kısa bekler (eşya bu arada yere düşüp bulunabilir), sonra düşer
            byte uid = 0;
            m_GullTicket = EventDirector.Request(EventKind.Telegram, EventSize.Small,
                () => { if (item == null || !item.IsSpawned || HasActive(TelegramType.GullLoot)) return false; if (!IssueServer(TelegramType.GullLoot, item)) return false; uid = m_LastIssuedUid; return true; },
                () => HasActiveUid(uid), gullQueueWait, 1, null, false, 160f);
        }
        EventTicket m_GullTicket;

        [Rpc(SendTo.ClientsAndHost)]
        void HatRpc()
        {
            try
            {
                var prof = LocalProfile.Current;
                for (int h = 2; h <= 7; h++)
                {
                    if (prof.IsHatUnlocked(h)) continue;
                    prof.UnlockHat(h);
                    GameplayEvents.RaiseToast(Loc.F("tg.hatGot", Achievements.HatName(h)), ToastKind.Good);
                    return;
                }
            }
            catch (Exception e) { Debug.LogWarning("[FENER] Telgraf şapkası: " + e.Message); }
        }
    }
}
