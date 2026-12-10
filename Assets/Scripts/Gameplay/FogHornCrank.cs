// [M3] El sis düdüğü (fener düzlüğü, kollu-körüklü). [E basılı tut] → kol döner, körük pompalar, ~2.6 sn'de bir derin "BWAAA"
// (tüm adada duyulur) + huni ağzından buhar. Her öttürme FogManager.SoundHornServer() ile "yakında öttü" sayacını yeniler.
// Sisli gecede posta gemisi geçerken düdük çalmalı (kural FogManager + Ship.MailTick). FogManager ile aynı ağ nesnesinde (FogSystems).
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class FogHornCrank : NetworkBehaviour, IHoldInteractable
    {
        [SerializeField] Transform crank;      // yerel X'te döner
        [SerializeField] Transform bellows;    // Y ölçeği 0.55..1
        [SerializeField] Transform hornMouth;  // ileri = ses/buhar yönü
        [Tooltip("Çevirirken öttürme aralığı (sn)")] [SerializeField] float blastInterval = 2.6f;
        [Tooltip("İlk öttürmeye kadar (körük dolsun) (sn)")] [SerializeField] float firstBlastDelay = 0.7f;
        [Tooltip("Kol dönüş hızı (derece/sn)")] [SerializeField] float crankSpeed = 260f;

        readonly NetworkVariable<byte> m_Holders = new NetworkVariable<byte>(0);
        readonly HashSet<ulong> m_Holding = new HashSet<ulong>();
        float m_BlastTimer;
        // istemci
        float m_CrankAngle, m_Spin, m_Pump;
        ParticleSystem m_Puff; Material m_PuffMat;
        SoundHandle m_CrankLoop;
        Quaternion m_CrankBase = Quaternion.identity;

        void Awake() { if (crank != null) m_CrankBase = crank.localRotation; }

        public bool IsCranking => m_Holders.Value > 0;
        public int Holders => m_Holders.Value;
        public Vector3 MouthPosition => hornMouth != null ? hornMouth.position : transform.position + Vector3.up * 1.6f;
        /// <summary>Oyuncunun durup bakacağı nokta (test/bot).</summary>
        public Vector3 GripPosition => crank != null ? crank.position : transform.position + Vector3.up;

        // ---------------------------------------------------------------- IInteractable
        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            if (m_Holders.Value > 0) return Loc.T("fog.horn.cranking");
            return FogManager.IsFoggy ? Loc.T("fog.horn.promptFog") : Loc.T("fog.horn.prompt");
        }
        public bool CanInteract(PlayerController viewer) => viewer != null && !viewer.IsGhost;
        public float HoldDuration => 600f; // kendiliğinden bitmez; tutulduğu sürece öter
        public void OnInteractServer(ulong clientId) { }
        public void OnHoldStartServer(ulong clientId)
        {
            if (!IsServer) return;
            if (m_Holding.Count == 0) m_BlastTimer = firstBlastDelay;
            m_Holding.Add(clientId); m_Holders.Value = (byte)m_Holding.Count;
        }
        public void OnHoldEndServer(ulong clientId, bool completed) { if (!IsServer) return; m_Holding.Remove(clientId); m_Holders.Value = (byte)m_Holding.Count; }

        // ---------------------------------------------------------------- sunucu
        void Update()
        {
            if (IsSpawned && IsServer) ServerTick(Time.deltaTime);
            ClientVisuals(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            if (m_Holding.Count > 0)
            {
                List<ulong> drop = null;
                foreach (var id in m_Holding)
                {
                    var p = PlayerController.Get(id);
                    if (p == null || p.IsGhost || Vector3.Distance(p.transform.position, transform.position) > 5f) (drop ??= new List<ulong>()).Add(id);
                }
                if (drop != null) { foreach (var id in drop) m_Holding.Remove(id); m_Holders.Value = (byte)m_Holding.Count; }
            }
            if (m_Holding.Count == 0) return;
            m_BlastTimer -= dt;
            if (m_BlastTimer > 0f) return;
            m_BlastTimer = blastInterval;
            var fm = FogManager.Instance;
            if (fm != null) fm.SoundHornServer(); else BlastServer();
        }

        /// <summary>SUNUCU: tek öttürme (ses + buhar herkeste). FogManager.SoundHornServer çağırır.</summary>
        public void BlastServer() { if (IsServer && IsSpawned) BlastRpc(); }

        [Rpc(SendTo.ClientsAndHost)]
        void BlastRpc()
        {
            AudioManager.Play("fog_horn_hand", MouthPosition, 1f, Random.Range(0.97f, 1.02f));
            EnsurePuff();
            if (m_Puff != null) m_Puff.Emit(18);
            m_Pump = 1f;
        }

        // ---------------------------------------------------------------- görünüş (her istemci)
        void ClientVisuals(float dt)
        {
            bool on = IsSpawned && m_Holders.Value > 0;
            m_Spin = Mathf.MoveTowards(m_Spin, on ? 1f : 0f, dt * (on ? 2.5f : 1.5f));
            m_CrankAngle = Mathf.Repeat(m_CrankAngle + crankSpeed * m_Spin * dt, 360f);
            if (crank != null) crank.localRotation = m_CrankBase * Quaternion.Euler(m_CrankAngle, 0f, 0f);
            if (bellows != null)
            {
                // körük kolla birlikte iner-kalkar; öttürmede bir kez tam söner
                m_Pump = Mathf.MoveTowards(m_Pump, 0f, dt * 1.2f);
                float cyc = 0.5f + 0.5f * Mathf.Cos(m_CrankAngle * Mathf.Deg2Rad * 0.5f);
                float y = Mathf.Lerp(1f, Mathf.Lerp(0.62f, 1f, cyc), m_Spin) - 0.07f * m_Pump;
                var s = bellows.localScale; s.y = Mathf.Clamp(y, 0.55f, 1f); bellows.localScale = s;
            }
            if (on)
            {
                if (!m_CrankLoop.IsValid || !m_CrankLoop.IsPlaying) m_CrankLoop = AudioManager.PlayAttached("foghorn_crank", crank != null ? crank : transform, true, 0.8f);
            }
            else StopLoop();
        }

        void EnsurePuff()
        {
            if (m_Puff != null) return;
            var baseMat = ParticlePresets.ResolveMaterial(ParticlePresets.MatSmoke);
            if (baseMat != null)
            {
                m_PuffMat = new Material(baseMat) { name = "Mat_FX_HornPuff" };
                if (m_PuffMat.HasProperty("_BaseColor")) m_PuffMat.SetColor("_BaseColor", new Color(0.85f, 0.87f, 0.9f, 0.55f));
            }
            var go = new GameObject("FX_HornPuff");
            go.transform.SetParent(hornMouth != null ? hornMouth : transform, false);
            m_Puff = go.AddComponent<ParticleSystem>();
            m_Puff.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m_PuffMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var m = m_Puff.main;
            m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); m.maxParticles = 80;
            m.startColor = new Color(0.9f, 0.92f, 0.95f, 0.6f);
            var e = m_Puff.emission; e.rateOverTime = 0f;
            var sh = m_Puff.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = 0.18f;
            var sz = m_Puff.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 3.2f));
            var col = m_Puff.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0.4f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var lim = m_Puff.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.15f; lim.limit = 0.6f;
            var vel = m_Puff.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.y = new ParticleSystem.MinMaxCurve(0.35f);
        }

        void StopLoop() { if (m_CrankLoop.IsValid) { m_CrankLoop.Stop(0.25f); m_CrankLoop = SoundHandle.None; } }

        public override void OnNetworkDespawn() { StopLoop(); base.OnNetworkDespawn(); }
        public override void OnDestroy() { StopLoop(); if (m_PuffMat != null) Destroy(m_PuffMat); base.OnDestroy(); }
    }
}
