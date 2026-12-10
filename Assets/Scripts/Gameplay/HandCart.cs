// [LEFTOVERS] İki kollu YÜK ARABASI: iki sap ([E] tut/bırak), iki kişi sürünce tam hız, tek kişi yavaş. Kasaya eşya/bidon konur,
// iki arkadaş binebilir (koltuk). Sert çarpmada sarsılır, binenler düşer; çok sert çarpmada devrilir (içindekiler saçılır).
// Devrilince sap ipucu "[E] Doğrult". Haritadan düşer / zemine gömülür / sıkışırsa en yakın zemine ışınlanır (eşyalar da).
// SUNUCU fizik yetkilisi (NetworkRigidbody).
// [v0.15.4] Ray vagonu gibi SÜRÜLÜR: sapa tek [E] → oyuncu sapın arkasına BAĞLANIR (SeatRider/IRideHost; kendisi yürümez, bakış serbest
// ve araba dönünce bakış da döner). [W] ileri / [S] geri (%70), [A]/[D] dön (yerinde yavaş, giderken daha hızlı), [Boşluk] ya da [E] bırak.
// Girdi sahipten sunucuya (DriveInput: değişince + 0.5 sn'de bir); sunucu W/S'yi TOPLAR (iki kişi aynı yöne = co-op hız +%25, yokuşta
// güçlü), A/D'yi ORTALAR; hedef hıza kuvvetle (Rigidbody) gider. Tek kişi düzde = RailCart.SoloSpeed. Yokuş ve kasadaki yük hedefi
// düşürür ama araba durmaz (eğimin %75/%90'ı telafi edilir). Bağlı oyuncu hayalet/baygın/koptu/oturdu/devrildi → otomatik bırakılır.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class HandCart : NetworkBehaviour, IRideHost
    {
        static readonly List<HandCart> s_All = new List<HandCart>();
        public static IReadOnlyList<HandCart> All => s_All;

        // [v0.15.4] sürüş hızları (kodda sabit; prefab'daki eski soloMaxSpeed/duoMaxSpeed/gripSpring yok sayılır)
        public const float SoloSpeed = RailCart.SoloSpeed;          // 3.4 m/sn (ray vagonuyla aynı)
        public const float DuoSpeed = RailCart.SoloSpeed * 1.25f;   // 4.25 m/sn (iki kişi aynı yöne)
        const float SoloAccel = 4f, DuoAccel = 5.5f, ReverseMul = 0.7f, TurnSlow = 40f, TurnFast = 75f;

        [Tooltip("Sap tutma noktaları (yerel; 0 sol, 1 sağ)")] [SerializeField] Transform[] grips = new Transform[2];
        [Tooltip("Koltuklar (başlangıçta kapalı; ağda doğunca kararlı kimlikle açılır)")] [SerializeField] SeatPoint[] seats;
        [Tooltip("Binenleri düşüren çarpma (m/sn hız değişimi)")] [SerializeField] float bumpThreshold = 3f;
        [Tooltip("Devirme eşiği (m/sn hız değişimi, sabit engele)")] [SerializeField] float tipThreshold = 4.6f;

        readonly NetworkVariable<ulong> m_Pusher0 = new NetworkVariable<ulong>(ulong.MaxValue);
        readonly NetworkVariable<ulong> m_Pusher1 = new NetworkVariable<ulong>(ulong.MaxValue);
        readonly NetworkVariable<bool> m_Tipped = new NetworkVariable<bool>(false);
        Rigidbody m_Body;
        Collider[] m_Colliders;
        Vector3 m_LastGood; bool m_HasGood;
        float m_SafetyTimer, m_TipTimer, m_ItemSafety;
        readonly HashSet<Collider> m_Ignored = new HashSet<Collider>();

        public bool IsTipped => m_Tipped.Value;
        public int PusherCount => (m_Pusher0.Value != ulong.MaxValue ? 1 : 0) + (m_Pusher1.Value != ulong.MaxValue ? 1 : 0);
        public ulong PusherOf(int handle) => handle == 0 ? m_Pusher0.Value : m_Pusher1.Value;
        public Rigidbody Body => m_Body;
        public IReadOnlyList<SeatPoint> Seats => seats;

        void Awake()
        {
            m_Body = GetComponent<Rigidbody>();
            m_Colliders = GetComponentsInChildren<Collider>(true);
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            SeatRider.Register(this); // [v0.15.4] sapa bağlanan sürücü
            m_Body.centerOfMass = new Vector3(0f, 0.3f, 0.05f);
            if (seats != null)
                for (int i = 0; i < seats.Length; i++)
                    if (seats[i] != null) { seats[i].SetStableKey((long)NetworkObjectId * 8 + i); seats[i].gameObject.SetActive(true); }
            if (IsServer)
            {
                m_LastGood = transform.position; m_HasGood = true;
                // [v0.15.2] gömülme çözülürken araba bir karede fırlamasın
                m_Body.maxDepenetrationVelocity = 2.5f;
                m_Body.maxAngularVelocity = 9f;
                m_PrevVel = Vector3.zero; m_PrevAng = Vector3.zero; m_HasPrev = false;
            }
        }

        public override void OnNetworkDespawn() { s_All.Remove(this); SeatRider.Unregister(this); }
        public override void OnDestroy() { s_All.Remove(this); SeatRider.Unregister(this); base.OnDestroy(); }

        // ---------------------------------------------------------------- saplar (HandCartHandle çağırır, SUNUCU)
        /// <summary>Bu oyuncunun bağlı olduğu sap (yoksa -1). Ağ değişkeninden: her eşte (geç katılan dahil) aynı.</summary>
        public int HandleOf(ulong clientId) => clientId == ulong.MaxValue ? -1 : m_Pusher0.Value == clientId ? 0 : m_Pusher1.Value == clientId ? 1 : -1;
        int LocalHandle => IsSpawned && NetworkManager != null ? HandleOf(NetworkManager.LocalClientId) : -1;

        public string HandlePrompt(int handle, PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            if (m_Tipped.Value) return Loc.T("cart.right");
            if (HandleOf(viewer.OwnerClientId) >= 0) return Loc.T("cart.release"); // [v0.15.4] bağlıyken her sap [E] = bırak
            if (PusherOf(handle) != ulong.MaxValue) return Loc.T("cart.taken");
            return Loc.T(PusherCount == 0 ? "cart.latch" : "cart.latchDuo");
        }

        public bool HandleCan(int handle, PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return false;
            if (HandleOf(viewer.OwnerClientId) >= 0) return true;
            if (viewer.IsSeated) return false;
            if (m_Tipped.Value) return true;
            return PusherOf(handle) == ulong.MaxValue;
        }

        public void HandleInteractServer(int handle, ulong clientId)
        {
            if (!IsServer) return;
            var pc = PlayerController.Get(clientId);
            if (pc == null || !HandleCan(handle, pc)) return;
            // [v0.15.4] bağlıysa (hangi sap olursa olsun) bırakır; değilse bu sapa bağlanır (sürüş W/S/A/D ile)
            int mine = HandleOf(clientId);
            if (mine >= 0) { SetPusherServer(mine, ulong.MaxValue); return; }
            if (m_Tipped.Value) { RightServer(); return; }
            if (grips[handle] == null || FenerUtil.Flat(pc.transform.position - grips[handle].position).magnitude > 3.5f) return;
            SetPusherServer(handle, clientId);
            if (pc.Carry != null && pc.Carry.IsCarrying) pc.Carry.ReleaseServer(Vector3.zero);
            Sfx.PlayNet(Sfx.Grab, grips[handle].position);
        }

        void SetPusherServer(int h, ulong id)
        {
            (h == 0 ? m_Pusher0 : m_Pusher1).Value = id;
            m_Thr[h] = 0; m_Str[h] = 0;
        }

        // ---------------------------------------------------------------- [v0.15.4] sürüş: girdi (sahip → sunucu) + sapa kilit (IRideHost)
        readonly sbyte[] m_Thr = new sbyte[2], m_Str = new sbyte[2];
        DriveInput m_DriveIn;
        Vector3 m_LastFeet; float m_LastYaw; bool m_HasYaw;

        /// <summary>Yerel oyuncu bir el arabası sapına bağlıyken HUD ikincil ipucu ("" = yok).</summary>
        public static string LocalHint { get { foreach (var c in s_All) if (c != null && c.LocalHandle >= 0) return Loc.T("cart.drive"); return ""; } }

        [Rpc(SendTo.Server)]
        void DriveRpc(sbyte thr, sbyte str, RpcParams rp = default)
        {
            int h = HandleOf(rp.Receive.SenderClientId);
            if (h < 0) return;
            m_Thr[h] = (sbyte)Mathf.Clamp(thr, -1, 1); m_Str[h] = (sbyte)Mathf.Clamp(str, -1, 1);
        }

        [Rpc(SendTo.Server)]
        void LeaveRpc(RpcParams rp = default)
        {
            int h = HandleOf(rp.Receive.SenderClientId);
            if (h >= 0) SetPusherServer(h, ulong.MaxValue);
        }

        // IRideHost (yalnız yerel oyuncu için: SeatRider sahipte çalışır). Ayak = sapın 0.45 m arkası, araba yönüne bakar.
        public bool TryGetSeat(ulong clientId, out Vector3 feet, out Quaternion rot)
        {
            feet = default; rot = default;
            if (!IsSpawned || m_Tipped.Value || NetworkManager == null || NetworkManager.LocalClientId != clientId) return false;
            int h = HandleOf(clientId);
            if (h < 0 || grips[h] == null) return false;
            Vector3 lg = transform.InverseTransformPoint(grips[h].position);
            feet = transform.TransformPoint(new Vector3(lg.x, 0.02f, lg.z - 0.45f));
            Vector3 f = FenerUtil.Flat(transform.forward);
            rot = Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward, Vector3.up);
            m_LastFeet = feet;
            return true;
        }
        public void RequestLeave() { if (IsSpawned) LeaveRpc(); }
        public Vector3 DismountPos => m_LastFeet != Vector3.zero ? m_LastFeet + Vector3.up * 0.1f : transform.TransformPoint(new Vector3(0f, 0.3f, -2.2f));

        void OwnerDriveUpdate()
        {
            var me = PlayerController.Local;
            if (me == null || !me.IsSpawned || LocalHandle < 0 || m_Tipped.Value) { m_DriveIn.Reset(); m_HasYaw = false; return; }
            SeatRider.Ensure(me);
            bool blocked = InputBlocker.IsBlocked;
            Vector2 mv = blocked ? Vector2.zero : GameInput.Move;
            int thr = DriveInput.Quant(mv.y), str = DriveInput.Quant(mv.x);
            if (m_DriveIn.Tick(thr, str, Time.deltaTime)) DriveRpc((sbyte)thr, (sbyte)str);
            // araba dönünce sürücünün bakışı da döner (direksiyon hissi)
            float cy = transform.eulerAngles.y;
            if (m_HasYaw && me.Look != null) me.Look.SetYaw(me.Look.Yaw + Mathf.DeltaAngle(m_LastYaw, cy));
            m_LastYaw = cy; m_HasYaw = true;
            // [E] bırak (bu arabanın sapına bakıyorsa sapın kendi [E]'si zaten bırakır)
            if (!blocked && GameInput.InteractPressed)
            {
                var c = DriveInput.Aimed(me);
                if (!(c is HandCartHandle) || c.GetComponentInParent<HandCart>() != this) RequestLeave();
            }
        }

        /// <summary>SUNUCU: bağlı sürücülerin girdisiyle kuvvet/tork (hedef hız denetimi).</summary>
        void DriveServer()
        {
            float effMass = m_Body.mass + Mathf.Min(m_LoadMass, m_Body.mass * 1.5f);
            int thr = 0, ns = 0; float str = 0f;
            for (int h = 0; h < 2; h++) if (PusherOf(h) != ulong.MaxValue) { thr += m_Thr[h]; str += m_Str[h]; ns++; }
            if (ns > 0) str /= ns;
            Vector3 fwd = transform.forward, right = transform.right, up = transform.up;
            Vector3 v = m_Body.linearVelocity;
            float vf = Vector3.Dot(v, fwd);
            bool duo = Mathf.Abs(thr) >= 2;
            float gAlong = Vector3.Dot(Physics.gravity, fwd); // ileri yön yokuş yukarıysa < 0
            float a;
            if (thr != 0)
            {
                float dir = Mathf.Sign(thr);
                float cap = duo ? DuoSpeed : SoloSpeed;
                // yük: 45 kg varil ≈ %20 yavaş (en çok %35); yokuş yukarı: tek kişi %45'e, iki kişi %25'e dek yavaşlar
                float loadMul = Mathf.Clamp(1f / (1f + m_LoadMass / (m_Body.mass * 2.5f)), 0.65f, 1f);
                float uphill = Mathf.Clamp01(-gAlong * dir / 9.81f / 0.35f);
                float slopeMul = 1f - uphill * (duo ? 0.25f : 0.45f);
                float target = dir * cap * loadMul * slopeMul * (dir < 0f ? ReverseMul : 1f);
                float aMax = duo ? DuoAccel : SoloAccel;
                a = Mathf.Clamp((target - vf) * 4f, -aMax, aMax);
                a += m_Body.linearDamping * vf;       // gövde sönümünü telafi (yoksa hedefe varamaz)
                a -= gAlong * (duo ? 0.9f : 0.75f);   // eğimin çoğu telafi: yavaşlar ama DURMAZ
            }
            else
            {
                // sap tutuluyor ama tuş yok: fren + eğimde tutma
                a = Mathf.Clamp(-vf * 3f, -3f, 3f) - gAlong * 0.9f;
            }
            m_Body.AddForce(fwd * a * effMass, ForceMode.Force);
            // yanal tutunma (tekerlek malzemesi kaygan: dönüşte yana kaymasın)
            float vl = Vector3.Dot(v, right);
            m_Body.AddForce(right * Mathf.Clamp(-vl * 8f, -8f, 8f) * effMass, ForceMode.Force);
            // direksiyon: A = sola. Yerinde yavaş, giderken hızlı; tuş yokken dönüş söner
            float rate = str * Mathf.Lerp(TurnSlow, TurnFast, Mathf.Clamp01(Mathf.Abs(vf) / SoloSpeed)) * Mathf.Deg2Rad;
            float wy = Vector3.Dot(m_Body.angularVelocity, up);
            float ay = Mathf.Clamp((rate - wy) * 6f, -6f, 6f) + m_Body.angularDamping * wy;
            m_Body.AddTorque(up * ay, ForceMode.Acceleration);
            // güvenlik tavanı (yokuş aşağı biraz aşabilir)
            Vector3 fv = FenerUtil.Flat(v);
            float hard = (PusherCount >= 2 ? DuoSpeed : SoloSpeed) * 1.3f;
            if (fv.magnitude > hard) { fv = fv.normalized * hard; m_Body.linearVelocity = new Vector3(fv.x, v.y, fv.z); }
        }

        /// <summary>SUNUCU: devrik arabayı doğrult (yönü korur).</summary>
        public void RightServer()
        {
            if (!IsServer) return;
            Vector3 fwd = FenerUtil.Flat(transform.forward); if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 p = GroundAt(transform.position) + Vector3.up * 0.15f;
            TeleportServer(p, Quaternion.LookRotation(fwd.normalized, Vector3.up));
            m_Tipped.Value = false;
            Sfx.PlayNet("impact_wood", p);
        }

        void TeleportServer(Vector3 p, Quaternion r)
        {
            m_Body.linearVelocity = Vector3.zero; m_Body.angularVelocity = Vector3.zero;
            m_PrevVel = Vector3.zero; m_PrevAng = Vector3.zero; m_HasPrev = false;
            transform.SetPositionAndRotation(p, r); m_Body.position = p; m_Body.rotation = r;
            var nt = GetComponent<Unity.Netcode.Components.NetworkTransform>();
            if (nt != null && nt.IsSpawned) nt.Teleport(p, r, transform.localScale);
        }

        static Vector3 GroundAt(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, p.y + 6f, p.z), Vector3.down, out var hit, 40f, Layers.OcclusionMask, QueryTriggerInteraction.Ignore)) return hit.point;
            return new Vector3(p.x, IslandShape.MeshHeight(p.x, p.z), p.z);
        }

        // ---------------------------------------------------------------- sunucu fizik
        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;
            float dt = Time.fixedDeltaTime;
            ValidatePusher(m_Pusher0, 0); ValidatePusher(m_Pusher1, 1);
            LimitVelocityJump();
            m_LoadTimer -= dt;
            if (m_LoadTimer <= 0f) { m_LoadTimer = 0.25f; m_LoadMass = MeasureLoadServer(); }
            // [v0.15.4] yürüyerek itme (sap yayı) kalktı: bağlı sürücülerin W/S/A/D girdisiyle sürülür
            if (!m_Tipped.Value && PusherCount > 0) DriveServer();
            // dik tutma (devrilmediyse): hafif doğrultma torku
            float upDot = Vector3.Dot(transform.up, Vector3.up);
            if (!m_Tipped.Value)
            {
                Vector3 axis = Vector3.Cross(transform.up, Vector3.up);
                m_Body.AddTorque(axis * 40f * m_Body.mass * dt * 50f * 0.02f - m_Body.angularVelocity * 0.5f * m_Body.mass * 0.02f, ForceMode.Force);
                if (upDot < 0.35f) TipServer(Vector3.zero, false);
            }
            else
            {
                m_TipTimer += dt;
                if (upDot > 0.9f && m_TipTimer > 1.5f) m_Tipped.Value = false; // kendiliğinden düzeldi
            }
            m_PrevVel = m_Body.linearVelocity; m_PrevAng = m_Body.angularVelocity; m_HasPrev = true;
        }

        // [v0.15.2 FIRLAMA FIX] tek fizik adımında ani hız KAZANCI sınırı (devrik değilken). Sap kuvvetleri adım başına ≤~1.4 m/sn
        // değiştirir; bundan büyük ani hızlanma = gömülme çözümü / kinematik itme → arabayı fırlatmasın. Yavaşlama (duvara çarpma) serbest.
        const float MaxDvStep = 2.5f, MaxDwStep = 3f;
        Vector3 m_PrevVel, m_PrevAng; bool m_HasPrev;
        float m_LoadMass, m_LoadTimer;

        void LimitVelocityJump()
        {
            if (m_Tipped.Value || !m_HasPrev || m_Body.isKinematic) return;
            Vector3 v = m_Body.linearVelocity, d = v - m_PrevVel;
            if (d.magnitude > MaxDvStep && v.magnitude > m_PrevVel.magnitude + 0.5f)
                m_Body.linearVelocity = m_PrevVel + d.normalized * MaxDvStep;
            Vector3 w = m_Body.angularVelocity, dw = w - m_PrevAng;
            if (dw.magnitude > MaxDwStep && w.magnitude > m_PrevAng.magnitude + 0.5f)
                m_Body.angularVelocity = m_PrevAng + dw.normalized * MaxDwStep;
        }

        /// <summary>SUNUCU: kasada duran (tutulmayan) eşyaların toplam kütlesi.</summary>
        float MeasureLoadServer()
        {
            float sum = 0f;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.Body == null || g.IsExternallyControlled) continue;
                Vector3 l = transform.InverseTransformPoint(g.Body.worldCenterOfMass);
                if (Mathf.Abs(l.x) < 0.62f && Mathf.Abs(l.z) < 0.8f && l.y > 0.45f && l.y < 2.2f) sum += g.Mass;
            }
            return sum;
        }

        void ValidatePusher(NetworkVariable<ulong> v, int h)
        {
            if (v.Value == ulong.MaxValue) return;
            var pc = PlayerController.Get(v.Value);
            // [v0.15.4] bağlı sürücü sahibi tarafından sapın arkasına kilitli; 6 m yalnız güvenlik (ağ gecikmesiyle sapma payı)
            bool ok = pc != null && pc.IsSpawned && !pc.IsGhost && !pc.IsSeated && (pc.Ragdoll == null || !pc.Ragdoll.IsDown)
                      && grips[h] != null && FenerUtil.Flat(pc.transform.position - grips[h].position).magnitude < 6f;
            if (!ok) SetPusherServer(h, ulong.MaxValue);
        }

        void OnCollisionEnter(Collision c)
        {
            if (!IsSpawned || !IsServer) return;
            float dv = c.impulse.magnitude / Mathf.Max(1f, m_Body.mass);
            if (dv < bumpThreshold) return;
            // [v0.15.2 FIRLAMA FIX] kasaya konan/düşen EŞYA "sabit engel" değildir: yerleştirme tween'inde eşya kinematikti → "sert çarpma"
            // sayılıp araba DEVRİLİYOR (yukarı fırlatma + kasadakileri saçma), sap tutanlar düşüyordu. Eşya çarpması asla devirmez;
            // yerleştirilmekte olan eşya binenleri de düşürmez.
            var item = c.rigidbody != null ? c.rigidbody.GetComponent<Grabbable>() : c.collider.GetComponentInParent<Grabbable>();
            if (item != null)
            {
                if (item.IsBeingPlaced || item.IsExternallyControlled || dv < bumpThreshold * 1.5f) return;
                EjectRidersServer(c.impulse.normalized * Mathf.Min(dv, 4f));
                Sfx.PlayNet("impact_wood", c.GetContact(0).point);
                return;
            }
            bool hard = (c.rigidbody == null || c.rigidbody.isKinematic) && c.collider.GetComponentInParent<PlayerController>() == null;
            EjectRidersServer(c.impulse.normalized * Mathf.Min(dv, 6f));
            Sfx.PlayNet("impact_wood", c.GetContact(0).point);
            if (hard && dv >= tipThreshold && !m_Tipped.Value) TipServer(c.impulse, true);
        }

        void TipServer(Vector3 impulse, bool push)
        {
            m_Tipped.Value = true; m_TipTimer = 0f;
            SetPusherServer(0, ulong.MaxValue); SetPusherServer(1, ulong.MaxValue);
            if (push)
            {
                Vector3 side = Vector3.Cross(Vector3.up, FenerUtil.Flat(m_Body.linearVelocity).sqrMagnitude > 0.01f ? FenerUtil.Flat(m_Body.linearVelocity).normalized : transform.forward);
                m_Body.AddTorque(transform.forward * Random.Range(-1f, 1f) * 4f + side * 3f, ForceMode.VelocityChange);
                m_Body.AddForce(Vector3.up * 2.2f, ForceMode.VelocityChange);
            }
            EjectRidersServer(Vector3.up * 3f);
            // kasadaki eşyalar saçılsın
            foreach (var g in Grabbable.All)
                if (g != null && g.IsSpawned && !g.IsHeld && g.Body != null && (g.transform.position - transform.position).sqrMagnitude < 2.2f * 2.2f)
                { g.MarkHandledServer(); g.AddImpulseServer((Random.insideUnitSphere + Vector3.up * 1.2f) * 2.5f * g.Mass); }
            Sfx.PlayNet("impact_wood", transform.position);
            Sfx.PlayNet("drop", transform.position);
        }

        void EjectRidersServer(Vector3 kick)
        {
            if (seats == null) return;
            foreach (var s in seats)
            {
                if (s == null) continue;
                var p = s.Occupant;
                if (p == null || p.Ragdoll == null) continue;
                p.Ragdoll.KnockdownServer(kick + Vector3.up * 2.5f + Random.insideUnitSphere * 1.5f, 1.4f); // sahip tarafında koltuktan kalkar
                Sfx.PlayNet("oof", p.transform.position + Vector3.up);
            }
        }

        void Update()
        {
            if (!IsSpawned) return;
            OwnerDriveUpdate(); // [v0.15.4] yerel oyuncu sapa bağlıysa W/S/A/D
            UpdateRiderCollisions();
            if (!IsServer) return;
            m_SafetyTimer -= Time.deltaTime;
            if (m_SafetyTimer <= 0f) { m_SafetyTimer = 1f; SafetyServer(); }
            m_ItemSafety -= Time.deltaTime;
            if (m_ItemSafety <= 0f) { m_ItemSafety = 2f; ItemSafetyServer(); }
        }

        /// <summary>Binenlerin kapsülü araba collider'larına çarpmasın (kinematik binici arabayı itmesin). Her istemcide.</summary>
        void UpdateRiderCollisions()
        {
            if (seats == null) return;
            foreach (var p in PlayerController.All)
            {
                if (p == null) continue;
                bool riding = false;
                foreach (var s in seats) if (s != null && s.isActiveAndEnabled && p.SeatId == s.Id && p.IsSeated) { riding = true; break; }
                if (!riding && p.IsSpawned && HandleOf(p.OwnerClientId) >= 0) riding = true; // [v0.15.4] sapa kilitli (kinematik) sürücü arabayı itmesin
                foreach (var pcol in p.GetComponentsInChildren<Collider>())
                {
                    if (pcol == null || pcol.isTrigger) continue;
                    bool ign = m_Ignored.Contains(pcol);
                    if (riding == ign) continue;
                    foreach (var c in m_Colliders) if (c != null && !c.isTrigger) Physics.IgnoreCollision(pcol, c, riding);
                    if (riding) m_Ignored.Add(pcol); else m_Ignored.Remove(pcol);
                }
            }
        }

        /// <summary>SUNUCU: haritadan düştü / zemine gömüldü / sıkıştı → son iyi konuma ya da en yakın zemine.</summary>
        void SafetyServer()
        {
            Vector3 p = transform.position;
            float ground = IslandShape.MeshHeight(p.x, p.z);
            bool lost = p.y < IslandAnchors.SeaLevel - 2f || p.y < ground - 1.5f || FenerUtil.Flat(p).magnitude > IslandAnchors.PlayableRadius + 5f;
            if (lost)
            {
                Vector3 to = m_HasGood ? m_LastGood : IslandAnchors.BarnDoor + new Vector3(-3f, 0f, 0f);
                if (UnityEngine.AI.NavMesh.SamplePosition(to, out var nh, 30f, UnityEngine.AI.NavMesh.AllAreas)) to = nh.position;
                TeleportServer(to + Vector3.up * 0.3f, Quaternion.LookRotation(FenerUtil.Flat(transform.forward).sqrMagnitude > 0.01f ? FenerUtil.Flat(transform.forward) : Vector3.forward));
                m_Tipped.Value = false;
                Debug.Log("[FENER] Yük arabası güvenli zemine taşındı: " + to);
                return;
            }
            if (!m_Tipped.Value && Vector3.Dot(transform.up, Vector3.up) > 0.85f && p.y > IslandAnchors.SeaLevel + 0.3f && m_Body.linearVelocity.sqrMagnitude < 4f)
            { m_LastGood = p; m_HasGood = true; }
        }

        /// <summary>SUNUCU: zeminin altına düşen/gömülen eşyalar en yakın zemine (deniz OceanBounds'ta).</summary>
        static void ItemSafetyServer()
        {
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.IsExternallyControlled) continue;
                Vector3 p = g.transform.position;
                if (StationAnchors.InsideCellar(p)) continue; // [0.15.5] bodrum zeminin altında: bodrum buluntuları "gömülü" sayılıp yüzeye ışınlanıyordu
                if (p.y < IslandAnchors.SeaLevel - 0.5f) continue; // deniz: OceanBounds kumsala vurdurur
                float ground = IslandShape.MeshHeight(p.x, p.z);
                if (p.y < ground - 1.2f)
                {
                    Vector3 to = new Vector3(p.x, ground + 0.6f, p.z);
                    if (UnityEngine.AI.NavMesh.SamplePosition(to, out var nh, 15f, UnityEngine.AI.NavMesh.AllAreas)) to = nh.position + Vector3.up * 0.6f;
                    g.TeleportServer(to, g.transform.rotation);
                    Debug.Log($"[FENER] Zemine gömülen eşya çıkarıldı: {g.name} → {to}");
                }
            }
        }

        /// <summary>SUNUCU: yük arabası doğur (yoksa). Ambar kapısının önüne.</summary>
        public static HandCart EnsureServer(GameObject prefab, Vector3 pos, float yaw)
        {
            if (s_All.Count > 0 || prefab == null) return s_All.Count > 0 ? s_All[0] : null;
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, pos, Quaternion.Euler(0f, yaw, 0f));
            return no != null ? no.GetComponent<HandCart>() : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
