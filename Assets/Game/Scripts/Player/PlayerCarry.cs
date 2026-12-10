// Fizik eşyası taşıma (GDD 8): [E] tut, sahip ~30 Hz "tutma hedefi" yollar (unreliable RPC), sunucu yay kuvveti uygular.
// [LMB basılı] fırlatma gücü doldur/bırak, [RMB] bırak. Yere serilince, hayalet olunca, ayrılınca eşya düşer. İki kişilik ağır eşya desteği.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCarry : NetworkBehaviour
    {
        static readonly Dictionary<ulong, PlayerCarry> s_ByClient = new Dictionary<ulong, PlayerCarry>();
        public static PlayerCarry FindByClient(ulong clientId) => s_ByClient.TryGetValue(clientId, out var c) && c != null ? c : null;

        [Tooltip("Tutma hedefi gönderim sıklığı (Hz)")]
        [SerializeField] float sendRate = 30f;
        [Tooltip("Tutma hedefinin duvar içine girmemesi için engel katmanları")]
        [SerializeField] LayerMask holdObstacleMask = (1 << Layers.Default) | (1 << Layers.Environment);
        [Tooltip("Tutma hedefi en düşük yükseklik (göze göre, m) — eşyayı ayağına sokmasın")]
        [SerializeField] float minTargetBelowEye = 1.3f;

        readonly NetworkVariable<NetworkObjectReference> m_Held = new NetworkVariable<NetworkObjectReference>(default(NetworkObjectReference));

        PlayerController m_Controller;
        Grabbable m_HeldCache;
        ulong m_HeldCacheId;
        float m_SendTimer;
        float m_Charge;
        bool m_Charging;
        float m_GrabRequestTime = -10f;

        /// <summary>Tutulan eşya (yoksa null).</summary>
        public Grabbable HeldItem => ResolveHeld();
        public bool IsCarrying => HeldItem != null;
        /// <summary>Fırlatma gücü (0-1), sahipte.</summary>
        public float ThrowCharge01 => m_Charging ? m_Charge : 0f;
        public bool IsCharging => m_Charging;
        /// <summary>Tutulan eşya değişti (tüm istemcilerde). null = bıraktı.</summary>
        public event Action<Grabbable> OnHeldChanged;
        /// <summary>Tüm istemcilerde: (oyuncu, eşya) fırlattı.</summary>
        public static event Action<PlayerController, Grabbable> OnAnyThrow;

        /// <summary>Hareket hız çarpanı (PlayerController uygular).</summary>
        public float CarrySpeedMultiplier
        {
            get
            {
                var g = HeldItem;
                if (g == null) return 1f;
                var b = GameBalance.Current;
                if (g.RequiresTwo)
                {
                    if (g.HolderCount >= 2) return b.twoPersonCarrySpeed;
                    // [SOLO] yardımcısız kaldırıp taşıma: yavaş; stamina biterse daha da ağırlaşır
                    if (g.IsSoloHeavyLift) return b.soloHeavyCarrySpeed * (m_Controller != null && m_Controller.IsExhausted ? 0.8f : 1f);
                    return b.singleDragSpeed;
                }
                return Mathf.Lerp(1f, 0.75f, Mathf.Clamp01(g.Mass / Mathf.Max(1f, b.heavyMassThreshold)));
            }
        }

        /// <summary>[SOLO] İki kişilik eşyayı tek başına tutarken (sürükleme ya da yardımcısız kaldırma) koşu yok.</summary>
        public bool BlocksSprint { get { var g = HeldItem; return g != null && g.RequiresTwo && g.HolderCount < 2; } }
        /// <summary>[SOLO] Yardımcısız ağır taşımada zıplama yok (sürüklemede yarım zıplama kalır).</summary>
        public bool BlocksJump { get { var g = HeldItem; return g != null && g.IsSoloHeavyLift; } }
        /// <summary>[SOLO] Yardımcısız ağır taşımada yürürken stamina azar azar harcanır.</summary>
        public bool DrainsStamina { get { var g = HeldItem; return g != null && g.IsSoloHeavyLift; } }

        /// <summary>HUD ipucu (taşırken).</summary>
        public string CarryHint
        {
            get
            {
                var g = HeldItem;
                if (g == null) return "";
                if (g.IsSoloHeavyLift) return Loc.T("it.soloHeavy");
                if (g.RequiresTwo && !g.IsLifted) return Loc.T("it.dropNeedTwo");
                // [CEP] cepten çekilen eşya: aynı tuş geri koyar
                var inv = m_Controller != null ? m_Controller.Inventory : null;
                if (inv != null && g.CanBeThrown && inv.DrawnItem == g && inv.DrawnSlot >= 0) return Loc.F("it.throwDropPocket", inv.DrawnSlot + 1);
                return Loc.T(g.CanBeThrown ? "it.throwDrop" : "it.drop");
            }
        }

        HeldItemView m_View;
        /// <summary>[v0.15.1] Elde tutma görünümü (yerel görsel kopya).</summary>
        public HeldItemView View => m_View;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
            m_View = GetComponent<HeldItemView>();
            if (m_View == null) m_View = gameObject.AddComponent<HeldItemView>(); // [v0.15.1] prefab değişmeden
        }

        // ---------------------------------------------------------------- [v0.15.1] [E] Yerleştir
        float m_PlaceRequestTime = -10f;
        /// <summary>SAHİP: tutulan eşyayı yuvaya yerleştir (PlayerInteractor çağırır; sunucu doğrular).</summary>
        public void RequestPlace(PlaceSpot spot)
        {
            if (!IsOwner || !IsSpawned || !spot.Valid || HeldItem == null) return;
            if (Time.time - m_PlaceRequestTime < 0.3f) return;
            m_PlaceRequestTime = Time.time;
            m_Charging = false;
            PlaceRpc((byte)spot.kind, new NetworkObjectReference(spot.target));
        }

        [Rpc(SendTo.Server)]
        void PlaceRpc(byte kind, NetworkObjectReference target, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            var g = HeldItem;
            if (g == null || !target.TryGet(out NetworkObject no) || no == null) { Debug.Log($"[FENER] Yerleştir RED: {(g == null ? "elde eşya yok (sunucu)" : "hedef çözülemedi")}"); return; }
            bool ok = PlaceAssist.ExecuteServer(m_Controller, g, (PlaceKind)kind, no);
            Debug.Log($"[FENER] Yerleştir {(PlaceKind)kind}: {g.DisplayName} → {(ok ? "OK" : "RED")}");
        }

        public override void OnNetworkSpawn()
        {
            s_ByClient[OwnerClientId] = this;
            m_Held.OnValueChanged += HandleHeldChanged;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) ReleaseServer(Vector3.zero);
            m_Held.OnValueChanged -= HandleHeldChanged;
            if (s_ByClient.TryGetValue(OwnerClientId, out var c) && c == this) s_ByClient.Remove(OwnerClientId);
        }

        void HandleHeldChanged(NetworkObjectReference a, NetworkObjectReference b)
        {
            m_HeldCache = null; m_HeldCacheId = 0;
            m_Charging = false; m_Charge = 0f;
            OnHeldChanged?.Invoke(HeldItem);
            if (IsOwner && HeldItem != null) Fener.Gameplay.GameplayEvents.RaiseLocalGrabbed(HeldItem); // [POLISH] ilk gece rehberi
        }

        Grabbable ResolveHeld()
        {
            if (!IsSpawned) return null;
            var r = m_Held.Value;
            if (r.NetworkObjectId == 0) return null;
            if (m_HeldCache != null && m_HeldCacheId == r.NetworkObjectId && m_HeldCache.IsSpawned) return m_HeldCache;
            if (r.TryGet(out NetworkObject no) && no != null)
            {
                m_HeldCache = no.GetComponent<Grabbable>();
                m_HeldCacheId = r.NetworkObjectId;
                return m_HeldCache;
            }
            return null;
        }

        // ---------------------------------------------------------------- sahip
        /// <summary>SAHİP: eşyayı tutmak iste (PlayerInteractor çağırır).</summary>
        public void RequestGrab(Grabbable g)
        {
            if (!IsOwner || g == null || !g.IsSpawned || IsCarrying) return;
            if (Time.time - m_GrabRequestTime < 0.25f) return;
            m_GrabRequestTime = Time.time;
            GrabRpc(new NetworkObjectReference(g.NetworkObject), ComputeTarget(g), m_Controller.Look != null ? m_Controller.Look.Yaw : transform.eulerAngles.y);
        }

        /// <summary>SAHİP: bırak.</summary>
        public void RequestDrop()
        {
            if (!IsOwner || !IsSpawned) return;
            m_Charging = false;
            if (m_Held.Value.NetworkObjectId != 0) DropRpc();
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            var g = HeldItem;
            if (g == null) { m_Charging = false; return; }

            // Tutma hedefi akışı (+ [SPRINT-TAŞIMA] tutanın yumuşatılmış hızı: sunucu hedefi ileri kestirir)
            m_SmoothVel = Vector3.Lerp(m_SmoothVel, m_Controller.Velocity, 1f - Mathf.Exp(-15f * Time.deltaTime));
            m_SendTimer -= Time.deltaTime;
            if (m_SendTimer <= 0f)
            {
                m_SendTimer = 1f / Mathf.Max(5f, sendRate);
                SetTargetRpc(ComputeTarget(g), m_Controller.Look != null ? m_Controller.Look.Yaw : transform.eulerAngles.y, m_SmoothVel);
            }

            if (InputBlocker.IsBlocked) { m_Charging = false; return; }

            if (GameInput.SecondaryPressed) { RequestDrop(); return; }

            bool canThrow = g.CanBeThrown && g.IsLifted && !g.IsSoloHeavyLift;
            if (canThrow)
            {
                if (GameInput.PrimaryPressed) { m_Charging = true; m_Charge = 0f; }
                if (m_Charging)
                {
                    m_Charge = Mathf.Clamp01(m_Charge + Time.deltaTime / Mathf.Max(0.05f, GameBalance.Current.throwChargeTime));
                    if (!GameInput.PrimaryHeld)
                    {
                        float c = m_Charge;
                        m_Charging = false; m_Charge = 0f;
                        Vector3 dir = m_Controller.Look != null ? m_Controller.Look.LookDirection : transform.forward;
                        if (m_View != null) m_View.PlayThrowLocal(); // [v0.15.1] ileri savurma (sunucu cevabı beklenmeden)
                        ThrowRpc(dir, c);
                    }
                }
            }
            else m_Charging = false;
        }

        Vector3 ComputeTarget(Grabbable g)
        {
            var look = m_Controller.Look;
            Vector3 eye = look != null ? look.LookOrigin : transform.position + Vector3.up * 1.6f;
            Vector3 dir = look != null ? look.LookDirection : transform.forward;
            float dist = g != null ? g.HoldDistance : GameBalance.Current.carryHoldDistance;
            // [B05-3] büyük eşyalar (varil, sandık) biraz daha uzakta ve bakış hattının altında tutulur: ekranı kaplamasın
            float big = g != null ? Mathf.Clamp01((g.ApproxRadius - 0.3f) / 0.4f) : 0f;
            if (big > 0f) dist = Mathf.Max(dist, g.ApproxRadius + 0.75f * big + 0.6f);
            Vector3 target = eye + dir * dist - Vector3.up * (g != null ? g.ApproxRadius * 0.55f * big : 0f);
            // [SOLO] yardımcısız ağır taşıma: yük biraz daha aşağıda (kucakta, ağır duruyor)
            if (g != null && g.IsSoloHeavyLift) target -= Vector3.up * GameBalance.Current.soloHeavyHoldDrop;
            if (Physics.Raycast(eye, dir, out var hit, dist + 0.3f, holdObstacleMask, QueryTriggerInteraction.Ignore))
                target = eye + dir * Mathf.Max(0.5f, hit.distance - 0.35f);
            target.y = Mathf.Max(target.y, eye.y - minTargetBelowEye);
            return target;
        }

        // ---------------------------------------------------------------- RPC'ler
        [Rpc(SendTo.Server)]
        void GrabRpc(NetworkObjectReference itemRef, Vector3 target, float yaw, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            if (!itemRef.TryGet(out NetworkObject no) || no == null) return;
            var g = no.GetComponent<Grabbable>();
            if (g == null) return;
            GrabServer(g, target, yaw);
        }

        [Rpc(SendTo.Server)]
        void DropRpc(RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            var g = HeldItem;
            if (g != null) Sfx.PlayNet(Sfx.Drop, g.transform.position);
            ReleaseServer(Vector3.zero);
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        void SetTargetRpc(Vector3 target, float yaw, Vector3 holderVel, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            var g = HeldItem;
            if (g == null) return;
            holderVel = Vector3.ClampMagnitude(holderVel, 14f);
            // Hedef oyuncudan çok uzaksa sınırla (hile / gecikme). [SPRINT-TAŞIMA] koşarken sunucudaki (gecikmeli) konumdan hız kadar pay.
            Vector3 eye = transform.position + Vector3.up * m_Controller.EyeHeight;
            Vector3 off = target - eye;
            float max = g.HoldDistance + 1.5f + holderVel.magnitude * 0.35f;
            if (off.magnitude > max) target = eye + off.normalized * max;
            g.SetHoldTargetServer(OwnerClientId, target, yaw, holderVel);
        }

        [Rpc(SendTo.Server)]
        void ThrowRpc(Vector3 direction, float charge, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            var g = HeldItem;
            if (g == null) return;
            if (!g.CanBeThrown || !g.IsLifted || g.IsSoloHeavyLift) { ReleaseServer(Vector3.zero); return; }
            var b = GameBalance.Current;
            direction = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
            charge = Mathf.Clamp01(charge);
            float speed = Mathf.Lerp(b.throwMinSpeed, b.throwMaxSpeed, charge) / (1f + g.Mass / 15f);
            Vector3 vc = direction * speed + Vector3.up * (0.8f * charge);
            Sfx.PlayNet(Sfx.Throw, g.transform.position);
            ReleaseServer(vc);
            ThrowFxRpc(new NetworkObjectReference(g.NetworkObject));
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ThrowFxRpc(NetworkObjectReference itemRef)
        {
            Grabbable g = null;
            if (itemRef.TryGet(out NetworkObject no) && no != null) g = no.GetComponent<Grabbable>();
            OnAnyThrow?.Invoke(m_Controller, g);
        }

        // ---------------------------------------------------------------- sunucu API
        /// <summary>SUNUCU: oyuncunun eşyayı tutmasını sağla (doğrulamalı).</summary>
        public bool GrabServer(Grabbable g, Vector3? target = null, float yaw = 0f)
        {
            if (!IsServer || g == null || !g.IsSpawned) return false;
            if (m_Controller.IsGhost) return false;
            if (m_Controller.Ragdoll != null && m_Controller.Ragdoll.IsDown) return false;
            if (IsCarrying) return false;
            float range = GameBalance.Current.interactRange + 2.5f;
            Vector3 eye = transform.position + Vector3.up * m_Controller.EyeHeight;
            if (Vector3.Distance(eye, g.Body.worldCenterOfMass) > range + g.HoldDistance) return false;
            Vector3 t = target ?? (eye + transform.forward * g.HoldDistance);
            if (!g.AddHolderServer(OwnerClientId, t, yaw)) return false;
            m_Held.Value = new NetworkObjectReference(g.NetworkObject);
            Sfx.PlayNet(Sfx.Grab, g.transform.position);
            return true;
        }

        /// <summary>SUNUCU: elindekini bırak (velocityChange ≠ 0 ise fırlat). Elinde bir şey yoksa bir şey yapmaz.</summary>
        public void ReleaseServer(Vector3 velocityChange)
        {
            if (!IsServer) return;
            var g = HeldItem;
            if (IsSpawned && m_Held.Value.NetworkObjectId != 0) m_Held.Value = default;
            if (g == null) return;
            g.RemoveHolderServer(OwnerClientId);
            if (velocityChange.sqrMagnitude > 0.0001f) g.ApplyThrowServer(velocityChange, OwnerClientId);
        }

        /// <summary>SUNUCU: zorla bırak (yere serilme, hayalet, ayrılma).</summary>
        public void ForceDropServer() => ReleaseServer(Vector3.zero);

        void LateUpdate()
        {
            if (!IsSpawned) return;
            // SUNUCU: eşya despawn olduysa değişkeni temizle
            if (IsServer && m_Held.Value.NetworkObjectId != 0 && HeldItem == null) m_Held.Value = default;
            if (IsOwner && !IsServer) UpdateOwnerVisual();
        }

        // ---------------------------------------------------------------- [SPRINT-TAŞIMA] istemci sahibinde görsel tahmin
        // Eşya sunucu fiziğinde; istemci sahibi onu (RTT/2 + yukarı yol + ara değerleme) kadar eski görür → koşarken eşya
        // "gecikme × hız" kadar arkada kalırdı. Sahip, tek başına havada tuttuğu eşyayı kendi tutma noktasında çizer
        // (sadece görsel; kinematik kopya). Eşya gerçekten takıldıysa (ağ konumu çok uzak) yavaşça ağ konumuna döner.
        // Bırakınca/fırlatınca görsel fark 0.25 sn'de erir (geri ışınlanma yok).
        Grabbable m_VisItem, m_RelItem;
        Vector3 m_VisNet, m_VisWritten, m_RelNet, m_RelWritten, m_RelOff, m_SmoothVel;
        float m_VisW, m_RelT;
        bool m_VisActive;
        const float ReleaseBlend = 0.25f;

        void UpdateOwnerVisual()
        {
            float dt = Time.deltaTime;
            var g = HeldItem;
            bool want = g != null && g.IsSpawned && g.HolderCount == 1 && g.IsLifted && !g.IsExternallyControlled && g.Body != null;
            if (m_VisItem != null && (!want || m_VisItem != g))
            {
                if (m_VisActive && m_VisItem != null && m_VisItem.IsSpawned)
                { m_RelItem = m_VisItem; m_RelNet = m_VisNet; m_RelWritten = m_VisWritten; m_RelOff = m_VisWritten - m_VisNet; m_RelT = ReleaseBlend; }
                m_VisItem = null; m_VisActive = false; m_VisW = 0f;
            }

            if (m_RelItem != null)
            {
                if (!m_RelItem.IsSpawned || m_RelT <= 0f || m_RelItem == g) m_RelItem = null;
                else
                {
                    var rt = m_RelItem.transform;
                    if ((rt.position - m_RelWritten).sqrMagnitude > 1e-10f) m_RelNet = rt.position; // NetworkTransform yeni değer yazdı
                    m_RelT -= dt;
                    Vector3 p = m_RelNet + m_RelOff * Mathf.Clamp01(m_RelT / ReleaseBlend);
                    rt.position = p; m_RelWritten = p;
                }
            }

            if (!want) return;
            if (m_VisItem != g) { m_VisItem = g; m_VisActive = false; m_VisW = 0f; }
            var tr = g.transform;
            if (!m_VisActive || (tr.position - m_VisWritten).sqrMagnitude > 1e-10f) m_VisNet = tr.position;
            m_VisActive = true;

            Vector3 local = ComputeTarget(g) - tr.rotation * g.Body.centerOfMass;
            float tol = 0.5f + m_Controller.PlanarSpeed * 0.35f;
            float d = Vector3.Distance(local, m_VisNet);
            float wantW = d <= tol ? 1f : Mathf.Clamp01(1f - (d - tol) / (tol * 0.8f + 0.3f));
            m_VisW = Mathf.MoveTowards(m_VisW, wantW, dt * 5f);
            Vector3 pos = Vector3.Lerp(m_VisNet, local, m_VisW);
            tr.position = pos; m_VisWritten = pos;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_ByClient.Clear(); OnAnyThrow = null; }
    }
}
