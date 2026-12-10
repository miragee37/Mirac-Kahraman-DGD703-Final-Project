// Etkileşim: kameradan raycast ile IInteractable veya Grabbable bulur; HUD için CurrentPrompt + basılı tutma ilerlemesi.
// Basılı tutma tamamlanınca ServerRpc → sunucu IInteractable.OnInteractServer(clientId) çağırır. Interactable bir NetworkObject altında olmalı.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerInteractor : NetworkBehaviour
    {
        [Tooltip("Etkileşim menzili (m). 0 = GameBalance.interactRange")]
        [SerializeField] float rangeOverride = 0f;
        [Tooltip("Raycast kalınlığı (m) — küçük nesneleri yakalamayı kolaylaştırır")]
        [SerializeField] float castRadius = 0.06f;

        PlayerController m_Controller;
        IInteractable m_Interactable;
        Grabbable m_Grabbable;
        NetworkObject m_TargetObject;
        int m_TargetIndex = -1;
        bool m_HoldActive;
        bool m_NeedRelease;
        float m_Hold;
        PlaceSpot m_Place; // [v0.15.1]
        /// <summary>[v0.15.1] Şu an gösterilen [E] Yerleştir yuvası (yoksa kind=None).</summary>
        public PlaceSpot CurrentPlaceSpot => m_Place;
        static readonly List<IInteractable> s_Tmp = new List<IInteractable>();
        static readonly HashSet<string> s_Warned = new HashSet<string>();

        /// <summary>HUD'da gösterilecek ipucu ("" = gösterme).</summary>
        public string CurrentPrompt { get; private set; } = "";
        /// <summary>Basılı tutma ilerlemesi (0-1). 0 = tutmuyor.</summary>
        public float HoldProgress01 { get; private set; }
        public bool IsHoldingInteract => m_HoldActive;
        /// <summary>İpucunun etkileşim yapılabilir olup olmadığı (false: gri göster).</summary>
        public bool PromptActionable { get; private set; }
        public GameObject CurrentTarget { get; private set; }
        public IInteractable CurrentInteractable => m_Interactable;
        public Grabbable CurrentGrabbable => m_Grabbable;
        public float Range => rangeOverride > 0f ? rangeOverride : GameBalance.Current.interactRange;
        /// <summary>SAHİP: etkileşim tamamlandı (yerel geri bildirim için).</summary>
        public event Action<IInteractable> OnInteracted;

        void Awake() { m_Controller = GetComponent<PlayerController>(); }

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            bool blocked = InputBlocker.IsBlocked || (m_Controller.Ragdoll != null && m_Controller.Ragdoll.IsDown);
            if (blocked) { ClearTarget(); return; }
            FindTarget();
            HandleInput();
        }

        void FindTarget()
        {
            IInteractable inter = null; Grabbable grab = null; GameObject go = null;
            if (m_Controller.RaycastFromEyes(Range, out RaycastHit hit, castRadius))
            {
                go = hit.collider.gameObject;
                inter = FindInteractable(hit.collider);
                grab = hit.collider.GetComponentInParent<Grabbable>();
            }

            bool carrying = m_Controller.Carry != null && m_Controller.Carry.IsCarrying;
            bool ghost = m_Controller.IsGhost;
            string prompt = ""; bool actionable = false;
            IInteractable useInter = null; Grabbable useGrab = null;

            if (inter != null)
            {
                string p = SafePrompt(inter);
                bool can = SafeCan(inter);
                if (!string.IsNullOrEmpty(p))
                {
                    if (can || grab == null || carrying || ghost) { useInter = inter; prompt = p; actionable = can; }
                }
            }
            if (useInter == null && !carrying && !ghost && grab != null && grab.CanBeGrabbedBy(OwnerClientId))
            {
                useGrab = grab; prompt = grab.GetPrompt(m_Controller); actionable = true;
            }
            // [CEP] elde küçük eşya (bidon/odun) varken de yerdeki küçük eşya [E] ile envantere alınır
            else if (useInter == null && carrying && !ghost && grab != null && m_Controller.Inventory != null && grab.CanBeGrabbedBy(OwnerClientId) && m_Controller.Inventory.CanPocket(grab))
            {
                useGrab = grab; prompt = grab.GetPrompt(m_Controller); actionable = true;
            }

            // [v0.15.1] [E] Yerleştir: taşınan eşya bir yuvaya (araba kasası, kızak, mancınık sepeti, teslim sandığı) yakınken
            // ve ona bakarken — başka bir yapılabilir etkileşim (dökme, kurulum…) yoksa ya da o etkileşim aynı yuvanınsa — öne geçer.
            PlaceSpot place = default;
            if (carrying && !ghost && m_Controller.Carry != null
                && PlaceAssist.Find(m_Controller, m_Controller.Carry.HeldItem, out var spot)
                && !(useInter != null && actionable && !PlaceAssist.IsSameTarget(useInter))
                && !(useGrab != null && HeldItemView.IsHandHeld(m_Controller.Carry.HeldItem)))
            {
                place = spot; useInter = null; useGrab = null;
                prompt = PlaceAssist.Prompt(spot, m_Controller.Carry.HeldItem); actionable = true;
            }
            if (place.kind != m_Place.kind || place.target != m_Place.target) CancelHold();
            m_Place = place;
            PlaceAssist.ShowMarker(m_Place.Valid, m_Place);

            if (useInter != m_Interactable || useGrab != m_Grabbable)
            {
                CancelHold();
                m_Interactable = useInter; m_Grabbable = useGrab;
                m_TargetObject = null; m_TargetIndex = -1;
                if (useInter != null) ResolveNetworkTarget(useInter, out m_TargetObject, out m_TargetIndex);
            }
            CurrentTarget = (useInter != null || useGrab != null) ? go : null;
            CurrentPrompt = prompt ?? "";
            PromptActionable = actionable;
        }

        IInteractable FindInteractable(Collider c)
        {
            // Collider'ın kendisinde ve parent'larında ara
            Transform t = c.transform;
            while (t != null)
            {
                var i = t.GetComponent<IInteractable>();
                if (i != null)
                {
                    var beh = i as Behaviour;
                    if (beh == null || beh.isActiveAndEnabled) return i;
                }
                t = t.parent;
            }
            return null;
        }

        string SafePrompt(IInteractable i) { try { return i.GetPrompt(m_Controller); } catch (Exception e) { Debug.LogException(e); return ""; } }
        bool SafeCan(IInteractable i) { try { return i.CanInteract(m_Controller); } catch (Exception e) { Debug.LogException(e); return false; } }

        void HandleInput()
        {
            if (m_NeedRelease)
            {
                if (!GameInput.InteractHeld) m_NeedRelease = false;
                HoldProgress01 = 0f;
                return;
            }

            if (m_Place.Valid)
            {
                if (GameInput.InteractPressed) { m_Controller.Carry.RequestPlace(m_Place); m_NeedRelease = true; OnInteracted?.Invoke(null); }
                return;
            }

            if (m_Grabbable != null)
            {
                if (GameInput.InteractPressed)
                {
                    // [CEP] küçük eşya envantere (sunucu yer yoksa eskisi gibi ele verir), büyük eşya ele
                    var inv = m_Controller.Inventory;
                    if (inv != null && inv.CanPocket(m_Grabbable)) inv.RequestPocket(m_Grabbable);
                    else m_Controller.Carry.RequestGrab(m_Grabbable);
                    m_NeedRelease = true;
                }
                return;
            }

            if (m_Interactable == null || !PromptActionable) { CancelHold(); return; }

            float dur = 0f;
            try { dur = m_Interactable.HoldDuration; } catch { }
            if (dur <= 0f)
            {
                if (GameInput.InteractPressed) { SendInteract(); m_NeedRelease = true; }
                return;
            }

            if (GameInput.InteractHeld)
            {
                if (!m_HoldActive)
                {
                    m_HoldActive = true; m_Hold = 0f;
                    if (m_Interactable is IHoldInteractable && m_TargetObject != null) HoldRpc(new NetworkObjectReference(m_TargetObject), m_TargetIndex, true, false);
                }
                m_Hold += Time.deltaTime / dur;
                HoldProgress01 = Mathf.Clamp01(m_Hold);
                if (m_Hold >= 1f)
                {
                    SendInteract(true);
                    m_HoldActive = false; m_Hold = 0f; HoldProgress01 = 0f;
                    m_NeedRelease = true;
                }
            }
            else CancelHold();
        }

        void SendInteract(bool fromHold = false)
        {
            // [POLISH] yerel etkileşim (oturak gibi ağ nesnesi olmayan sahne öğeleri; ağ durumu oyuncu üzerinden eşitlenir)
            if (m_Interactable is Fener.Core.ILocalInteractable li) { li.OnInteractLocal(m_Controller); OnInteracted?.Invoke(m_Interactable); return; }
            if (m_TargetObject == null)
            {
                string key = (m_Interactable as Component) != null ? (m_Interactable as Component).name : "?";
                if (s_Warned.Add(key)) Debug.LogWarning($"[FENER] Etkileşim '{key}' bir NetworkObject altında değil; ağ üzerinden çağrılamıyor.");
                return;
            }
            InteractRpc(new NetworkObjectReference(m_TargetObject), m_TargetIndex, fromHold);
            OnInteracted?.Invoke(m_Interactable);
        }

        void CancelHold()
        {
            if (m_HoldActive && m_Interactable is IHoldInteractable && m_TargetObject != null && IsSpawned)
                HoldRpc(new NetworkObjectReference(m_TargetObject), m_TargetIndex, false, false);
            m_HoldActive = false; m_Hold = 0f; HoldProgress01 = 0f;
        }

        void ClearTarget()
        {
            CancelHold();
            m_Place = default; PlaceAssist.ShowMarker(false, default);
            m_Interactable = null; m_Grabbable = null; m_TargetObject = null; m_TargetIndex = -1;
            CurrentPrompt = ""; CurrentTarget = null; PromptActionable = false;
        }

        static void ResolveNetworkTarget(IInteractable inter, out NetworkObject no, out int index)
        {
            no = null; index = -1;
            var comp = inter as Component;
            if (comp == null) return;
            no = comp.GetComponentInParent<NetworkObject>();
            if (no == null) return;
            s_Tmp.Clear();
            no.GetComponentsInChildren(true, s_Tmp);
            index = s_Tmp.IndexOf(inter);
            if (index < 0) no = null;
        }

        static IInteractable ResolveServer(NetworkObjectReference r, int index)
        {
            if (!r.TryGet(out NetworkObject no) || no == null) return null;
            s_Tmp.Clear();
            no.GetComponentsInChildren(true, s_Tmp);
            if (index < 0 || index >= s_Tmp.Count) return null;
            return s_Tmp[index];
        }

        bool ServerValidate(IInteractable inter)
        {
            var comp = inter as Component;
            if (comp == null) return false;
            float dist = Vector3.Distance(transform.position + Vector3.up * m_Controller.EyeHeight, comp.transform.position);
            // Büyük nesneler için cömert pay (collider yüzeyi merkezden uzak olabilir)
            float slack = 4f;
            var col = comp.GetComponentInChildren<Collider>();
            if (col != null) { slack = Mathf.Max(slack, col.bounds.extents.magnitude + 2f); }
            if (dist > Range + slack) return false;
            try { return inter.CanInteract(m_Controller); } catch (Exception e) { Debug.LogException(e); return false; }
        }

        [Rpc(SendTo.Server)]
        void InteractRpc(NetworkObjectReference target, int index, bool fromHold, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            var inter = ResolveServer(target, index);
            if (inter == null || !ServerValidate(inter)) { if (fromHold && inter is IHoldInteractable h0) SafeHoldEnd(h0, false); return; }
            try { inter.OnInteractServer(OwnerClientId); } catch (Exception e) { Debug.LogException(e); }
            if (fromHold && inter is IHoldInteractable h) SafeHoldEnd(h, true);
        }

        [Rpc(SendTo.Server)]
        void HoldRpc(NetworkObjectReference target, int index, bool start, bool completed, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            if (!(ResolveServer(target, index) is IHoldInteractable h)) return;
            if (start) { if (ServerValidate(h)) { try { h.OnHoldStartServer(OwnerClientId); } catch (Exception e) { Debug.LogException(e); } } }
            else SafeHoldEnd(h, completed);
        }

        void SafeHoldEnd(IHoldInteractable h, bool completed)
        {
            try { h.OnHoldEndServer(OwnerClientId, completed); } catch (Exception e) { Debug.LogException(e); }
        }
    }
}
