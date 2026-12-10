// Deniz ve görünmez sınır (GDD 5): denize düşen yerel oyuncu yavaşlar, su üstünde kalır ve kıyıya sürüklenir ("Deniz çok soğuk!").
// Oyun alanının dışına çıkan geri itilir; çok uzaklaşan/batan kıyıya ışınlanır. SUNUCU: denize düşen eşyaları kumsala geri vurdurur.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class OceanBounds : MonoBehaviour
    {
        [Tooltip("Deniz seviyesi (m)")]
        [SerializeField] float seaLevel = IslandAnchors.SeaLevel;
        [Tooltip("Ada merkezi")]
        [SerializeField] Vector3 islandCenter = Vector3.zero;
        [Tooltip("Oyun alanı yarıçapı (m) — bunun dışı geri iter")]
        [SerializeField] float playableRadius = IslandAnchors.PlayableRadius;
        [Tooltip("Suda hız çarpanı")]
        [Range(0.1f, 1f)] [SerializeField] float waterSpeedMultiplier = 0.45f;
        [Tooltip("Suda kıyıya doğru sürüklenme ivmesi (m/sn²)")]
        [SerializeField] float shoreDrift = 3f;
        [Tooltip("Sınır dışında geri itme ivmesi (m/sn²)")]
        [SerializeField] float boundaryPush = 25f;
        [Tooltip("Su yüzeyinde tutma (yüzme) ivmesi (m/sn²)")]
        [SerializeField] float buoyancy = 30f;
        [Tooltip("Kıyıya ışınlanma noktaları (boşsa kulübe doğum noktaları)")]
        [SerializeField] Transform[] shoreReturnPoints;
        [Tooltip("Denize düşen eşyaların vurduğu kumsal noktaları (boşsa SpawnPoints/WreckBeach veya Enkaz Kumsalı)")]
        [SerializeField] Transform[] itemRescuePoints;

        float m_WarnCooldown;
        bool m_InWater, m_SetSpeed;
        float m_ItemTimer;

        public float SeaLevel => seaLevel;
        /// <summary>Yerel oyuncu suda mı?</summary>
        public bool LocalInWater => m_InWater;

        void FixedUpdate()
        {
            var p = PlayerController.Local;
            if (p != null && p.IsSpawned && p.IsOwner) HandleLocal(p, Time.fixedDeltaTime);
            HandleItemsServer(Time.fixedDeltaTime);
        }

        void HandleLocal(PlayerController p, float dt)
        {
            Vector3 pos = p.transform.position;
            Vector3 flat = pos - islandCenter; flat.y = 0f;
            float dist = flat.magnitude;
            Vector3 toCenter = dist > 0.01f ? -flat / dist : Vector3.zero;
            m_WarnCooldown -= dt;

            // Sınır
            if (dist > playableRadius)
            {
                float over = dist - playableRadius;
                p.AddVelocityLocal(toCenter * boundaryPush * dt * (1f + over * 0.3f));
                if (over > 15f) { TeleportToShore(p); return; }
            }

            if (p.IsGhost)
            {
                if (m_SetSpeed) { p.SpeedMultiplier = 1f; m_SetSpeed = false; }
                m_InWater = false;
                return;
            }

            // [M3] kulübe bodrumu deniz seviyesinin altında: orada su/soğuk/kaldırma/kurtarma YOK
            bool cellar = StationAnchors.InsideCellar(pos);
            bool inWater = !cellar && pos.y < seaLevel + 0.15f;
            if (!cellar && pos.y < seaLevel - 10f) { TeleportToShore(p); return; }
            if (inWater)
            {
                if (!m_InWater && m_WarnCooldown <= 0f)
                {
                    m_WarnCooldown = 6f;
                    GameplayEvents.RaiseToast(Loc.T("ui.ColdWater"), ToastKind.Warning);
                    GameplayEvents.RaiseColdWater();
                }
                p.SpeedMultiplier = waterSpeedMultiplier;
                m_SetSpeed = true;
                p.AddVelocityLocal(toCenter * shoreDrift * dt);
                float depth = seaLevel - 0.35f - pos.y;
                var v = p.Body != null ? p.Body.linearVelocity : Vector3.zero;
                if (depth > 0f && v.y < 1.5f) p.AddVelocityLocal(Vector3.up * Mathf.Min(buoyancy * dt, depth * 4f + 0.2f));
                if (v.y < -2f) p.AddVelocityLocal(Vector3.up * (-v.y * 0.25f));
            }
            else if (m_SetSpeed) { p.SpeedMultiplier = 1f; m_SetSpeed = false; }
            m_InWater = inWater;
        }

        void TeleportToShore(PlayerController p)
        {
            Vector3 target = NearestShorePoint(p.transform.position);
            p.TeleportLocal(target, p.Look != null ? p.Look.Yaw : p.transform.eulerAngles.y);
            GameplayEvents.RaiseToast(Loc.T("toast.wavesBack"), ToastKind.Info);
        }

        Vector3 NearestShorePoint(Vector3 from)
        {
            var pts = new List<Vector3>();
            if (shoreReturnPoints != null) foreach (var t in shoreReturnPoints) if (t != null) pts.Add(t.position);
            if (pts.Count == 0 && NightManager.Instance != null) pts.AddRange(NightManager.Instance.GetPlayerSpawns());
            if (pts.Count == 0) pts.AddRange(IslandAnchors.PlayerSpawns);
            Vector3 best = pts[0]; float bd = float.MaxValue;
            foreach (var q in pts) { float d = (q - from).sqrMagnitude; if (d < bd) { bd = d; best = q; } }
            return best + Vector3.up * 0.3f;
        }

        void HandleItemsServer(float dt)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer || !nm.IsListening) return;
            m_ItemTimer -= dt;
            if (m_ItemTimer > 0f) return;
            m_ItemTimer = 0.5f;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.IsExternallyControlled) continue;
                Vector3 pos = g.transform.position;
                Vector3 flat = pos - islandCenter; flat.y = 0f;
                if (pos.y > seaLevel - 1.5f && flat.magnitude < playableRadius + 6f) continue;
                if (StationAnchors.InsideCellar(pos)) continue; // [M3] bodrum
                Vector3 target = RescuePoint(pos) + Vector3.up * 1.0f;
                g.TeleportServer(target, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }
            foreach (var t in ToolItem.All)
            {
                if (t == null || !t.IsSpawned || t.IsHeld) continue;
                Vector3 pos = t.transform.position;
                if (pos.y > seaLevel - 1.5f || StationAnchors.InsideCellar(pos)) continue; // [M3] bodrum
                t.DropServer(RescuePoint(pos) + Vector3.up * 1.0f, Quaternion.identity, Vector3.zero);
            }
        }

        Vector3 RescuePoint(Vector3 from)
        {
            var pts = new List<Vector3>();
            if (itemRescuePoints != null) foreach (var t in itemRescuePoints) if (t != null) pts.Add(t.position);
            if (pts.Count == 0) { var go = GameObject.Find("SpawnPoints/WreckBeach"); if (go != null) foreach (Transform c in go.transform) pts.Add(c.position); }
            if (pts.Count == 0) pts.Add(IslandAnchors.WreckBeach);
            Vector3 best = pts[0]; float bd = float.MaxValue;
            foreach (var q in pts) { float d = (q - from).sqrMagnitude; if (d < bd) { bd = d; best = q; } }
            return best;
        }

        void OnDisable()
        {
            var p = PlayerController.Local;
            if (m_SetSpeed && p != null) p.SpeedMultiplier = 1f;
            m_SetSpeed = false;
        }
    }
}
