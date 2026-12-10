// Gece değiştiricisi oylaması: başarılı gecenin sonunda 8'den rastgele 3 öneri; oyuncular kulübedeki 3 panoya dokunarak oy verir
// (veya host UI'dan seçer). Vardiya çanı çalınınca en çok oy alan (eşitlikte rastgele, oy yoksa rastgele) o gece için uygulanır.
using System.Collections.Generic;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class ModifierSystem : NetworkBehaviour
    {
        public static ModifierSystem Instance { get; private set; }

        [Tooltip("Bir önceki gecenin değiştiricisi tekrar önerilmesin")]
        [SerializeField] bool avoidRepeat = true;

        readonly NetworkVariable<bool> m_HasOffer = new NetworkVariable<bool>(false);
        readonly NetworkVariable<ModifierType> m_Offer0 = new NetworkVariable<ModifierType>(ModifierType.None);
        readonly NetworkVariable<ModifierType> m_Offer1 = new NetworkVariable<ModifierType>(ModifierType.None);
        readonly NetworkVariable<ModifierType> m_Offer2 = new NetworkVariable<ModifierType>(ModifierType.None);
        readonly NetworkVariable<int> m_Votes0 = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Votes1 = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Votes2 = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_HostPick = new NetworkVariable<int>(-1);
        NetworkList<ulong> m_VoteKeys;
        NetworkList<int> m_VoteValues;
        ModifierType m_LastUsed = ModifierType.None;

        /// <summary>Oylanacak öneri var mı?</summary>
        public bool HasOffer => m_HasOffer.Value;
        public ModifierType GetOffer(int i) => i == 0 ? m_Offer0.Value : i == 1 ? m_Offer1.Value : i == 2 ? m_Offer2.Value : ModifierType.None;
        public int GetVotes(int i) => i == 0 ? m_Votes0.Value : i == 1 ? m_Votes1.Value : i == 2 ? m_Votes2.Value : 0;
        /// <summary>Host'un zorla seçtiği öneri (-1 = yok).</summary>
        public int HostPick => m_HostPick.Value;
        /// <summary>Bu oyuncunun oyu (-1 = vermedi).</summary>
        public int GetVoteOf(ulong clientId)
        {
            if (m_VoteKeys == null || !IsSpawned) return -1;
            for (int i = 0; i < m_VoteKeys.Count; i++) if (m_VoteKeys[i] == clientId) return i < m_VoteValues.Count ? m_VoteValues[i] : -1;
            return -1;
        }
        /// <summary>Şu an önde olan öneri indeksi (-1 = öneri yok).</summary>
        public int LeadingIndex
        {
            get
            {
                if (!HasOffer) return -1;
                if (m_HostPick.Value >= 0) return m_HostPick.Value;
                int best = 0;
                for (int i = 1; i < 3; i++) if (GetVotes(i) > GetVotes(best)) best = i;
                return best;
            }
        }

        void Awake()
        {
            Instance = this;
            m_VoteKeys = new NetworkList<ulong>();
            m_VoteValues = new NetworkList<int>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_HasOffer.OnValueChanged += Changed;
            m_Votes0.OnValueChanged += ChangedI; m_Votes1.OnValueChanged += ChangedI; m_Votes2.OnValueChanged += ChangedI;
            m_HostPick.OnValueChanged += ChangedI;
            m_Offer0.OnValueChanged += ChangedM;
            if (IsServer) NightManager.OnNightEndedServer += HandleNightEnded;
        }

        public override void OnNetworkDespawn()
        {
            m_HasOffer.OnValueChanged -= Changed;
            m_Votes0.OnValueChanged -= ChangedI; m_Votes1.OnValueChanged -= ChangedI; m_Votes2.OnValueChanged -= ChangedI;
            m_HostPick.OnValueChanged -= ChangedI;
            m_Offer0.OnValueChanged -= ChangedM;
            NightManager.OnNightEndedServer -= HandleNightEnded;
        }

        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        void Changed(bool a, bool b) => GameplayEvents.RaiseModifierVoteChanged();
        void ChangedI(int a, int b) => GameplayEvents.RaiseModifierVoteChanged();
        void ChangedM(ModifierType a, ModifierType b) => GameplayEvents.RaiseModifierVoteChanged();

        void HandleNightEnded(bool successAndContinues)
        {
            if (!IsServer) return;
            if (successAndContinues) OfferServer();
            else ClearServer();
        }

        /// <summary>SUNUCU: 3 farklı rastgele değiştirici öner.</summary>
        public void OfferServer()
        {
            if (!IsServer) return;
            var pool = new List<ModifierType>();
            for (int i = 1; i <= ModifierCatalog.Count; i++)
            {
                var m = (ModifierType)i;
                if (avoidRepeat && m == m_LastUsed) continue;
                pool.Add(m);
            }
            for (int i = pool.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var t = pool[i]; pool[i] = pool[j]; pool[j] = t; }
            ClearVotes();
            m_Offer0.Value = pool[0]; m_Offer1.Value = pool[1]; m_Offer2.Value = pool[2];
            m_HasOffer.Value = true;
        }

        /// <summary>SUNUCU: öneriyi kaldır.</summary>
        public void ClearServer()
        {
            if (!IsServer) return;
            ClearVotes();
            m_HasOffer.Value = false;
            m_Offer0.Value = m_Offer1.Value = m_Offer2.Value = ModifierType.None;
        }

        void ClearVotes()
        {
            m_VoteKeys.Clear(); m_VoteValues.Clear();
            m_Votes0.Value = m_Votes1.Value = m_Votes2.Value = 0;
            m_HostPick.Value = -1;
        }

        /// <summary>SUNUCU: oy ver (aynı oyuncu tekrar oy verirse oyu değişir).</summary>
        public bool VoteServer(ulong clientId, int index)
        {
            if (!IsServer || !HasOffer || index < 0 || index > 2) return false;
            var nm = NightManager.Instance;
            if (nm != null && nm.Phase != GamePhase.Hub && nm.Phase != GamePhase.Results) return false;
            int at = -1;
            for (int i = 0; i < m_VoteKeys.Count; i++) if (m_VoteKeys[i] == clientId) { at = i; break; }
            if (at >= 0) m_VoteValues[at] = index;
            else { m_VoteKeys.Add(clientId); m_VoteValues.Add(index); }
            RecountVotes();
            return true;
        }

        void RecountVotes()
        {
            int a = 0, b = 0, c = 0;
            for (int i = 0; i < m_VoteValues.Count; i++)
            {
                if (!NetworkManager.ConnectedClients.ContainsKey(m_VoteKeys[i])) continue;
                switch (m_VoteValues[i]) { case 0: a++; break; case 1: b++; break; case 2: c++; break; }
            }
            m_Votes0.Value = a; m_Votes1.Value = b; m_Votes2.Value = c;
        }

        /// <summary>İstemci: oy ver (UI veya pano).</summary>
        public void RequestVote(int index) { if (IsSpawned) VoteRpc(index); }

        [Rpc(SendTo.Server)]
        void VoteRpc(int index, RpcParams rp = default)
        {
            if (VoteServer(rp.Receive.SenderClientId, index)) Sfx.PlayNet("modifier_select", transform.position);
        }

        /// <summary>Host (UI): öneriyi zorla seç (-1 = oylamaya bırak).</summary>
        public void RequestHostPick(int index) { if (IsSpawned) HostPickRpc(index); }

        [Rpc(SendTo.Server)]
        void HostPickRpc(int index, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != NetworkManager.ServerClientId || !HasOffer) return;
            m_HostPick.Value = Mathf.Clamp(index, -1, 2);
        }

        /// <summary>SUNUCU: gece başlarken seçimi sonuçlandır ve öneriyi temizle.</summary>
        public ModifierType ResolveChosenServer()
        {
            if (!IsServer || !HasOffer) { m_LastUsed = ModifierType.None; return ModifierType.None; }
            RecountVotes();
            int pick = m_HostPick.Value;
            if (pick < 0)
            {
                int max = Mathf.Max(m_Votes0.Value, Mathf.Max(m_Votes1.Value, m_Votes2.Value));
                var tied = new List<int>();
                for (int i = 0; i < 3; i++) if (GetVotes(i) == max) tied.Add(i);
                pick = tied[Random.Range(0, tied.Count)];
            }
            var chosen = GetOffer(pick);
            m_LastUsed = chosen;
            ClearServer();
            return chosen;
        }
    }
}
