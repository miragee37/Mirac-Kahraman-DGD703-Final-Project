// Bayılan oyuncunun yerde kalan, taşınabilir bedeni (komik!). Sahibinin rengini ve şapkasını taşır; dirilince kaybolur.
// Prefab: NetworkObject + Rigidbody + NetworkTransform + NetworkRigidbody + Grabbable + bu bileşen.
using Fener.Items;
using Unity.Collections;
using Unity.Netcode;
using Fener.Core;
using UnityEngine;

namespace Fener.Player
{
    public class PlayerCorpse : NetworkBehaviour, IItemDescriber
    {
        [Tooltip("Renk uygulanacak renderer'lar (tulum)")]
        [SerializeField] Renderer[] bodyRenderers;
        [Tooltip("Şapka nesneleri (PlayerCosmetics ile aynı sırada, 8 adet)")]
        [SerializeField] GameObject[] hats;

        readonly NetworkVariable<ulong> m_OwnerClient = new NetworkVariable<ulong>(ulong.MaxValue);
        readonly NetworkVariable<int> m_Color = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Hat = new NetworkVariable<int>(-1);
        readonly NetworkVariable<FixedString64Bytes> m_Nick = new NetworkVariable<FixedString64Bytes>();

        ulong m_PendingOwner = ulong.MaxValue; int m_PendingColor, m_PendingHat = -1; string m_PendingNick;
        bool m_HasPending;

        public ulong PlayerClientId => m_OwnerClient.Value;
        public string Nickname => m_Nick.Value.ToString();

        /// <summary>SUNUCU: Spawn'dan önce çağrılır (PlayerLife).</summary>
        public void Setup(ulong ownerClientId, int colorIndex, int hatIndex, string nickname)
        {
            m_PendingOwner = ownerClientId; m_PendingColor = colorIndex; m_PendingHat = hatIndex; m_PendingNick = nickname ?? "";
            m_HasPending = true;
            if (IsSpawned && IsServer) ApplyPending();
        }

        void ApplyPending()
        {
            m_OwnerClient.Value = m_PendingOwner;
            m_Color.Value = m_PendingColor;
            m_Hat.Value = m_PendingHat;
            string n = m_PendingNick;
            while (System.Text.Encoding.UTF8.GetByteCount(n) > 60 && n.Length > 1) n = n.Substring(0, n.Length - 1);
            m_Nick.Value = new FixedString64Bytes(n);
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer && m_HasPending) ApplyPending();
            m_Color.OnValueChanged += (a, b) => Apply();
            m_Hat.OnValueChanged += (a, b) => Apply();
            Apply();
            var g = GetComponent<Grabbable>();
            if (g != null && !string.IsNullOrEmpty(Nickname)) g.DisplayName = "Beden";
        }

        void Apply()
        {
            PlayerCosmetics.ApplyColor(bodyRenderers, m_Color.Value);
            PlayerCosmetics.ApplyHat(hats, m_Hat.Value);
        }

        public string DescribeForPrompt() => string.IsNullOrEmpty(Nickname) ? "" : $"({Nickname})";
    }
}
