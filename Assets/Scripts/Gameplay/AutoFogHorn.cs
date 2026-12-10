// [M3] OTOMATİK SİS DÜDÜĞÜ (kurulum "autohorn": saat mekanizması + körük, el düdüğüyle aynı kök). Kurulunca sisli gecede
// posta gemisi yaklaşırken/geçerken (NightManager.Mail == Approaching) her ~2.6 sn'de FogManager.SoundHornServer() çağırır; arada
// atmosfer için tek tük öter. Yay gerilimi sisli gecede boşalır (gecenin ~%55'inde biter) → az kalınca uyarı "Düdük saati
// duruyor — kur!" → saat kutusuna bakıp [E basılı tut] ile kurulur (cırcır). Yay boşken geçişte SUSAR (el düdüğü yine çalışır).
// [OLAY YÖNETMENİ] "az kaldı" uyarısı EventDirector'a KÜÇÜK talep; izin gelene dek yay eşikte durur.
// StationSystems ağ nesnesinin altında (kendi NetworkObject'i yok). Görsel: ClockHand yerel Z'de tıklar, ClockGear yerel X'te döner,
// Bellows (pivot taban) öttürmede söner.
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class AutoFogHorn : NetworkBehaviour, IHoldInteractable
    {
        [SerializeField] Installation installation;
        [Tooltip("Saat mekanizması noktası (kurma tetikleri bu kurulunca açılır)")]
        [SerializeField] InstallPoint clockPoint;
        [SerializeField] Transform clockHand;   // yerel Z'de döner
        [SerializeField] Transform clockGear;   // yerel X'te döner
        [SerializeField] Transform bellows;     // Y ölçeği pompa
        [Tooltip("Kurma [E] tetikleri (saat kurulu değilken kapalı)")]
        [SerializeField] Collider[] windColliders;
        [Tooltip("Gemi yaklaşırken öttürme aralığı (sn)")] [SerializeField] float blastInterval = 2.6f;
        [Tooltip("Gemi yokken atmosfer öttürmesi aralığı (sn, min..max)")] [SerializeField] Vector2 ambientInterval = new Vector2(28f, 55f);
        [Tooltip("Dolu yay sisli gecenin bu kesrinde biter")] [SerializeField] float springNightFraction = 0.55f;
        [Tooltip("Bu gerilimin altında uyarı")] [SerializeField] float lowTension = 0.22f;
        [Tooltip("[E] tutarken saniyede kurulan gerilim")] [SerializeField] float windPerSecond = 0.25f;

        readonly NetworkVariable<float> m_Tension = new NetworkVariable<float>(1f);
        readonly NetworkVariable<bool> m_Running = new NetworkVariable<bool>(false);   // saat işliyor (sis + kurulu + gergin)
        readonly NetworkVariable<byte> m_Winders = new NetworkVariable<byte>(0);
        readonly HashSet<ulong> m_Holding = new HashSet<ulong>();
        float m_BlastTimer, m_AmbientTimer = 20f;
        bool m_WasComplete, m_LowWarned, m_EmptyWarned, m_DebugForcePass;
        // istemci
        float m_HandAngle, m_GearAngle, m_TickAcc, m_Pump;
        Quaternion m_HandBase = Quaternion.identity, m_GearBase = Quaternion.identity;
        Vector3 m_BellowsBase = Vector3.one;
        SoundHandle m_TickLoop, m_WindLoop;
        bool m_CollOn = true;

        public static AutoFogHorn Instance { get; private set; }
        public bool IsComplete => installation != null && installation.IsComplete;
        public float Tension => m_Tension.Value;
        public bool IsRunning => m_Running.Value;
        public bool IsWinding => m_Winders.Value > 0;
        /// <summary>Sunucu: bu sezon kaç kez öttü (test).</summary>
        public int BlastCountServer { get; private set; }
        public Vector3 WindPosition => clockGear != null ? clockGear.position : transform.position + Vector3.up;

        void Awake()
        {
            Instance = this;
            if (clockHand != null) m_HandBase = clockHand.localRotation;
            if (clockGear != null) m_GearBase = clockGear.localRotation;
            if (bellows != null) m_BellowsBase = bellows.localScale;
        }

        // ---------------------------------------------------------------- IInteractable (kurma)
        bool ClockInstalled => clockPoint != null ? clockPoint.IsInstalled : IsComplete;

        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost || !ClockInstalled) return "";
            if (m_Winders.Value > 0) return Loc.F("ah.winding", Mathf.RoundToInt(m_Tension.Value * 100f));
            if (!IsComplete) return Loc.F("ah.windPartial", Mathf.RoundToInt(m_Tension.Value * 100f));
            return Loc.F(m_Tension.Value < lowTension ? "ah.windLow" : "ah.wind", Mathf.RoundToInt(m_Tension.Value * 100f));
        }
        public bool CanInteract(PlayerController viewer) => viewer != null && !viewer.IsGhost && ClockInstalled;
        public float HoldDuration => 600f;
        public void OnInteractServer(ulong clientId) { }
        public void OnHoldStartServer(ulong clientId)
        {
            if (!IsServer || !ClockInstalled) return;
            m_Holding.Add(clientId); m_Winders.Value = (byte)m_Holding.Count;
        }
        public void OnHoldEndServer(ulong clientId, bool completed) { if (!IsServer) return; m_Holding.Remove(clientId); m_Winders.Value = (byte)m_Holding.Count; }

        // ---------------------------------------------------------------- sunucu
        public override void OnNetworkSpawn() { Instance = this; }
        public override void OnNetworkDespawn() { StopLoops(); if (Instance == this) Instance = null; }

        void Update()
        {
            if (IsSpawned && IsServer) ServerTick(Time.deltaTime);
            ClientVisuals(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            bool complete = IsComplete;
            if (complete && !m_WasComplete) { m_Tension.Value = 1f; m_LowWarned = m_EmptyWarned = false; } // fabrikadan kurulu gelir
            m_WasComplete = complete;

            // kuranlar (uzaklaşan / hayalet düşer)
            if (m_Holding.Count > 0)
            {
                List<ulong> drop = null;
                foreach (var id in m_Holding)
                {
                    var p = PlayerController.Get(id);
                    if (p == null || p.IsGhost || Vector3.Distance(p.transform.position, WindPosition) > 4.5f) (drop ??= new List<ulong>()).Add(id);
                }
                if (drop != null) { foreach (var id in drop) m_Holding.Remove(id); m_Winders.Value = (byte)m_Holding.Count; }
                if (m_Holding.Count > 0 && ClockInstalled)
                {
                    float t = Mathf.Min(1f, m_Tension.Value + windPerSecond * dt * (m_Holding.Count > 1 ? 1.5f : 1f));
                    if (t != m_Tension.Value) m_Tension.Value = t;
                    if (t > lowTension + 0.1f) { m_LowWarned = false; m_EmptyWarned = false; }
                }
            }

            var nm = NightManager.Instance;
            bool night = nm != null && nm.IsNight;
            bool foggy = FogManager.IsFoggy;
            bool run = complete && night && foggy && m_Tension.Value > 0f;
            if (m_Running.Value != run) m_Running.Value = run;

            // yay boşalır (yalnız sisli gecede saat işlerken; kurulurken boşalmaz)
            if (complete && night && foggy && m_Holding.Count == 0 && m_Tension.Value > 0f)
            {
                float nightLen = nm.NightDuration > 0f ? nm.NightDuration : 1200f;
                float drain = 1f / Mathf.Max(60f, nightLen * springNightFraction);
                float cur = m_Tension.Value;
                float next = Mathf.Max(0f, cur - drain * FinaleDirector.FaultRate * dt); // [M6] Büyük Final: yay daha çabuk boşalır
                // [OLAY YÖNETMENİ] "yay boşalıyor" = KÜÇÜK talep (kurulum uyarısı); izin gelene dek yay eşikte bekler (düdük susmaz)
                if (!m_LowWarned && next < lowTension && (m_LowTicket == null || m_LowTicket.IsFinished))
                    m_LowTicket = EventDirector.Request(EventKind.InstallWarning, EventSize.Small,
                        () => { WarnLowServer(); return true; }, () => m_LowWarned && IsComplete, 600f, 0,
                        () => WarnLowServer(), false, 180f);
                if (!m_LowWarned && m_LowTicket != null && m_LowTicket.IsQueued && next < lowTension) next = Mathf.Min(cur, lowTension);
                if (next != cur) m_Tension.Value = next;
                if (!m_EmptyWarned && m_Tension.Value <= 0f)
                {
                    m_EmptyWarned = true;
                    nm.BroadcastToast(Loc.Pack("ah.toast.stopped"), ToastKind.Danger);
                }
            }

            if (!run) { m_BlastTimer = 0.8f; return; }
            bool pass = m_DebugForcePass || (nm != null && nm.Mail == MailState.Approaching);
            var fm = FogManager.Instance;
            bool handCranking = fm != null && fm.Horn != null && fm.Horn.IsCranking; // el düdüğü çalıyorsa üst üste öttürme
            if (pass)
            {
                m_BlastTimer -= dt;
                if (m_BlastTimer <= 0f)
                {
                    m_BlastTimer = blastInterval;
                    if (!handCranking || !FogManager.HornSoundedRecently) Blast(fm);
                }
            }
            else
            {
                m_AmbientTimer -= dt;
                if (m_AmbientTimer <= 0f)
                {
                    m_AmbientTimer = Random.Range(ambientInterval.x, ambientInterval.y);
                    if (!handCranking) Blast(fm);
                }
            }
        }

        EventTicket m_LowTicket;

        void WarnLowServer()
        {
            if (m_LowWarned) return;
            m_LowWarned = true;
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("ah.toast.low"), ToastKind.Warning);
            Sfx.PlayNet("breakdown_alarm", WindPosition);
        }

        void Blast(FogManager fm)
        {
            BlastCountServer++;
            if (fm != null) fm.SoundHornServer();
            PumpRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PumpRpc() { m_Pump = 1f; }

        /// <summary>SUNUCU test kancası: gemi geçiyormuş gibi davran.</summary>
        public void DebugForcePassServer(bool on) { if (IsServer) { m_DebugForcePass = on; m_BlastTimer = 0.3f; } }
        /// <summary>SUNUCU test kancası: yay gerilimini ayarla.</summary>
        public void DebugSetTensionServer(float t) { if (IsServer) m_Tension.Value = Mathf.Clamp01(t); }

        // ---------------------------------------------------------------- görünüş
        void ClientVisuals(float dt)
        {
            bool clock = IsSpawned && ClockInstalled;
            if (clock != m_CollOn)
            {
                m_CollOn = clock;
                if (windColliders != null) foreach (var c in windColliders) if (c != null) c.enabled = clock;
            }
            bool running = IsSpawned && m_Running.Value;
            bool winding = IsSpawned && m_Winders.Value > 0;
            // akrep: saniyede bir 6° tık (işlerken); kurulurken geri sarar gibi titrer
            if (running)
            {
                m_TickAcc += dt;
                if (m_TickAcc >= 1f) { m_TickAcc -= 1f; m_HandAngle = Mathf.Repeat(m_HandAngle + 6f, 360f); }
            }
            if (clockHand != null) clockHand.localRotation = m_HandBase * Quaternion.Euler(0f, 0f, -m_HandAngle + (winding ? Mathf.Sin(Time.time * 30f) * 1.5f : 0f));
            float gearSpeed = winding ? 220f : running ? 24f : 0f;
            m_GearAngle = Mathf.Repeat(m_GearAngle + gearSpeed * dt, 360f);
            if (clockGear != null) clockGear.localRotation = m_GearBase * Quaternion.Euler(m_GearAngle, 0f, 0f);
            if (bellows != null)
            {
                m_Pump = Mathf.MoveTowards(m_Pump, 0f, dt * 1.4f);
                float breathe = running ? 0.03f * Mathf.Sin(Time.time * 1.2f) : 0f;
                var s = m_BellowsBase; s.y *= Mathf.Clamp(1f - 0.4f * Mathf.Sin(m_Pump * Mathf.PI) + breathe, 0.55f, 1.05f);
                bellows.localScale = s;
            }
            // sesler
            var anchor = clockGear != null ? clockGear : transform;
            if (running && !winding) { if (!m_TickLoop.IsValid || !m_TickLoop.IsPlaying) m_TickLoop = AudioManager.PlayAttached("autohorn_tick", anchor, true, 0.7f); }
            else if (m_TickLoop.IsValid) { m_TickLoop.Stop(0.2f); m_TickLoop = SoundHandle.None; }
            if (winding) { if (!m_WindLoop.IsValid || !m_WindLoop.IsPlaying) m_WindLoop = AudioManager.PlayAttached("crank_ratchet", anchor, true, 0.85f); }
            else if (m_WindLoop.IsValid) { m_WindLoop.Stop(0.15f); m_WindLoop = SoundHandle.None; }
        }

        void StopLoops()
        {
            if (m_TickLoop.IsValid) { m_TickLoop.Stop(0.1f); m_TickLoop = SoundHandle.None; }
            if (m_WindLoop.IsValid) { m_WindLoop.Stop(0.1f); m_WindLoop = SoundHandle.None; }
        }

        public override void OnDestroy() { StopLoops(); if (Instance == this) Instance = null; base.OnDestroy(); }
    }
}
