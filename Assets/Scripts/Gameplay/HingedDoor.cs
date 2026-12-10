// [Kapılar] Menteşeli bina kapısı: [E] ile aç/kapat, oyuncudan UZAĞA doğru açılır, sunucu yetkili (NetworkVariable; geç
// katılan doğru durumu alır). Kanat dönerken önünde oyuncu/eşya varsa durur (itmez, duvara sıkıştırmaz).
// Kulübe dış kapısı (hubLock): gece başlamadan (Vardiya Çanı çalınmadan) ve şafaktan sonra kilitli + kapalı; gece başlayınca
// kendiliğinden açılır. Gece tüm kapılar serbest; düşman (Enemy katmanı) yaklaşınca kapalı kapı kendiliğinden açılır.
// Kanat: 'leaf' alt nesnesi menteşe ekseninde (yerel Y) döner; kapalıyken yerel +X boyunca uzanır.
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class HingedDoor : NetworkBehaviour, IInteractable
    {
        static readonly List<HingedDoor> s_All = new List<HingedDoor>();
        public static IReadOnlyList<HingedDoor> All => s_All;
        /// <summary>Kulübe dış kapısı (hubLock'lu ilk kapı).</summary>
        public static HingedDoor CabinDoor { get { foreach (var d in s_All) if (d != null && d.hubLock) return d; return null; } }
        /// <summary>Otomatik test: kulübe evresinde kilidi kaldırır (bot kulübeden çıkıp oturak testini yapabilsin). Yalnız sunucuda anlamlı.</summary>
        public static bool DebugBypassHubLock;

        [SerializeField] Transform leaf;
        [Tooltip("Kanat genişliği / yüksekliği / kalınlığı (m) — süpürme kontrolü için")]
        [SerializeField] Vector3 leafSize = new Vector3(1.25f, 2.15f, 0.06f);
        [SerializeField] float openAngle = 92f;
        [SerializeField] float swingSpeed = 150f;
        [Tooltip("Gece başlayınca / düşman gelince açılma yönü (+1: yerel -Z'ye, -1: yerel +Z'ye)")]
        [SerializeField] int autoOpenSign = 1;
        [Tooltip("Kulübe dış kapısı: kulübe evresinde kilitli")]
        [SerializeField] bool hubLock;
        [Tooltip("Kulübe evresinde (kilitsiz kapılar) başlangıçta açık dursun")]
        [SerializeField] bool startOpen = true;

        readonly NetworkVariable<sbyte> m_State = new NetworkVariable<sbyte>(0);
        float m_Angle;
        bool m_Moving;
        GamePhase m_LastPhase = (GamePhase)255;
        float m_NextEnemyCheck;
        static readonly Collider[] s_Hits = new Collider[8];
        const int BlockMask = (1 << Layers.Player) | (1 << Layers.Item) | (1 << Layers.Enemy);

        public bool IsOpen => m_State.Value != 0;
        public bool HubLock => hubLock;
        /// <summary>Kanadın KAPALI konumdaki orta noktası (dünya; otomatik test [E] ile bakmak için).</summary>
        public Vector3 ClosedLeafCenter => transform.position + transform.right * (leafSize.x * 0.5f) + Vector3.up * Mathf.Min(1.2f, leafSize.y * 0.5f);
        public bool Locked
        {
            get
            {
                if (!hubLock || DebugBypassHubLock) return false;
                if (PlaygroundDirector.Active) return false; // [v0.15.1 PLAYGROUND] gündüz de kulübe kapısı kilitlenmez
                if (CabinTutorial.IsRunning) return false; // [QA 0.15.1] eğitim avluya çıkarıyor: eğitim sürerken kapı açık
                var nm = NightManager.Instance;
                return nm != null && nm.Phase != GamePhase.Night;
            }
        }

        void OnEnable() { if (!s_All.Contains(this)) s_All.Add(this); }
        void OnDisable() { s_All.Remove(this); }

        public override void OnNetworkSpawn()
        {
            m_State.OnValueChanged += OnStateChanged;
            if (IsServer && !hubLock && startOpen) m_State.Value = (sbyte)autoOpenSign;
            m_Angle = m_State.Value * openAngle; // geç katılan: anında doğru açı
            Apply();
        }

        public override void OnNetworkDespawn() { m_State.OnValueChanged -= OnStateChanged; }

        void OnStateChanged(sbyte prev, sbyte cur)
        {
            m_Moving = true;
            Sfx.Play("door_creak", HingePos + Vector3.up * 1.2f, cur != 0 ? 1f : 0.7f, cur != 0 ? 1f : 1.12f);
        }

        Vector3 HingePos => leaf != null ? leaf.position : transform.position;

        // ------------------------------------------------------------------ etkileşim
        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null) return "";
            if (Locked) return Loc.T("door.locked");
            return Loc.T(IsOpen ? "door.close" : "door.open");
        }

        public bool CanInteract(PlayerController viewer) => viewer != null && !Locked;
        public float HoldDuration => 0f;

        public void OnInteractServer(ulong clientId)
        {
            if (Locked) return;
            if (IsOpen) { m_State.Value = 0; return; }
            var p = PlayerController.Get(clientId);
            m_State.Value = (sbyte)(p != null ? AwaySign(p.transform.position) : autoOpenSign);
        }

        /// <summary>Kapı, bu noktadan UZAĞA açılacak yön (+1 = kanat yerel -Z'ye döner).</summary>
        int AwaySign(Vector3 from)
        {
            float d = Vector3.Dot(from - HingePos, transform.forward);
            return d >= 0f ? 1 : -1;
        }

        // ------------------------------------------------------------------ sunucu: evre + düşman
        void ServerTick()
        {
            var nm = NightManager.Instance;
            if (nm != null && nm.Phase != m_LastPhase)
            {
                var ph = nm.Phase;
                m_LastPhase = ph;
                if (ph == GamePhase.Night) { if (!IsOpen) m_State.Value = (sbyte)autoOpenSign; }
                else if (hubLock && !DebugBypassHubLock && ph == GamePhase.Hub && IsOpen) m_State.Value = 0;
            }
            if (hubLock && Locked && IsOpen) m_State.Value = 0; // kilitliyken açık kalamaz

            if (!IsOpen && !Locked && Time.time >= m_NextEnemyCheck)
            {
                m_NextEnemyCheck = Time.time + 0.3f;
                Vector3 c = HingePos + transform.right * (leafSize.x * 0.5f) + Vector3.up * 0.8f;
                int n = Physics.OverlapSphereNonAlloc(c, 1.8f, s_Hits, 1 << Layers.Enemy, QueryTriggerInteraction.Ignore);
                if (n > 0) m_State.Value = (sbyte)AwaySign(s_Hits[0].transform.position);
            }
        }

        // ------------------------------------------------------------------ kanat
        void Update()
        {
            if (IsSpawned && IsServer) ServerTick();
            if (leaf == null) return;
            float target = m_State.Value * openAngle;
            if (Mathf.Approximately(m_Angle, target)) { if (m_Moving) { m_Moving = false; if (target == 0f) Sfx.Play("door_thump", HingePos + Vector3.up * 1.2f); } return; }
            float next = Mathf.MoveTowards(m_Angle, target, swingSpeed * Time.deltaTime);
            if (Blocked(next)) return; // önünde oyuncu/eşya: itme, bekle
            m_Angle = next;
            Apply();
        }

        void Apply() { if (leaf != null) leaf.localRotation = Quaternion.Euler(0f, m_Angle, 0f); }

        bool Blocked(float angle)
        {
            Quaternion rot = transform.rotation * Quaternion.Euler(0f, angle, 0f);
            Vector3 c = HingePos + rot * new Vector3(leafSize.x * 0.5f + 0.04f, leafSize.y * 0.5f, 0f);
            Vector3 half = new Vector3(leafSize.x * 0.5f - 0.06f, leafSize.y * 0.5f - 0.08f, leafSize.z * 0.5f + 0.02f);
            int n = Physics.OverlapBoxNonAlloc(c, half, s_Hits, rot, BlockMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (s_Hits[i] != null && !s_Hits[i].transform.IsChildOf(transform)) return true;
            return false;
        }
    }
}
