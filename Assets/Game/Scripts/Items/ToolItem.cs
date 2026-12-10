// Alet temel sınıfı (El Feneri, Fişek, İngiliz Anahtarı): yerdeyken fizik eşyası, [E] ile envantere alınır.
// Tutulurken tüm istemcilerde tutan oyuncunun el/kemer noktasını takip eder (sunucu sahipli NetworkObject, ebeveynleme yok).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.Items
{
    public enum ToolType { Lantern, Flare, Wrench, Other, Pickaxe, Axe }

    [RequireComponent(typeof(Rigidbody))]
    public abstract class ToolItem : NetworkBehaviour, IInteractable
    {
        public const ulong NoHolder = ulong.MaxValue;

        static readonly List<ToolItem> s_All = new List<ToolItem>();
        public static IReadOnlyList<ToolItem> All => s_All;

        [Header("Alet")]
        [Tooltip("Türkçe ad (ipucu ve HUD)")]
        [SerializeField] protected string displayName = "Alet";
        [Tooltip("HUD slot ikonu (isteğe bağlı)")]
        [SerializeField] Sprite icon;
        [Tooltip("Eldeyken el noktasına göre konum ofseti")]
        [SerializeField] protected Vector3 handPositionOffset = Vector3.zero;
        [Tooltip("Eldeyken el noktasına göre dönüş ofseti (derece)")]
        [SerializeField] protected Vector3 handRotationOffset = Vector3.zero;
        [Tooltip("Kemerdeyken konum ofseti")]
        [SerializeField] protected Vector3 beltPositionOffset = Vector3.zero;
        [Tooltip("Kemerdeyken dönüş ofseti (derece)")]
        [SerializeField] protected Vector3 beltRotationOffset = Vector3.zero;
        [Tooltip("Seçili değilken kemerde görünsün mü? (El feneri: evet)")]
        [SerializeField] protected bool showOnBelt = false;

        readonly NetworkVariable<ulong> m_Holder = new NetworkVariable<ulong>(NoHolder);

        protected Rigidbody m_Body;
        Collider[] m_Colliders;
        Renderer[] m_Renderers;
        NetworkTransform m_NetTransform;
        bool m_Visible = true;
        bool m_AppliedHeld;
        float m_OrphanTime;
        RigidbodyInterpolation m_DefaultInterpolation = RigidbodyInterpolation.Interpolate;

        public abstract ToolType Type { get; }
        public string DisplayName => Loc.Name(displayName);
        public Sprite Icon => icon;
        public bool ShowOnBelt => showOnBelt;
        /// <summary>Renderer'lar açık mı (tutulurken seçili slot değilse gizli).</summary>
        public bool IsVisible => m_Visible;
        public bool IsHeld => IsSpawned && m_Holder.Value != NoHolder;
        public ulong HolderClientId => m_Holder.Value;
        public PlayerController Holder => IsHeld ? PlayerController.Get(m_Holder.Value) : null;
        public bool IsEquipped { get { var h = Holder; return h != null && h.Inventory != null && h.Inventory.EquippedTool == this; } }
        public Rigidbody Body => m_Body;
        /// <summary>HUD için kısa kullanım ipucu ("[LMB] Fırlat" vb.).</summary>
        public virtual string UseHint => "";
        /// <summary>Yerden alınabilir mi? (yanmış fişek: hayır)</summary>
        public virtual bool CanPickup => true;
        public event Action OnHolderChanged;

        protected virtual void Awake()
        {
            m_Body = GetComponent<Rigidbody>();
            m_Colliders = GetComponentsInChildren<Collider>(true);
            m_Renderers = GetComponentsInChildren<Renderer>(true);
            m_NetTransform = GetComponent<NetworkTransform>();
            if (m_NetTransform != null) m_NetTransform.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            m_DefaultInterpolation = m_Body.interpolation == RigidbodyInterpolation.None ? RigidbodyInterpolation.Interpolate : m_Body.interpolation;
            if (gameObject.layer == Layers.Default) gameObject.layer = Layers.Item;
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            m_Holder.OnValueChanged += HandleHolderChanged;
            m_AppliedHeld = !IsHeld; // zorla uygula
            ApplyHeldState();
        }

        public override void OnNetworkDespawn()
        {
            s_All.Remove(this);
            m_Holder.OnValueChanged -= HandleHolderChanged;
        }

        public override void OnDestroy() { s_All.Remove(this); base.OnDestroy(); }

        void HandleHolderChanged(ulong prev, ulong cur)
        {
            // [v0.15.2 JUICE] yerden alınca oyuncuya uçan kopya (alet ele/kemere geçmeden, eski konumundan); bırakınca "tok" iniş
            if (prev == NoHolder && cur != NoHolder) Fener.Visual.ItemJuice.PocketFly(this, cur);
            ApplyHeldState();
            if (cur == NoHolder) Fener.Visual.ItemJuice.TrackRelease(this);
            OnHolderChanged?.Invoke();
            var a = PlayerController.Get(prev); if (a != null && a.Inventory != null) a.Inventory.NotifyChanged();
            var b = PlayerController.Get(cur); if (b != null && b.Inventory != null) b.Inventory.NotifyChanged();
        }

        void ApplyHeldState()
        {
            bool held = IsHeld;
            if (held == m_AppliedHeld) return;
            m_AppliedHeld = held;
            foreach (var c in m_Colliders) if (c != null) c.enabled = !held;
            if (IsServer)
            {
                m_Body.isKinematic = held;
                m_Body.interpolation = held ? RigidbodyInterpolation.None : m_DefaultInterpolation;
            }
            else
            {
                m_Body.isKinematic = true;
                m_Body.interpolation = RigidbodyInterpolation.None;
            }
            if (!held) SetVisible(true);
        }

        protected virtual void LateUpdate()
        {
            if (!IsSpawned) return;
            if (!IsHeld) { m_OrphanTime = 0f; m_EquipWasShown = false; return; }
            var holder = Holder;
            if (holder == null || holder.Inventory == null)
            {
                if (IsServer)
                {
                    m_OrphanTime += Time.deltaTime;
                    if (m_OrphanTime > 1f) DropServer(transform.position, transform.rotation, Vector3.zero);
                }
                return;
            }
            m_OrphanTime = 0f;
            var inv = holder.Inventory;
            Transform anchor = inv.GetAnchorFor(this, out bool visible, out bool onBelt);
            SetVisible(visible);
            if (anchor == null) return;
            GetHeldPose(anchor, holder, onBelt, out Vector3 pos, out Quaternion rot);
            if (holder.IsOwner) ApplyEquipJuice(anchor, visible && !onBelt, ref pos, ref rot);
            transform.SetPositionAndRotation(pos, rot);
        }

        // [v0.15.2 JUICE] Alete geçince/alınca elde "pop": aşağıdan eğik gelir, hafifçe taşıp yerine oturur (yalnız sahip, yalnız poz;
        // ölçeğe dokunulmaz — ağ nesnesi).
        const float EquipTime = 0.3f;
        float m_EquipT = 1f;
        bool m_EquipWasShown;

        void ApplyEquipJuice(Transform anchor, bool shown, ref Vector3 pos, ref Quaternion rot)
        {
            if (shown && !m_EquipWasShown) m_EquipT = 0f;
            m_EquipWasShown = shown;
            if (!shown || m_EquipT >= 1f) return;
            m_EquipT = Mathf.Min(1f, m_EquipT + Time.deltaTime / EquipTime);
            const float c1 = 1.7f, c3 = c1 + 1f;
            float u = m_EquipT - 1f;
            float e = 1f + c3 * u * u * u + c1 * u * u; // ease-out-back
            float k = 1f - e;
            pos -= anchor.up * (0.2f * k) + anchor.forward * (0.05f * k);
            rot = Quaternion.AngleAxis(-30f * k, anchor.right) * Quaternion.AngleAxis(12f * k, anchor.forward) * rot;
        }

        /// <summary>Eldeyken/kemerdeyken poz. Alt sınıflar (ör. fener: bakış yönüne nişan) değiştirebilir.</summary>
        protected virtual void GetHeldPose(Transform anchor, PlayerController holder, bool onBelt, out Vector3 pos, out Quaternion rot)
        {
            Vector3 po = onBelt ? beltPositionOffset : handPositionOffset;
            Vector3 ro = onBelt ? beltRotationOffset : handRotationOffset;
            // [POLISH] birinci şahıs görünüm modeli: kendi elimizdeki alet ekranın sağ altını doldurmasın — daha sağa, aşağı, biraz ileri
            if (!onBelt && holder != null && holder.IsOwner) po += new Vector3(0.1f, -0.13f, 0.1f);
            pos = anchor.TransformPoint(po);
            rot = anchor.rotation * Quaternion.Euler(ro);
        }

        protected void SetVisible(bool v)
        {
            if (m_Visible == v) return;
            m_Visible = v;
            foreach (var r in m_Renderers) if (r != null) r.enabled = v;
            OnVisibilityChanged(v);
        }
        protected virtual void OnVisibilityChanged(bool visible) { }

        // ---------------------------------------------------------------- IInteractable (yerden alma)
        public virtual string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || IsHeld || !CanPickup || viewer.IsGhost) return "";
            if (viewer.Inventory == null) return "";
            if (!viewer.Inventory.HasFreeSlot) return Loc.F("it.invFull", Loc.Name(displayName));
            return Loc.F("it.take", Loc.Name(displayName));
        }

        public virtual bool CanInteract(PlayerController viewer)
            => viewer != null && !viewer.IsGhost && !IsHeld && CanPickup && viewer.Inventory != null && viewer.Inventory.HasFreeSlot;

        public float HoldDuration => 0f;

        public void OnInteractServer(ulong clientId)
        {
            var pc = PlayerController.Get(clientId);
            if (pc == null || pc.Inventory == null || !CanInteract(pc)) return;
            pc.Inventory.TryAddServer(this);
        }

        // ---------------------------------------------------------------- sunucu API
        /// <summary>SUNUCU: PlayerInventory çağırır.</summary>
        internal void SetHolderServer(ulong clientId)
        {
            if (!IsServer) return;
            m_Holder.Value = clientId;
            ApplyHeldState();
        }

        /// <summary>SUNUCU: bırak/fırlat. Envanterden çıkarma PlayerInventory.RemoveServer ile yapılır (bu metot da çağırır).</summary>
        public void DropServer(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            if (!IsServer) return;
            var holder = Holder;
            if (holder != null && holder.Inventory != null) holder.Inventory.ClearSlotOfServer(this);
            m_Holder.Value = NoHolder;
            ApplyHeldState();
            transform.SetPositionAndRotation(position, rotation);
            m_Body.position = position; m_Body.rotation = rotation;
            if (!m_Body.isKinematic)
            {
                m_Body.linearVelocity = velocity;
                m_Body.angularVelocity = UnityEngine.Random.insideUnitSphere * 2f;
                m_Body.WakeUp();
            }
            if (m_NetTransform != null && m_NetTransform.IsSpawned) m_NetTransform.Teleport(position, rotation, transform.localScale);
            OnDroppedServer();
        }

        protected virtual void OnDroppedServer() { }

        // ---------------------------------------------------------------- [LEFTOVERS] G ile fırlatılan alet
        ulong m_ThrownBy = NoHolder; float m_ThrownUntil;
        /// <summary>SUNUCU: alet fırlatıldı; kısa süre çarptığı yaratık/oyuncuya etki eder.</summary>
        public void MarkThrownServer(ulong thrower) { if (!IsServer) return; m_ThrownBy = thrower; m_ThrownUntil = Time.time + 2.5f; }

        void OnCollisionEnter(Collision c)
        {
            if (!IsServer || m_ThrownBy == NoHolder || IsHeld) return;
            if (Time.time > m_ThrownUntil) { m_ThrownBy = NoHolder; return; }
            float rel = c.relativeVelocity.magnitude;
            var go = c.collider != null ? c.collider.gameObject : null;
            if (go == null || rel < 4f) return;
            Vector3 dir = m_Body != null && m_Body.linearVelocity.sqrMagnitude > 0.01f ? m_Body.linearVelocity.normalized : -c.relativeVelocity.normalized;
            var pc = go.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                if (pc.OwnerClientId == m_ThrownBy || pc.IsGhost || pc.Ragdoll == null) return;
                pc.Ragdoll.KnockdownServer(FenerUtil.Flat(dir) * 3.5f + Vector3.up * 2f, 1.0f); // kısa komik devrilme
                Sfx.PlayNet("oof", pc.transform.position + Vector3.up * 1.2f);
                m_ThrownBy = NoHolder;
                return;
            }
            var info = new HitInfo { point = c.GetContact(0).point, direction = (FenerUtil.Flat(dir) + Vector3.up * 0.3f).normalized, force = Mathf.Clamp(rel * 0.8f, 4f, 12f), attackerClientId = m_ThrownBy, kind = HitKind.Other };
            if (go.GetComponentInParent<IHittable>() != null && HitResolver.ApplyServer(go, info, 0f, false)) { Sfx.PlayNet(Sfx.WrenchHit, info.point); m_ThrownBy = NoHolder; }
        }

        // ---------------------------------------------------------------- kullanım
        /// <summary>SAHİP istemcide LMB (PlayerInventory çağırır).</summary>
        public void UsePrimaryLocal(PlayerController owner) { if (owner != null && owner.IsOwner) OnUsePrimaryOwner(owner); }
        protected virtual void OnUsePrimaryOwner(PlayerController owner) { }
        /// <summary>F tuşu vb. ikincil kullanım (sahip istemci).</summary>
        public virtual void UseSecondaryLocal(PlayerController owner) { }

        /// <summary>Sahip istemciden sunucuya kullanım bildirimi. Alt sınıf OnUseServer'da uygular.</summary>
        protected void SendUse(byte action, Vector3 origin, Vector3 direction, GameObject target = null, Vector3 point = default)
        {
            NetworkObjectReference r = default;
            bool has = false;
            if (target != null)
            {
                var no = target.GetComponentInParent<NetworkObject>();
                if (no != null && no.IsSpawned) { r = new NetworkObjectReference(no); has = true; }
            }
            UseRpc(action, origin, direction, r, has, point);
        }

        [Rpc(SendTo.Server)]
        void UseRpc(byte action, Vector3 origin, Vector3 direction, NetworkObjectReference target, bool hasTarget, Vector3 point, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (!IsHeld || m_Holder.Value != sender) return;
            var holder = Holder;
            if (holder == null || holder.IsGhost) return;
            if (direction.sqrMagnitude < 0.0001f) direction = holder.transform.forward;
            direction.Normalize();
            // Kaynak noktası oyuncudan çok uzaksa düzelt (hile/gecikme)
            Vector3 head = holder.transform.position + Vector3.up * 1.5f;
            if ((origin - head).sqrMagnitude > 9f) origin = head;
            GameObject tgo = hasTarget ? HitResolver.Resolve(target) : null;
            OnUseServer(holder, action, origin, direction, tgo, point);
        }

        /// <summary>SUNUCUDA kullanım uygulaması.</summary>
        protected virtual void OnUseServer(PlayerController holder, byte action, Vector3 origin, Vector3 direction, GameObject target, Vector3 point) { }

        /// <summary>SUNUCU: herkese görsel efekt (tutan yerel oyuncu hariç — o zaten oynattı).</summary>
        protected void BroadcastUseFx(byte action)
        {
            if (IsServer) UseFxRpc(action);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void UseFxRpc(byte action)
        {
            var h = Holder;
            if (h != null && h.IsOwner) return;
            OnUseFx(action);
        }

        /// <summary>Yerel görsel efekt (sallanma animasyonu vb.).</summary>
        protected virtual void OnUseFx(byte action) { }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
