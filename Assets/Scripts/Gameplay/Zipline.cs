// [M3] ZİPLİNE + İNSAN SAPANI (GDD absürt çift: vincin alternatifi): doğu uçurumu → doğu kumsalı. "zipline" Installation
// (direk demeti → kablo + makara → sapan lastiği). Tamamken:
//  ZİPLİNE: tepe kulesinde [E] → makaraya tutun (elde eşya olabilir), kablo eğrisi StationAnchors.ZipCablePoint(t) boyunca yerçekimiyle kayar
//   (eğim ivmesi − hava/yuvarlanma sürtünmesi). Alt uçta can simidi tamponuna çarpar, geri seker (≥6 m/sn çarpışta elindeki %50 düşer),
//   durunca alt istasyonun yanına iner. [Boşluk] = yolda bırak (savrulur). Makara boşken kendi kendine yavaşça tepeye döner.
//   Sunucu ve binici AYNI adım fonksiyonunu (StepZip) koşar: binici kendi kopyasını izler (gecikmesiz), diğerleri makara t'sini (ağ) görür.
//  SAPAN: alttaki sapanın torbasına [E] → oturur. Biri çerçeveden [E basılı tut] (ya da binici kendisi [E] basılı tutarak) lastiği geri çeker;
//   bırakınca ≥%30 gerginlikte fırlatır: tam gerginlik = tepedeki saman yığını (balistik, oyuncu yerçekimi); az = kısa düşer (uçurum!),
//   %12 "sert esinti" ıskası. Uçuş/iniş/kamera mancınık binicisi gibi (ZipRider). Bildirim "X sapanla uçtu!", rapor: Uçan Bekçi sayacı.
// SUNUCU yetkili: binici/makara/gerginlik NetworkVariable (geç katılan doğru görür); oyuncu hareketi sahip-otoriter.
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class Zipline : NetworkBehaviour
    {
        public static Zipline Instance { get; private set; }

        [SerializeField] Installation installation;
        [SerializeField] Transform trolley, pouch, pouchSeat, bandL, bandR, launchDir, landingPoint, landingHay, bottomStation;
        [Tooltip("Sapan çatal uçları (bant pivotları, sapan yereli)")] [SerializeField] Vector3 tipL = new Vector3(-1.05f, 2.62f, 0f), tipR = new Vector3(1.05f, 2.62f, 0f);
        [Tooltip("Uçuşta binicinin yok sayacağı collider'lar (sapan çerçevesi)")] [SerializeField] Collider[] ownColliders;
        [Tooltip("Kurulum tamamken açılan kontrol tetikleri")] [SerializeField] Collider[] controlColliders;
        [SerializeField] float returnSpeed = 1.6f, pullSeconds = 1.3f, gustChance = 0.12f;

        public const float TDock = 0.025f;
        /// <summary>Makara tutamağından ayak tabanına (eller başın üstünde).</summary>
        public const float HangDrop = 2.0f;

        readonly NetworkVariable<ulong> m_ZipRider = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<float> m_TrolleyT = new NetworkVariable<float>(TDock);
        readonly NetworkVariable<ulong> m_SlingRider = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<float> m_Pull = new NetworkVariable<float>(0f);
        readonly NetworkVariable<int> m_NightRides = new NetworkVariable<int>(0);

        readonly HashSet<ulong> m_Pullers = new HashSet<ulong>();
        readonly List<ulong> m_Tmp = new List<ulong>();
        float m_SrvT = TDock, m_SrvV, m_SrvEndWait, m_ShownT = -1f, m_SrvPull, m_ShownPull, m_PullSync, m_TSync, m_SeatFar;
        bool m_SrvBumped, m_SrvEnded, m_Inited, m_CollidersOn = true;
        Vector3 m_PouchRest;
        SoundHandle m_Whirr, m_Stretch;

        public bool IsComplete => installation != null && installation.IsComplete;
        public bool HasZipRider => IsSpawned && m_ZipRider.Value != 0;
        public ulong ZipRiderId => IsSpawned && m_ZipRider.Value != 0 ? m_ZipRider.Value - 1 : ulong.MaxValue;
        public bool HasSlingRider => IsSpawned && m_SlingRider.Value != 0;
        public ulong SlingRiderId => IsSpawned && m_SlingRider.Value != 0 ? m_SlingRider.Value - 1 : ulong.MaxValue;
        public PlayerController ZipRider => HasZipRider ? PlayerController.Get(ZipRiderId) : null;
        public PlayerController SlingRider => HasSlingRider ? PlayerController.Get(SlingRiderId) : null;
        public float TrolleyT => IsSpawned ? m_TrolleyT.Value : TDock;
        public bool TrolleyDocked => !HasZipRider && TrolleyT <= TDock + 0.01f;
        public float Pull01 => IsSpawned ? m_Pull.Value : 0f;
        public int NightRides => m_NightRides.Value;
        public Vector3 TopBoardPos => StationAnchors.ZipCablePoint(TDock) + Vector3.down * (StationAnchors.ZipHandleDrop + HangDrop);
        public Vector3 SeatFeet => (pouchSeat != null ? pouchSeat.position : (pouch != null ? pouch.position : transform.position)) + Vector3.down * 0.45f;
        public Vector3 LandingPos => landingPoint != null ? landingPoint.position : StationAnchors.SlingLandingPos + Vector3.up;
        public Vector3 SlingPos => pouch != null ? pouch.parent.position : StationAnchors.SlingshotPos;
        public IReadOnlyList<Collider> OwnColliders => ownColliders;

        void Awake() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; StopSounds(); base.OnDestroy(); }

        void Init()
        {
            if (m_Inited) return;
            m_Inited = true;
            if (pouch != null) m_PouchRest = pouch.localPosition;
            // [v0.15.2 JUICE] makara görseli kalkış/duruşta sönümlü sallanır (yalnız görsel kopya; Grip çapaları ve binici mantığı değişmez)
            Fener.Visual.PendulumSway.Attach(trolley, 7f, 0.75f, 0.14f, 1.6f);
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            Init();
            if (IsServer)
            {
                NightManager.OnRunResetServer += HandleReset;
                NightManager.OnNightStartedServer += HandleNight;
            }
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnRunResetServer -= HandleReset;
            NightManager.OnNightStartedServer -= HandleNight;
            StopSounds();
        }

        void HandleNight() { m_NightRides.Value = 0; }
        void HandleReset()
        {
            m_ZipRider.Value = 0; m_SlingRider.Value = 0; m_Pullers.Clear(); m_SrvPull = 0f; m_Pull.Value = 0f;
            m_SrvT = TDock; m_TrolleyT.Value = TDock; m_NightRides.Value = 0;
        }

        // ================================================================ zipline fiziği (sunucu + binici aynı)
        static float s_Len = -1f;
        public static float CableLength
        {
            get
            {
                if (s_Len > 0f) return s_Len;
                float l = 0f; Vector3 a = StationAnchors.ZipCablePoint(0f);
                for (int i = 1; i <= 48; i++) { Vector3 b = StationAnchors.ZipCablePoint(i / 48f); l += Vector3.Distance(a, b); a = b; }
                return s_Len = Mathf.Max(1f, l);
            }
        }

        /// <summary>Bir fizik adımı. bump: bu adımda tampona çarptı (impact = çarpma hızı m/sn). Bitiş: done.</summary>
        public static void StepZip(ref float t, ref float v, ref bool bumped, float dt, out float impact, out bool done)
        {
            impact = 0f; done = false;
            float e = 0.004f;
            Vector3 d = StationAnchors.ZipCablePoint(Mathf.Min(1f, t + e)) - StationAnchors.ZipCablePoint(Mathf.Max(0f, t - e));
            float sin = d.sqrMagnitude > 1e-8f ? -d.y / d.magnitude : 0f;
            float a = 9.81f * 0.55f * sin - 0.012f * v * Mathf.Abs(v) - 0.12f * Mathf.Sign(v);
            v += a * dt;
            t += v * dt / CableLength;
            if (t >= 1f)
            {
                impact = Mathf.Abs(v);
                t = 1f; v = -v * 0.32f;
                bumped = true;
            }
            if (t < TDock) { t = TDock; if (v < 0f) v = 0f; }
            if (bumped && t > 0.97f && Mathf.Abs(v) < 0.45f) { done = true; v = 0f; }
        }

        public static Vector3 FeetAt(float t) => StationAnchors.ZipCablePoint(t) + Vector3.down * (StationAnchors.ZipHandleDrop + HangDrop);
        public static Vector3 TangentAt(float t)
        {
            Vector3 d = StationAnchors.ZipCablePoint(Mathf.Min(1f, t + 0.01f)) - StationAnchors.ZipCablePoint(Mathf.Max(0f, t - 0.01f));
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
        }

        /// <summary>Alt istasyonda inilen nokta (kablonun yanında, zeminde).</summary>
        public Vector3 DismountPos
        {
            get
            {
                Vector3 end = StationAnchors.ZipCableEnd;
                Vector3 f = FenerUtil.Flat(TangentAt(0.98f)).normalized;
                Vector3 r = Vector3.Cross(Vector3.up, f);
                Vector3 p = end - f * 1.6f + r * 1.5f;
                return IslandAnchors.Ground(p.x, p.z) + Vector3.up * 0.15f;
            }
        }

        // ================================================================ zipline (SUNUCU)
        public bool CanBoardZip(PlayerController p)
        {
            if (p == null || !IsComplete || HasZipRider || !TrolleyDocked || p.IsGhost || p.IsSeated) return false;
            if (p.Ragdoll != null && p.Ragdoll.IsDown) return false;
            if (HasSlingRider && SlingRiderId == p.OwnerClientId) return false;
            return true;
        }

        public bool BoardZipServer(ulong clientId)
        {
            if (!IsServer) return false;
            var p = PlayerController.Get(clientId);
            if (!CanBoardZip(p)) return false;
            m_ZipRider.Value = clientId + 1;
            m_SrvT = TDock; m_SrvV = 1.2f; m_SrvBumped = false; m_SrvEnded = false; m_SrvEndWait = 0f;
            m_NightRides.Value++;
            Sfx.PlayNet(Sfx.ImpactMetal, StationAnchors.ZipCablePoint(TDock));
            if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("zip.toast.ride", p.Nickname), ToastKind.Info);
            Debug.Log($"[FENER] Zipline: {p.Nickname} kaymaya başladı");
            return true;
        }

        /// <summary>BİNİCİ: yolda bırak ([Boşluk]) ya da inişi bitir.</summary>
        public void RequestZipRelease(bool letGo) { if (IsSpawned) ZipReleaseRpc(letGo); }

        [Rpc(SendTo.Server)]
        void ZipReleaseRpc(bool letGo, RpcParams rp = default)
        {
            if (ZipRiderId != rp.Receive.SenderClientId) return;
            var p = PlayerController.Get(rp.Receive.SenderClientId);
            m_ZipRider.Value = 0;
            if (letGo && p != null && NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("zip.toast.letgo", p.Nickname), ToastKind.Info);
        }

        /// <summary>BİNİCİ: tamponda elindeki düştü (bildirim).</summary>
        public void ReportZipDrop() { if (IsSpawned) ZipDropRpc(); }

        [Rpc(SendTo.Server)]
        void ZipDropRpc(RpcParams rp = default)
        {
            var p = PlayerController.Get(rp.Receive.SenderClientId);
            if (p != null && NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("zip.toast.drop", p.Nickname), ToastKind.Info);
        }

        void ServerZip(float dt)
        {
            if (HasZipRider)
            {
                var p = ZipRider;
                if (p == null || p.IsGhost || !IsComplete) { m_ZipRider.Value = 0; return; }
                if (!m_SrvEnded)
                {
                    StepZip(ref m_SrvT, ref m_SrvV, ref m_SrvBumped, dt, out float impact, out bool done);
                    if (impact > 0.5f)
                    {
                        Vector3 at = StationAnchors.ZipCablePoint(1f);
                        Sfx.PlayNet("zip_bump", at);
                        if (impact > 6f && NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("zip.toast.bump", p.Nickname), ToastKind.Info);
                    }
                    if (done) m_SrvEnded = true;
                }
                else
                {
                    // binicinin kendi kopyası biraz geride olabilir: kısa bekle, sonra in
                    m_SrvEndWait += dt;
                    if (m_SrvEndWait > 0.8f) { m_ZipRider.Value = 0; Debug.Log($"[FENER] Zipline: {p.Nickname} indi"); }
                }
            }
            else if (m_SrvT > TDock)
            {
                m_SrvT = Mathf.Max(TDock, m_SrvT - returnSpeed * dt / CableLength); // boş makara tepeye döner
            }
            m_TSync -= dt;
            if (Mathf.Abs(m_SrvT - m_TrolleyT.Value) > 0.0005f && (m_TSync <= 0f || m_SrvT <= TDock)) { m_TrolleyT.Value = m_SrvT; m_TSync = 0.08f; }
        }

        // ================================================================ sapan (SUNUCU)
        public bool CanBoardSling(PlayerController p)
        {
            if (p == null || !IsComplete || HasSlingRider || p.IsGhost || p.IsSeated) return false;
            if (p.Ragdoll != null && p.Ragdoll.IsDown) return false;
            if (p.Carry != null && p.Carry.IsCarrying && !CatapultControl.HoldsDrawnPocketItem(p)) return false; // [v0.15.1] cepteki küçük eşya engel değil
            if (HasZipRider && ZipRiderId == p.OwnerClientId) return false;
            return m_SrvPull < 0.05f && Pull01 < 0.05f;
        }

        public bool BoardSlingServer(ulong clientId)
        {
            if (!IsServer) return false;
            var p = PlayerController.Get(clientId);
            if (!CanBoardSling(p)) return false;
            if (p.Inventory != null) p.Inventory.StowDrawnServer(); // [v0.15.1] eldeki küçük eşya çantaya
            if (p.Carry != null && p.Carry.IsCarrying) return false;
            m_SlingRider.Value = clientId + 1;
            m_SeatFar = 0f;
            Sfx.PlayNet("sling_stretch", SeatFeet);
            if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("sling.toast.board", p.Nickname), ToastKind.Info);
            Debug.Log($"[FENER] Sapan: {p.Nickname} torbaya oturdu");
            return true;
        }

        public void HoldPullServer(ulong clientId, bool on)
        {
            if (!IsServer) return;
            if (on && IsComplete) m_Pullers.Add(clientId); else m_Pullers.Remove(clientId);
        }

        /// <summary>BİNİCİ: kendisi çekiyor ([E] basılı) / bıraktı.</summary>
        public void RequestSelfPull(bool on) { if (IsSpawned) SelfPullRpc(on); }

        [Rpc(SendTo.Server)]
        void SelfPullRpc(bool on, RpcParams rp = default)
        {
            ulong id = rp.Receive.SenderClientId;
            if (on && SlingRiderId != id) return;
            HoldPullServer(id, on);
        }

        /// <summary>BİNİCİ: torbadan in ([Boşluk], çekilmemişken).</summary>
        public void RequestSlingExit() { if (IsSpawned) SlingExitRpc(); }

        [Rpc(SendTo.Server)]
        void SlingExitRpc(RpcParams rp = default)
        {
            if (SlingRiderId == rp.Receive.SenderClientId && m_SrvPull < 0.3f) { m_SlingRider.Value = 0; m_Pullers.Remove(rp.Receive.SenderClientId); }
        }

        void ServerSling(float dt)
        {
            // geçersiz çekenleri ayıkla
            if (m_Pullers.Count > 0)
            {
                m_Tmp.Clear();
                foreach (var id in m_Pullers)
                {
                    var p = PlayerController.Get(id);
                    bool self = id == SlingRiderId;
                    if (p == null || p.IsGhost || (!self && p.Ragdoll != null && p.Ragdoll.IsDown) || (!self && Vector3.Distance(p.transform.position, SlingPos) > 5f)) m_Tmp.Add(id);
                }
                foreach (var id in m_Tmp) m_Pullers.Remove(id);
            }
            if (HasSlingRider)
            {
                var r = SlingRider;
                bool far = r != null && Vector3.Distance(r.transform.position, SeatFeet) > 3f;
                m_SeatFar = far ? m_SeatFar + dt : 0f;
                if (r == null || r.IsGhost || !IsComplete || m_SeatFar > 2f) { m_SlingRider.Value = 0; m_Pullers.Clear(); }
            }
            if (m_Pullers.Count > 0 && IsComplete) m_SrvPull = Mathf.Min(1f, m_SrvPull + dt / pullSeconds * (m_Pullers.Count >= 2 ? 1.3f : 1f));
            else if (m_SrvPull > 0f)
            {
                if (m_SrvPull >= 0.3f) LaunchServer(m_SrvPull);
                m_SrvPull = 0f;
            }
            m_PullSync -= dt;
            if (Mathf.Abs(m_SrvPull - m_Pull.Value) > 0.02f && (m_PullSync <= 0f || m_SrvPull <= 0f)) { m_Pull.Value = m_SrvPull; m_PullSync = 0.06f; }
        }

        void LaunchServer(float pull)
        {
            Vector3 at = SeatFeet;
            Sfx.PlayNet("sling_twang", at + Vector3.up);
            if (!HasSlingRider) { Debug.Log("[FENER] Sapan: boş atış"); return; } // boş torba: yalnız şaplak sesi
            var p = SlingRider;
            ulong id = SlingRiderId;
            m_SlingRider.Value = 0;
            m_Pullers.Clear();
            if (p == null) return;
            float g = -Physics.gravity.y * GameBalance.Current.playerGravityScale * PlayerController.GlobalGravityMultiplier;
            Vector3 com = at + Vector3.up * 0.9f;
            Vector3 vel = SolveSling(com, pull, g, out Vector3 target, out bool gust);
            Vector3 fv = FenerUtil.Flat(vel), fd = FenerUtil.Flat(target - com);
            float flight = fd.magnitude / Mathf.Max(1f, fv.magnitude);
            SlingLaunchRpc(at, vel, flight + 1.6f, RpcTarget.Single(id, RpcTargetUse.Temp));
            var nm = NightManager.Instance;
            if (nm != null)
            {
                nm.RecordLaunchServer(id);
                nm.BroadcastToast(Loc.Pack("sling.toast.launched", p.Nickname), ToastKind.Good);
                if (gust) nm.BroadcastToast(Loc.Pack("cat.toast.gust"), ToastKind.Info);
            }
            FxRpc(new NetworkObjectReference(p.NetworkObject), 0, at);
            Debug.Log($"[FENER] Sapan: {p.Nickname} FIRLATILDI gerginlik {pull:F2} → hedef {target} (hız {vel.magnitude:F1} m/sn, uçuş ~{flight:F1} sn{(gust ? ", SERT ESİNTİ" : "")})");
        }

        /// <summary>Test: rüzgâr/esinti yok.</summary>
        public static bool DebugNoWind;

        /// <summary>Gerginliğe göre hedef (tam = saman yığını; az = kısa) ve oradan geçen balistik hız (fırlatma açısı LaunchDir'den).</summary>
        public Vector3 SolveSling(Vector3 from, float pull, float g, out Vector3 target, out bool gust)
        {
            Vector3 lp = LandingPos;
            float k = Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(0.3f, 0.97f, pull));
            target = from + (lp - from) * k;
            if (k < 0.99f) target.y = Mathf.Lerp(from.y - 1f, lp.y, k * k); // kısa atış: yamaca düşer
            gust = false;
            Vector3 fwd = FenerUtil.Flat(lp - from).normalized, lat = Vector3.Cross(Vector3.up, fwd);
            if (!DebugNoWind)
            {
                target += lat * Random.Range(-0.6f, 0.6f) + fwd * Random.Range(-0.5f, 0.5f);
                if (Random.value < gustChance) { gust = true; target += lat * (Random.value < 0.5f ? -1f : 1f) * Random.Range(2.4f, 3.4f); }
            }
            float th = launchDir != null ? Mathf.Clamp(Mathf.Asin(Mathf.Clamp(launchDir.forward.y, -1f, 1f)), 0.35f, 1.2f) : 40f * Mathf.Deg2Rad;
            Vector3 delta = target - from;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            float dist = flat.magnitude, dy = delta.y;
            float denom = 2f * Mathf.Cos(th) * Mathf.Cos(th) * (dist * Mathf.Tan(th) - dy);
            float v = denom > 0.01f ? Mathf.Sqrt(g * dist * dist / denom) : 25f;
            Vector3 vel = flat.normalized * (v * Mathf.Cos(th)) + Vector3.up * (v * Mathf.Sin(th));
            vel.y += g * Time.fixedDeltaTime * 0.5f;
            return vel;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void SlingLaunchRpc(Vector3 feet, Vector3 vel, float downTime, RpcParams rp)
        {
            var r = Fener.Gameplay.ZipRider.Ensure(PlayerController.Local);
            if (r != null) r.BeginSlingFlight(this, feet, vel, downTime);
        }

        /// <summary>BİNİCİ: sapan uçuşu sonucu (1 = saman, 2 = yer, 3 = deniz).</summary>
        public void ReportSlingLanding(byte kind, Vector3 pos) { if (IsSpawned) SlingLandedRpc(kind, pos); }

        [Rpc(SendTo.Server)]
        void SlingLandedRpc(byte kind, Vector3 pos, RpcParams rp = default)
        {
            var p = PlayerController.Get(rp.Receive.SenderClientId);
            if (p == null) return;
            string key = kind == 1 ? "sling.toast.hay" : kind == 3 ? "sling.toast.sea" : "sling.toast.ground";
            if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack(key, p.Nickname), kind == 1 ? ToastKind.Good : ToastKind.Info);
            FxRpc(new NetworkObjectReference(p.NetworkObject), kind, pos);
            Debug.Log($"[FENER] Sapan: {p.Nickname} indi → {(kind == 1 ? "SAMAN" : kind == 3 ? "DENİZ" : "YER")} @ {pos}");
        }

        [Rpc(SendTo.ClientsAndHost)]
        void FxRpc(NetworkObjectReference player, byte kind, Vector3 pos)
        {
            PlayerController pc = null;
            if (player.TryGet(out NetworkObject no) && no != null) pc = no.GetComponent<PlayerController>();
            var me = PlayerController.Local;
            float d = me != null ? Vector3.Distance(me.transform.position, pos) : 999f;
            switch (kind)
            {
                case 0:
                    if (pc != null) AudioManager.PlayAttached("catapult_wheee", pc.transform, false); else Sfx.Play("catapult_wheee", pos);
                    break;
                case 1:
                    Sfx.Play("hay_flump", pos);
                    if (pc != null) ParticlePresets.SpawnDizzyStars(pc.transform, 1.6f);
                    if (me != null && me.Look != null && d < 10f) me.Look.AddShake(me == pc ? 0.45f : 0.2f);
                    break;
                case 2:
                    Sfx.Play("oof", pos + Vector3.up * 0.8f);
                    Sfx.Play(Sfx.Land, pos);
                    if (pc != null) ParticlePresets.SpawnDizzyStars(pc.transform, 2.6f);
                    if (me != null && me.Look != null && d < 12f) me.Look.AddShake(me == pc ? 0.9f : 0.3f);
                    break;
                case 3:
                    Sfx.Play(Sfx.Drop, pos, 1f, 0.6f);
                    break;
            }
        }

        /// <summary>Saman yığını hacminde mi (dünya noktası)?</summary>
        public bool InHay(Vector3 p, float pad = 0f)
        {
            Transform h = landingHay;
            if (h == null) return false;
            Vector3 l = h.InverseTransformPoint(p);
            return Mathf.Abs(l.x) < 1.35f + pad && Mathf.Abs(l.z) < 1.3f + pad && l.y > -0.4f && l.y < 2.4f + pad;
        }
        public Transform HayRoot => landingHay;

        // ================================================================ döngü
        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;
            float dt = Time.fixedDeltaTime;
            ServerZip(dt);
            ServerSling(dt);
        }

        void Update()
        {
            if (!IsSpawned) return;
            Init();
            bool complete = IsComplete;
            // [0.15.1] gerçek collider durumuna bak: baştan kurulu gelince (Playground / sezon kaydı) da açılsın
            if (controlColliders != null) foreach (var c in controlColliders) if (c != null && c.enabled != complete) c.enabled = complete;
            float dt = Time.deltaTime;
            if (complete && Fener.Gameplay.ZipRider.Local == null && PlayerController.Local != null) Fener.Gameplay.ZipRider.Ensure(PlayerController.Local);
            // makara: binici kendi kopyasını, sunucu kendi t'sini, diğerleri ağ t'sini (yumuşatılmış) gösterir
            float t;
            var zr = Fener.Gameplay.ZipRider.Local;
            if (zr != null && zr.IsZipping) t = zr.ZipT;
            else if (IsServer) t = m_SrvT;
            else { float net = m_TrolleyT.Value; t = m_ShownT < 0f || Mathf.Abs(net - m_ShownT) > 0.2f ? net : Mathf.Lerp(m_ShownT, net, 1f - Mathf.Exp(-10f * dt)); }
            float speed = m_ShownT < 0f ? 0f : Mathf.Abs(t - m_ShownT) * CableLength / Mathf.Max(0.0001f, dt);
            m_ShownT = t;
            if (trolley != null) trolley.SetPositionAndRotation(StationAnchors.ZipCablePoint(t), Quaternion.LookRotation(TangentAt(t), Vector3.up));
            // sapan torbası + lastikler
            float pull = IsServer ? m_SrvPull : m_Pull.Value;
            m_ShownPull = Mathf.MoveTowards(m_ShownPull, pull, dt * (pull < m_ShownPull ? 12f : 3f));
            if (pouch != null)
            {
                pouch.localPosition = m_PouchRest + new Vector3(0f, -0.35f, -1.25f) * m_ShownPull;
                for (int bi = 0; bi < 2; bi++) // [v0.15.2] kare başı dizi ayırma yok
                {
                    var band = bi == 0 ? bandL : bandR; var tip = bi == 0 ? tipL : tipR; float side = bi == 0 ? -1f : 1f;
                    if (band == null) continue;
                    Vector3 to = pouch.localPosition + new Vector3(side * 0.32f, 0.06f, 0f) - tip;
                    if (to.sqrMagnitude < 1e-4f) continue;
                    band.localRotation = Quaternion.LookRotation(to.normalized, Vector3.up);
                    var s = band.localScale; s.z = to.magnitude; band.localScale = s;
                }
            }
            // sesler
            bool whirr = complete && speed > 0.8f;
            if (whirr)
            {
                if (!m_Whirr.IsValid || !m_Whirr.IsPlaying) m_Whirr = AudioManager.PlayAttached("zip_whirr", trolley != null ? trolley : transform, true, 0.8f);
                if (m_Whirr.IsValid) { AudioManager.SetHandlePitch(m_Whirr, Mathf.Clamp(0.7f + speed * 0.05f, 0.7f, 1.6f)); AudioManager.SetHandleVolume(m_Whirr, Mathf.Clamp01(0.3f + speed * 0.08f)); }
            }
            else if (m_Whirr.IsValid) { m_Whirr.Stop(0.25f); m_Whirr = SoundHandle.None; }
            bool stretching = complete && pull > m_ShownPull - 0.001f && pull > 0.05f && pull < 0.999f;
            if (stretching) { if (!m_Stretch.IsValid || !m_Stretch.IsPlaying) m_Stretch = AudioManager.PlayAttached("sling_stretch", pouch != null ? pouch : transform, false, 0.8f); }
        }

        void StopSounds()
        {
            if (m_Whirr.IsValid) { m_Whirr.Stop(0.1f); m_Whirr = SoundHandle.None; }
            if (m_Stretch.IsValid) { m_Stretch.Stop(0.1f); m_Stretch = SoundHandle.None; }
        }
    }
}
