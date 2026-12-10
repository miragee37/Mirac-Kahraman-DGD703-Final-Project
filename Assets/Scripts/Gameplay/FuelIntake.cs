// Fener kulesinin dibindeki Yakıt Ağzı: elindeki bidonu/varili yaklaştırıp [E basılı tut] → yakıt akar (fuel_pour sesi), kap boşalınca yok olur.
// Sunucu her karede dökeni doğrular (taşıyor mu, yakın mı, süre aşımı); bırakınca akış durur.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class FuelIntake : NetworkBehaviour, IHoldInteractable
    {
        public static FuelIntake Instance { get; private set; }

        [Tooltip("Döküm hızı (yakıt birimi / sn)")]
        [SerializeField] float pourRate = 9f;
        [Tooltip("Taşınan kap ağza en fazla bu kadar uzak olabilir (m)")]
        [SerializeField] float maxContainerDistance = 4.5f;
        [Tooltip("Döküm sesi tekrar aralığı (sn)")]
        [SerializeField] float pourSoundInterval = 0.9f;
        [Tooltip("Ses / efekt noktası (boşsa bu nesne)")]
        [SerializeField] Transform pourPoint;
        [Tooltip("Dökülürken açılan efekt objesi (akan yakıt, isteğe bağlı)")]
        [SerializeField] GameObject pouringFx;

        readonly NetworkVariable<int> m_Pourers = new NetworkVariable<int>(0);
        readonly Dictionary<ulong, float> m_Active = new Dictionary<ulong, float>();
        readonly List<ulong> m_Tmp = new List<ulong>();
        float m_SoundTimer;

        public bool IsPouring => m_Pourers.Value > 0;
        public float PourRate => pourRate;
        Vector3 PourPos => pourPoint != null ? pourPoint.position : transform.position;

        void Awake() { Instance = this; }
        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Pourers.OnValueChanged += (a, b) => { if (pouringFx != null) pouringFx.SetActive(b > 0); if (b > a) GameplayEvents.RaiseFuelPoured(); };
            if (pouringFx != null) pouringFx.SetActive(m_Pourers.Value > 0);
        }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        static FuelContainer HeldContainer(PlayerController p)
        {
            if (p == null || p.Carry == null) return null;
            var g = p.Carry.HeldItem;
            return g != null ? g.GetComponent<FuelContainer>() : null;
        }

        // ---------------------------------------------------------------- IInteractable
        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            var nm = NightManager.Instance;
            var can = HeldContainer(viewer);
            if (nm == null) return "";
            if (!nm.IsNight) return Loc.T(can != null ? "intake.day" : "intake.name");
            if (nm.Fuel >= nm.MaxFuel - 0.5f) return Loc.T("intake.full");
            if (can == null) return Loc.F("intake.bring", Mathf.RoundToInt(nm.Fuel), Mathf.RoundToInt(nm.MaxFuel));
            if (can.IsEmpty) return Loc.T("intake.empty");
            return Loc.T("p.holdE") + " " + Loc.F("intake.pour", Mathf.CeilToInt(can.Fuel));
        }

        public bool CanInteract(PlayerController viewer)
        {
            var nm = NightManager.Instance;
            if (viewer == null || viewer.IsGhost || nm == null || !nm.IsNight) return false;
            var can = HeldContainer(viewer);
            return can != null && !can.IsEmpty && nm.Fuel < nm.MaxFuel - 0.5f;
        }

        /// <summary>Yerel oyuncunun elindeki kabı boşaltma süresi (ilerleme çubuğu için).</summary>
        public float HoldDuration
        {
            get
            {
                var nm = NightManager.Instance;
                var can = HeldContainer(PlayerController.Local);
                if (can == null || nm == null) return 1f;
                float amount = Mathf.Min(can.Fuel, Mathf.Max(0f, nm.MaxFuel - nm.Fuel));
                return Mathf.Max(0.5f, amount / Mathf.Max(0.1f, pourRate));
            }
        }

        public void OnHoldStartServer(ulong clientId)
        {
            if (!IsServer) return;
            var p = PlayerController.Get(clientId);
            if (!CanInteract(p)) return;
            m_Active[clientId] = Time.time;
            m_Pourers.Value = m_Active.Count;
            m_SoundTimer = 0f;
        }

        public void OnHoldEndServer(ulong clientId, bool completed)
        {
            if (!IsServer) return;
            if (m_Active.Remove(clientId)) m_Pourers.Value = m_Active.Count;
        }

        /// <summary>Basılı tutma bitti (istemcide süre doldu): gecikme payı olarak kalan yakıtı dök.</summary>
        public void OnInteractServer(ulong clientId)
        {
            var p = PlayerController.Get(clientId);
            if (!CanInteract(p)) return;
            PourServer(p, float.MaxValue);
        }

        // ---------------------------------------------------------------- sunucu
        /// <summary>SUNUCU: oyuncunun elindeki kaptan en fazla maxAmount yakıt dök. Dökülen miktarı döndürür.</summary>
        public float PourServer(PlayerController p, float maxAmount)
        {
            var nm = NightManager.Instance;
            var can = HeldContainer(p);
            if (!IsServer || nm == null || can == null || can.IsEmpty) return 0f;
            if (Vector3.Distance(can.transform.position, PourPos) > maxContainerDistance + 1.5f
                && Vector3.Distance(p.transform.position, PourPos) > maxContainerDistance + 1f) return 0f;
            float want = Mathf.Min(maxAmount, can.Fuel);
            float accepted = nm.AddFuelServer(want, p.OwnerClientId);
            if (accepted > 0f) can.TakeFuelServer(accepted);
            return accepted;
        }

        void Update()
        {
            if (!IsSpawned || !IsServer || m_Active.Count == 0) return;
            float dt = Time.deltaTime;
            m_Tmp.Clear();
            bool poured = false;
            foreach (var kv in m_Active)
            {
                var p = PlayerController.Get(kv.Key);
                var can = HeldContainer(p);
                // Güvenlik: bırakmayı kaçırırsak 20 sn sonra dur
                if (p == null || p.IsGhost || can == null || can.IsEmpty || Time.time - kv.Value > 20f || !CanInteract(p)) { m_Tmp.Add(kv.Key); continue; }
                if (PourServer(p, pourRate * dt) > 0f) poured = true;
                else m_Tmp.Add(kv.Key);
            }
            foreach (var id in m_Tmp) m_Active.Remove(id);
            if (m_Pourers.Value != m_Active.Count) m_Pourers.Value = m_Active.Count;

            if (poured)
            {
                m_SoundTimer -= dt;
                if (m_SoundTimer <= 0f) { m_SoundTimer = pourSoundInterval; Sfx.PlayNet("fuel_pour", PourPos); }
            }
        }
    }
}
