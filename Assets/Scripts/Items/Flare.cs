// İşaret Fişeği (GDD 3 Aletler): eldeyken LMB → ateşlenip fırlatılır; 25 sn boyunca 9 m yarıçaplı kırmızı ışık (hortlakları dondurur).
// Yanıp bitince söner ve birkaç saniye sonra yok olur. Yanmamış fişek yerden tekrar alınabilir.
using System;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Items
{
    public class Flare : ToolItem
    {
        [Header("Fişek")]
        [Tooltip("Oyun mantığı ışık kaynağı (küre). Boşsa çocuklarda aranır, yoksa eklenir.")]
        [SerializeField] LightSource lightSource;
        [Tooltip("Unity Point Light (görsel, kırmızı)")]
        [SerializeField] Light pointLight;
        [Tooltip("Yanarken açılan efekt objesi (parçacık/kıvılcım, isteğe bağlı)")]
        [SerializeField] GameObject burningFx;
        [Tooltip("Yanarken çalan döngü sesi (isteğe bağlı AudioSource; AudioManager döngü desteklemiyorsa)")]
        [SerializeField] AudioSource loopSource;
        [Tooltip("Süre/yarıçap GameBalance'tan al")]
        [SerializeField] bool useBalanceValues = true;
        [Tooltip("Söndükten kaç sn sonra yok olsun")]
        [SerializeField] float despawnDelayAfterBurnout = 4f;

        readonly NetworkVariable<bool> m_Lit = new NetworkVariable<bool>(false);
        readonly NetworkVariable<bool> m_Spent = new NetworkVariable<bool>(false);
        readonly NetworkVariable<double> m_BurnEnd = new NetworkVariable<double>(0);
        float m_ServerSpentTime = -1f;
        float m_LightBaseIntensity = -1f;

        public override ToolType Type => ToolType.Flare;
        public bool IsLit => m_Lit.Value;
        public bool IsSpent => m_Spent.Value;
        public override bool CanPickup => !m_Lit.Value && !m_Spent.Value;
        public override string UseHint => Loc.T("it.flareUse");
        public float BurnSeconds => GameBalance.Current.flareBurnSeconds;
        /// <summary>Kalan yanma süresi (sn).</summary>
        public float RemainingBurn => IsLit && NetworkManager != null ? Mathf.Max(0f, (float)(m_BurnEnd.Value - NetworkManager.ServerTime.Time)) : 0f;
        /// <summary>Tüm istemcilerde: fişek ateşlendi (konum).</summary>
        public static event Action<Flare> OnIgnited;

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(displayName) || displayName == "Alet") displayName = "İşaret Fişeği";
            if (lightSource == null) lightSource = GetComponentInChildren<LightSource>(true);
            if (lightSource == null) lightSource = gameObject.AddComponent<LightSource>();
            lightSource.shape = LightSourceShape.Sphere;
            if (pointLight == null) pointLight = GetComponentInChildren<Light>(true);
            if (pointLight != null) { lightSource.controlledLight = pointLight; m_LightBaseIntensity = pointLight.intensity; }
            if (useBalanceValues) lightSource.range = GameBalance.Current.flareRadius;
            lightSource.requireLineOfSight = true;
            lightSource.freezesWraiths = true;
            lightSource.IsOn = false;
            lightSource.ApplyToLight();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            m_Lit.OnValueChanged += HandleLit;
            ApplyLit();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            m_Lit.OnValueChanged -= HandleLit;
        }

        void HandleLit(bool a, bool b)
        {
            ApplyLit();
            if (b) OnIgnited?.Invoke(this);
        }

        void ApplyLit()
        {
            bool lit = m_Lit.Value;
            if (lightSource != null) lightSource.IsOn = lit;
            if (burningFx != null) burningFx.SetActive(lit);
            if (loopSource != null) { if (lit && !loopSource.isPlaying) loopSource.Play(); else if (!lit) loopSource.Stop(); }
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer)
            {
                if (GamePause.IsPaused && m_Lit.Value) m_BurnEnd.Value += GamePause.FrozenDelta; // [UI/UX] solo pause
                if (m_Lit.Value && NetworkManager.ServerTime.Time >= m_BurnEnd.Value)
                {
                    m_Lit.Value = false;
                    m_Spent.Value = true;
                    m_ServerSpentTime = Time.time;
                }
                if (m_Spent.Value && m_ServerSpentTime > 0f && Time.time - m_ServerSpentTime > despawnDelayAfterBurnout)
                {
                    m_ServerSpentTime = -1f;
                    if (IsHeld) DropServer(transform.position, transform.rotation, Vector3.zero);
                    NetworkObject.Despawn(true);
                    return;
                }
            }
            // Yanarken titreme, son 3 sn'de sönümlenme
            if (m_Lit.Value && pointLight != null && m_LightBaseIntensity > 0f)
            {
                float rem = RemainingBurn;
                float fade = Mathf.Clamp01(rem / 3f);
                float flick = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 12f, GetInstanceID() * 0.01f);
                pointLight.intensity = m_LightBaseIntensity * flick * Mathf.Lerp(0.3f, 1f, fade);
            }
        }

        protected override void OnUsePrimaryOwner(PlayerController owner)
        {
            if (m_Lit.Value || m_Spent.Value) return;
            var look = owner.Look;
            Vector3 origin = look != null ? look.LookOrigin : owner.transform.position + Vector3.up * 1.5f;
            Vector3 dir = look != null ? look.LookDirection : owner.transform.forward;
            SendUse(0, origin, dir);
        }

        protected override void OnUseServer(PlayerController holder, byte action, Vector3 origin, Vector3 direction, GameObject target, Vector3 point)
        {
            if (m_Lit.Value || m_Spent.Value) return;
            var b = GameBalance.Current;
            Vector3 vel = direction * b.flareThrowSpeed + Vector3.up * 1.5f + holder.Velocity * 0.5f;
            DropServer(origin + direction * 0.6f, Quaternion.LookRotation(direction), vel);
            IgniteServer();
        }

        /// <summary>SUNUCU: ateşle (yere konmuş fişek için de kullanılabilir).</summary>
        public void IgniteServer()
        {
            if (!IsServer || m_Lit.Value || m_Spent.Value) return;
            m_BurnEnd.Value = NetworkManager.ServerTime.Time + BurnSeconds;
            m_Lit.Value = true;
            Sfx.PlayNet(Sfx.FlareIgnite, transform.position);
        }
    }
}
