// [M2] Kurulum parçası (kısa/uzun boru, mancınık parçaları): taşınır (Grabbable; uzun boru requiresTwo), DEĞERSİZ
// (kota/teslim sandığı/-akçe yok, gece temizliğine girmez → sezon boyu yerinde kalır). InstallPoint [E basılı tut] ile tüketir.
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using UnityEngine;

namespace Fener.Items
{
    [RequireComponent(typeof(Grabbable))]
    [DisallowMultipleComponent]
    public class StationPartItem : MonoBehaviour, IItemDescriber
    {
        static readonly List<StationPartItem> s_All = new List<StationPartItem>();
        /// <summary>Sahnedeki tüm kurulum parçaları.</summary>
        public static IReadOnlyList<StationPartItem> All => s_All;

        [Tooltip("Parça türü (hangi kazık noktasına takılır)")]
        [SerializeField] StationPart part = StationPart.PipeShort;

        Grabbable m_Grab;
        public StationPart Part => part;
        public Grabbable Grabbable => m_Grab != null ? m_Grab : (m_Grab = GetComponent<Grabbable>());

        void OnEnable() { if (!s_All.Contains(this)) s_All.Add(this); }
        void OnDisable() { s_All.Remove(this); }

        public string DescribeForPrompt() => Loc.T("st.partHint");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
