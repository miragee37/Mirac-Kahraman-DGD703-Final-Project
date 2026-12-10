// Deniz feneri: yakıt varken lamba yanar, dişli sağlamken ışın döner, cam isliyse yarı parlaklık. Dönüş açısı sunucu saatine bağlı (herkeste aynı).
// Işının gameplay karşılığı LightSource konileridir (hortlak dondurur); görsel ışın Fener.Visual.LightBeam ile sürülür.
using Fener.Core;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class Lighthouse : NetworkBehaviour
    {
        public static Lighthouse Instance { get; private set; }

        [Header("Işın")]
        [Tooltip("Y ekseninde dönen pivot (görsel ışın bunun altında). Boşsa LightBeam'in pivotu, o da yoksa otomatik oluşturulur.")]
        [SerializeField] Transform beamPivot;
        [Tooltip("Görsel dönen ışın (Fener.Visual.LightBeam). İsteğe bağlı; dönüşü bu bileşen sürer.")]
        [SerializeField] LightBeam beamVisual;
        [Tooltip("Hortlak donduran oyun ışıkları (koni). Boşsa otomatik oluşturulur (sweepBeamCount adet, eşit aralıklı).")]
        [SerializeField] LightSource[] sweepLights;
        [Tooltip("Dönüş hızı (derece/sn)")]
        [SerializeField] float rotationSpeed = 24f;
        [Tooltip("Otomatik oluşturulacak süpürme konisi sayısı (görsel ışın sayısıyla aynı olmalı, genelde 2)")]
        [SerializeField] int sweepBeamCount = 2;
        [Tooltip("Süpürme ışığının oyun menzili (m). Kulübe çevresi dışında adanın çoğunu kapsamalı.")]
        [SerializeField] float sweepRange = 110f;
        [Tooltip("Süpürme konisinin tam açısı (derece). Görselden geniş tutulur ki adayı tarasın.")]
        [SerializeField] float sweepConeAngle = 24f;
        [Tooltip("Süpürme konisinin eğimi (derece, negatif = aşağı)")]
        [SerializeField] float sweepPitch = -8f;
        [Tooltip("Süpürme ışığının çıkış noktası. Boşsa kule tabanından sweepOriginHeight yukarısı. Yaw her zaman görsel ışınla aynıdır.\n" +
                 "Not: Görsel ışın 23 m yüksekten geçer; oyun ışığı daha alçaktan çıkar ki yerdeki hortlakları tarasın (ışık 'yere vuruyor' gibi).")]
        [SerializeField] Transform sweepOrigin;
        [Tooltip("sweepOrigin boşsa: kule tabanından süpürme çıkış yüksekliği (m)")]
        [SerializeField] float sweepOriginHeight = 6f;

        [Header("Lamba ve noktalar")]
        [Tooltip("Lamba odasındaki nokta ışık (yanınca açılır, isteğe bağlı)")]
        [SerializeField] Light lampLight;
        [Tooltip("Fener yanınca açılan objeler (parlayan mercek vb.)")]
        [SerializeField] GameObject[] litObjects;
        [Tooltip("Fener yanmazken açılan objeler (sönük mercek vb.)")]
        [SerializeField] GameObject[] unlitObjects;
        [Tooltip("Lamba merkezi (ses ve hedef işareti). Boşsa pivot.")]
        [SerializeField] Transform lampPoint;
        [Tooltip("Yakıt ağzı noktası (hedef işareti). Boşsa FuelIntake bileşeni.")]
        [SerializeField] Transform intakePoint;

        readonly NetworkVariable<float> m_RotBase = new NetworkVariable<float>(0f);
        readonly NetworkVariable<double> m_RotTime = new NetworkVariable<double>(0);
        readonly NetworkVariable<bool> m_RotActive = new NetworkVariable<bool>(false);

        Transform m_SweepRig;
        float m_LampBaseIntensity = -1f;
        bool m_AppliedLit = true, m_AppliedInit;

        public bool IsLit => NightManager.Instance != null && NightManager.Instance.LampOn;
        public bool IsJammed => Breakdown.IsTypeActive(BreakdownType.GearJam);
        public bool IsSooty => Breakdown.IsTypeActive(BreakdownType.SootyLens);
        /// <summary>Işın dönüyor mu? (yanık ve dişli sağlam)</summary>
        public bool IsRotating => IsLit && !IsJammed;
        /// <summary>Gemiler için: fener yanık ve dönüyor.</summary>
        public bool IsBeamFunctional => IsRotating;
        public float Brightness => IsSooty ? GameBalance.Current.dirtyGlassLightFactor : 1f;
        public float BeamYaw { get; private set; }
        public Transform BeamPivot => beamPivot;
        public LightSource[] SweepLights => sweepLights;
        public Vector3 LampPosition => lampPoint != null ? lampPoint.position : (beamPivot != null ? beamPivot.position : transform.position + Vector3.up * 23f);
        public Vector3 IntakePosition => intakePoint != null ? intakePoint.position : (FuelIntake.Instance != null ? FuelIntake.Instance.transform.position : IslandAnchors.FuelIntakePos);
        /// <summary>Test/ayar: süpürme menzili.</summary>
        public float SweepRange { get => sweepRange; set { sweepRange = Mathf.Max(0.1f, value); if (sweepLights != null) foreach (var l in sweepLights) if (l != null) l.range = sweepRange; } }

        void Awake()
        {
            Instance = this;
            if (beamPivot == null && beamVisual != null) beamPivot = beamVisual.Pivot;
            if (beamPivot == null)
            {
                beamPivot = new GameObject("BeamPivot (auto)").transform;
                beamPivot.SetParent(transform, false);
                beamPivot.localPosition = new Vector3(0f, LighthouseSpec.LensCenterHeight, 0f);
            }
            BuildSweepLights();
            if (lampLight != null) m_LampBaseIntensity = lampLight.intensity;
        }

        void BuildSweepLights()
        {
            if (sweepLights != null && sweepLights.Length > 0)
            {
                foreach (var l in sweepLights) if (l != null) { l.freezesWraiths = true; l.range = sweepRange; }
                return;
            }
            m_SweepRig = new GameObject("SweepRig (auto)").transform;
            m_SweepRig.SetParent(transform, false);
            if (sweepOrigin != null) m_SweepRig.position = sweepOrigin.position;
            else m_SweepRig.localPosition = new Vector3(0f, sweepOriginHeight, 0f);
            int n = Mathf.Max(1, sweepBeamCount);
            sweepLights = new LightSource[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("SweepLight_" + i);
                go.transform.SetParent(m_SweepRig, false);
                go.transform.localRotation = Quaternion.Euler(-sweepPitch, i * 360f / n, 0f);
                var ls = go.AddComponent<LightSource>();
                ls.shape = LightSourceShape.Cone;
                ls.range = sweepRange;
                ls.coneAngle = Mathf.Clamp(sweepConeAngle, 1f, 179f);
                ls.freezesWraiths = true;
                ls.requireLineOfSight = true;
                ls.IsOn = false;
                sweepLights[i] = ls;
            }
        }

        public override void OnNetworkSpawn() { Instance = this; }

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        void Update()
        {
            if (!IsSpawned) return;
            bool rotating = IsRotating;
            double now = NetworkManager.ServerTime.Time;
            if (IsServer && rotating != m_RotActive.Value)
            {
                m_RotBase.Value = CurrentAngle(now);
                m_RotTime.Value = now;
                m_RotActive.Value = rotating;
            }
            float angle = CurrentAngle(now);
            BeamYaw = angle;
            beamPivot.localRotation = Quaternion.Euler(0f, angle, 0f);
            if (m_SweepRig != null)
            {
                if (sweepOrigin != null) m_SweepRig.position = sweepOrigin.position;
                m_SweepRig.rotation = Quaternion.Euler(0f, beamPivot.eulerAngles.y, 0f);
            }
            ApplyLampState();
        }

        float CurrentAngle(double now)
        {
            float a = m_RotBase.Value;
            if (m_RotActive.Value) a += rotationSpeed * (float)(now - m_RotTime.Value);
            return Mathf.Repeat(a, 360f);
        }

        void ApplyLampState()
        {
            bool lit = IsLit;
            float bright = Brightness;
            if (sweepLights != null)
                foreach (var l in sweepLights)
                {
                    if (l == null) continue;
                    l.IsOn = lit;
                    l.intensityFactor = bright;
                }
            if (beamVisual != null)
            {
                beamVisual.SetRotating(false); // dönüşü biz sürüyoruz
                beamVisual.SetOn(lit);
                beamVisual.SetBrightness(bright);
            }
            if (lampLight != null)
            {
                if (m_LampBaseIntensity < 0f) m_LampBaseIntensity = lampLight.intensity;
                lampLight.enabled = lit;
                lampLight.intensity = m_LampBaseIntensity * bright;
            }
            if (!m_AppliedInit || lit != m_AppliedLit)
            {
                m_AppliedInit = true; m_AppliedLit = lit;
                if (litObjects != null) foreach (var g in litObjects) if (g != null) g.SetActive(lit);
                if (unlitObjects != null) foreach (var g in unlitObjects) if (g != null) g.SetActive(!lit);
            }
        }

        /// <summary>Nokta fener ışınının içinde mi? (yanık değilse false)</summary>
        public bool IsPointInSweep(Vector3 p)
        {
            if (!IsLit || sweepLights == null) return false;
            foreach (var l in sweepLights) if (l != null && l.Illuminates(p)) return true;
            return false;
        }
    }
}
