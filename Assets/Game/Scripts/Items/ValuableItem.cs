// Değerli eşya (GDD 3 Ekonomi): ağ üzerinden senkron değer, çarpma hızına göre değer kaybı (kırılganlık), %0'da kırılma.
// Değer kaybında herkese uçan kırmızı "-12 akçe" (FloatingTextEvents), kırılınca parçacık + ses + despawn.
using System;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Items
{
    [RequireComponent(typeof(Grabbable))]
    public class ValuableItem : NetworkBehaviour, IItemDescriber
    {
        /// <summary>SUNUCU: doğarken uygulanan değer çarpanı (Cam Gibi → 1.6).</summary>
        public static float ValueMultiplier = 1f;
        /// <summary>SUNUCU: kırılganlık çarpanı (Cam Gibi → 2).</summary>
        public static float FragilityMultiplier = 1f;
        /// <summary>[v0.10.1] SUNUCU teşhis sayacı: çarpma hasarı olayları / 8 sn'dir dokunulmamış eşyadakiler.</summary>
        public static int ImpactDamageEvents, UnhandledDamageEvents;

        /// <summary>SUNUCU: eşya kırıldı (eşya, son tutan clientId).</summary>
        public static event Action<ValuableItem, ulong> OnBrokenServer;
        /// <summary>Tüm istemcilerde: kırılma efekti noktası (görsel agent parçacık çıkarabilir).</summary>
        public static event Action<Vector3, ItemMaterial> OnBrokenFx;
        /// <summary>Tüm istemcilerde: değer kaybı (eşya, kayıp).</summary>
        public static event Action<ValuableItem, int> OnValueLost;

        [Tooltip("Temel değer (akçe). GDD: 15–250")]
        [SerializeField] int baseValue = 40;
        [Tooltip("Doğarken değere ± rastgele oran (0.1 = ±%10)")]
        [Range(0f, 0.5f)] [SerializeField] float valueRandomness = 0.1f;
        [Tooltip("Kırılganlık: value -= fragility * max(0, hız - 2)^2. Porselen ~3, pusula ~0.5, sandık ~0.1")]
        [SerializeField] float fragility = 1f;
        [Tooltip("Kırılınca oluşturulacak yerel efekt prefab'ı (ağsız, isteğe bağlı)")]
        [SerializeField] GameObject breakEffectPrefab;
        [Tooltip("Kırılma sesi id'si")]
        [SerializeField] string breakSound = Sfx.BreakGlass;
        [Tooltip("Eşya kırılabilir mi? (false: değer 1$'ın altına düşmez)")]
        [SerializeField] bool canBreak = true;

        readonly NetworkVariable<int> m_Value = new NetworkVariable<int>(0);
        Grabbable m_Grab;
        float m_LastDamageTime;
        bool m_ValueSetExternally;
        bool m_Broken;

        public int Value => m_Value.Value;
        public int BaseValue => baseValue;
        public float Fragility => fragility;
        public Grabbable Grabbable => m_Grab;
        public event Action<int> OnValueChanged;

        void Awake() { m_Grab = GetComponent<Grabbable>(); }

        public override void OnNetworkSpawn()
        {
            m_Value.OnValueChanged += HandleValueChanged;
            m_SpawnTime = Time.time;
            if (IsServer)
            {
                if (m_ValueSetExternally) m_Value.Value = m_PendingValue;
                else if (m_Value.Value <= 0)
                {
                    float v = baseValue * ValueMultiplier * (1f + UnityEngine.Random.Range(-valueRandomness, valueRandomness));
                    m_Value.Value = Mathf.Max(1, Mathf.RoundToInt(v));
                }
                m_Grab.OnImpact += HandleImpactServer;
            }
        }

        public override void OnNetworkDespawn()
        {
            m_Value.OnValueChanged -= HandleValueChanged;
            if (m_Grab != null) m_Grab.OnImpact -= HandleImpactServer;
        }

        void HandleValueChanged(int prev, int cur) => OnValueChanged?.Invoke(cur);

        /// <summary>SUNUCU: değeri doğrudan ayarla (enkaz için vb.). Spawn'dan önce de çağrılabilir.</summary>
        public void SetValueServer(int value)
        {
            m_ValueSetExternally = true;
            m_PendingValue = Mathf.Max(1, value);
            if (IsSpawned && IsServer) m_Value.Value = m_PendingValue;
        }
        int m_PendingValue;
        float m_SpawnTime;

        public string DescribeForPrompt() => Loc.F("it.value", m_Value.Value);

        void HandleImpactServer(float speed, Collision c)
        {
            if (m_Broken) return;
            if (Time.time - m_LastDamageTime < 0.15f) return;
            // [LEFTOVERS] "durduk yere -X akçe": doğma/ışınlanma sonrası 3 sn muaf; eşya kendisi hızlı gitmiyorsa (yerleşme, üst üste duran
            // eşyalar, ağ düzeltmesi, oyuncunun sürtünmesi) hasar yok; duran başka eşyaya çarpma ancak yüksek hızda sayılır.
            if (Time.time - m_SpawnTime < 3f || Time.time - m_Grab.LastSettleResetTime < 3f) return;
            // [BLOK1] deniz kurtarma ışınlaması sonrası eşya kumsalda yuvarlanıp durana kadar muaf; dalga itmesinden sonra 4 sn yalnız sert çarpma
            if (!m_Grab.SettledSinceReset && !m_Grab.IsHeld) return;
            if (Time.time - m_Grab.LastEnvPushTime < 4f && speed < 7f) return;
            // [BLOK1] 8 sn'dir kimse dokunmamış eşya (kumsalda yuvarlanan şişe vb.) yalnız çok sert çarpmada (>= 8 m/sn) değer kaybeder
            if (Time.time - m_Grab.LastHandledTime > 8f && speed < 8f) return;
            // [v0.10.1] "hayalet -akçe" (M1): doğduğundan beri hiçbir oyuncu dokunmamış eşya yalnız dalga itmesindeki sert çarpmada
            // değer kaybeder — gelgit dalgası/yeniden kullanılan doğma noktasında üst üste doğan eşyaların ayrılma (depenetrasyon) fırlaması sayılmaz.
            bool everHandled = m_Grab.LastHandledTime >= m_Grab.SpawnedAtTime;
            bool envHit = Time.time - m_Grab.LastEnvPushTime < 4f;
            if (!everHandled && !envHit) return;
            // Karşıdaki eşya yeni doğmuş/ışınlanmış ve henüz yerleşmemişse (içine doğup itti) hasar yok
            var otherGrab = c.rigidbody != null ? c.rigidbody.GetComponent<Grabbable>() : null;
            if (otherGrab != null && !otherGrab.IsHeld && (!otherGrab.SettledSinceReset || Time.time - otherGrab.LastSettleResetTime < 3f)) return;
            if (m_Grab.Body != null && m_Grab.Body.IsSleeping()) return;
            // [CEP/DÜŞME FIX] elde taşınırken duvara/kapıya/ağaca sürtünme ("durduk yere -akçe") sayılmaz; yalnız gerçekten sert çarpma
            if (m_Grab.IsHeld && speed < 7f) return;
            float own = m_Grab.PreImpactVelocity.magnitude;
            if (own < 2.5f) return;
            var otherRb = c.rigidbody;
            bool otherResting = otherRb != null && !otherRb.isKinematic && otherRb.linearVelocity.magnitude < 0.6f;
            if (otherResting && speed < 6f) return;
            speed = Mathf.Min(speed, own * 1.15f + 0.5f); // karşı tarafın titreşimi hasarı şişirmesin
            float dmg = GameBalance.Current.GetImpactDamage(fragility * FragilityMultiplier, speed);
            int d = Mathf.RoundToInt(dmg);
            if (d < 1) return;
            m_LastDamageTime = Time.time;
            float handledAgo = Time.time - m_Grab.LastHandledTime;
            ImpactDamageEvents++;
            if (handledAgo > 8f) UnhandledDamageEvents++;
            Debug.Log($"[FENER] Değer kaybı: {name} -{d} (hız {speed:0.0}, dokunma {handledAgo:0.0} sn önce, tutuluyor={m_Grab.IsHeld}) [toplam {ImpactDamageEvents}, dokunulmamış {UnhandledDamageEvents}]");
            int newValue = m_Value.Value - d;
            if (!canBreak) newValue = Mathf.Max(1, newValue);
            int lost = m_Value.Value - Mathf.Max(0, newValue);
            m_Value.Value = Mathf.Max(0, newValue);
            ShowLossRpc(lost, transform.position + Vector3.up * 0.4f);
            if (m_Value.Value <= 0 && canBreak) BreakServer();
        }

        /// <summary>SUNUCU: hasar ver (dalga, düşman vb.).</summary>
        public void DamageServer(int amount)
        {
            if (!IsServer || m_Broken || amount <= 0) return;
            int newValue = m_Value.Value - amount;
            if (!canBreak) newValue = Mathf.Max(1, newValue);
            int lost = m_Value.Value - Mathf.Max(0, newValue);
            m_Value.Value = Mathf.Max(0, newValue);
            ShowLossRpc(lost, transform.position + Vector3.up * 0.4f);
            if (m_Value.Value <= 0 && canBreak) BreakServer();
        }

        /// <summary>SUNUCU: eşyayı kır (efekt + ses + despawn).</summary>
        public void BreakServer()
        {
            if (!IsServer || m_Broken) return;
            m_Broken = true;
            Vector3 p = transform.position;
            m_Grab.ReleaseAllServer();
            BrokenFxRpc(p);
            Sfx.PlayNet(breakSound, p);
            try { OnBrokenServer?.Invoke(this, m_Grab.LastHolderClientId); } catch (Exception e) { Debug.LogException(e); }
            if (NetworkObject != null && NetworkObject.IsSpawned) NetworkObject.Despawn(true);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ShowLossRpc(int lost, Vector3 pos)
        {
            if (lost <= 0) return;
            FloatingTextEvents.Show(pos, Loc.F("fx.lossNamed", m_Grab != null ? m_Grab.LocalizedName : "", lost), new Color(1f, 0.25f, 0.2f)); // [LEFTOVERS] hangi eşya olduğu görünsün
            OnValueLost?.Invoke(this, lost);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BrokenFxRpc(Vector3 pos)
        {
            if (breakEffectPrefab != null)
            {
                var fx = Instantiate(breakEffectPrefab, pos, Quaternion.identity);
                Destroy(fx, 6f);
            }
            OnBrokenFx?.Invoke(pos, m_Grab != null ? m_Grab.Material : ItemMaterial.Glass);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ValueMultiplier = 1f; FragilityMultiplier = 1f; ImpactDamageEvents = 0; UnhandledDamageEvents = 0; OnBrokenServer = null; OnBrokenFx = null; OnValueLost = null; }
    }
}
