// [M2] Kurulum parça sandığı: StationManager.BuyPartServer doğurur (ambar kapısının kuzeyi, StationAnchors.KitCrateSpots).
// [GDD 2b parça parça satın alma] Her sipariş = TEK parçalı küçük sandık (kök %72 ölçek). Çok parçalı (büyük) sandık yalnız
// test/hata ayıklama (-stationkit, StationManager.DebugSpawnMissingPartsServer) içindir.
// [E] → kapak açılır (yerel X +110°), parça(lar) sandığın önüne fırlar. Açılmamış sandık sezon boyu kalır;
// açılmış sandık ertesi kulübe evresinde kaldırılır. Sezon sıfırlanınca silinir.
// İçerik herkeste görünür (m_Contents: parça türü baytları rakam olarak) → istemci dükkânı "bekleyen parça" sayabilir.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class KitCrate : NetworkBehaviour, IInteractable
    {
        static readonly List<KitCrate> s_All = new List<KitCrate>();
        public static IReadOnlyList<KitCrate> All => s_All;

        const float SmallScale = 0.72f;

        [Tooltip("Kapak (menteşe arkada; açık = localRotation X +110)")]
        [SerializeField] Transform lid;
        [Tooltip("Parçaların çıktığı nokta (boşsa kök)")]
        [SerializeField] Transform partsAnchor;

        readonly NetworkVariable<FixedString32Bytes> m_Kit = new NetworkVariable<FixedString32Bytes>();
        readonly NetworkVariable<FixedString32Bytes> m_Contents = new NetworkVariable<FixedString32Bytes>();
        readonly NetworkVariable<bool> m_Opened = new NetworkVariable<bool>(false);
        Quaternion m_LidClosed = Quaternion.identity;
        Vector3 m_BaseScale = Vector3.one;
        float m_LidT;

        /// <summary>Hangi kuruluma ait (StationCatalog id).</summary>
        public string KitId => m_Kit.Value.ToString();
        public bool IsOpened => m_Opened.Value;

        /// <summary>Herkeste: sipariş içeriği (açıldıktan sonra da kalır; bekleyen sayımı için CountOf kullan).</summary>
        public List<StationPart> Contents
        {
            get
            {
                var l = new List<StationPart>();
                string s = m_Contents.Value.ToString();
                foreach (char ch in s) if (ch >= '1' && ch <= '9') l.Add((StationPart)(ch - '0'));
                return l;
            }
        }
        /// <summary>Herkeste: açılmamış sandıkta bu türden kaç parça var.</summary>
        public int CountOf(StationPart p)
        {
            if (IsOpened) return 0;
            int n = 0; char want = (char)('0' + (int)p);
            foreach (char ch in m_Contents.Value.ToString()) if (ch == want) n++;
            return n;
        }

        void Awake() { if (lid != null) m_LidClosed = lid.localRotation; m_BaseScale = transform.localScale; }
        void OnEnable() { if (!s_All.Contains(this)) s_All.Add(this); }
        void OnDisable() { s_All.Remove(this); }

        public override void OnNetworkSpawn()
        {
            m_LidT = m_Opened.Value ? 1f : 0f; ApplyLid();
            m_Contents.OnValueChanged += OnContentsChanged;
            ApplySize();
        }
        public override void OnNetworkDespawn() { m_Contents.OnValueChanged -= OnContentsChanged; }

        void OnContentsChanged(FixedString32Bytes a, FixedString32Bytes b) => ApplySize();

        // tek parçalı sipariş sandığı küçük
        bool m_SizeSet;
        void ApplySize()
        {
            if (m_SizeSet) return;
            int n = m_Contents.Value.Length;
            if (n == 0) return;
            m_SizeSet = true;
            transform.localScale = m_BaseScale * (n == 1 ? SmallScale : 1f);
        }

        /// <summary>SUNUCU: içerik (doğduktan hemen sonra).</summary>
        public void SetupServer(string kitId, List<StationPart> parts)
        {
            if (!IsServer) return;
            m_Kit.Value = new FixedString32Bytes(kitId);
            var sb = new System.Text.StringBuilder();
            foreach (var p in parts) if (sb.Length < 28) sb.Append((char)('0' + (int)p));
            m_Contents.Value = new FixedString32Bytes(sb.ToString());
            ApplySize();
        }

        /// <summary>SUNUCU: aç ve parçaları çıkar. Çıkan parça ağ nesnelerini döndürür.</summary>
        public List<NetworkObject> OpenServer()
        {
            var made = new List<NetworkObject>();
            if (!IsServer || m_Opened.Value) return made;
            var parts = Contents;
            m_Opened.Value = true;
            var pf = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            Vector3 c = partsAnchor != null ? partsAnchor.position : transform.position + Vector3.up * 0.3f;
            // sandığın önü (yerel -Z) yönünde, borular yanal eksende yan yana; üst üste doğmasın diye aralıklı
            Vector3 fwd = -transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            for (int i = 0; i < parts.Count; i++)
            {
                var prefab = pf != null ? pf.PartPrefab(parts[i]) : null;
                if (prefab == null) { Debug.LogWarning("[FENER] Sandık parçası prefab'ı yok: " + parts[i]); continue; }
                Vector3 p = c + fwd * (1.1f + 0.55f * i) + Vector3.up * 0.35f;
                var rot = Quaternion.LookRotation(side, Vector3.up); // boru ekseni (yerel Z) yanal
                var no = SpawnDirector.SpawnNetworkPrefab(prefab, p, rot);
                if (no != null)
                {
                    made.Add(no);
                    var rb = no.GetComponent<Rigidbody>();
                    if (rb != null) rb.AddForce(Vector3.up * 1.6f + fwd * 0.6f, ForceMode.VelocityChange);
                }
            }
            Sfx.PlayNet("door_creak", transform.position + Vector3.up * 0.6f);
            Sfx.PlayNet(Sfx.ImpactWood, transform.position + Vector3.up * 0.6f);
            Debug.Log($"[FENER] Parça sandığı açıldı: {KitId}, {made.Count} parça çıktı");
            return made;
        }

        public void DespawnServer()
        {
            if (!IsServer || !IsSpawned) return;
            try { NetworkObject.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Sandık despawn: " + e.Message); }
        }

        // ---------------------------------------------------------------- IInteractable
        string LabelName()
        {
            var parts = Contents;
            return parts.Count == 1 ? StationCatalog.PartName(parts[0]) : StationCatalog.Name(KitId);
        }

        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            return IsOpened ? Loc.F("st.crate.empty", StationCatalog.Name(KitId)) : Loc.F("st.crate.open", LabelName());
        }
        public bool CanInteract(PlayerController viewer) => viewer != null && !viewer.IsGhost && !IsOpened;
        public float HoldDuration => 0f;
        public void OnInteractServer(ulong clientId) { if (IsServer && !IsOpened) OpenServer(); }

        // ---------------------------------------------------------------- görsel
        void Update()
        {
            float target = IsSpawned && m_Opened.Value ? 1f : 0f;
            if (Mathf.Approximately(m_LidT, target)) return;
            m_LidT = Mathf.MoveTowards(m_LidT, target, Time.deltaTime / 0.45f);
            ApplyLid();
        }

        void ApplyLid()
        {
            if (lid == null) return;
            float e = 1f - (1f - m_LidT) * (1f - m_LidT);
            lid.localRotation = m_LidClosed * Quaternion.Euler(110f * e, 0f, 0f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
