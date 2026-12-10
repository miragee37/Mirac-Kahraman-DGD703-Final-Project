// [M2] Dal / odun: kamp ateşinin yakıtı. Taşınır (Grabbable), DEĞERSİZ (kotaya girmez, teslim sandığı almaz).
// Kamp ateşinin halkasına düşünce/atılınca ya da elde tutarken [E] ile ateşe gider (Campfire tüketir).
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Items
{
    [RequireComponent(typeof(Grabbable))]
    [DisallowMultipleComponent]
    public class Firewood : MonoBehaviour
    {
        static readonly List<Firewood> s_All = new List<Firewood>();
        /// <summary>Sahnedeki tüm dal/odunlar (sunucu tüketimi + doğurma sayımı için).</summary>
        public static IReadOnlyList<Firewood> All => s_All;

        [Tooltip("Ateş seviyesine eklenen miktar (0..1). Dal ≈ 0.12, odun ≈ 0.35")]
        [SerializeField] float fuel = 0.12f;
        [Tooltip("Kütük odun mu (false = dal)")]
        [SerializeField] bool isLog;

        Grabbable m_Grab;
        public float Fuel => fuel;
        public bool IsLog => isLog;
        public Grabbable Grabbable => m_Grab != null ? m_Grab : (m_Grab = GetComponent<Grabbable>());

        void OnEnable() { if (!s_All.Contains(this)) s_All.Add(this); }
        void OnDisable() { s_All.Remove(this); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
