// [M2] Bir istasyon kurulumu (ör. "pipeline" = 5 kazık, "catapult"): N InstallPoint çocuğu. Durum noktaların NetworkVariable'ında;
// burası sayar ve StationManager olaylarını tetikler. StationSystems ağ nesnesinin altında durur (kendi NetworkObject'i yok).
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Gameplay
{
    [DisallowMultipleComponent]
    public class Installation : MonoBehaviour
    {
        [Tooltip("Kimlik: \"pipeline\", \"catapult\" … (StationCatalog)")]
        [SerializeField] string id = StationCatalog.Pipeline;
        [Tooltip("Noktalar (sırayla). Boşsa çocuklardan toplanır.")]
        [SerializeField] InstallPoint[] points;

        bool m_FlowVisual;

        public string Id => id;
        public string DisplayName => StationCatalog.Name(id);
        public IReadOnlyList<InstallPoint> Points { get { Ensure(); return points; } }
        public int Total { get { Ensure(); return points.Length; } }
        public int InstalledCount { get { Ensure(); int n = 0; foreach (var p in points) if (p != null && p.IsInstalled) n++; return n; } }
        public bool IsComplete => Total > 0 && InstalledCount >= Total;

        /// <summary>Bu kurulumun istediği parça türleri (nokta sırasıyla, tekrarsız) — dükkân satırları.</summary>
        public List<StationPart> PartTypes
        {
            get { Ensure(); var l = new List<StationPart>(); foreach (var p in points) if (p != null && !l.Contains(p.Part)) l.Add(p.Part); return l; }
        }
        /// <summary>Bu türden toplam kaç parça gerekir (nokta sayısı).</summary>
        public int NeededOf(StationPart part) { Ensure(); int n = 0; foreach (var p in points) if (p != null && p.Part == part) n++; return n; }
        /// <summary>Bu türden kaç parça takılı.</summary>
        public int InstalledOf(StationPart part) { Ensure(); int n = 0; foreach (var p in points) if (p != null && p.Part == part && p.IsInstalled) n++; return n; }
        public bool Uses(StationPart part) => NeededOf(part) > 0;

        void Ensure()
        {
            if (points == null || points.Length == 0) points = GetComponentsInChildren<InstallPoint>(true);
        }

        public int IndexOf(InstallPoint p) { Ensure(); return System.Array.IndexOf(points, p); }

        /// <summary>Henüz kurulmamış noktaların istediği parçalar.</summary>
        public List<StationPart> MissingParts()
        {
            Ensure();
            var l = new List<StationPart>();
            foreach (var p in points) if (p != null && !p.IsInstalled) l.Add(p.Part);
            return l;
        }

        /// <summary>Tüm noktalardaki akış görselini aç/kapat (boru hattında yakıt akarken).</summary>
        public void SetFlowVisual(bool on)
        {
            Ensure();
            m_FlowVisual = on;
            foreach (var p in points) if (p != null) p.SetFlowVisual(on);
        }
        public bool FlowVisual => m_FlowVisual;

        /// <summary>SUNUCU: tüm noktaları kurulu/boş yap (test kancası, sezon sıfırlama).</summary>
        public void SetAllServer(bool installed)
        {
            Ensure();
            foreach (var p in points) if (p != null) p.SetInstalledServer(installed);
        }

        /// <summary>Herkeste: bir noktanın durumu ağdan değişti.</summary>
        internal void NotifyPointChanged(InstallPoint p, bool was, bool now)
        {
            StationManager.RaisePointChanged(this, p, was, now);
        }
    }
}
