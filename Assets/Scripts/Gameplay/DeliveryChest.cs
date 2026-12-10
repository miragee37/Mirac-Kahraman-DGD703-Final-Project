// İskeledeki Teslim Sandığı: içine bırakılan/atılan değerli eşyalar bozdurulur → gece kazancına eklenir.
// Para sesi + uçan altın "+45 akçe", kapak zıplar. Tutulan eşya, elden bırakılınca sayılır. Bakınca kota durumunu söyler.
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class DeliveryChest : NetworkBehaviour, IInteractable
    {
        public static DeliveryChest Instance { get; private set; }
        /// <summary>[TELGRAF+OMUZ] SUNUCU: eşya bozdurulmak üzere (eşya, son tutan, akçe) — despawn'dan hemen önce.</summary>
        public static event System.Action<ValuableItem, ulong, int> OnDepositedServer;

        [Tooltip("Teslim hacmi (isTrigger kutu önerilir). Boşsa bu nesnedeki ilk tetik collider, o da yoksa yarıçap.")]
        [SerializeField] Collider depositVolume;
        [Tooltip("Hacim yoksa teslim yarıçapı (m)")]
        [SerializeField] float fallbackRadius = 1.2f;
        [Tooltip("Eşya hacmin içinde bu kadar sn kalınca bozdurulur")]
        [SerializeField] float settleSeconds = 0.25f;
        [Tooltip("Kapak (teslimde zıplar, isteğe bağlı). Yerel X ekseninde döner.")]
        [SerializeField] Transform lid;
        [Tooltip("Kapak açılma açısı (derece)")]
        [SerializeField] float lidOpenAngle = -55f;
        [Tooltip("Uçan yazı rengi")]
        [SerializeField] Color moneyColor = new Color(1f, 0.82f, 0.35f);
        [Tooltip("[POLISH] Sandığın çevresindeki kabul payı (m, yatay): bırakılan eşya sandığın önüne/kenarına düşse de sayılır")]
        [SerializeField] float nearMargin = 0.75f;
        [Tooltip("[POLISH] Hacmin üstüne eklenen kabul yüksekliği (m): üstünde bırakılan eşya düşerken de sayılır")]
        [SerializeField] float nearUp = 1.6f;
        [Tooltip("Sadece gece mi teslim alınır?")]
        [SerializeField] bool onlyAtNight = true;

        readonly System.Collections.Generic.Dictionary<ValuableItem, float> m_Inside = new System.Collections.Generic.Dictionary<ValuableItem, float>();
        readonly System.Collections.Generic.List<ValuableItem> m_Tmp = new System.Collections.Generic.List<ValuableItem>();
        Quaternion m_LidClosed;
        float m_LidT = 1f;
        float m_ScanTimer;

        void Awake()
        {
            Instance = this;
            if (depositVolume == null)
                foreach (var c in GetComponentsInChildren<Collider>(true)) if (c.isTrigger) { depositVolume = c; break; }
            if (lid != null) m_LidClosed = lid.localRotation;
        }

        public override void OnNetworkSpawn() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        public bool Contains(Vector3 p)
        {
            if (depositVolume != null && depositVolume.enabled)
            {
                if (!depositVolume.bounds.Contains(p)) return false;
                if (depositVolume is BoxCollider || depositVolume is SphereCollider || depositVolume is CapsuleCollider)
                    return (depositVolume.ClosestPoint(p) - p).sqrMagnitude < 0.0001f;
                return true;
            }
            return (p - transform.position).sqrMagnitude <= fallbackRadius * fallbackRadius;
        }

        /// <summary>[POLISH] Genişletilmiş kabul bölgesi: hacmin çevresi (nearMargin) ve üstü (nearUp). Hızla uçan eşya sayılmaz (sekip gidebilir).</summary>
        public bool InNearZone(Vector3 p, Grabbable g = null)
        {
            Bounds b = depositVolume != null && depositVolume.enabled ? depositVolume.bounds : new Bounds(transform.position, Vector3.one * fallbackRadius * 2f);
            var min = b.min - new Vector3(nearMargin, 0.35f, nearMargin);
            var max = b.max + new Vector3(nearMargin, nearUp, nearMargin);
            if (p.x < min.x || p.y < min.y || p.z < min.z || p.x > max.x || p.y > max.y || p.z > max.z) return false;
            if (g != null && g.LastHolderClientId == ulong.MaxValue) return false; // hiç taşınmamış (doğduğu yerde duran) eşya sayılmaz
            if (g != null && g.Body != null && !g.Body.isKinematic && g.Body.linearVelocity.sqrMagnitude > 9f) return false;
            return true;
        }

        // ---------------------------------------------------------------- IInteractable (bilgi)
        public string GetPrompt(PlayerController viewer)
        {
            var nm = NightManager.Instance;
            if (nm == null) return Loc.T("chest.name");
            if (!nm.IsNight) return Loc.T("chest.day");
            var hv = HeldValuable(viewer);
            if (hv != null) return Loc.F("chest.deposit", hv.Grabbable != null ? hv.Grabbable.LocalizedName : "", hv.Value); // [CEP] [E] Teslim et
            return Loc.F("chest.tonight", nm.NightEarnings, nm.Quota);
        }

        static ValuableItem HeldValuable(PlayerController p)
        {
            var g = p != null && p.Carry != null ? p.Carry.HeldItem : null;
            return g != null ? g.GetComponent<ValuableItem>() : null;
        }

        // [CEP] elde (cepten çekilmiş ya da taşınan) değerli eşya varken [E] → doğrudan teslim (içine bırakmak da hâlâ çalışır)
        public bool CanInteract(PlayerController viewer)
        {
            var nm = NightManager.Instance;
            return viewer != null && !viewer.IsGhost && (!onlyAtNight || (nm != null && nm.IsNight)) && HeldValuable(viewer) != null;
        }
        public float HoldDuration => 0f;
        public void OnInteractServer(ulong clientId)
        {
            if (!IsServer) return;
            var p = PlayerController.Get(clientId);
            var v = HeldValuable(p);
            if (v == null || !CanInteract(p)) return;
            if (Vector3.Distance(p.transform.position, transform.position) > 6f) return;
            if (p.Carry != null) p.Carry.ReleaseServer(Vector3.zero);
            m_Inside.Remove(v);
            DepositServer(v);
        }

        // ---------------------------------------------------------------- sunucu
        void Update()
        {
            if (lid != null && m_LidT < 1f)
            {
                m_LidT = Mathf.Min(1f, m_LidT + Time.deltaTime * 2.2f);
                float a = Mathf.Sin(m_LidT * Mathf.PI) * lidOpenAngle;
                lid.localRotation = m_LidClosed * Quaternion.Euler(a, 0f, 0f);
            }
            if (!IsSpawned || !IsServer) return;
            var nm = NightManager.Instance;
            if (onlyAtNight && (nm == null || !nm.IsNight)) { m_Inside.Clear(); return; }

            m_ScanTimer -= Time.deltaTime;
            if (m_ScanTimer > 0f) return;
            float step = 0.1f;
            m_ScanTimer = step;

            m_Tmp.Clear();
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned) continue;
                var v = g.GetComponent<ValuableItem>();
                if (v == null) continue;
                Vector3 cp = g.Body != null ? g.Body.worldCenterOfMass : g.transform.position;
                // [POLISH] Elde tutma noktası sandığın önüne çekildiği için oyuncular yükseğe nişan almak zorunda kalıyordu:
                // artık sandığın hemen önüne/kenarına/üstüne bırakılan (yavaşlamış) eşya da teslim alınır.
                bool inside = (Contains(cp) || InNearZone(cp, g)) && !g.IsHeld && !g.IsExternallyControlled;
                if (!inside) { m_Inside.Remove(v); continue; }
                m_Inside.TryGetValue(v, out float t);
                t += step;
                m_Inside[v] = t;
                if (t >= settleSeconds) m_Tmp.Add(v);
            }
            foreach (var v in m_Tmp) { m_Inside.Remove(v); DepositServer(v); }
            // Despawn olanları temizle
            if (m_Inside.Count > 0)
            {
                m_Tmp.Clear();
                foreach (var kv in m_Inside) if (kv.Key == null || !kv.Key.IsSpawned) m_Tmp.Add(kv.Key);
                foreach (var k in m_Tmp) m_Inside.Remove(k);
            }
        }

        /// <summary>SUNUCU: eşyayı bozdur (değer × kazanç çarpanı), despawn et.</summary>
        public int DepositServer(ValuableItem v)
        {
            if (!IsServer || v == null || !v.IsSpawned) return 0;
            var nm = NightManager.Instance;
            int amount = Mathf.Max(0, Mathf.RoundToInt(v.Value * (nm != null ? nm.EarningsMultiplier : 1f)));
            ulong who = v.Grabbable != null ? v.Grabbable.LastHolderClientId : ulong.MaxValue;
            Vector3 pos = v.transform.position;
            try { OnDepositedServer?.Invoke(v, who, amount); } catch (System.Exception e) { Debug.LogException(e); }
            if (v.Grabbable != null) v.Grabbable.ReleaseAllServer();
            string itemName = v.Grabbable != null ? v.Grabbable.DisplayName : v.name;
            try { v.NetworkObject.Despawn(true); }
            catch (System.Exception e)
            {
                // [v0.15.5] despawn olmadıysa eşya havada/gizli kalmasın: fiziğe geri ver, kazanç yazma
                Debug.LogException(e);
                if (v != null && v.Grabbable != null && v.IsSpawned) v.Grabbable.SetExternalControlServer(false);
                return 0;
            }
            Debug.Log($"[FENER] Teslim: {itemName} → +{amount} akçe");
            if (amount <= 0) return 0;
            if (nm != null) nm.AddEarningsServer(amount, who, true);
            DepositFxRpc(pos, amount);
            return amount;
        }

        [Rpc(SendTo.ClientsAndHost)]
        void DepositFxRpc(Vector3 pos, int amount)
        {
            Sfx.Play("coin", transform.position);
            Sfx.Play("deposit", transform.position, 0.8f);
            FloatingTextEvents.Show(transform.position + Vector3.up * 1.1f, Loc.F("fx.plus", amount), moneyColor);
            m_LidT = 0f;
            GameplayEvents.RaiseDelivered(transform.position, amount);
        }
    }
}
