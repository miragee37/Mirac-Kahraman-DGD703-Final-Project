// Envanter (GDD 3): 5 yuva (1-5 / tekerlek), F el fenerini aç/kapa, LMB alet kullan veya boş elle tokat, RMB aleti bırak.
// Slotlar sunucu yazımlı ağ değişkenleridir (geç katılanlar görür); seçili slot sahip yazımlıdır. Hayalet olunca/ayrılınca aletler düşer.
// [CEP] Yuvalar alet YA DA küçük eşya yığını (yakıt bidonu, dal/odun, ≤10 kg değerli eşya; aynı türden en çok 5) tutar. Cepteki eşya
// ağda doğmuş kalır ama gizlidir (Grabbable.PocketServer). Küçük eşya yuvası seçilince bir tanesi ELE çekilir (normal taşıma, PlayerCarry):
// mevcut [E] hedefleri (yakıt ağzı/depo, kamp ateşi/şömine, teslim sandığı...) aynen çalışır; RMB yere koyar, LMB fırlatır. Başka yuva
// seçilince eldeki geri cebe girer. Tüketilince (ateşe atıldı/teslim/boşaldı) aynı yığından sıradaki ele gelir.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerInventory : NetworkBehaviour
    {
        public const int SlotCount = 5;
        /// <summary>[CEP] Aynı türden küçük eşya yığını en çok.</summary>
        public const int MaxStack = 5;

        [Tooltip("Eldeki alet noktası. Birinci şahıs için CameraRoot'un çocuğu olmalı (ör. yerel konum 0.28, -0.32, 0.5).")]
        [SerializeField] Transform handAnchor;
        [Tooltip("Kemer noktası (gövdenin çocuğu, ör. 0.22, 0.95, 0.18). Seçili olmayan fener burada asılı durur.")]
        [SerializeField] Transform beltAnchor;

        readonly NetworkVariable<ulong> m_Slot0 = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<ulong> m_Slot1 = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<ulong> m_Slot2 = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<ulong> m_Slot3 = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<ulong> m_Slot4 = new NetworkVariable<ulong>(0);
        // [CEP] cepteki eşyalar: (NetworkObjectId | (yuva+1) << 56). Sunucu yazar.
        NetworkList<ulong> m_Pocket;
        // [CEP] cepten ele çekilmiş eşya (aynı kodlama), 0 = yok. Sunucu yazar.
        readonly NetworkVariable<ulong> m_Drawn = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<sbyte> m_Selected = new NetworkVariable<sbyte>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        PlayerController m_Controller;
        float m_LastSlap = -10f;

        public Transform HandAnchor => handAnchor;
        public Transform BeltAnchor => beltAnchor;
        /// <summary>Seçili slot (0-2), -1 = eller boş.</summary>
        public int SelectedSlot => m_Selected.Value;
        public ToolItem EquippedTool => SelectedSlot >= 0 ? GetTool(SelectedSlot) : null;
        public bool HasFreeSlot => FreeSlotCount > 0;
        public int FreeSlotCount { get { int n = 0; for (int i = 0; i < SlotCount; i++) if (IsSlotEmpty(i)) n++; return n; } }
        /// <summary>Yuvada ne alet ne küçük eşya var.</summary>
        public bool IsSlotEmpty(int i) => GetTool(i) == null && PocketCount(i) == 0;
        /// <summary>Envanter veya seçim değişti (tüm istemcilerde). HUD dinler.</summary>
        public event Action OnInventoryChanged;
        /// <summary>Tüm istemcilerde: oyuncu tokat attı.</summary>
        public static event Action<PlayerController> OnAnySlap;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
            m_Pocket = new NetworkList<ulong>();
            if (handAnchor == null)
            {
                var look = GetComponent<PlayerLook>();
                Transform parent = look != null && look.CameraRoot != null ? look.CameraRoot : transform;
                handAnchor = parent.Find("HandAnchor");
                if (handAnchor == null)
                {
                    handAnchor = new GameObject("HandAnchor").transform;
                    handAnchor.SetParent(parent, false);
                    handAnchor.localPosition = parent == transform ? new Vector3(0.28f, 1.3f, 0.5f) : new Vector3(0.28f, -0.32f, 0.5f);
                }
            }
            if (beltAnchor == null)
            {
                beltAnchor = transform.Find("BeltAnchor");
                if (beltAnchor == null)
                {
                    beltAnchor = new GameObject("BeltAnchor").transform;
                    beltAnchor.SetParent(transform, false);
                    beltAnchor.localPosition = new Vector3(0.22f, 0.95f, 0.18f);
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            m_Slot0.OnValueChanged += HandleSlot; m_Slot1.OnValueChanged += HandleSlot; m_Slot2.OnValueChanged += HandleSlot;
            m_Slot3.OnValueChanged += HandleSlot; m_Slot4.OnValueChanged += HandleSlot;
            m_Drawn.OnValueChanged += HandleSlot;
            m_Pocket.OnListChanged += HandlePocketList;
            m_Selected.OnValueChanged += HandleSelected;
            m_SrvSel = m_Selected.Value;
            NotifyChanged();
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) DropAllServer();
            m_Slot0.OnValueChanged -= HandleSlot; m_Slot1.OnValueChanged -= HandleSlot; m_Slot2.OnValueChanged -= HandleSlot;
            m_Slot3.OnValueChanged -= HandleSlot; m_Slot4.OnValueChanged -= HandleSlot;
            m_Drawn.OnValueChanged -= HandleSlot;
            m_Pocket.OnListChanged -= HandlePocketList;
            m_Selected.OnValueChanged -= HandleSelected;
        }

        void HandleSlot(ulong a, ulong b) => NotifyChanged();
        void HandlePocketList(NetworkListEvent<ulong> e) => NotifyChanged();
        void HandleSelected(sbyte a, sbyte b) => NotifyChanged();
        internal void NotifyChanged() => OnInventoryChanged?.Invoke();

        NetworkVariable<ulong> SlotVar(int i)
        {
            switch (i) { case 0: return m_Slot0; case 1: return m_Slot1; case 2: return m_Slot2; case 3: return m_Slot3; default: return m_Slot4; }
        }

        // ================================================================== [CEP] küçük eşya yuvaları
        const int PocketShift = 56;
        const ulong PocketIdMask = (1UL << PocketShift) - 1UL;
        static ulong Enc(ulong id, int slot) => (id & PocketIdMask) | ((ulong)(slot + 1) << PocketShift);
        static int SlotOfEnc(ulong e) => (int)(e >> PocketShift) - 1;
        static ulong IdOfEnc(ulong e) => e & PocketIdMask;

        Grabbable ResolveGrab(ulong id)
        {
            if (id == 0 || NetworkManager == null || NetworkManager.SpawnManager == null) return null;
            return NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) && no != null ? no.GetComponent<Grabbable>() : null;
        }

        /// <summary>[CEP] Cepten ele çekilmiş (şu an elde taşınan) eşya; yoksa null.</summary>
        public Grabbable DrawnItem
        {
            get
            {
                if (!IsSpawned || m_Drawn.Value == 0) return null;
                var g = ResolveGrab(IdOfEnc(m_Drawn.Value));
                return g != null && g.IsSpawned && g.IsHeldBy(OwnerClientId) ? g : null;
            }
        }
        /// <summary>[CEP] Ele çekilen eşyanın yuvası (-1 yok).</summary>
        public int DrawnSlot => IsSpawned && m_Drawn.Value != 0 && DrawnItem != null ? SlotOfEnc(m_Drawn.Value) : -1;

        /// <summary>[CEP] Yuvadaki küçük eşya sayısı (cepteki + o yuvadan elde olan).</summary>
        public int PocketCount(int slot)
        {
            if (!IsSpawned || m_Pocket == null || slot < 0) return 0;
            int n = 0;
            for (int i = 0; i < m_Pocket.Count; i++) if (SlotOfEnc(m_Pocket[i]) == slot) n++;
            if (DrawnSlot == slot) n++;
            return n;
        }

        /// <summary>[CEP] Yuvadaki küçük eşyalardan biri (ikon/ad için; önce eldeki). Yoksa null.</summary>
        public Grabbable PocketSample(int slot)
        {
            if (!IsSpawned || m_Pocket == null || slot < 0) return null;
            if (DrawnSlot == slot) return DrawnItem;
            for (int i = 0; i < m_Pocket.Count; i++) if (SlotOfEnc(m_Pocket[i]) == slot) { var g = ResolveGrab(IdOfEnc(m_Pocket[i])); if (g != null) return g; }
            return null;
        }

        /// <summary>[CEP] Eşya hangi yuvada (cepte ya da elde, bu oyuncunun); yoksa -1.</summary>
        public int PocketSlotOf(Grabbable g)
        {
            if (g == null || !IsSpawned || m_Pocket == null) return -1;
            ulong id = g.NetworkObjectId;
            for (int i = 0; i < m_Pocket.Count; i++) if (IdOfEnc(m_Pocket[i]) == id) return SlotOfEnc(m_Pocket[i]);
            if (m_Drawn.Value != 0 && IdOfEnc(m_Drawn.Value) == id && DrawnItem == g) return SlotOfEnc(m_Drawn.Value);
            return -1;
        }

        /// <summary>[CEP] Cepte (ya da elde, cepten) bu bileşene sahip eşya var mı?</summary>
        public bool HasPocketed<T>() where T : Component
        {
            for (int s = 0; s < SlotCount; s++) { var g = PocketSample(s); if (g != null && g.GetComponent<T>() != null) return true; }
            return false;
        }

        /// <summary>Seçili yuva küçük eşya yuvası mı?</summary>
        public bool SelectedIsPocket => SelectedSlot >= 0 && PocketCount(SelectedSlot) > 0;
        /// <summary>[CEP] Seçili yuvada alet yok (küçük eşya ya da son eşya tüketilmiş boş yuva): yanık fener kemerde yanmaya devam eder.</summary>
        public bool LanternStaysOnBelt => SelectedSlot >= 0 && GetTool(SelectedSlot) == null;

        /// <summary>[CEP] Eşya için yuva: aynı türden dolmamış yığın, yoksa ilk boş yuva; yer yoksa -1.</summary>
        public int FindPocketSlotFor(Grabbable g)
        {
            if (g == null || !g.IsPocketable) return -1;
            for (int s = 0; s < SlotCount; s++)
            {
                if (GetTool(s) != null) continue;
                int c = PocketCount(s);
                if (c <= 0 || c >= MaxStack) continue;
                var sample = PocketSample(s);
                if (sample != null && sample.PocketKey == g.PocketKey) return s;
            }
            for (int s = 0; s < SlotCount; s++) if (IsSlotEmpty(s) && SlotVar(s).Value == 0) return s;
            return -1;
        }

        /// <summary>[CEP] Bu eşya şu an envantere alınabilir mi (elde büyük eşya yokken; elde küçük eşya varken de olur)?</summary>
        public bool CanPocket(Grabbable g)
        {
            if (g == null || !IsSpawned || m_Controller.IsGhost || !g.IsPocketable || g.IsHeld || g.IsExternallyControlled) return false;
            var held = m_Controller.Carry != null ? m_Controller.Carry.HeldItem : null;
            if (held != null && !held.IsPocketable) return false; // büyük eşya taşırken envanter kullanılamaz
            return FindPocketSlotFor(g) >= 0;
        }

        /// <summary>SAHİP: küçük eşyayı envantere al (PlayerInteractor [E]).</summary>
        public void RequestPocket(Grabbable g)
        {
            if (!IsOwner || g == null || !g.IsSpawned) return;
            PocketRpc(new NetworkObjectReference(g.NetworkObject));
        }

        [Rpc(SendTo.Server)]
        void PocketRpc(NetworkObjectReference itemRef, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            if (!itemRef.TryGet(out NetworkObject no) || no == null) return;
            var g = no.GetComponent<Grabbable>();
            if (g == null || !g.IsSpawned) return;
            if (m_Controller.IsGhost || (m_Controller.Ragdoll != null && m_Controller.Ragdoll.IsDown)) return;
            Vector3 eye = transform.position + Vector3.up * m_Controller.EyeHeight;
            Vector3 c = g.Body != null ? g.Body.worldCenterOfMass : g.transform.position;
            if (Vector3.Distance(eye, c) > GameBalance.Current.interactRange + 2.5f + g.ApproxRadius) return;
            var carry = m_Controller.Carry;
            if (!CanPocket(g))
            {
                // yer yok / büyük eşya: eski davranış (elde taşı)
                if (carry != null && !carry.IsCarrying) carry.GrabServer(g);
                return;
            }
            TryPocketServer(g);
        }

        /// <summary>SUNUCU: küçük eşyayı envantere al. Eller boşsa yuvayı seçtirir ve ele çeker.</summary>
        public bool TryPocketServer(Grabbable g)
        {
            if (!IsServer || !IsSpawned || !CanPocket(g)) return false;
            int slot = FindPocketSlotFor(g);
            if (slot < 0) return false;
            g.PocketServer(OwnerClientId);
            m_Pocket.Add(Enc(g.NetworkObjectId, slot));
            Sfx.PlayNet(Sfx.Grab, transform.position + Vector3.up * 1f);
            bool carrying = m_Controller.Carry != null && m_Controller.Carry.IsCarrying;
            if (!carrying)
            {
                int sel = m_Selected.Value;
                if (sel == slot) DrawServer(slot);
                else if (sel < 0 || IsSlotEmpty(sel)) AutoSelectRpc(slot); // eller boştu: eski his — alınca elde
            }
            NotifyChanged();
            return true;
        }

        /// <summary>SAHİP: seçili küçük eşya yuvasından bir tanesini ele çek (ör. elindekini bıraktıktan sonra aynı tuşa basınca).</summary>
        public void RequestDraw(int slot) { if (IsOwner && IsSpawned) DrawRpc(slot); }

        [Rpc(SendTo.Server)]
        void DrawRpc(int slot, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            if (m_Selected.Value == slot) DrawServer(slot);
        }

        float m_LastDrawTime = -10f;
        /// <summary>SUNUCU: yuvadaki ilk eşyayı ele çek (normal taşıma).</summary>
        bool DrawServer(int slot)
        {
            if (!IsServer || slot < 0) return false;
            var carry = m_Controller.Carry;
            if (carry == null || carry.IsCarrying || m_Controller.IsGhost || m_Controller.IsSeated) return false;
            if (m_Controller.Ragdoll != null && m_Controller.Ragdoll.IsDown) return false;
            for (int i = 0; i < m_Pocket.Count; i++)
            {
                if (SlotOfEnc(m_Pocket[i]) != slot) continue;
                var g = ResolveGrab(IdOfEnc(m_Pocket[i]));
                m_Pocket.RemoveAt(i);
                if (g == null || !g.IsSpawned) return DrawServer(slot); // bozuk kayıt: sıradakini dene
                Vector3 fwd = FenerUtil.Flat(transform.forward); if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward; fwd.Normalize();
                Vector3 eye = transform.position + Vector3.up * m_Controller.EyeHeight;
                Vector3 p = eye + fwd * Mathf.Min(g.HoldDistance, 1.2f) - Vector3.up * 0.35f;
                g.UnpocketServer(p, Quaternion.LookRotation(fwd), Vector3.zero);
                if (!carry.GrabServer(g, p, transform.eulerAngles.y))
                {
                    // tutulamadı (çok nadir): cebe geri koy
                    g.PocketServer(OwnerClientId);
                    m_Pocket.Insert(0, Enc(g.NetworkObjectId, slot));
                    return false;
                }
                m_Drawn.Value = Enc(g.NetworkObjectId, slot);
                m_LastDrawTime = Time.time;
                return true;
            }
            return false;
        }

        /// <summary>[v0.15.1] SUNUCU: elde cepten çekilmiş küçük eşya varsa yuvasına geri koy (mancınık sepeti / sapan "eller boş" binişi).
        /// Seçim değişmez → kendiliğinden yeniden ele gelmez; oyuncu yuva tuşuyla tekrar çeker.</summary>
        public bool StowDrawnServer()
        {
            if (!IsServer || m_Drawn.Value == 0) return false;
            var g = DrawnItem;
            if (g == null || m_Controller.Carry == null || m_Controller.Carry.HeldItem != g) return false;
            RepocketDrawnServer();
            return m_Controller.Carry.HeldItem == null;
        }

        /// <summary>SUNUCU: eldeki (cepten çekilmiş) eşyayı yuvasına geri koy.</summary>
        void RepocketDrawnServer()
        {
            var g = DrawnItem;
            int slot = SlotOfEnc(m_Drawn.Value);
            m_Drawn.Value = 0;
            if (g == null) return;
            if (m_Controller.Carry != null) m_Controller.Carry.ReleaseServer(Vector3.zero);
            // yuvaya artık alet konduysa başka yuvaya
            if (GetTool(slot) != null) slot = FindPocketSlotFor(g);
            if (slot < 0) return; // yer yok: eşya yere düşer (zaten bırakıldı)
            g.PocketServer(OwnerClientId);
            m_Pocket.Insert(0, Enc(g.NetworkObjectId, slot));
        }

        int m_SrvSel = -1;
        /// <summary>SUNUCU: geçersiz kayıtları temizle, seçim değişince ele çek/geri koy, tüketilen yerine sıradakini çek.</summary>
        void PocketServerTick()
        {
            for (int i = m_Pocket.Count - 1; i >= 0; i--)
            {
                var g = ResolveGrab(IdOfEnc(m_Pocket[i]));
                if (g == null || !g.IsSpawned || g.PocketOwnerClientId != OwnerClientId) m_Pocket.RemoveAt(i);
            }
            int sel = m_Selected.Value;
            bool selChanged = sel != m_SrvSel;
            m_SrvSel = sel;
            bool redraw = false;
            if (m_Drawn.Value != 0)
            {
                int dslot = SlotOfEnc(m_Drawn.Value);
                var g = ResolveGrab(IdOfEnc(m_Drawn.Value));
                var held = m_Controller.Carry != null ? m_Controller.Carry.HeldItem : null;
                if (g == null || !g.IsSpawned)
                {
                    // tüketildi (ateşe atıldı / teslim edildi / bidon boşaldı) → aynı yığından sıradaki
                    m_Drawn.Value = 0;
                    redraw = sel == dslot;
                }
                else if (held != g)
                {
                    if (Time.time - m_LastDrawTime > 0.3f) m_Drawn.Value = 0; // bırakıldı/fırlatıldı/düştü: artık dünyada
                }
                else if (sel != dslot || m_Controller.IsGhost || m_Controller.IsSeated) RepocketDrawnServer();
            }
            if (m_Drawn.Value == 0 && sel >= 0 && (selChanged || redraw) && GetTool(sel) == null) DrawServer(sel);
        }

        /// <summary>SUNUCU: cepteki tüm küçük eşyaları oyuncunun etrafına bırak (hayalet olma, ayrılma).</summary>
        void DropPocketServer()
        {
            if (m_Pocket == null) return;
            if (IsSpawned && m_Drawn.Value != 0) m_Drawn.Value = 0;
            int k = 0;
            for (int i = m_Pocket.Count - 1; i >= 0; i--)
            {
                var g = ResolveGrab(IdOfEnc(m_Pocket[i]));
                if (g != null && g.IsSpawned && g.PocketOwnerClientId == OwnerClientId)
                {
                    Vector3 off = Quaternion.Euler(0f, 40f + k * 67f, 0f) * Vector3.forward * 0.6f; k++;
                    g.UnpocketServer(transform.position + Vector3.up * (1f + 0.25f * (k % 3)) + off, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f), off * 2f + Vector3.up * 1.5f);
                }
            }
            if (IsSpawned) m_Pocket.Clear();
        }

        public ToolItem GetTool(int slot)
        {
            if (!IsSpawned || slot < 0 || slot >= SlotCount) return null;
            ulong id = SlotVar(slot).Value;
            if (id == 0 || NetworkManager == null || NetworkManager.SpawnManager == null) return null;
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) && no != null)
            {
                var t = no.GetComponent<ToolItem>();
                if (t != null && t.HolderClientId == OwnerClientId) return t;
            }
            return null;
        }

        public int IndexOf(ToolItem t)
        {
            if (t == null) return -1;
            for (int i = 0; i < SlotCount; i++) if (SlotVar(i).Value == t.NetworkObjectId) return i;
            return -1;
        }

        public T FindTool<T>() where T : ToolItem
        {
            for (int i = 0; i < SlotCount; i++) if (GetTool(i) is T t) return t;
            return null;
        }
        public bool HasTool<T>() where T : ToolItem => FindTool<T>() != null;
        public bool HasEquipped<T>() where T : ToolItem => EquippedTool is T;

        /// <summary>Aletin takılacağı nokta ve görünürlüğü (ToolItem.LateUpdate çağırır).</summary>
        public Transform GetAnchorFor(ToolItem t, out bool visible, out bool onBelt)
        {
            bool carrying = m_Controller.Carry != null && m_Controller.Carry.IsCarrying;
            bool ghost = m_Controller.IsGhost;
            bool equipped = EquippedTool == t;
            if (ghost) { visible = false; onBelt = true; return beltAnchor; }
            if (equipped && !carrying) { visible = true; onBelt = false; return handAnchor; }
            onBelt = true;
            // [v0.13] Yalnız SEÇİLİ slottaki alet görünür. Eskiden seçili olmayan fener kemerde asılı (ve ışığı açık) kalıyordu;
            // birinci şahısta aşağı bakınca kemerdeki fener kameranın dibinde "elde" gibi görünüyordu (şiş + fener birlikte).
            // Seçili alet bir şey taşırken kemere iner (fener ışığı yanık kalır) — bunu yalnız başkaları görür, kendi kameramızda gizli.
            visible = equipped && t.ShowOnBelt && (!IsOwner || ThirdPersonView);
            // [CEP] küçük eşya yuvası seçiliyken yanık fener kemerde kalır (fener + bidon birlikte)
            if (!equipped && t is Lantern lan && lan.IsOn && LanternStaysOnBelt) visible = t.ShowOnBelt && (!IsOwner || ThirdPersonView);
            return beltAnchor;
        }

        EmoteCamera m_EmoteCam;
        /// <summary>Sahip kendini üçüncü şahıstan görüyor mu (ifade kamerası).</summary>
        bool ThirdPersonView
        {
            get { if (m_EmoteCam == null) m_EmoteCam = GetComponent<EmoteCamera>(); return m_EmoteCam != null && m_EmoteCam.IsShowing; }
        }

        // ---------------------------------------------------------------- sahip girdisi
        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            if (InputBlocker.IsBlocked || m_Controller.IsGhost) return;
            if (Fener.UI.PhotoMode.SelfieActive) return; // [LEFTOVERS] özçekimde LMB deklanşördür
            if (m_Controller.Ragdoll != null && m_Controller.Ragdoll.IsDown) return;

            bool carrying = m_Controller.Carry != null && m_Controller.Carry.IsCarrying;
            // [CEP] elde büyük (cepten gelmeyen) eşya varken yuvalar kullanılamaz (içerik kaybolmaz)
            bool bigInHands = carrying && DrawnItem == null;
            if (!bigInHands)
            {
                if (GameInput.Slot1Pressed) ToggleSelect(0);
                else if (GameInput.Slot2Pressed) ToggleSelect(1);
                else if (GameInput.Slot3Pressed) ToggleSelect(2);
                else if (GameInput.Slot4Pressed) ToggleSelect(3);
                else if (GameInput.Slot5Pressed) ToggleSelect(4);
                int scroll = GameInput.ScrollStep;
                if (scroll != 0) CycleSelection(-scroll);
            }

            if (GameInput.LanternPressed)
            {
                var lantern = FindTool<Lantern>();
                // [v0.13] seçili olmayan fener gizli + sönük: F feneri ele alır ve yakar; eldeyse aç/kapa
                // [CEP] küçük eşya yuvası seçiliyken F seçimi değiştirmez: fener kemerde yanar/söner (bidon elde kalır)
                if (lantern != null)
                {
                    if (EquippedTool != lantern && !SelectedIsPocket) { Select(IndexOf(lantern)); if (!lantern.IsOn) lantern.RequestToggle(); }
                    else lantern.RequestToggle();
                }
            }

            if (carrying) return; // LMB/RMB taşımaya ait

            var tool = EquippedTool;
            if (GameInput.PrimaryPressed)
            {
                if (tool != null) tool.UsePrimaryLocal(m_Controller);
                else if (m_Controller.IsSprinting && BashReady && m_Controller.CanBashLunge) TryBash(); // [TELGRAF+OMUZ] koşarken boş el → omuz
                else TrySlap();
            }
            if (GameInput.SecondaryPressed && tool != null) DropToolRpc(SelectedSlot);
            // [LEFTOVERS] G: eldeki aleti fırlat (basılı tut → güç)
            if (tool != null && GameInput.ThrowToolHeld) { m_ToolCharging = true; m_ToolCharge = Mathf.Min(1f, m_ToolCharge + Time.deltaTime / Mathf.Max(0.1f, GameBalance.Current.throwChargeTime)); }
            else if (m_ToolCharging)
            {
                if (tool != null) ThrowToolRpc(SelectedSlot, m_ToolCharge, m_Controller.Look != null ? m_Controller.Look.LookDirection : transform.forward);
                m_ToolCharging = false; m_ToolCharge = 0f;
            }
        }

        bool m_ToolCharging; float m_ToolCharge;
        /// <summary>SAHİP: alet fırlatma şarjı (0-1), nişangâh halkası için.</summary>
        public float ToolThrowCharge01 => m_ToolCharging ? m_ToolCharge : 0f;

        [Rpc(SendTo.Server)]
        void ThrowToolRpc(int slot, float charge, Vector3 dir, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId || m_Controller.IsGhost) return;
            var t = GetTool(slot);
            if (t == null) return;
            var b = GameBalance.Current;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            Vector3 pos = transform.position + Vector3.up * (m_Controller.EyeHeight - 0.25f) + dir * 0.7f;
            float speed = Mathf.Lerp(b.throwMinSpeed, b.throwMaxSpeed, Mathf.Clamp01(charge)) * 0.85f;
            t.DropServer(pos, Quaternion.LookRotation(dir), dir * speed + Vector3.up * 1.2f + FenerUtil.Flat(m_Controller.Velocity) * 0.5f);
            t.MarkThrownServer(OwnerClientId);
            Sfx.PlayNet(Sfx.Throw, pos);
        }

        /// <summary>SAHİP: slot seç (aynı slot tekrar → eller boş).</summary>
        public void ToggleSelect(int slot)
        {
            if (!IsOwner) return;
            // [CEP] seçili küçük eşya yuvası, elde bir şey yokken tekrar basılınca sıradakini ele çeker (bırakılmayı/fırlatmayı izler)
            if (m_Selected.Value == slot && PocketCount(slot) > 0 && DrawnItem == null && !(m_Controller.Carry != null && m_Controller.Carry.IsCarrying))
            { RequestDraw(slot); return; }
            Select(m_Selected.Value == slot ? -1 : slot);
        }

        public void Select(int slot)
        {
            if (!IsOwner || !IsSpawned) return;
            slot = Mathf.Clamp(slot, -1, SlotCount - 1);
            if (m_Selected.Value != slot) m_Selected.Value = (sbyte)slot;
        }

        void CycleSelection(int dir)
        {
            int cur = m_Selected.Value;
            for (int k = 0; k < SlotCount + 1; k++)
            {
                cur += dir;
                if (cur >= SlotCount) cur = -1;
                if (cur < -1) cur = SlotCount - 1;
                if (cur == -1 || !IsSlotEmpty(cur)) break;
            }
            Select(cur);
        }

        void TrySlap()
        {
            var b = GameBalance.Current;
            if (Time.time - m_LastSlap < b.slapCooldown) return;
            m_LastSlap = Time.time;
            if (m_Controller.Emotes != null) m_Controller.Emotes.PlaySlapLocal();
            var look = m_Controller.Look;
            Vector3 dir = look != null ? look.LookDirection : transform.forward;
            if (m_Controller.RaycastFromEyes(b.slapRange, out RaycastHit hit, 0.25f))
            {
                var no = hit.collider.GetComponentInParent<NetworkObject>();
                if (no != null && no.IsSpawned) SlapRpc(new NetworkObjectReference(no), true, hit.point, dir);
                else { Sfx.Play(Sfx.Slap, hit.point, 0.6f); SlapRpc(default, false, hit.point, dir); }
            }
            else SlapRpc(default, false, Vector3.zero, dir);
            LocalProfile.Current.ModifyStats(s => s.slaps++, false);
        }

        [Rpc(SendTo.Server)]
        void SlapRpc(NetworkObjectReference target, bool hasTarget, Vector3 point, Vector3 dir, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId || m_Controller.IsGhost) return;
            SlapFxRpc();
            if (!hasTarget) return;
            var go = HitResolver.Resolve(target);
            if (go == null || go == gameObject) return;
            var b = GameBalance.Current;
            if (!HitResolver.InRange(transform.position + Vector3.up * 1.2f, go, point, b.slapRange)) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            var info = new HitInfo { point = point, direction = dir, force = b.slapImpulse, attackerClientId = OwnerClientId, kind = HitKind.Slap };
            // Tokat oyuncuları yere sermez, sadece iter
            var otherPlayer = go.GetComponentInParent<PlayerController>();
            if (otherPlayer != null)
            {
                if (!otherPlayer.IsGhost) { otherPlayer.PushServer(dir * 3f + Vector3.up * 1f); Sfx.PlayNet(Sfx.Slap, point); }
                return;
            }
            if (HitResolver.ApplyServer(go, info, 0f, false)) Sfx.PlayNet(Sfx.Slap, point);
        }

        // ================================================================== [TELGRAF+OMUZ] koşarak omuz atma
        float m_LastBash = -100f, m_ServerLastBash = -100f;
        /// <summary>SAHİP: omuz hazır mı (bekleme bitti).</summary>
        public bool BashReady => Time.time - m_LastBash >= GameBalance.Current.bashCooldown;
        public float BashCooldown01 => Mathf.Clamp01((Time.time - m_LastBash) / Mathf.Max(0.01f, GameBalance.Current.bashCooldown));
        /// <summary>Tüm istemcilerde: (saldıran, vurulan ya da null).</summary>
        public static event Action<PlayerController, PlayerController> OnAnyBash;
        static readonly RaycastHit[] s_BashHits = new RaycastHit[16];

        /// <summary>SAHİP: omuz at (koşarken, eller boş). Koşu yönünde kısa atılma, hedef sunucuda doğrulanır.</summary>
        public void TryBash()
        {
            if (!IsOwner || m_Controller.IsGhost || !BashReady) return;
            var b = GameBalance.Current;
            Vector3 dir = FenerUtil.Flat(m_Controller.Velocity);
            if (dir.sqrMagnitude < 0.5f) dir = FenerUtil.Flat(m_Controller.Look != null ? m_Controller.Look.LookDirection : transform.forward);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
            // [QA 0.15] Jett-dash yok: hız eklenmez, yerde kısa yumuşak hamle (en fazla bashLungeDistance)
            if (!m_Controller.BeginBashLunge(dir)) return;
            m_LastBash = Time.time;
            m_Controller.ConsumeStaminaLocal(b.bashStaminaCost * b.staminaMax);
            if (m_Controller.Emotes != null) m_Controller.Emotes.PlaySlapLocal();
            // hedef: göğüs hizasında koşu yönüne kalın tarama, en yakın ağ nesnesi (kendisi hariç)
            Vector3 o = transform.position + Vector3.up * 1.0f - dir * 0.25f;
            int mask = ~((1 << Layers.Ghost) | (1 << Layers.Water) | (1 << Layers.IgnoreRaycast));
            int n = Physics.SphereCastNonAlloc(o, 0.45f, dir, s_BashHits, b.bashRange + 0.25f, mask, QueryTriggerInteraction.Ignore);
            NetworkObject best = null; float bd = float.MaxValue; Vector3 bp = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var h = s_BashHits[i];
                if (h.collider == null || h.collider.transform.IsChildOf(transform)) continue;
                var no = h.collider.GetComponentInParent<NetworkObject>();
                if (no == null || !no.IsSpawned || no == NetworkObject) continue;
                bool valid = no.GetComponent<PlayerController>() != null || no.GetComponentInChildren<IHittable>() != null || no.GetComponent<Grabbable>() != null;
                if (!valid) continue;
                float d = h.distance;
                if (d < bd) { bd = d; best = no; bp = h.point == Vector3.zero ? no.transform.position : h.point; }
            }
            BashRpc(best != null ? new NetworkObjectReference(best) : default, best != null, bp, dir);
            LocalProfile.Current.ModifyStats(s => s.slaps++, false);
        }

        [Rpc(SendTo.Server)]
        void BashRpc(NetworkObjectReference target, bool hasTarget, Vector3 point, Vector3 dir, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId || m_Controller.IsGhost) return;
            if (m_Controller.Ragdoll != null && m_Controller.Ragdoll.IsDown) return;
            var b = GameBalance.Current;
            if (Time.time - m_ServerLastBash < b.bashCooldown * 0.75f) return; // gecikme payı
            m_ServerLastBash = Time.time;
            dir = FenerUtil.Flat(dir); dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
            PlayerController victim = null; bool landed = false;
            if (hasTarget)
            {
                var go = HitResolver.Resolve(target);
                if (go != null && go != gameObject)
                {
                    Vector3 to = FenerUtil.Flat(go.transform.position - transform.position);
                    float dist = to.magnitude, ang = dist > 0.01f ? Vector3.Angle(dir, to) : 0f;
                    bool inReach = dist <= b.bashRange + 1.5f && (ang <= b.bashMaxAngle || dist < 1f);
                    if (inReach)
                    {
                        var pc = go.GetComponentInParent<PlayerController>();
                        if (pc != null)
                        {
                            if (!pc.IsGhost && pc != m_Controller && pc.Ragdoll != null)
                            {
                                pc.Ragdoll.KnockdownServer(dir * b.bashPlayerForce + Vector3.up * 3.2f, b.bashKnockdownSeconds);
                                victim = pc; landed = true;
                                var nm = Fener.Gameplay.NightManager.Instance;
                                if (nm != null) nm.RecordBashServer(OwnerClientId);
                            }
                        }
                        else
                        {
                            var info = new HitInfo { point = point, direction = (dir + Vector3.up * 0.35f).normalized, force = b.bashImpulse, attackerClientId = OwnerClientId, kind = HitKind.Kick };
                            landed = HitResolver.ApplyServer(go, info, 0f, false);
                        }
                    }
                }
            }
            if (landed)
            {
                Vector3 at = victim != null ? victim.transform.position + Vector3.up * 1.2f : point;
                Sfx.PlayNet(Sfx.Slap, at);
                if (victim != null) Sfx.PlayNet("oof", at);
            }
            else if (UnityEngine.Random.value < b.bashMissFallChance && m_Controller.Ragdoll != null)
                m_Controller.Ragdoll.KnockdownServer(dir * 0.6f + Vector3.up * 1.0f, b.bashMissFallSeconds); // tökezledi ([OMUZ v2] yerinde; eskisi 2.2 m/sn ileri fırlatıyordu)
            BashFxRpc(victim != null ? new NetworkObjectReference(victim.NetworkObject) : default, victim != null, landed);
            Debug.Log($"[FENER] Omuz: {m_Controller.Nickname} → {(victim != null ? victim.Nickname : (landed ? "nesne" : "boşluk"))}");
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BashFxRpc(NetworkObjectReference victimRef, bool hasVictim, bool landed)
        {
            if (!IsOwner && m_Controller.Emotes != null) m_Controller.Emotes.PlaySlapLocal();
            PlayerController victim = null;
            if (hasVictim && victimRef.TryGet(out NetworkObject vno) && vno != null) victim = vno.GetComponent<PlayerController>();
            if (victim != null)
            {
                Fener.Visual.ParticlePresets.SpawnDizzyStars(victim.transform, GameBalance.Current.bashKnockdownSeconds + 0.6f);
                if (victim.IsOwner && victim.Look != null) victim.Look.AddShake(0.6f); // [OMUZ v2] küçük sarsıntı
            }
            if (IsOwner && m_Controller.Look != null) m_Controller.Look.AddShake(landed ? 0.25f : 0.1f);
            try { OnAnyBash?.Invoke(m_Controller, victim); } catch (Exception e) { Debug.LogException(e); }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void SlapFxRpc()
        {
            if (!IsOwner && m_Controller.Emotes != null) m_Controller.Emotes.PlaySlapLocal();
            OnAnySlap?.Invoke(m_Controller);
        }

        [Rpc(SendTo.Server)]
        void DropToolRpc(int slot, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            var t = GetTool(slot);
            if (t == null) return;
            Vector3 fwd = m_Controller.Look != null ? m_Controller.Look.LookDirection : transform.forward;
            Vector3 pos = transform.position + Vector3.up * (m_Controller.EyeHeight - 0.3f) + FenerUtil.Flat(fwd).normalized * 0.6f;
            t.DropServer(pos, Quaternion.LookRotation(FenerUtil.Flat(fwd).sqrMagnitude > 0.01f ? FenerUtil.Flat(fwd) : Vector3.forward), fwd * 2.5f);
            Sfx.PlayNet(Sfx.Drop, pos);
        }

        [Rpc(SendTo.Owner)]
        void AutoSelectRpc(int slot)
        {
            if (m_Selected.Value < 0 || IsSlotEmpty(m_Selected.Value)) Select(slot);
        }

        // ---------------------------------------------------------------- sunucu API
        /// <summary>SUNUCU: aleti envantere ekle. Boş slot yoksa veya alet başkasındaysa false.</summary>
        public bool TryAddServer(ToolItem t)
        {
            if (!IsServer || t == null || !t.IsSpawned || t.IsHeld || !t.CanPickup || m_Controller.IsGhost) return false;
            int free = -1;
            for (int i = 0; i < SlotCount; i++) if (IsSlotEmpty(i)) { free = i; break; } // [CEP] küçük eşya yığınlı yuvalar dolu sayılır
            if (free < 0) return false;
            SlotVar(free).Value = t.NetworkObjectId;
            t.SetHolderServer(OwnerClientId);
            AutoSelectRpc(free);
            Sfx.PlayNet(Sfx.Grab, t.transform.position);
            return true;
        }

        /// <summary>SUNUCU: aleti slotundan çıkarır (bırakmaz). ToolItem.DropServer kullanır.</summary>
        internal void ClearSlotOfServer(ToolItem t)
        {
            if (!IsServer || t == null) return;
            for (int i = 0; i < SlotCount; i++) if (SlotVar(i).Value == t.NetworkObjectId) SlotVar(i).Value = 0;
        }

        /// <summary>SUNUCU: tüm aletleri oyuncunun etrafına bırak (hayalet olma, ayrılma).</summary>
        public void DropAllServer()
        {
            if (!IsServer) return;
            for (int i = 0; i < SlotCount; i++)
            {
                var t = GetTool(i);
                if (t == null) { if (IsSpawned) SlotVar(i).Value = 0; continue; }
                Vector3 off = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.5f;
                Vector3 pos = transform.position + Vector3.up * 1f + off;
                t.DropServer(pos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f), off * 2f + Vector3.up * 1.5f);
            }
            DropPocketServer(); // [CEP] küçük eşyalar da dünyaya döner
        }

        void LateUpdate()
        {
            if (!IsServer || !IsSpawned) return;
            // Despawn olmuş aletlerin slotlarını temizle
            for (int i = 0; i < SlotCount; i++)
            {
                var v = SlotVar(i);
                if (v.Value != 0 && GetTool(i) == null) v.Value = 0;
            }
            PocketServerTick();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OnAnySlap = null; }
    }
}
