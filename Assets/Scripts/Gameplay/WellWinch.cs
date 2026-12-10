// [TELGRAF+OMUZ] Kuyu Kovası telgrafı: kuyunun çıkrığı. Gereken sayıda bekçi aynı anda [E basılı tut] → kova yavaşça çıkar;
// bırakan olursa ilerleme yavaşça geri kayar. Bitince kovadan bir değerli eşya fırlar, telgraf tamamlanır. SUNUCU yetkili.
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class WellWinch : NetworkBehaviour, IHoldInteractable
    {
        [Tooltip("Yükselen kova görseli (isteğe bağlı)")] [SerializeField] Transform bucket;
        [Tooltip("Kovanın alt / üst yerel yüksekliği (m)")] [SerializeField] Vector2 bucketY = new Vector2(0.45f, 1.3f);

        readonly NetworkVariable<float> m_Progress = new NetworkVariable<float>(0f);
        readonly NetworkVariable<byte> m_Holders = new NetworkVariable<byte>(0);
        readonly NetworkVariable<byte> m_Need = new NetworkVariable<byte>(1);
        readonly NetworkVariable<bool> m_Done = new NetworkVariable<bool>(false);
        readonly HashSet<ulong> m_Holding = new HashSet<ulong>();
        float m_Seconds = 4f, m_ShownY = -1f, m_ServerP;
        SoundHandle m_WinchLoop; // [v0.13 ses] çıkrık döngüsü (her istemcide yerel; ağ durumundan)

        public float Progress01 => m_Progress.Value;
        public int Holders => m_Holders.Value;
        public int Need => m_Need.Value;
        public bool IsDone => m_Done.Value;

        public void SetupServer(int need, float seconds) { if (!IsServer) return; m_Need.Value = (byte)Mathf.Clamp(need, 1, 4); m_Seconds = Mathf.Max(0.5f, seconds); }

        // ---------------------------------------------------------------- IInteractable
        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost || m_Done.Value) return "";
            return Loc.F("tg.winch", m_Holders.Value, m_Need.Value, Mathf.RoundToInt(m_Progress.Value * 100f));
        }
        public bool CanInteract(PlayerController viewer) => viewer != null && !viewer.IsGhost && !m_Done.Value && NightManager.Instance != null && NightManager.Instance.IsNight;
        public float HoldDuration => 600f; // kendiliğinden bitmez; ilerleme sunucuda, birlikte tutunca
        public void OnInteractServer(ulong clientId) { }
        public void OnHoldStartServer(ulong clientId) { if (!IsServer || m_Done.Value) return; m_Holding.Add(clientId); m_Holders.Value = (byte)m_Holding.Count; }
        public void OnHoldEndServer(ulong clientId, bool completed) { if (!IsServer) return; m_Holding.Remove(clientId); m_Holders.Value = (byte)m_Holding.Count; }

        void Update()
        {
            if (bucket != null)
            {
                float y = Mathf.Lerp(bucketY.x, bucketY.y, m_Progress.Value);
                m_ShownY = m_ShownY < 0f ? y : Mathf.Lerp(m_ShownY, y, 1f - Mathf.Exp(-8f * Time.deltaTime));
                bucket.localPosition = new Vector3(0f, m_ShownY, 0f);
                bucket.gameObject.SetActive(!m_Done.Value);
            }
            UpdateWinchSound();
            if (!IsSpawned || !IsServer || m_Done.Value) return;
            // geçersiz tutanları ayıkla (ayrıldı / hayalet / uzaklaştı)
            if (m_Holding.Count > 0)
            {
                List<ulong> drop = null;
                foreach (var id in m_Holding)
                {
                    var p = PlayerController.Get(id);
                    if (p == null || p.IsGhost || Vector3.Distance(p.transform.position, transform.position) > 5f) (drop ??= new List<ulong>()).Add(id);
                }
                if (drop != null) { foreach (var id in drop) m_Holding.Remove(id); m_Holders.Value = (byte)m_Holding.Count; }
            }
            float dt = Time.deltaTime;
            float p01 = m_ServerP; // sunucu birikimi (ağ değişkeni yalnız %1 adımlarla yazılır)
            if (m_Holding.Count >= m_Need.Value)
            {
                p01 += dt / m_Seconds;
            }
            else if (p01 > 0f) p01 -= dt / (m_Seconds * 3f);
            p01 = Mathf.Clamp01(p01);
            m_ServerP = p01;
            if (Mathf.Abs(p01 - m_Progress.Value) > 0.01f || p01 >= 1f || p01 <= 0f) m_Progress.Value = p01;
            if (p01 >= 1f) FinishServer();
        }

        /// <summary>[v0.13 ses] Yeterli el çevirirken halat/aks/mandal döngüsü; bırakınca söner.</summary>
        void UpdateWinchSound()
        {
            bool winding = IsSpawned && !m_Done.Value && m_Holders.Value > 0 && m_Holders.Value >= m_Need.Value;
            if (winding)
            {
                if (!m_WinchLoop.IsValid || !m_WinchLoop.IsPlaying) m_WinchLoop = AudioManager.PlayAttached("well_winch", transform, true, 0.9f);
            }
            else StopWinchSound();
        }

        void StopWinchSound() { if (m_WinchLoop.IsValid) { m_WinchLoop.Stop(0.2f); m_WinchLoop = SoundHandle.None; } }

        public override void OnNetworkDespawn() { StopWinchSound(); base.OnNetworkDespawn(); }
        public override void OnDestroy() { StopWinchSound(); base.OnDestroy(); }

        void FinishServer()
        {
            m_Done.Value = true;
            m_Holding.Clear(); m_Holders.Value = 0;
            Sfx.PlayNet("deposit", transform.position + Vector3.up * 1.2f);
            var sd = SpawnDirector.Instance;
            var nm = NightManager.Instance;
            if (sd != null && sd.Prefabs != null)
            {
                var prefab = sd.Prefabs.PickValuable(nm != null ? nm.NightIndex : 0, new System.Random((int)NetworkObjectId * 31 + 5), false);
                var no = prefab != null ? SpawnDirector.SpawnNetworkPrefab(prefab, transform.position + new Vector3(0f, 1.5f, 0f), Quaternion.identity) : null;
                var g = no != null ? no.GetComponent<Fener.Items.Grabbable>() : null;
                if (g != null) { g.MarkEnvPushServer(); g.AddImpulseServer(new Vector3(Random.Range(-1f, 1f), 2.5f, Random.Range(-1f, 1f)) * g.Mass); }
            }
            if (TelegramDirector.Instance != null) TelegramDirector.Instance.CompleteByObjectServer(NetworkObjectId);
        }
    }
}
