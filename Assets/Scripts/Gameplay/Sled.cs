// [M4] YOKUŞ KIZAĞI (GDD §3 v3 madde 6, araba rayının ABSÜRT eşi: "raysız, hızlı, devrilir"). "sled" Installation: Kızak (2 kişi) → Gres kovası.
// Ambar tepesindeki raftaki kızağa [E] → otur (4 koltuk; SeatRider), kızağa yük de konabilir. Rafın kolu [E] → kızak gresli yoldan doğu
// kumsalına (M3 insan sapanının yanına) iner: hız eğimle artar (uç ~8 m/sn; hızlıyken ara sıra kendiliğinden de), virajlarda hızlıysa DEVRİLİR (binenler + yük savrulur).
// Yolun sonunda saman tamponu: binenler ileri uçar ("kızaktan uçtu"), yük saçılır. 10 sn sonra kızak rafa döner (görevli yok, sihir).
// [Boşluk] = raftayken in, yoldayken atla (kızağın hızıyla savrulur). SUNUCU yetkili: konum (s, v) + evre + koltuklar ağda.
// [v0.15.4 BUG] "binince kızak hareket ettirilemiyor": kızağı YALNIZ raftaki kol başlatıyordu ve kolu binen çekemiyordu (ControlCan:
// oturan → false), binene hiçbir tuş/ipucu yoktu → tek başına (ya da herkes bindiyse) kızak hiç kalkmıyordu. Artık binen sürer:
// rafta [W] = ayakla it, kay (kol da çekilebilir, binen dahil); yolda [W] it (yavaşken), [S] fren (durmaz), [A/D] yaslan (virajın içine
// yaslanmak devrilmeyi zorlaştırır, dışına kolaylaştırır), [Boşluk]/[E] in/atla. Girdi DriveInput ile (değişince + 0.5 sn'de bir).
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class Sled : NetworkBehaviour, IStationControlHost, IRideHost
    {
        public static Sled Instance { get; private set; }
        public enum Mode : byte { Docked = 0, Sliding = 1, Crashed = 2, Ended = 3 }
        public const int RoleSeat = 0, RoleLever = 1;

        [SerializeField] Installation installation;
        [SerializeField] InstallPoint runnersPoint;
        [SerializeField] GameObject sledOnRack;
        [SerializeField] Transform sled, lever, sledSpot, slideStart, slideEnd;
        [SerializeField] Transform[] seats;
        [SerializeField] float friction = 0.12f, drag = 0.01f, tipLateral = 7f, returnSeconds = 10f;

        readonly NetworkVariable<byte> m_Mode = new NetworkVariable<byte>(0);
        readonly NetworkVariable<float> m_S = new NetworkVariable<float>(0f);
        readonly NetworkVariable<float> m_V = new NetworkVariable<float>(0f);
        readonly NetworkVariable<ulong> m_Seat0 = new NetworkVariable<ulong>(ulong.MaxValue), m_Seat1 = new NetworkVariable<ulong>(ulong.MaxValue),
                                         m_Seat2 = new NetworkVariable<ulong>(ulong.MaxValue), m_Seat3 = new NetworkVariable<ulong>(ulong.MaxValue);

        Vector3[] m_Pts; float[] m_Cum; float m_Len;
        float m_ShownS, m_ServerS, m_ServerV, m_Timer, m_SyncT, m_LeverAnim, m_CrashRoll;
        Quaternion m_LeverBase; bool m_LeverInit;
        Pose m_LastPose; bool m_HasPose;

        public bool IsComplete => installation != null && installation.IsComplete;
        public Mode CurMode => (Mode)(IsSpawned ? m_Mode.Value : 0);
        /// <summary>[v0.15.1] Kızak gövdesi ([E] Yerleştir yuvası).</summary>
        public Transform SledTransform => sled;
        public float Speed => IsSpawned ? m_V.Value : 0f;
        NetworkVariable<ulong> SeatVar(int i) => i == 0 ? m_Seat0 : i == 1 ? m_Seat1 : i == 2 ? m_Seat2 : m_Seat3;
        public Vector3 DismountPos => sledSpot != null ? sledSpot.position + sledSpot.right * 1.4f + Vector3.up * 0.3f : transform.position;

        void Awake() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; SeatRider.Unregister(this); base.OnDestroy(); }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            BuildPath();
            SeatRider.Register(this);
            m_ShownS = m_S.Value;
            if (IsServer) NightManager.OnRunResetServer += DockServer;
        }
        public override void OnNetworkDespawn() { NightManager.OnRunResetServer -= DockServer; SeatRider.Unregister(this); }

        // ---------------------------------------------------------------- yol
        void BuildPath()
        {
            var raw = new List<Vector3>();
            if (sledSpot != null) raw.Add(sledSpot.position);
            if (slideStart != null) raw.Add(slideStart.position);
            var r = StationAnchors.SlideRouteXZ;
            for (int i = 1; i < r.Length - 1; i++) raw.Add(new Vector3(r[i].x, IslandShape.MeshHeight(r[i].x, r[i].y) + 0.05f, r[i].y));
            raw.Add(slideEnd != null ? slideEnd.position : StationAnchors.SlideEndPos);
            // 0.5 m'de bir örnekle; rampa sonrası yükseklik zeminden
            var pts = new List<Vector3> { raw[0] };
            for (int i = 1; i < raw.Count; i++)
            {
                Vector3 a = raw[i - 1], b = raw[i];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.5f));
                for (int k = 1; k <= n; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (float)k / n);
                    if (i >= 2) p.y = Mathf.Max(p.y, IslandShape.MeshHeight(p.x, p.z) + 0.05f);
                    pts.Add(p);
                }
            }
            m_Pts = pts.ToArray();
            m_Cum = new float[m_Pts.Length];
            for (int i = 1; i < m_Pts.Length; i++) m_Cum[i] = m_Cum[i - 1] + Vector3.Distance(m_Pts[i - 1], m_Pts[i]);
            m_Len = m_Cum[m_Cum.Length - 1];
        }

        int Seg(float s) { int lo = 0, hi = m_Cum.Length - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (m_Cum[m] <= s) lo = m; else hi = m; } return lo; }
        Vector3 PointAt(float s) { s = Mathf.Clamp(s, 0f, m_Len); int i = Seg(s); float d = m_Cum[i + 1] - m_Cum[i]; return Vector3.Lerp(m_Pts[i], m_Pts[i + 1], d > 1e-4f ? (s - m_Cum[i]) / d : 0f); }
        Vector3 DirAt(float s) { Vector3 d = PointAt(s + 0.8f) - PointAt(s - 0.8f); return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward; }
        Pose PoseAt(float s)
        {
            if (m_Pts == null || m_Pts.Length < 2) return new Pose(sled != null ? sled.position : transform.position, Quaternion.identity);
            if (s <= 0.01f && sledSpot != null) return new Pose(sledSpot.position, sledSpot.rotation);
            Vector3 d = DirAt(s);
            return new Pose(PointAt(s), Quaternion.LookRotation(d, Vector3.up));
        }

        // ---------------------------------------------------------------- koltuklar
        public bool TryGetSeat(ulong id, out Vector3 feet, out Quaternion rot)
        {
            feet = default; rot = default;
            if (!IsSpawned || sled == null) return false;
            for (int i = 0; i < 4; i++)
                if (SeatVar(i).Value == id)
                {
                    var t = seats != null && i < seats.Length ? seats[i] : null;
                    feet = t != null ? t.position - Vector3.up * 0.05f : sled.position + Vector3.up * 0.4f;
                    rot = sled.rotation; return true;
                }
            return false;
        }
        int SeatOf(ulong id) { for (int i = 0; i < 4; i++) if (SeatVar(i).Value == id) return i; return -1; }
        int RiderCount { get { int n = 0; for (int i = 0; i < 4; i++) if (SeatVar(i).Value != ulong.MaxValue) n++; return n; } }

        public void RequestLeave() { if (IsSpawned) LeaveRpc(); }

        [Rpc(SendTo.Server)]
        void LeaveRpc(RpcParams rp = default)
        {
            ulong id = rp.Receive.SenderClientId;
            int i = SeatOf(id);
            if (i < 0) return;
            if (CurMode == Mode.Sliding) { EjectServer(id, DirAt(m_ServerS) * m_ServerV * 0.8f + Vector3.up * 2.5f); return; }
            SeatVar(i).Value = ulong.MaxValue;
        }

        void EjectServer(ulong id, Vector3 vel)
        {
            int i = SeatOf(id);
            if (i >= 0) SeatVar(i).Value = ulong.MaxValue;
            EjectRpc(id, vel);
            Sfx.PlayNet("oof", sled != null ? sled.position + Vector3.up : transform.position);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void EjectRpc(ulong id, Vector3 vel)
        {
            var me = PlayerController.Local;
            if (me == null || me.OwnerClientId != id) return;
            var r = SeatRider.Ensure(me);
            if (r != null) r.EjectLocal(this, vel);
        }

        void EjectAllServer(Vector3 baseVel, bool scatter)
        {
            for (int i = 0; i < 4; i++)
            {
                ulong id = SeatVar(i).Value;
                if (id == ulong.MaxValue) continue;
                var p = PlayerController.Get(id);
                Vector3 v = baseVel + (scatter ? Random.insideUnitSphere * 2.5f : Vector3.zero);
                EjectServer(id, v);
                var nm = NightManager.Instance;
                if (nm != null && p != null) nm.BroadcastToast(Loc.Pack(scatter ? "sled.tipped" : "sled.flew", p.Nickname), ToastKind.Info);
                if (nm != null && p != null) nm.RecordLaunchServer(id);
            }
            // yük saçılır
            if (sled == null) return;
            foreach (var g in Grabbable.All)
                if (g != null && g.IsSpawned && !g.IsHeld && g.Body != null && InSled(g.Body.position, m_LastPose))
                { g.MarkHandledServer(); g.AddImpulseServer((baseVel + Random.insideUnitSphere * 2f) * g.Mass * 0.8f); }
        }

        // ---------------------------------------------------------------- [v0.15.4] binen sürer (W/S/A/D)
        readonly Dictionary<ulong, Vector2Int> m_In = new Dictionary<ulong, Vector2Int>(); // x = A/D, y = W/S
        readonly Dictionary<ulong, float> m_SeatAt = new Dictionary<ulong, float>();
        DriveInput m_DriveIn;
        bool m_LocalSeated; float m_LocalSeatedAt;

        /// <summary>Yerel oyuncu kızakta oturuyorsa HUD ikincil ipucu ("" = yok).</summary>
        public static string LocalHint
        {
            get
            {
                var s = Instance; var me = PlayerController.Local;
                if (s == null || !s.IsSpawned || me == null || s.SeatOf(me.OwnerClientId) < 0) return "";
                return Loc.T(s.CurMode == Mode.Sliding ? "sled.rideSlide" : "sled.rideDocked");
            }
        }

        [Rpc(SendTo.Server)]
        void DriveRpc(sbyte thr, sbyte str, RpcParams rp = default)
        {
            ulong id = rp.Receive.SenderClientId;
            if (SeatOf(id) < 0) return;
            m_In[id] = new Vector2Int(Mathf.Clamp(str, -1, 1), Mathf.Clamp(thr, -1, 1));
        }

        void OwnerDriveUpdate(PlayerController me)
        {
            SeatRider.Ensure(me);
            bool blocked = InputBlocker.IsBlocked;
            Vector2 mv = blocked ? Vector2.zero : GameInput.Move;
            int thr = DriveInput.Quant(mv.y), str = DriveInput.Quant(mv.x);
            if (m_DriveIn.Tick(thr, str, Time.deltaTime)) DriveRpc((sbyte)thr, (sbyte)str);
            // [E] = in / atla (raftaki kola bakıyorsa kol çekilir)
            if (!blocked && GameInput.InteractPressed && Time.time - m_LocalSeatedAt > 0.3f) // oturtan [E] aynı karede indirmesin
            {
                var c = DriveInput.Aimed(me);
                if (!(c is StationControl sc && sc.Role == RoleLever)) RequestLeave();
            }
        }

        /// <summary>SUNUCU: binenlerin toplam W/S'si (−4..4) ve ortalama yaslanması (−1..1).</summary>
        void RiderInput(out int thr, out float lean, out ulong pusher)
        {
            thr = 0; lean = 0f; pusher = ulong.MaxValue; int n = 0;
            for (int i = 0; i < 4; i++)
            {
                ulong id = SeatVar(i).Value;
                if (id == ulong.MaxValue || !m_In.TryGetValue(id, out var v)) continue;
                thr += v.y; lean += v.x; n++;
                if (v.y > 0 && pusher == ulong.MaxValue && (!m_SeatAt.TryGetValue(id, out var at) || Time.time - at > 0.6f)) pusher = id;
            }
            if (n > 0) lean /= n;
        }

        void ClearSeatsServer() { for (int i = 0; i < 4; i++) if (SeatVar(i).Value != ulong.MaxValue) SeatVar(i).Value = ulong.MaxValue; }

        void DockServer()
        {
            if (!IsServer) return;
            ClearSeatsServer();
            m_ServerS = 0f; m_ServerV = 0f; m_S.Value = 0f; m_V.Value = 0f; m_Mode.Value = (byte)Mode.Docked;
        }

        // ---------------------------------------------------------------- sunucu
        void ReleaseServer(ulong by)
        {
            if (!IsComplete || CurMode != Mode.Docked) return;
            m_Mode.Value = (byte)Mode.Sliding; m_ServerS = 0f; m_ServerV = 4f;
            LeverRpc(RiderCount > 0);
            var nm = NightManager.Instance; var p = PlayerController.Get(by);
            if (nm != null) nm.BroadcastToast(Loc.Pack(RiderCount > 0 ? "sled.go" : "sled.goEmpty", p != null ? p.Nickname : Loc.K("toast.someone")), ToastKind.Info);
            Debug.Log($"[FENER] Kızak bırakıldı ({RiderCount} binici)");
        }

        [Rpc(SendTo.ClientsAndHost)]
        void LeverRpc(bool riders)
        {
            m_LeverAnim = 1f;
            Sfx.Play(Sfx.ImpactWood, lever != null ? lever.position : transform.position);
            if (riders) Sfx.Play("catapult_wheee", sled != null ? sled.position : transform.position);
        }

        void ServerTick(float dt)
        {
            var mode = CurMode;
            if (!IsComplete) { if (mode != Mode.Docked || RiderCount > 0) DockServer(); return; }
            // geçersiz binicileri at (oyundan çıkan / hayalet)
            for (int i = 0; i < 4; i++) { ulong id = SeatVar(i).Value; if (id == ulong.MaxValue) continue; var p = PlayerController.Get(id); if (p == null || p.IsGhost) SeatVar(i).Value = ulong.MaxValue; }
            RiderInput(out int thr, out float lean, out ulong pusher);
            // [v0.15.4] rafta binen [W] = ayakla it, kay (kol gerekmez)
            if (mode == Mode.Docked) { if (pusher != ulong.MaxValue) ReleaseServer(pusher); return; }
            if (mode == Mode.Sliding)
            {
                float s = m_ServerS, v = m_ServerV;
                Vector3 d = DirAt(s);
                float a = -9.81f * d.y - friction - drag * v * v;
                if (thr > 0 && v < 5.5f) a += 1.6f;      // [W] ayakla it (yavaşken)
                if (thr < 0) a -= 2.5f;                  // [S] fren (ayak sürtme)
                float nv = v + a * dt;
                if (thr < 0 && nv < 0.8f) nv = Mathf.Min(v, 0.8f); // fren kızağı durdurmaz
                v = Mathf.Max(0f, nv);
                s += v * dt;
                // viraj: yanal ivme = v² · eğrilik. [v0.15.4] virajın içine yaslanmak (A/D) eşiği yükseltir, dışına düşürür
                Vector3 d2 = DirAt(s + 2f);
                float k = Vector3.Angle(FenerUtil.Flat(d), FenerUtil.Flat(d2)) * Mathf.Deg2Rad / 2f;
                float turn = Vector3.Cross(FenerUtil.Flat(d), FenerUtil.Flat(d2)).y; // > 0 sağa viraj
                float leanIn = Mathf.Abs(turn) > 0.01f ? lean * Mathf.Sign(turn) : 0f;
                float tipAt = tipLateral * (leanIn > 0.3f ? 1.7f : leanIn < -0.3f ? 0.7f : 1f);
                if ((v * v * k > tipAt && Random.value < dt * 2f) || (v > 6.5f && Random.value < dt * 0.08f)) { m_ServerS = s; m_ServerV = v; CrashServer(); return; }
                if (s >= m_Len - 0.05f) { m_ServerS = m_Len; m_ServerV = v; EndServer(); return; }
                if (v < 0.05f && s > 6f) { m_ServerS = s; m_ServerV = 0f; EndServer(); return; }
                m_ServerS = s; m_ServerV = v;
                m_SyncT -= dt;
                if (m_SyncT <= 0f) { m_SyncT = 0.1f; m_S.Value = s; m_V.Value = v; }
            }
            else if (mode == Mode.Crashed || mode == Mode.Ended)
            {
                m_Timer -= dt;
                if (m_Timer <= 0f) DockServer();
            }
        }

        void CrashServer()
        {
            m_Mode.Value = (byte)Mode.Crashed; m_S.Value = m_ServerS; m_V.Value = 0f; m_Timer = 8f;
            Vector3 d = DirAt(m_ServerS);
            Vector3 side = Vector3.Cross(Vector3.up, FenerUtil.Flat(d)).normalized * (Random.value < 0.5f ? -1f : 1f);
            EjectAllServer(d * m_ServerV * 0.6f + side * 4f + Vector3.up * 3.5f, true);
            Sfx.PlayNet(Sfx.ImpactWood, PointAt(m_ServerS)); Sfx.PlayNet("drop", PointAt(m_ServerS));
            Debug.Log($"[FENER] Kızak DEVRİLDİ s={m_ServerS:F1} v={m_ServerV:F1}");
            m_ServerV = 0f;
        }

        void EndServer()
        {
            m_Mode.Value = (byte)Mode.Ended; m_S.Value = m_ServerS; m_V.Value = 0f; m_Timer = returnSeconds;
            Vector3 d = DirAt(m_ServerS);
            EjectAllServer(d * Mathf.Max(3f, m_ServerV * 0.7f) + Vector3.up * 4f, false);
            Sfx.PlayNet("hay_flump", PointAt(m_ServerS));
            Debug.Log($"[FENER] Kızak yolun sonunda (v={m_ServerV:F1})");
            m_ServerV = 0f;
        }

        // ---------------------------------------------------------------- konum + taşıma (herkeste)
        bool InSled(Vector3 p, Pose pose)
        {
            Vector3 l = Quaternion.Inverse(pose.rotation) * (p - pose.position);
            return Mathf.Abs(l.x) < 0.6f && Mathf.Abs(l.z) < 1.3f && l.y > -0.1f && l.y < 1.4f;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || sled == null || m_Pts == null) return;
            float dt = Time.fixedDeltaTime;
            if (IsServer) ServerTick(dt);
            var mode = CurMode;
            float target = IsServer ? m_ServerS : m_S.Value;
            if (mode == Mode.Sliding && !IsServer) { m_ShownS += m_V.Value * dt; m_ShownS = Mathf.Lerp(m_ShownS, target, 0.12f); }
            else m_ShownS = IsServer ? target : Mathf.MoveTowards(m_ShownS, target, 20f * dt);
            if (mode == Mode.Docked) m_ShownS = 0f;
            var pose = PoseAt(m_ShownS);
            m_CrashRoll = Mathf.MoveTowards(m_CrashRoll, mode == Mode.Crashed ? 100f : 0f, 300f * dt);
            if (m_CrashRoll > 0.1f) pose.rotation = pose.rotation * Quaternion.AngleAxis(m_CrashRoll, Vector3.forward);
            if (!m_HasPose) { m_LastPose = pose; m_HasPose = true; }
            // yük (sunucu): eski pozdan yeniye taşı
            if (IsServer && mode == Mode.Sliding)
                foreach (var g in Grabbable.All)
                {
                    if (g == null || !g.IsSpawned || g.IsHeld || g.Body == null || g.Body.isKinematic) continue;
                    if (!InSled(g.Body.position, m_LastPose)) continue;
                    Vector3 l = Quaternion.Inverse(m_LastPose.rotation) * (g.Body.position - m_LastPose.position);
                    g.Body.position = pose.position + pose.rotation * l;
                    g.Body.linearVelocity = DirAt(m_ShownS) * m_ServerV;
                }
            var rb = sled.GetComponent<Rigidbody>();
            if (rb != null) { rb.position = pose.position; rb.rotation = pose.rotation; }
            sled.SetPositionAndRotation(pose.position, pose.rotation);
            m_LastPose = pose;
        }

        void Update()
        {
            bool inst = runnersPoint != null && runnersPoint.IsInstalled;
            if (sledOnRack != null && sledOnRack.activeSelf) sledOnRack.SetActive(false); // raftaki kızak = hareketli kızak nesnesi
            if (sled != null && sled.gameObject.activeSelf != inst) sled.gameObject.SetActive(inst);
            if (lever != null)
            {
                if (!m_LeverInit) { m_LeverBase = lever.localRotation; m_LeverInit = true; }
                m_LeverAnim = Mathf.MoveTowards(m_LeverAnim, 0f, Time.deltaTime * 0.6f);
                lever.localRotation = m_LeverBase * Quaternion.Euler(-60f * Mathf.Clamp01(m_LeverAnim * 2f), 0f, 0f);
            }
            var me = PlayerController.Local;
            if (me != null && IsSpawned && SeatOf(me.OwnerClientId) >= 0)
            {
                if (!m_LocalSeated) { m_LocalSeated = true; m_LocalSeatedAt = Time.time; }
                OwnerDriveUpdate(me); // [v0.15.4] SeatRider + W/S/A/D + [E] in
            }
            else { m_DriveIn.Reset(); m_LocalSeated = false; }
            // [Ses M4–M6] kayma döngüsü: hızla ses/perde (herkeste yerel; kızağı izler). İniş = hay_flump (EndServer).
            float sp = IsSpawned && CurMode == Mode.Sliding && sled != null ? Mathf.Abs(m_V.Value) : 0f;
            if (sp > 0.3f)
            {
                if (!m_SlideSnd.IsValid || !m_SlideSnd.IsPlaying) m_SlideSnd = Fener.Audio.AudioManager.PlayAttached("sled_slide", sled, true, 0f, 1f);
                float k = Mathf.Clamp01(sp / 8f);
                Fener.Audio.AudioManager.SetHandleVolume(m_SlideSnd, Mathf.Lerp(0.35f, 1f, k));
                Fener.Audio.AudioManager.SetHandlePitch(m_SlideSnd, Mathf.Lerp(0.8f, 1.25f, k));
            }
            else if (m_SlideSnd.IsValid) { m_SlideSnd.Stop(0.2f); m_SlideSnd = Fener.Audio.SoundHandle.None; }
        }
        Fener.Audio.SoundHandle m_SlideSnd;

        // ---------------------------------------------------------------- kontrol
        public bool ControlEnabled(int role) => IsComplete && CurMode == Mode.Docked;
        public string ControlPrompt(int role, PlayerController v)
        {
            if (role == RoleLever) return Loc.F("sled.lever", RiderCount);
            if (SeatOf(v.OwnerClientId) >= 0) return Loc.T("sled.rideDocked");
            if (RiderCount >= 4) return Loc.T("sled.full");
            return Loc.T("sled.sit");
        }
        // [v0.15.4] kolu binen de çekebilir (eskiden oturan çekemiyordu → tek başına kızak kalkmıyordu)
        public bool ControlCan(int role, PlayerController v) => v != null && !v.IsGhost && (role == RoleLever || (SeatOf(v.OwnerClientId) < 0 && RiderCount < 4));
        public float ControlHold(int role, PlayerController v) => 0f;
        public void ControlInteractServer(int role, ulong id)
        {
            if (!IsServer || !IsComplete || CurMode != Mode.Docked) return;
            if (role == RoleLever) { ReleaseServer(id); return; }
            if (SeatOf(id) >= 0) return;
            for (int i = 0; i < 4; i++) if (SeatVar(i).Value == ulong.MaxValue) { SeatVar(i).Value = id; m_In.Remove(id); m_SeatAt[id] = Time.time; Sfx.PlayNet(Sfx.ImpactWood, sled.position); return; }
        }
        public void ControlHoldServer(int role, ulong id, bool on) { }

        /// <summary>SUNUCU (test): kızağı bırak (binicisiz de).</summary>
        public void DebugReleaseServer() { if (IsServer) ReleaseServer(ulong.MaxValue); }
    }
}
