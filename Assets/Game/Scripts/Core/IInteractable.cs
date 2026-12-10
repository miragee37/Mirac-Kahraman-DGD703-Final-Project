// Ortak sözleşmeler (GDD bölüm 10): etkileşim arayüzü, oyun evresi, vurulabilir nesneler.
// PlayerInteractor raycast ile IInteractable arar (collider'ın parent'larında da arar).
using UnityEngine;

namespace Fener.Core
{
    /// <summary>Etkileşim: PlayerInteractor raycast ile bunu arar (collider'ın parent'ında da arar).</summary>
    public interface IInteractable
    {
        /// <summary>"" ise ipucu gösterilmez. Örn: "[E] Yakıt doldur", "[E basılı tut] Tamir et".</summary>
        string GetPrompt(Fener.Player.PlayerController viewer);
        /// <summary>İstemcide (ipucu/girdi için) ve sunucuda (doğrulama için) çağrılabilir.</summary>
        bool CanInteract(Fener.Player.PlayerController viewer);
        /// <summary>0 = anında; &gt;0 = E basılı tutma süresi (sn). Dinamik olabilir (ör. 2 kişi → yarı süre).</summary>
        float HoldDuration { get; }
        /// <summary>SUNUCUDA çağrılır (PlayerInteractor ServerRpc üzerinden).</summary>
        void OnInteractServer(ulong clientId);
    }

    /// <summary>
    /// İsteğe bağlı: basılı tutma başlarken/biterken sunucuya haber almak isteyen etkileşimler
    /// (ör. 2 kişi aynı anda tamir ediyor mu saymak için).
    /// </summary>
    public interface IHoldInteractable : IInteractable
    {
        void OnHoldStartServer(ulong clientId);
        /// <param name="completed">true: süre doldu ve OnInteractServer çağrıldı; false: yarıda bırakıldı.</param>
        void OnHoldEndServer(ulong clientId, bool completed);
    }

    /// <summary>[POLISH] NetworkObject altında olmayan, sahibin yerelde işlediği etkileşim (ör. bank oturağı).</summary>
    public interface ILocalInteractable : IInteractable
    {
        void OnInteractLocal(Fener.Player.PlayerController who);
    }

    public enum GamePhase { Hub, Night, Results, GameOver }

    public enum HitKind : byte { Slap = 0, Wrench = 1, GhostPush = 2, Kick = 3, Other = 4 }

    /// <summary>Tokat / İngiliz anahtarı / hayalet itmesi ile vurulabilen şeyler (düşmanlar vb.). SUNUCUDA çağrılır.</summary>
    public interface IHittable
    {
        void OnHitServer(HitInfo hit);
    }

    public struct HitInfo
    {
        public Vector3 point;
        public Vector3 direction;   // normalize
        public float force;         // itme büyüklüğü (impulse)
        public ulong attackerClientId;
        public HitKind kind;
    }
}
