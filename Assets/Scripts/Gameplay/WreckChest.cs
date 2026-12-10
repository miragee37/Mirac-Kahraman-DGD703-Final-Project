// [TELGRAF+OMUZ] Enkaz Sandığı telgrafı: Enkaz Kumsalı'nda kilitli sandık. Anahtarı (lamba odasında doğar) sandığa yaklaştırınca
// açılır: anahtar gider, içinden 2–3 değerli eşya fırlar, telgraf tamamlanır. SUNUCU yetkili; açık/kapalı herkese eşitlenir.
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class WreckChest : NetworkBehaviour, IInteractable
    {
        [Tooltip("Anahtar bu mesafeye (m) gelince sandık açılır")] [SerializeField] float unlockRadius = 1.6f;
        [Tooltip("Açılınca kalkan kapak / eğilen görsel (isteğe bağlı)")] [SerializeField] Transform lid;

        readonly NetworkVariable<bool> m_Open = new NetworkVariable<bool>(false);
        float m_Scan, m_LidT;

        public bool IsOpen => m_Open.Value;

        public string GetPrompt(PlayerController viewer)
        {
            if (m_Open.Value) return Loc.T("tg.chestOpen");
            var held = viewer != null && viewer.Carry != null ? viewer.Carry.HeldItem : null;
            if (held != null && TelegramDirector.Instance != null && TelegramDirector.Instance.IsTarget(held.NetworkObjectId, out var t) && t.objId2 == held.NetworkObjectId)
                return Loc.T("tg.chestKey");
            return Loc.T("tg.chestLocked");
        }
        public bool CanInteract(PlayerController viewer) => false;
        public float HoldDuration => 0f;
        public void OnInteractServer(ulong clientId) { }

        void Update()
        {
            if (lid != null)
            {
                m_LidT = Mathf.MoveTowards(m_LidT, m_Open.Value ? 1f : 0f, Time.deltaTime * 2f);
                lid.localRotation = Quaternion.Euler(-70f * Mathf.SmoothStep(0f, 1f, m_LidT), 0f, 0f);
            }
            if (!IsSpawned || !IsServer || m_Open.Value) return;
            m_Scan -= Time.deltaTime;
            if (m_Scan > 0f) return;
            m_Scan = 0.15f;
            var td = TelegramDirector.Instance;
            if (td == null || !td.IsTarget(NetworkObjectId, out var tel)) return;
            var nmgr = NetworkManager.Singleton;
            if (nmgr == null || !nmgr.SpawnManager.SpawnedObjects.TryGetValue(tel.objId2, out var keyNo) || keyNo == null) return;
            Vector3 kp = keyNo.transform.position;
            if (FenerUtil.Flat(kp - transform.position).magnitude > unlockRadius || Mathf.Abs(kp.y - transform.position.y) > 2.5f) return;
            OpenServer(keyNo);
        }

        void OpenServer(NetworkObject keyNo)
        {
            m_Open.Value = true;
            var g = keyNo.GetComponent<Grabbable>();
            if (g != null) g.ReleaseAllServer();
            keyNo.Despawn(true);
            Sfx.PlayNet("wrench_tighten", transform.position + Vector3.up * 0.5f);
            Sfx.PlayNet("deposit", transform.position + Vector3.up * 0.6f);
            var sd = SpawnDirector.Instance; var nm = NightManager.Instance;
            if (sd != null && sd.Prefabs != null)
            {
                int n = 2 + (nm != null && nm.PlayerCount >= 3 ? 1 : 0);
                var rng = new System.Random((int)NetworkObjectId * 17 + 3);
                for (int i = 0; i < n; i++)
                {
                    var prefab = sd.Prefabs.PickValuable(nm != null ? nm.NightIndex : 0, rng, true);
                    if (prefab == null) break;
                    var no = SpawnDirector.SpawnNetworkPrefab(prefab, transform.position + Vector3.up * (1.1f + 0.35f * i), Quaternion.identity);
                    var vg = no != null ? no.GetComponent<Grabbable>() : null;
                    if (vg != null) { vg.MarkEnvPushServer(); vg.AddImpulseServer(new Vector3((float)rng.NextDouble() * 2f - 1f, 2.2f, (float)rng.NextDouble() * 2f - 1f) * vg.Mass); }
                }
            }
            if (TelegramDirector.Instance != null) TelegramDirector.Instance.CompleteByObjectServer(NetworkObjectId);
        }
    }
}
