// El Feneri (GDD 3 Aletler): F / LMB ile aç-kapa, 25° / 18 m spot koni, pil 120 sn (yükseltme ×2), şarj bölgesinde dolar.
// Işık LightSource ile oyun mantığına bağlı (hortlak donar); eldeyken veya kemerdeyken bakış yönüne nişan alır.
using System;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Items
{
    public class Lantern : ToolItem
    {
        /// <summary>SUNUCU: pil süresi çarpanı (Uzun Ömürlü Pil yükseltmesi → 2).</summary>
        public static float BatteryMultiplier = 1f;
        /// <summary>SUNUCU: bu konum şarj bölgesinde mi? (Gameplay ayarlar: kulübe, fener dibi). null → şarj yok.</summary>
        public static Func<Vector3, bool> ChargeZoneQuery;

        [Header("El Feneri")]
        [Tooltip("Oyun mantığı ışık kaynağı (koni). Boşsa çocuklarda aranır, yoksa eklenir.")]
        [SerializeField] LightSource lightSource;
        [Tooltip("Unity Spot Light (görsel). LightSource.controlledLight olarak bağlanır.")]
        [SerializeField] Light spotLight;
        [Tooltip("Açıkken parlayan cam/ampul renderer'ı (isteğe bağlı, emission rengi değişmez; sadece açılıp kapanır)")]
        [SerializeField] GameObject glowObject;
        [Tooltip("Koni açısı ve menzili GameBalance'tan al")]
        [SerializeField] bool useBalanceValues = true;
        [Tooltip("Kemerdeyken ışığın aşağı eğimi (derece)")]
        [SerializeField] float beltPitchDown = 8f;

        readonly NetworkVariable<bool> m_On = new NetworkVariable<bool>(false);
        readonly NetworkVariable<float> m_Battery = new NetworkVariable<float>(-1f);
        float m_ServerBattery;
        float m_FlickerSeed;
        bool m_ServerWasEquipped;

        public override ToolType Type => ToolType.Lantern;
        public bool IsOn => m_On.Value;
        public float MaxBattery => GameBalance.Current.lanternBatterySeconds * Mathf.Max(0.1f, BatteryMultiplier);
        public float Battery => Mathf.Max(0f, m_Battery.Value);
        public float Battery01 => MaxBattery > 0f ? Mathf.Clamp01(Battery / MaxBattery) : 0f;
        public LightSource Light => lightSource;
        public override string UseHint => Loc.T(IsOn ? "it.lanternOff" : (Battery01 <= 0.001f ? "it.batteryDead" : "it.lanternOn"));
        public event Action<bool> OnToggled;

        protected override void Awake()
        {
            showOnBelt = true;
            base.Awake();
            if (string.IsNullOrEmpty(displayName) || displayName == "Alet") displayName = "El Feneri";
            if (lightSource == null) lightSource = GetComponentInChildren<LightSource>(true);
            if (lightSource == null)
            {
                lightSource = gameObject.AddComponent<LightSource>();
                lightSource.shape = LightSourceShape.Cone;
            }
            if (spotLight == null) spotLight = GetComponentInChildren<Light>(true);
            if (spotLight != null) lightSource.controlledLight = spotLight;
            if (useBalanceValues)
            {
                lightSource.coneAngle = GameBalance.Current.lanternConeAngle;
                lightSource.range = GameBalance.Current.lanternRange;
            }
            lightSource.freezesWraiths = true;
            lightSource.IsOn = false;
            lightSource.ApplyToLight();
            m_FlickerSeed = UnityEngine.Random.value * 100f;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            m_On.OnValueChanged += HandleOnChanged;
            if (IsServer)
            {
                m_ServerBattery = m_Battery.Value >= 0f ? m_Battery.Value : MaxBattery;
                m_Battery.Value = m_ServerBattery;
            }
            ApplyLight();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            m_On.OnValueChanged -= HandleOnChanged;
        }

        void HandleOnChanged(bool a, bool b) { ApplyLight(); OnToggled?.Invoke(b); Fener.Gameplay.GameplayEvents.RaiseLanternToggled(this, b); }

        void ApplyLight()
        {
            if (lightSource != null) lightSource.IsOn = m_On.Value;
            if (glowObject != null) glowObject.SetActive(m_On.Value);
        }

        void Update()
        {
            if (!IsSpawned) return;
            // [QA FIX] NetworkVariable henüz NetworkBehaviour'una bağlanmadıysa (doğum karesi) yazma: NGO uyarısı veriyordu.
            if (IsServer && m_Battery.GetBehaviour() != null && m_On.GetBehaviour() != null)
            {
                float max = MaxBattery;
                bool charging = ChargeZoneQuery != null && ChargeZoneQuery(transform.position);
                if (m_On.Value) m_ServerBattery -= Time.deltaTime;
                if (charging) m_ServerBattery += GameBalance.Current.lanternRechargeRate * Time.deltaTime;
                m_ServerBattery = Mathf.Clamp(m_ServerBattery, 0f, max);
                if (m_ServerBattery <= 0f && m_On.Value)
                {
                    m_On.Value = false;
                    Sfx.PlayNet(Sfx.LanternClick, transform.position);
                }
                // [v0.13] elden başka slota geçince fener gizlenir → söner (yalnız seçiliyken bırakılma geçişinde; yerdeki fenere dokunmaz)
                // [CEP] küçük eşya yuvasına (bidon/odun) geçince fener sönmez: kemerde yanmaya devam eder
                var hold = Holder;
                bool eq = IsHeld && (IsEquipped || (hold != null && hold.Inventory != null && hold.Inventory.LanternStaysOnBelt));
                if (m_ServerWasEquipped && !eq && IsHeld && m_On.Value) SetOnServer(false);
                m_ServerWasEquipped = eq;
                // Ağ trafiğini azalt: 0.5 sn'lik değişimlerde veya uçlarda güncelle
                float shown = m_Battery.Value;
                if (Mathf.Abs(shown - m_ServerBattery) >= 0.5f || (m_ServerBattery <= 0f && shown > 0f) || (m_ServerBattery >= max && shown < max))
                    m_Battery.Value = m_ServerBattery;
            }
            // Düşük pilde titreme (yerel görsel)
            if (lightSource != null && m_On.Value)
            {
                float b = Battery01;
                if (b < 0.25f) // [LEFTOVERS] daha erken ve belirgin titreme (eski %15)
                {
                    float n = Mathf.PerlinNoise(m_FlickerSeed, Time.time * 11f);
                    float f = n < 0.12f + (0.25f - b) * 2.4f ? 0.1f : Mathf.Lerp(0.55f, 1f, n);
                    lightSource.SetVisualFlicker(f);
                }
                else lightSource.SetVisualFlicker(1f);
            }
        }

        protected override void GetHeldPose(Transform anchor, PlayerController holder, bool onBelt, out Vector3 pos, out Quaternion rot)
        {
            base.GetHeldPose(anchor, holder, onBelt, out pos, out rot);
            // Işık her zaman bakış yönüne nişan alır (kemerdeyken biraz aşağı)
            var look = holder.Look;
            if (look != null)
            {
                Quaternion lr = look.LookRotation;
                if (onBelt) lr = Quaternion.Euler(Mathf.Clamp(look.Pitch + beltPitchDown, -60f, 80f), lr.eulerAngles.y, 0f);
                rot = lr * Quaternion.Euler(onBelt ? beltRotationOffset : handRotationOffset);
            }
        }

        /// <summary>Sahip istemci: aç/kapa isteği.</summary>
        public void RequestToggle()
        {
            if (!IsSpawned) return;
            Sfx.Play(Sfx.LanternClick, transform.position, 0.6f);
            ToggleRpc();
        }

        protected override void OnUsePrimaryOwner(PlayerController owner) => RequestToggle();
        public override void UseSecondaryLocal(PlayerController owner) => RequestToggle();

        [Rpc(SendTo.Server)]
        void ToggleRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (IsHeld && HolderClientId != sender) return;
            if (!IsHeld)
            {
                // Yerdeki feneri sadece yakındaki biri açıp kapatabilir
                var pc = PlayerController.Get(sender);
                if (pc == null || Vector3.Distance(pc.transform.position, transform.position) > GameBalance.Current.interactRange + 2f) return;
            }
            SetOnServer(!m_On.Value);
        }

        /// <summary>SUNUCU: aç/kapa (pil bitmişse açılmaz).</summary>
        public void SetOnServer(bool on)
        {
            if (!IsServer) return;
            if (on && m_ServerBattery <= 0f) on = false;
            if (m_On.Value == on) return;
            m_On.Value = on;
            Sfx.PlayNet(Sfx.LanternClick, transform.position);
        }

        /// <summary>SUNUCU: pili doldur (yeni gece vb.).</summary>
        public void RechargeFullServer()
        {
            if (!IsServer) return;
            m_ServerBattery = MaxBattery;
            m_Battery.Value = m_ServerBattery;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStaticsLantern() { BatteryMultiplier = 1f; ChargeZoneQuery = null; }
    }
}
