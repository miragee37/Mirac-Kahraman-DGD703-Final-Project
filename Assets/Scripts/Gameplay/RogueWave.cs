// Dev Dalga (GDD 3): 5 sn önce derin uyarı kornası + ufukta köpük (görsel kanca olayı), sonra seçilen kıyı bölgesindeki
// oyuncuları yere serip içeri savurur, eşyaları iter. Öldürmez. Fırtına'da çok daha sık gelir.
// [OLAY YÖNETMENİ] Otomatik dalga EventDirector.TryInstant'a sorar (final sessizliğinde gelmez); WarnServer (test) yönetmeni atlar.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class RogueWave : NetworkBehaviour
    {
        public static RogueWave Instance { get; private set; }

        [Tooltip("Kıyı tetik hacimleri (isTrigger). Dalga, gelen yöne en yakın hacmi vurur. Boşsa: alçak ve adanın kenarındaki her yer.")]
        [SerializeField] Collider[] shoreVolumes;
        [Tooltip("İki dalga arası süre aralığı (sn)")]
        [SerializeField] Vector2 interval = new Vector2(110f, 170f);
        [Tooltip("Fırtına değiştiricisinde aralık çarpanı")]
        [SerializeField] float stormIntervalMultiplier = 0.35f;
        [Tooltip("İlk dalga gece başından en erken (sn)")]
        [SerializeField] float firstWaveDelay = 70f;
        [Tooltip("Uyarı ile çarpma arası (sn)")]
        [SerializeField] float warningSeconds = 5f;
        [Tooltip("Oyuncuyu içeri savurma hızı (m/sn)")]
        [SerializeField] float pushSpeed = 8f;
        [Tooltip("Yere serilme süresi (sn)")]
        [SerializeField] float knockdownSeconds = 2.2f;
        [Tooltip("Eşyalara verilen itme (kütle başına m/sn)")]
        [SerializeField] float itemPush = 5f;
        [Tooltip("Hacim yoksa: bu yükseklikten (m) alçak noktalar kıyı sayılır")]
        [SerializeField] float fallbackShoreHeight = 3.2f;
        [Tooltip("Hacim yoksa: ada merkezine bundan (m) uzak noktalar kıyı sayılır")]
        [SerializeField] float fallbackShoreMinRadius = 55f;
        [Tooltip("Hacim yoksa: dalganın vurduğu kıyı yayı (derece)")]
        [SerializeField] float fallbackArcDegrees = 110f;
        [Tooltip("Ada merkezi")]
        [SerializeField] Vector3 islandCenter = Vector3.zero;

        /// <summary>Test: otomatik dalga.</summary>
        public bool AutoSchedule { get; set; } = true;
        /// <summary>Uyarı verildi, çarpma bekleniyor mu?</summary>
        public bool IsIncoming => m_Incoming.Value;
        public float SecondsUntilImpact => IsSpawned && m_Incoming.Value ? Mathf.Max(0f, (float)(m_ImpactTime.Value - NetworkManager.ServerTime.Time)) : 0f;
        /// <summary>Dalganın geldiği yön (adadan dışarı, yatay birim vektör).</summary>
        public Vector3 IncomingFrom => m_FromDir.Value;

        readonly NetworkVariable<bool> m_Incoming = new NetworkVariable<bool>(false);
        readonly NetworkVariable<double> m_ImpactTime = new NetworkVariable<double>(0);
        readonly NetworkVariable<Vector3> m_FromDir = new NetworkVariable<Vector3>(Vector3.forward);
        float m_Next = -1f;
        Collider m_TargetVolume;

        void Awake() { Instance = this; }
        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer) { NightManager.OnNightStartedServer += HandleNightStarted; NightManager.OnNightEndedServer += HandleNightEnded; }
        }
        public override void OnNetworkDespawn()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
        }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        float IntervalNow()
        {
            var nm = NightManager.Instance;
            float k = nm != null && nm.ActiveModifier == ModifierType.Storm ? stormIntervalMultiplier : 1f;
            return Random.Range(interval.x, interval.y) * k;
        }

        void HandleNightStarted()
        {
            var nm = NightManager.Instance;
            bool storm = nm != null && nm.ActiveModifier == ModifierType.Storm;
            m_Next = (storm ? firstWaveDelay * 0.5f : firstWaveDelay) + Random.Range(0f, 30f);
            m_Incoming.Value = false;
        }

        void HandleNightEnded(bool s) { m_Next = -1f; if (IsSpawned) m_Incoming.Value = false; }

        void Update()
        {
            if (!IsSpawned || !IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;
            if (GamePause.IsPaused && m_Incoming.Value) m_ImpactTime.Value += GamePause.FrozenDelta; // [UI/UX] solo pause
            if (m_Incoming.Value)
            {
                if (NetworkManager.ServerTime.Time >= m_ImpactTime.Value) ImpactServer();
                return;
            }
            if (!AutoSchedule || m_Next < 0f) return;
            m_Next -= Time.deltaTime;
            if (m_Next <= 0f)
            {
                m_Next = IntervalNow();
                // [OLAY YÖNETMENİ] anlık tehlike: final sessizliğinde / başka bir şey yeni patladıysa 15 sn sonra tekrar dener
                if (nm.SecondsUntilDawn > warningSeconds + 2f)
                {
                    if (EventDirector.TryInstant(EventKind.RogueWave, false)) WarnServer(Random.Range(0f, 360f));
                    else m_Next = Mathf.Min(m_Next, 15f);
                }
            }
        }

        /// <summary>SUNUCU: verilen yönden (derece, 0 = +Z kuzey) dalga uyarısı başlat.</summary>
        public void WarnServer(float fromAngleDeg)
        {
            if (!IsServer || m_Incoming.Value) return;
            Vector3 dir = Quaternion.Euler(0f, fromAngleDeg, 0f) * Vector3.forward;
            m_TargetVolume = PickVolume(dir);
            if (m_TargetVolume != null)
            {
                Vector3 v = m_TargetVolume.bounds.center - islandCenter; v.y = 0f;
                if (v.sqrMagnitude > 1f) dir = v.normalized;
            }
            m_FromDir.Value = dir;
            m_ImpactTime.Value = NetworkManager.ServerTime.Time + warningSeconds;
            m_Incoming.Value = true;
            Vector3 horizon = islandCenter + dir * (IslandAnchors.IslandRadius + 60f);
            horizon.y = IslandAnchors.SeaLevel;
            WarnRpc(horizon, -dir, warningSeconds);
            if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("toast.wave"), ToastKind.Danger);
        }

        Collider PickVolume(Vector3 dir)
        {
            if (shoreVolumes == null || shoreVolumes.Length == 0) return null;
            Collider best = null; float bestDot = -2f;
            foreach (var c in shoreVolumes)
            {
                if (c == null) continue;
                Vector3 v = c.bounds.center - islandCenter; v.y = 0f;
                float d = v.sqrMagnitude > 0.01f ? Vector3.Dot(v.normalized, dir) : -1f;
                if (d > bestDot) { bestDot = d; best = c; }
            }
            return best;
        }

        bool InHitZone(Vector3 p, Vector3 dir)
        {
            if (m_TargetVolume != null)
            {
                if (!m_TargetVolume.bounds.Contains(p)) return false;
                if (m_TargetVolume is BoxCollider || m_TargetVolume is SphereCollider || m_TargetVolume is CapsuleCollider)
                    return (m_TargetVolume.ClosestPoint(p) - p).sqrMagnitude < 0.0001f;
                return true;
            }
            if (shoreVolumes != null && shoreVolumes.Length > 0) return false;
            Vector3 v = p - islandCenter; v.y = 0f;
            if (v.magnitude < fallbackShoreMinRadius || p.y > fallbackShoreHeight) return false;
            return Vector3.Angle(v, dir) <= fallbackArcDegrees * 0.5f;
        }

        void ImpactServer()
        {
            m_Incoming.Value = false;
            Vector3 dir = m_FromDir.Value;           // adadan dışarı
            Vector3 inland = -dir;
            int hitPlayers = 0;
            foreach (var p in PlayerController.All)
            {
                if (p == null || p.IsGhost) continue;
                if (!InHitZone(p.transform.position, dir)) continue;
                hitPlayers++;
                if (p.Ragdoll != null) p.Ragdoll.KnockdownServer(inland * pushSpeed + Vector3.up * 3.5f, knockdownSeconds);
                else p.PushServer(inland * pushSpeed + Vector3.up * 3f);
            }
            var items = new List<Grabbable>(Grabbable.All);
            foreach (var g in items)
            {
                if (g == null || !g.IsSpawned || g.IsExternallyControlled) continue;
                if (!InHitZone(g.transform.position, dir)) continue;
                if (g.IsHeld) g.ReleaseAllServer();
                g.MarkEnvPushServer(); // [BLOK1] dalga itmesi: hafif çarpmalar değer düşürmesin
                g.AddImpulseServer((inland * itemPush + Vector3.up * itemPush * 0.6f) * g.Mass);
            }
            Vector3 center = m_TargetVolume != null ? m_TargetVolume.bounds.center : islandCenter + dir * (fallbackShoreMinRadius + 15f);
            Sfx.PlayNet("wave_crash", center);
            ImpactRpc(center, inland);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void WarnRpc(Vector3 horizon, Vector3 travelDir, float seconds)
        {
            Sfx.PlayUI("wave_warning");
            GameplayEvents.RaiseRogueWaveWarning(horizon, travelDir, seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ImpactRpc(Vector3 center, Vector3 dir) => GameplayEvents.RaiseRogueWaveHit(center, dir);
    }
}
