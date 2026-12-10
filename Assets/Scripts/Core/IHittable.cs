// Split from IInteractable.cs (one type per file).
using UnityEngine;

namespace Fener.Core
{
    /// <summary>Tokat / İngiliz anahtarı / hayalet itmesi ile vurulabilen şeyler (düşmanlar vb.). SUNUCUDA çağrılır.</summary>
    public interface IHittable
    {
        void OnHitServer(HitInfo hit);
    }
}
