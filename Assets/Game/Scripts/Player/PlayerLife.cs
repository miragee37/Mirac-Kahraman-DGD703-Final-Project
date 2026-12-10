// Canlı / hayalet durumu (GDD 3 Hayalet modu): KnockOutServer → hayalet olur, yere taşınabilir beden (ceset) bırakır, eşyaları düşer.
// ReviveServer(pos) → dirilir, beden kaybolur. Görsel kökleri (canlı/hayalet) tüm istemcilerde değiştirilir.
using System;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerLife : NetworkBehaviour
    {
        /// <summary>SUNUCU: oyuncu bayıldı → hayalet (oyuncu, sebep).</summary>
        public static event Action<PlayerController, string> OnKnockedOutServer;
        /// <summary>SUNUCU: oyuncu dirildi.</summary>
        public static event Action<PlayerController> OnRevivedServer;
        /// <summary>Tüm istemcilerde: (oyuncu, hayalet mi).</summary>
        public static event Action<PlayerController, bool> OnLifeStateChanged;

        [Tooltip("Bayılınca yerde kalan taşınabilir beden prefab'ı (NetworkObject + Grabbable + PlayerCorpse). İsteğe bağlı.")]
        [SerializeField] NetworkObject corpsePrefab;
        [Tooltip("Canlıyken görünen görsel kök (gövde, eller, şapka...)")]
        [SerializeField] GameObject aliveVisualRoot;
        [Tooltip("Hayaletken görünen görsel kök (ruh: kafa + şapka + kuyruk)")]
        [SerializeField] GameObject ghostVisualRoot;

        PlayerController m_Controller;
        NetworkObject m_Corpse;

        public bool IsGhost => m_Controller.IsGhost;
        public bool IsAlive => !m_Controller.IsGhost;
        /// <summary>SUNUCU: bu oyuncunun yerdeki bedeni.</summary>
        public NetworkObject Corpse => m_Corpse;
        public GameObject AliveVisualRoot => aliveVisualRoot;
        public GameObject GhostVisualRoot => ghostVisualRoot;

        public static int AliveCount { get { int n = 0; foreach (var p in PlayerController.All) if (p != null && !p.IsGhost) n++; return n; } }
        public static int GhostCount { get { int n = 0; foreach (var p in PlayerController.All) if (p != null && p.IsGhost) n++; return n; } }
        /// <summary>En az bir oyuncu var ve hepsi hayalet mi?</summary>
        public static bool AllGhosts => PlayerController.All.Count > 0 && AliveCount == 0;

        void Awake() { m_Controller = GetComponent<PlayerController>(); }

        public override void OnNetworkSpawn()
        {
            m_Controller.OnGhostChanged += HandleGhostChanged;
            ApplyVisuals(m_Controller.IsGhost);
        }

        public override void OnNetworkDespawn()
        {
            m_Controller.OnGhostChanged -= HandleGhostChanged;
            if (IsServer) DespawnCorpse();
        }

        void HandleGhostChanged(bool ghost)
        {
            ApplyVisuals(ghost);
            if (IsOwner)
            {
                if (m_Controller.Ragdoll != null) m_Controller.Ragdoll.ForceRecover();
                if (ghost) m_Controller.AddVelocityLocal(Vector3.up * 3f);
            }
            OnLifeStateChanged?.Invoke(m_Controller, ghost);
        }

        void ApplyVisuals(bool ghost)
        {
            if (aliveVisualRoot != null) aliveVisualRoot.SetActive(!ghost);
            if (ghostVisualRoot != null) ghostVisualRoot.SetActive(ghost);
        }

        /// <summary>SUNUCU: oyuncuyu bayılt → hayalet.</summary>
        public void KnockOutServer(string cause = "")
        {
            if (!IsServer || !IsSpawned || m_Controller.IsGhost) return;
            if (m_Controller.Carry != null) m_Controller.Carry.ForceDropServer();
            if (m_Controller.Inventory != null) m_Controller.Inventory.DropAllServer();
            SpawnCorpse();
            m_Controller.SetGhostServer(true);
            Sfx.PlayNet(Sfx.GhostWhoosh, transform.position + Vector3.up);
            KnockedOutRpc(cause ?? "");
            try { OnKnockedOutServer?.Invoke(m_Controller, cause ?? ""); } catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>SUNUCU: hayaleti dirilt ve verilen konuma ışınla.</summary>
        public void ReviveServer(Vector3 position) => ReviveServer(position, transform.rotation);

        public void ReviveServer(Vector3 position, Quaternion rotation)
        {
            if (!IsServer || !IsSpawned || !m_Controller.IsGhost) return;
            DespawnCorpse();
            m_Controller.SetGhostServer(false);
            m_Controller.TeleportServer(position, rotation);
            Sfx.PlayNet(Sfx.Revive, position + Vector3.up);
            try { OnRevivedServer?.Invoke(m_Controller); } catch (Exception e) { Debug.LogException(e); }
        }

        [Rpc(SendTo.Owner)]
        void KnockedOutRpc(string cause)
        {
            LocalProfile.Current.ModifyStats(s => s.knockouts++, false);
        }

        void SpawnCorpse()
        {
            if (corpsePrefab == null) return;
            DespawnCorpse();
            Vector3 pos = transform.position + Vector3.up * 0.5f;
            Quaternion rot = Quaternion.Euler(-75f, transform.eulerAngles.y, 0f);
            var no = Instantiate(corpsePrefab, pos, rot);
            var pc = no.GetComponent<PlayerCorpse>();
            if (pc != null) pc.Setup(OwnerClientId, m_Controller.ColorIndex, m_Controller.HatIndex, m_Controller.Nickname);
            no.Spawn(true);
            var rb = no.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic) rb.AddForce(m_Controller.Velocity * 0.5f + transform.forward * 1.5f, ForceMode.VelocityChange);
            m_Corpse = no;
        }

        void DespawnCorpse()
        {
            if (m_Corpse != null && m_Corpse.IsSpawned)
            {
                var g = m_Corpse.GetComponent<Fener.Items.Grabbable>();
                if (g != null) g.ReleaseAllServer();
                m_Corpse.Despawn(true);
            }
            m_Corpse = null;
        }
    }
}
