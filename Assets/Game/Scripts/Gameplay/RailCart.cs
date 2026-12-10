// [M4] ARABA RAYI (GDD §3 v3 madde 6 "Yük: Araba rayı"; İSTASYON KURULUM NOKTALARI). "rail" Installation: 5 Ray Parçası (2 kişi) + Uç Tamponu.
// 5 parça takılınca ambar ağılının girişinde RAY ARABASI belirir (yük arabası gövdesi, raya oturmuş; ayrı nesne, el arabasından bağımsız).
// Kasasına eşya/varil konur, içine binilir (ayakta). Arka sapa [E basılı tut] = fenere doğru it, ön sapa = ambara doğru it
// (1 kişi yavaş; fener rampası %30 — tek kişi zor çıkar, 2 kişi rahat). Bırakınca araba eğime göre kendi yuvarlanır (sürtünme az).
// Fener ucunda TAMPON takılıysa: sert vuruşta yük ileri savrulur, ayaktakiler düşer. Takılı DEĞİLSE ve hızlıysa araba raydan UÇAR
// (yük + binenler savrulur, 6 sn sonra araba ambar ucuna geri konur). Çok hızlıyken (>7.5 m/sn) virajda kasadan eşya uçar.
// SUNUCU yetkili: t (0 ambar … 1 fener), hız, evre ağda; her eşte araba aynı formülle konumlanır. Eşyaları SUNUCU, yerel oyuncuyu SAHİBİ taşır.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class RailCart : NetworkBehaviour, IStationControlHost, IRideHost
    {
        public static RailCart Instance { get; private set; }
        public enum Mode : byte { Hidden = 0, OnRail = 1, Flying = 2 }
        public const int RolePushOut = 0, RolePushBack = 1;

        [SerializeField] Installation installation;
        [SerializeField] InstallPoint[] railPoints;
        [SerializeField] InstallPoint bufferPoint;
        [Tooltip("Araba kökü (kinematik Rigidbody + kasa collider'ları + görsel + sap tetikleri)")] [SerializeField] Transform cart;
        // [v0.15.4] hız ~%40 arttı (2.4/4.4 → 3.4/6.2 m/sn). Kodda sabit: prefab'daki eski serileştirilmiş değerler yok sayılır.
        // El arabası (HandCart) tek kişi hızı = SoloSpeed. Tek kişi tamponda (>3.5) sekmez; iki kişi tampona vurur/raydan uçar (komedi korunur).
        public const float SoloSpeed = 3.4f, DuoSpeed = 6.2f;
        const float soloAccel = 3.8f, duoAccel = 7.2f, soloSpeed = SoloSpeed, duoSpeed = DuoSpeed, rollFriction = 0.3f;

        readonly NetworkVariable<byte> m_Mode = new NetworkVariable<byte>(0);
        readonly NetworkVariable<float> m_T = new NetworkVariable<float>(0f);
        readonly NetworkVariable<float> m_V = new NetworkVariable<float>(0f);
        readonly NetworkVariable<byte> m_Out = new NetworkVariable<byte>(0), m_Back = new NetworkVariable<byte>(0);
        readonly HashSet<ulong> m_PushOut = new HashSet<ulong>(), m_PushBack = new HashSet<ulong>();
        readonly List<ulong> m_Tmp = new List<ulong>();
        float m_ServerT, m_ServerV, m_ShownT, m_SyncT, m_Timer, m_FastCd, m_Len = 80f;
        bool m_FastWarned;
        Pose m_LastPose; bool m_HasPose;
        Vector3 m_FlyVel, m_FlyPos; Quaternion m_FlyRot; float m_FlyT, m_FlyRpcTime = -99f;
        Rigidbody m_Rb;

        public bool Ready { get { if (railPoints == null || railPoints.Length == 0) return false; foreach (var p in railPoints) if (p == null || !p.IsInstalled) return false; return true; } }
        public bool HasBuffer => bufferPoint != null && bufferPoint.IsInstalled;
        public Mode CurMode => (Mode)(IsSpawned ? m_Mode.Value : 0);
        public float T => IsSpawned ? m_T.Value : 0f;
        public float Speed => IsSpawned ? m_V.Value : 0f;
        /// <summary>[v0.15.1] Araba kökü (kasa = Item_HandCart görseli; [E] Yerleştir yuvası).</summary>
        public Transform CartTransform => cart;

        void Awake() { Instance = this; if (cart != null) m_Rb = cart.GetComponent<Rigidbody>(); }
        public override void OnDestroy() { if (Instance == this) Instance = null; SeatRider.Unregister(this); base.OnDestroy(); }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Len = Mathf.Max(10f, StationAnchors.RailLength);
            m_ShownT = m_T.Value;
            SeatRider.Register(this);
            if (IsServer) NightManager.OnRunResetServer += ResetServer;
        }
        void ResetServer() { if (!IsServer) return; m_ServerT = 0f; m_ServerV = 0f; m_T.Value = 0f; m_V.Value = 0f; UnlatchAllServer(); }

        // ---------------------------------------------------------------- [v0.15.1] sapa bağlanma + W/S sürme
        // [E] ile sapa kilitlenen oyuncu sapın arkasına sabitlenir (SeatRider; bakış serbest). W = kilitlendiği sapın yönüne it
        // (arka sap: fenere, ön sap: ambara), S = ters. Girdi sahipten sunucuya (değişince + 0.5 sn'de bir); sunucu m_PushOut/m_PushBack'e
        // çevirir (iki kişi aynı yöne = duo hız). Tuş bırakılınca itme durur, araba mevcut eğim/sürtünme fiziğinde kalır.
        // Boşluk / [E] bırakır; raydan uçma, sıfırlama, hayalet/yere serilme bağı çözer. Bağlıyken 2.8 m sap mesafesi kuralı yok.
        readonly Dictionary<ulong, int> m_Latch = new Dictionary<ulong, int>();
        readonly Dictionary<ulong, int> m_Drive = new Dictionary<ulong, int>();
        DriveInput m_DriveIn; // [v0.15.4] ortak girdi (DriveInput.cs)
        Vector3 m_LastFeet;
        /// <summary>Yerel oyuncu bir sapa bağlıyken HUD ikincil ipucu ("" = yok).</summary>
        public static string LocalHint => Instance != null && Instance.IsSpawned && Instance.m_LatchedLocal >= 0 ? Loc.T("rail.drive") : "";

        void UnlatchAllServer()
        {
            m_Latch.Clear(); m_Drive.Clear();
            m_PushOut.Clear(); m_PushBack.Clear(); m_Out.Value = 0; m_Back.Value = 0;
            if (IsSpawned) LatchClientRpc(ulong.MaxValue, -1);
        }

        void LatchServer(ulong id, int role)
        {
            if (role < 0) { m_Latch.Remove(id); m_Drive.Remove(id); }
            else { m_Latch[id] = role; m_Drive[id] = 0; }
            RecomputePushServer();
            LatchClientRpc(id, role);
        }

        void RecomputePushServer()
        {
            m_PushOut.Clear(); m_PushBack.Clear();
            int nOut = 0, nBack = 0;
            foreach (var kv in m_Latch)
            {
                if (kv.Value == RolePushOut) nOut++; else nBack++;
                int d = m_Drive.TryGetValue(kv.Key, out var dd) ? dd : 0;
                if (d == 0) continue;
                int dir = kv.Value == RolePushOut ? d : -d; // +1 = fenere (t artar)
                (dir > 0 ? m_PushOut : m_PushBack).Add(kv.Key);
            }
            m_Out.Value = (byte)nOut; m_Back.Value = (byte)nBack;
        }

        [Rpc(SendTo.Server)]
        void DriveRpc(sbyte d, RpcParams rp = default)
        {
            ulong id = rp.Receive.SenderClientId;
            if (!m_Latch.ContainsKey(id)) return;
            int v = Mathf.Clamp(d, -1, 1);
            if (m_Drive.TryGetValue(id, out var old) && old == v) return;
            m_Drive[id] = v;
            RecomputePushServer();
        }

        // IRideHost (yalnız yerel oyuncu için anlamlı: SeatRider sahipte çalışır)
        public bool TryGetSeat(ulong clientId, out Vector3 feet, out Quaternion rot)
        {
            feet = default; rot = default;
            if (!IsSpawned || cart == null || m_LatchedLocal < 0 || CurMode != Mode.OnRail) return false;
            if (NetworkManager == null || NetworkManager.LocalClientId != clientId) return false;
            bool outRole = m_LatchedLocal == RolePushOut;
            int count = outRole ? m_Out.Value : m_Back.Value;
            float x = count >= 2 ? ((clientId & 1) == 0 ? -0.3f : 0.3f) : 0f;
            feet = cart.TransformPoint(new Vector3(x, 0.02f, outRole ? -2.05f : 1.5f));
            rot = cart.rotation * (outRole ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f));
            m_LastFeet = feet;
            return true;
        }
        public void RequestLeave() { if (IsSpawned) LeaveRpc(); }
        public Vector3 DismountPos => m_LastFeet != Vector3.zero ? m_LastFeet + Vector3.up * 0.1f : (cart != null ? cart.position + Vector3.up * 0.3f : transform.position);

        [Rpc(SendTo.Server)]
        void LeaveRpc(RpcParams rp = default)
        {
            ulong id = rp.Receive.SenderClientId;
            if (m_Latch.ContainsKey(id)) LatchServer(id, -1);
        }

        void OwnerDriveUpdate()
        {
            var me = PlayerController.Local;
            if (me == null || !me.IsSpawned || m_LatchedLocal < 0 || CurMode != Mode.OnRail) { m_DriveIn.Reset(); return; }
            SeatRider.Ensure(me);
            bool blocked = InputBlocker.IsBlocked;
            int d = DriveInput.Quant(blocked ? 0f : GameInput.Move.y);
            if (m_DriveIn.Tick(d, 0, Time.deltaTime)) DriveRpc((sbyte)d);
            // [E] bırak (sapa bakıyorsa sapın kendi [E]'si zaten bırakır)
            if (!blocked && GameInput.InteractPressed)
            {
                var c = DriveInput.Aimed(me);
                if (c == null || c.GetComponentInParent<RailCart>() != this) RequestLeave();
            }
        }

        static Pose PoseAt(float t)
        {
            Vector3 tan = StationAnchors.RailTangent(Mathf.Clamp(t, 0.003f, 0.997f));
            return new Pose(StationAnchors.RailPoint(t), Quaternion.LookRotation(tan, Vector3.up));
        }

        Vector3 HandlePos(int role) => cart != null ? cart.TransformPoint(role == RolePushOut ? new Vector3(0f, 0.9f, -1.6f) : new Vector3(0f, 0.9f, 1.0f)) : transform.position;

        bool InBed(Vector3 p, Pose pose)
        {
            Vector3 l = Quaternion.Inverse(pose.rotation) * (p - pose.position);
            return Mathf.Abs(l.x) < 0.58f && Mathf.Abs(l.z) < 0.8f && l.y > 0.3f && l.y < 2.3f;
        }

        // ---------------------------------------------------------------- sunucu
        public void HoldServer(int role, ulong id, bool on)
        {
            // [v0.15.1] eski API (test): on = sapa bağla + o sapın yönüne it; off = bırak
            if (!IsServer) return;
            if (on && Ready && CurMode == Mode.OnRail) { LatchServer(id, role); m_Drive[id] = 1; RecomputePushServer(); }
            else if (m_Latch.ContainsKey(id)) LatchServer(id, -1);
        }

        bool BadPusher(ulong id, int role)
        {
            // [v0.15.1] bağlı oyuncu sapın arkasına sabit: mesafe kuralı yok
            var p = PlayerController.Get(id);
            return p == null || !p.IsSpawned || p.IsGhost || (p.Ragdoll != null && p.Ragdoll.IsDown);
        }

        void ServerTick(float dt)
        {
            var mode = CurMode;
            if (!Ready) { if (mode != Mode.Hidden) { m_Mode.Value = (byte)Mode.Hidden; ResetServer(); } return; }
            if (mode == Mode.Hidden) { m_Mode.Value = (byte)Mode.OnRail; ResetServer(); return; }
            if (mode == Mode.Flying)
            {
                m_Timer -= dt;
                if (m_Timer <= 0f) { ResetServer(); m_Mode.Value = (byte)Mode.OnRail; NightManager.Instance?.BroadcastToast(Loc.Pack("rail.reset"), ToastKind.Info); }
                return;
            }
            // itenleri ayıkla
            m_Tmp.Clear();
            foreach (var kv in m_Latch) if (BadPusher(kv.Key, kv.Value)) m_Tmp.Add(kv.Key);
            foreach (var id in m_Tmp) LatchServer(id, -1);

            float t = m_ServerT, v = m_ServerV;
            Vector3 tan = StationAnchors.RailTangent(Mathf.Clamp(t, 0.003f, 0.997f));
            float grav = -9.81f * tan.y * 0.9f;
            float a = grav;
            int net = m_PushOut.Count - m_PushBack.Count;
            if (net != 0)
            {
                int n = Mathf.Abs(net); float sgn = Mathf.Sign(net);
                float target = n >= 2 ? duoSpeed : soloSpeed, acc = n >= 2 ? duoAccel : soloAccel;
                if (v * sgn < target) a += sgn * acc;
            }
            if (Mathf.Abs(v) > 0.05f) a -= Mathf.Sign(v) * rollFriction;
            v += a * dt;
            if (net == 0 && Mathf.Abs(v) < 0.12f && Mathf.Abs(grav) < 0.6f) v = 0f; // durgun sürtünme
            t += v * dt / m_Len;
            if (t <= 0f)
            {
                if (v < -1.5f) Sfx.PlayNet("cart_bump", PoseAt(0f).position);
                t = 0f; v = 0f;
            }
            else if (t >= 1f)
            {
                if (HasBuffer)
                {
                    if (v > 3.5f) BonkServer(v);
                    else if (v > 0.8f) Sfx.PlayNet("cart_bump", PoseAt(1f).position);
                    t = 1f; v = v > 0f ? -v * 0.2f : v;
                }
                else if (v > 2f) { m_ServerT = 1f; m_ServerV = v; FlyOffServer(); return; }
                else { t = 1f; v = 0f; }
            }
            // çok hızlı: virajda kasadan eşya uçar
            if (m_FastCd > 0f) m_FastCd -= dt;
            if (Mathf.Abs(v) > 7.5f && m_FastCd <= 0f)
            {
                m_FastCd = 1.2f;
                var pose = PoseAt(t);
                foreach (var g in Grabbable.All)
                    if (g != null && g.IsSpawned && !g.IsHeld && g.Body != null && InBed(g.Body.position, pose))
                    {
                        g.MarkHandledServer();
                        g.AddImpulseServer((pose.rotation * Vector3.right * (Random.value < 0.5f ? -1f : 1f) * 4f + Vector3.up * 3f) * g.Mass);
                        if (!m_FastWarned) { m_FastWarned = true; NightManager.Instance?.BroadcastToast(Loc.Pack("rail.tooFast"), ToastKind.Warning); }
                        break;
                    }
            }
            if (Mathf.Abs(v) < 3f) m_FastWarned = false;
            m_ServerT = t; m_ServerV = v;
            m_SyncT -= dt;
            if (m_SyncT <= 0f || (v == 0f && m_V.Value != 0f)) { m_SyncT = 0.08f; m_T.Value = t; m_V.Value = v; }
        }

        void BonkServer(float v)
        {
            var pose = PoseAt(1f);
            Sfx.PlayNet("cart_bump", pose.position); Sfx.PlayNet("drop", pose.position);
            Vector3 fwd = pose.rotation * Vector3.forward;
            foreach (var g in Grabbable.All)
                if (g != null && g.IsSpawned && !g.IsHeld && g.Body != null && InBed(g.Body.position, pose))
                { g.MarkHandledServer(); g.AddImpulseServer((fwd * v * 0.7f + Vector3.up * 2.5f) * g.Mass); }
            KnockRidersServer(pose, fwd * v * 0.8f + Vector3.up * 3f, "rail.bonk");
        }

        void KnockRidersServer(Pose pose, Vector3 vel, string toastKey)
        {
            var nm = NightManager.Instance;
            foreach (var p in PlayerController.All)
            {
                if (p == null || !p.IsSpawned || p.IsGhost || p.Ragdoll == null || !InBed(p.transform.position + Vector3.up * 0.1f, pose)) continue;
                p.Ragdoll.KnockdownServer(vel + Random.insideUnitSphere, 2f);
                Sfx.PlayNet("oof", p.transform.position + Vector3.up);
                if (nm != null) { nm.BroadcastToast(Loc.Pack(toastKey, p.Nickname), ToastKind.Info); nm.RecordLaunchServer(p.OwnerClientId); }
            }
        }

        void FlyOffServer()
        {
            var pose = PoseAt(1f);
            Vector3 vel = pose.rotation * Vector3.forward * m_ServerV + Vector3.up * 3.5f;
            m_Mode.Value = (byte)Mode.Flying; m_Timer = 6f;
            UnlatchAllServer(); // [v0.15.1] uçuşta saptaki bağ çözülür
            foreach (var g in Grabbable.All)
                if (g != null && g.IsSpawned && !g.IsHeld && g.Body != null && InBed(g.Body.position, pose))
                { g.MarkHandledServer(); g.Body.linearVelocity = vel + Random.insideUnitSphere; }
            KnockRidersServer(pose, vel * 1.1f, "rail.flewRider");
            FlyRpc(vel);
            NightManager.Instance?.BroadcastToast(Loc.Pack("rail.flew"), ToastKind.Warning);
            Debug.Log($"[FENER] Ray arabası raydan UÇTU (v={m_ServerV:F1}, tampon yok)");
        }

        [Rpc(SendTo.ClientsAndHost)]
        void FlyRpc(Vector3 vel)
        {
            var pose = PoseAt(1f);
            m_FlyPos = pose.position; m_FlyRot = pose.rotation; m_FlyVel = vel; m_FlyT = 0f; m_FlyRpcTime = Time.time;
            Sfx.Play("catapult_whoosh", pose.position);
        }

        // ---------------------------------------------------------------- konum + taşıma (herkeste)
        void FixedUpdate()
        {
            if (!IsSpawned || cart == null) return;
            float dt = Time.fixedDeltaTime;
            if (IsServer) ServerTick(dt);
            var mode = CurMode;
            bool show = mode != Mode.Hidden;
            if (cart.gameObject.activeSelf != show) cart.gameObject.SetActive(show);
            if (!show) { m_HasPose = false; return; }
            Pose pose;
            if (mode == Mode.Flying)
            {
                // yerel balistik + yere çakılınca yan yatar (geç katılan / RPC'siz: uç noktada yan yatmış)
                if (m_FlyPos == Vector3.zero) { var e = PoseAt(1f); m_FlyPos = e.position; m_FlyRot = e.rotation * Quaternion.Euler(0f, 0f, 90f); m_FlyT = 2.5f; }
                m_FlyT += dt;
                if (m_FlyT < 2.5f)
                {
                    m_FlyVel += Physics.gravity * dt;
                    Vector3 np = m_FlyPos + m_FlyVel * dt;
                    float gy = IslandShape.MeshHeight(np.x, np.z);
                    if (np.y <= gy) { np.y = gy; if (m_FlyT < 2.4f) { m_FlyT = 2.5f; Sfx.Play(Sfx.ImpactWood, np); try { ParticlePresets.SpawnBreakBurst(np, new Color(0.5f, 0.4f, 0.3f), 16); } catch { } } }
                    m_FlyPos = np;
                    m_FlyRot = m_FlyRot * Quaternion.Euler(140f * dt, 0f, 90f * dt);
                }
                pose = new Pose(m_FlyPos, m_FlyRot);
                Apply(pose);
                m_HasPose = false;
                return;
            }
            if (Time.time - m_FlyRpcTime > 1f) m_FlyPos = Vector3.zero; // RPC evre değerinden önce gelmiş olabilir
            float target = IsServer ? m_ServerT : m_T.Value;
            if (IsServer) m_ShownT = target;
            else { m_ShownT += m_V.Value * dt / m_Len; m_ShownT = Mathf.Lerp(m_ShownT, target, 0.15f); m_ShownT = Mathf.Clamp01(m_ShownT); }
            pose = PoseAt(m_ShownT);
            if (!m_HasPose) { m_LastPose = pose; m_HasPose = true; }
            Vector3 dpos = pose.position - m_LastPose.position;
            if (dpos.sqrMagnitude > 1e-10f)
            {
                Quaternion inv = Quaternion.Inverse(m_LastPose.rotation);
                if (IsServer)
                    foreach (var g in Grabbable.All)
                    {
                        if (g == null || !g.IsSpawned || g.IsHeld || g.Body == null || g.Body.isKinematic) continue;
                        if (!InBed(g.Body.position, m_LastPose)) continue;
                        g.Body.position = pose.position + pose.rotation * (inv * (g.Body.position - m_LastPose.position));
                    }
                var me = PlayerController.Local;
                if (me != null && me.IsSpawned && !me.IsGhost && me.Body != null && !me.Body.isKinematic && InBed(me.Body.position + Vector3.up * 0.1f, m_LastPose))
                {
                    me.Body.position = pose.position + pose.rotation * (inv * (me.Body.position - m_LastPose.position));
                    if (dpos.y > 0f) { var vv = me.Body.linearVelocity; if (vv.y < 0f) { vv.y = 0f; me.Body.linearVelocity = vv; } }
                }
            }
            Apply(pose);
            m_LastPose = pose;
        }

        // [Ses M4–M6] tekerlek döngüsü: hızla ses/perde (herkeste yerel; 3D, arabayı izler)
        Fener.Audio.SoundHandle m_RollSnd;
        void Update()
        {
            if (IsSpawned) OwnerDriveUpdate(); // [v0.15.1] yerel oyuncu sapa bağlıysa W/S
            float sp = IsSpawned && CurMode == Mode.OnRail && cart != null && cart.gameObject.activeInHierarchy ? Mathf.Abs(m_V.Value) : 0f;
            if (sp > 0.25f)
            {
                if (!m_RollSnd.IsValid || !m_RollSnd.IsPlaying) m_RollSnd = Fener.Audio.AudioManager.PlayAttached("cart_roll", cart, true, 0f, 1f);
                float k = Mathf.Clamp01(sp / 6f);
                Fener.Audio.AudioManager.SetHandleVolume(m_RollSnd, Mathf.Lerp(0.3f, 1f, k));
                Fener.Audio.AudioManager.SetHandlePitch(m_RollSnd, Mathf.Lerp(0.75f, 1.35f, k));
            }
            else if (m_RollSnd.IsValid) { m_RollSnd.Stop(0.25f); m_RollSnd = Fener.Audio.SoundHandle.None; }
        }
        public override void OnNetworkDespawn() { NightManager.OnRunResetServer -= ResetServer; SeatRider.Unregister(this); m_LatchedLocal = -1; if (m_RollSnd.IsValid) { m_RollSnd.Stop(0.1f); m_RollSnd = Fener.Audio.SoundHandle.None; } }

        void Apply(Pose pose)
        {
            if (m_Rb != null) { m_Rb.position = pose.position; m_Rb.rotation = pose.rotation; }
            cart.SetPositionAndRotation(pose.position, pose.rotation);
        }

        // ---------------------------------------------------------------- kontrol (saplar)
        public bool ControlEnabled(int role) => Ready && CurMode == Mode.OnRail;
        public string ControlPrompt(int role, PlayerController v)
        {
            int n = role == RolePushOut ? m_Out.Value : m_Back.Value;
            string key = role == RolePushOut ? "rail.pushOut" : "rail.pushBack";
            string tail = role == RolePushOut && !HasBuffer ? " " + Loc.T("rail.noBuffer") : "";
            // [0.15.1] tek [E] ile kilitlenir (basılı tutma yok); tekrar [E] ya da 2.8 m uzaklaşınca bırakır
            bool mine = v != null && m_LatchedLocal >= 0; // [v0.15.1] bağlıyken her sap [E] = bırak
            return (mine ? Loc.T("p.pressE") + " " + Loc.T("rail.release") : Loc.T("p.pressE") + " " + Loc.F(key, n)) + tail;
        }
        int m_LatchedLocal = -1;
        public bool ControlCan(int role, PlayerController v) => v != null && !v.IsGhost;
        public float ControlHold(int role, PlayerController v) => 0f;
        public void ControlInteractServer(int role, ulong id)
        {
            // [v0.15.1] bağlıysa (hangi sap olursa olsun) bırakır; değilse bu sapa bağlanır (itme W/S ile)
            if (m_Latch.ContainsKey(id)) { LatchServer(id, -1); return; }
            if (!Ready || CurMode != Mode.OnRail) return;
            var p = PlayerController.Get(id);
            if (p == null || p.IsGhost || p.IsSeated || FenerUtil.Flat(p.transform.position - HandlePos(role)).magnitude > 3.2f) return;
            LatchServer(id, role);
        }
        public void ControlHoldServer(int role, ulong id, bool on) { }
        [ClientRpc] void LatchClientRpc(ulong id, int role) { if (id == ulong.MaxValue || (NetworkManager != null && NetworkManager.LocalClientId == id)) m_LatchedLocal = role; }

        /// <summary>SUNUCU (test): arabayı t'ye koy, hız ver.</summary>
        public void DebugSetServer(float t, float v) { if (!IsServer) return; m_ServerT = Mathf.Clamp01(t); m_ServerV = v; m_T.Value = m_ServerT; m_V.Value = v; }
    }
}
