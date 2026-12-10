// Yakıt bidonu / varili: içindeki yakıt miktarı ağ üzerinden senkron. Fener Yakıt Ağzı (Gameplay) TakeFuelServer ile boşaltır.
// Boşalınca (isteğe bağlı) yok olur — GDD: boş bidon tekrar bulunmaz.
using System;
using Unity.Netcode;
using Fener.Core;
using UnityEngine;

namespace Fener.Items
{
    [RequireComponent(typeof(Grabbable))]
    public class FuelContainer : NetworkBehaviour, IItemDescriber
    {
        /// <summary>SUNUCU: doğarken miktar çarpanı (Bol Yakıt → 1.5).</summary>
        public static float AmountMultiplier = 1f;

        [Tooltip("Kap kapasitesi (fener yakıt birimi). Bidon ~12, varil ~35")]
        [SerializeField] float capacity = 12f;
        [Tooltip("Doğarken dolu mu? (false: rastgele %40–100)")]
        [SerializeField] bool spawnFull = true;
        [Tooltip("Boşalınca despawn et")]
        [SerializeField] bool destroyWhenEmpty = true;

        readonly NetworkVariable<float> m_Fuel = new NetworkVariable<float>(-1f);
        bool m_SetExternally;

        public float Fuel => Mathf.Max(0f, m_Fuel.Value);
        public float Capacity => capacity;
        public float Fill01 => capacity > 0f ? Mathf.Clamp01(Fuel / (capacity * Mathf.Max(1f, AmountMultiplier))) : 0f;
        public bool IsEmpty => Fuel <= 0.001f;
        public Grabbable Grabbable { get; private set; }
        public event Action<float> OnFuelChanged;

        void Awake() { Grabbable = GetComponent<Grabbable>(); }

        public override void OnNetworkSpawn()
        {
            m_Fuel.OnValueChanged += HandleChanged;
            if (!IsServer) return;
            if (m_SetExternally) m_Fuel.Value = m_Pending;
            else if (m_Fuel.Value < 0f)
                m_Fuel.Value = capacity * AmountMultiplier * (spawnFull ? 1f : UnityEngine.Random.Range(0.4f, 1f));
        }
        float m_Pending;

        public override void OnNetworkDespawn() { m_Fuel.OnValueChanged -= HandleChanged; }

        void HandleChanged(float a, float b) => OnFuelChanged?.Invoke(b);

        public void SetFuelServer(float amount)
        {
            m_SetExternally = true;
            m_Pending = Mathf.Max(0f, amount);
            if (IsSpawned && IsServer) m_Fuel.Value = m_Pending;
        }

        /// <summary>SUNUCU: en fazla maxAmount kadar yakıt alır, alınan miktarı döndürür. Boşalırsa (ayar açıksa) despawn olur.</summary>
        public float TakeFuelServer(float maxAmount)
        {
            if (!IsServer || maxAmount <= 0f) return 0f;
            float take = Mathf.Min(Fuel, maxAmount);
            m_Fuel.Value = Fuel - take;
            if (IsEmpty && destroyWhenEmpty) StartCoroutine(DespawnSoon());
            return take;
        }

        /// <summary>SUNUCU: tamamını boşaltır.</summary>
        public float DrainAllServer() => TakeFuelServer(float.MaxValue);

        System.Collections.IEnumerator DespawnSoon()
        {
            yield return null;
            if (Grabbable != null) Grabbable.ReleaseAllServer();
            if (NetworkObject != null && NetworkObject.IsSpawned) NetworkObject.Despawn(true);
        }

        public string DescribeForPrompt() => Loc.F("it.fuel", Mathf.CeilToInt(Fuel));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { AmountMultiplier = 1f; }
    }
}
