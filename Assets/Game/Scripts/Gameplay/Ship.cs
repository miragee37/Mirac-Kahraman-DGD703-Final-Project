// Ufukta geçen gemi (SUNUCU hareket ettirir, NetworkTransform yayınlar). Kontrol noktasında fener yanık + dönüyorsa selamlar (+akçe),
// sönük/sıkışıksa (veya sis düdüğü bozukken şanssızsa) kayalara bindirir: yan yatar, batar, enkaz batı kumsalına vurur.
using System;
using System.Collections.Generic;
using Fener.Core;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum ShipState : byte { Sailing = 0, Passed = 1, Crashing = 2, Wrecked = 3 }

    public class Ship : NetworkBehaviour
    {
        static readonly List<Ship> s_All = new List<Ship>();
        public static IReadOnlyList<Ship> All => s_All;

        [Tooltip("Seyir hızı (m/sn)")]
        [SerializeField] float speed = 9f;
        [Tooltip("Dönüş keskinliği")]
        [SerializeField] float turnSharpness = 1.2f;
        [Tooltip("Gövde görseli (kazada yan yatar ve batar). Boşsa ilk çocuk.")]
        [SerializeField] Transform hullVisual;
        [Tooltip("Kazada yan yatma açısı (derece)")]
        [SerializeField] float crashTilt = 32f;
        [Tooltip("Kazadan sonra batma derinliği (m)")]
        [SerializeField] float sinkDepth = 3.5f;
        [Tooltip("Batma süresi (sn)")]
        [SerializeField] float sinkSeconds = 25f;
        [Tooltip("Gemi ışıkları (kazada söner, isteğe bağlı)")]
        [SerializeField] GameObject[] shipLights;
        [Tooltip("Kontrol noktasına bu kadar sn kala korna çalar (uyarı)")]
        [SerializeField] float hornWarningSeconds = 20f;
        [Tooltip("Kaza sonrası kaç sn sonra yok olur")]
        [SerializeField] float despawnAfterWreck = 45f;

        readonly NetworkVariable<ShipState> m_State = new NetworkVariable<ShipState>(ShipState.Sailing);
        readonly NetworkVariable<Vector3> m_Checkpoint = new NetworkVariable<Vector3>(Vector3.zero);
        readonly NetworkVariable<double> m_WreckTime = new NetworkVariable<double>(0);
        readonly NetworkVariable<bool> m_Approaching = new NetworkVariable<bool>(false);
        // [POSTA] posta gemisi: daha büyük, yavaş; ~40 sn geçiş penceresinde fener yanık + dönüyor olmalı
        readonly NetworkVariable<bool> m_Mail = new NetworkVariable<bool>(false);
        // [M1] posta gemisi yayı: kayalık geçidine varış anı (gece başından sn, -1 yok). Geç katılan istemciler de görür.
        readonly NetworkVariable<float> m_PassElapsed = new NetworkVariable<float>(-1f);
        public bool IsMail => m_Mail.Value;
        /// <summary>[M1] Posta gemisinin kayalık geçidine varış anı (gece başından sn), yoksa -1.</summary>
        public float PassElapsed => m_PassElapsed.Value;
        bool m_MailWarned, m_MailWindow, m_MailHalf; float m_MailDark, m_MailFogSilent;
        /// <summary>SUNUCU: bu gemi gecenin posta gemisi.</summary>
        public void SetMailServer(float spd) { if (!IsServer) return; m_Mail.Value = true; speed = Mathf.Max(0.5f, spd); ApplyMailLook(); }
        void ApplyMailLook()
        {
            if (!m_Mail.Value) return;
            transform.localScale = Vector3.one * 1.3f;
            if (GetComponent<Fener.Visual.MailShipBeacon>() == null) gameObject.AddComponent<Fener.Visual.MailShipBeacon>();
            if (m_Flagship.Value) ApplyFlagshipLook();
        }
        void HandleMail(bool a, bool b) => ApplyMailLook();

        // [M6] AMİRAL GEMİSİ (Gece 5 finali): posta gemisi yayının büyük, yavaş, daha çok ışık isteyen hâli.
        // Görsel: prefab'da "FlagshipVisual" çocuğu (Visual/Ship_Flagship, PrefabFactory null-güvenli ekler) varsa o, yoksa mevcut gövde × flagshipScale.
        [Tooltip("[M6] Amiral gemisi görseli (Visual/Ship_Flagship; kapalı durur). Boşsa normal gövde büyütülür.")]
        [SerializeField] Transform flagshipVisual;
        [Tooltip("[M6] Amiral görselinin ışıkları (güverte, projektör, seyir fenerleri; kazada söner)")]
        [SerializeField] GameObject[] flagshipLights;
        [Tooltip("[M6] Yalnız posta gövdesine göre konumlu ışıklar (yan seyir fenerleri): amiral görselinde kapanır")]
        [SerializeField] GameObject[] mailOnlyLights;
        readonly NetworkVariable<bool> m_Flagship = new NetworkVariable<bool>(false);
        bool m_FlagLookApplied;
        public bool IsFlagship => m_Flagship.Value;
        /// <summary>[Ses M4–M6] düdük: amiral gemisinde derin/uzun "flagship_horn", posta/küçük gemide "ship_horn".</summary>
        public string HornId => m_Flagship.Value ? "flagship_horn" : "ship_horn";
        /// <summary>[M6] SUNUCU: Büyük Final yuvası (0, 1 posta; 2 amiral), yoksa -1.</summary>
        public int FinaleSlotServer { get; set; } = -1;
        /// <summary>[M6] Bu geminin geçiş penceresi (sn): amiral gemisinde daha uzun.</summary>
        public float WindowSeconds => GameBalance.Current.mailWindowSeconds * (m_Flagship.Value ? Mathf.Max(1f, GameBalance.Current.flagshipWindowFactor) : 1f);
        float FailDarkSeconds => GameBalance.Current.mailFailDarkSeconds * (m_Flagship.Value ? Mathf.Clamp(GameBalance.Current.flagshipFailDarkFactor, 0.1f, 1f) : 1f);
        /// <summary>[M6] SUNUCU: bu posta gemisi amiral gemisi olsun (SetMailServer'dan sonra).</summary>
        public void SetFlagshipServer() { if (!IsServer) return; m_Flagship.Value = true; ApplyMailLook(); }
        void HandleFlagship(bool a, bool b) => ApplyMailLook();
        void ApplyFlagshipLook()
        {
            if (m_FlagLookApplied) return;
            m_FlagLookApplied = true;
            if (flagshipVisual != null)
            {
                if (hullVisual != null && hullVisual != flagshipVisual) hullVisual.gameObject.SetActive(false);
                flagshipVisual.gameObject.SetActive(true);
                hullVisual = flagshipVisual;
                m_HullBasePos = hullVisual.localPosition; m_HullBaseRot = hullVisual.localRotation;
                if (mailOnlyLights != null) foreach (var l in mailOnlyLights) if (l != null) l.SetActive(false);
                // model zaten posta gemisinin 1.6 katı: kök posta ölçeğinde (1.3) kalır, ek ölçek YOK
            }
            else transform.localScale = Vector3.one * 1.3f * Mathf.Max(1f, GameBalance.Current.flagshipScale);
            var beacon = GetComponent<Fener.Visual.MailShipBeacon>();
            if (beacon != null) beacon.Relayout(); // duman/tepe feneri amiral noktalarına
        }

        // [M1] zamanla sürülen rota (sunucu): konum = f(gece süresi) → hızlı sarma/debug atlaması da tutarlı
        Vector3[] m_Arc; float[] m_ArcCum; int m_ArcRouteIdx, m_ArcCheckIdx; float m_ArcStart, m_ArcFinalSpeed;
        /// <summary>Bu gemi duyuruları (ufukta / yarı yol) yapan gemi mi (Gece 3'te iki gemiden ilki).</summary>
        public bool AnnouncesServer { get; set; }

        /// <summary>[M1] SUNUCU: posta gemisi yayını kur. path[0] = ufuk, path[routeIdx] = rota başı, path[checkIdx] = kayalık geçidi.</summary>
        public void InitMailArcServer(Vector3[] path, int routeIdx, int checkIdx, float startElapsed, float passElapsed, float finalSpeed)
        {
            if (!IsServer || path == null || path.Length < 2) return;
            m_Arc = path; m_ArcRouteIdx = Mathf.Clamp(routeIdx, 0, path.Length - 1); m_ArcCheckIdx = Mathf.Clamp(checkIdx, m_ArcRouteIdx, path.Length - 1);
            m_ArcCum = new float[path.Length];
            for (int i = 1; i < path.Length; i++) m_ArcCum[i] = m_ArcCum[i - 1] + FlatDist(path[i - 1], path[i]);
            m_ArcStart = startElapsed; m_ArcFinalSpeed = Mathf.Max(0.5f, finalSpeed);
            m_PassElapsed.Value = passElapsed;
            m_Checkpoint.Value = path[m_ArcCheckIdx];
            speed = m_ArcFinalSpeed;
            ArcPlace(ArcDistance(startElapsed), 0f, true);
        }

        /// <summary>Gece süresine göre yay üzerindeki mesafe.</summary>
        float ArcDistance(float el)
        {
            float tp = m_PassElapsed.Value, t0 = m_ArcStart;
            float dr = m_ArcCum[m_ArcRouteIdx], dc = m_ArcCum[m_ArcCheckIdx], lr = dc - dr, vf = m_ArcFinalSpeed;
            float tf = tp - lr / vf;
            if (el >= tp) return dc + (el - tp) * vf;
            if (tf <= t0 + 1f) return dc * Mathf.Clamp01((el - t0) / Mathf.Max(1f, tp - t0));
            if (el <= tf) return dr * Mathf.Clamp01((el - t0) / Mathf.Max(1f, tf - t0));
            return dr + (el - tf) * vf;
        }

        /// <summary>Yay üzerinde s mesafesine yerleştir; rota sonundaysa false.</summary>
        bool ArcPlace(float s, float dt, bool snap)
        {
            int n = m_Arc.Length;
            if (s >= m_ArcCum[n - 1]) return false;
            int i = 1; while (i < n - 1 && m_ArcCum[i] < s) i++;
            float seg = Mathf.Max(0.001f, m_ArcCum[i] - m_ArcCum[i - 1]);
            Vector3 a = m_Arc[i - 1], b = m_Arc[i];
            Vector3 p = Vector3.Lerp(a, b, Mathf.Clamp01((s - m_ArcCum[i - 1]) / seg)); p.y = transform.position.y;
            Vector3 prev = transform.position;
            transform.position = p;
            if ((p - prev).sqrMagnitude > 900f) snap = true; // hızlı sarma (debug/test atlaması)
            Vector3 dir = b - a; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                var look = Quaternion.LookRotation(dir.normalized);
                transform.rotation = snap ? look : Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-0.6f * dt));
            }
            if (dt > 0f && !snap) { Vector3 v = (p - prev) / dt; v.y = 0f; m_Velocity = v; }
            else if (dir.sqrMagnitude > 0.01f) m_Velocity = dir.normalized * m_ArcFinalSpeed;
            return true;
        }

        void MailTick(float dt)
        {
            var b = GameBalance.Current;
            var nm = NightManager.Instance;
            float el = nm != null ? nm.NightElapsed : 0f;
            float eta = EtaSeconds;
            if (!m_MailHalf && m_PassElapsed.Value > 0f && el >= m_ArcStart + (m_PassElapsed.Value - m_ArcStart) * 0.5f)
            {
                m_MailHalf = true;
                if (m_Manager != null && AnnouncesServer) m_Manager.OnMailHalfwayServer(this);
            }
            if (!m_MailWarned && eta < b.mailWarnSeconds)
            {
                m_MailWarned = true;
                Sfx.PlayNet(HornId, transform.position);
                if (nm != null) { nm.MailWarnServer(); if (nm.Mail != MailState.Crashed) nm.SetMailServer(nm.HourForElapsed(m_PassElapsed.Value), MailState.Approaching); }
            }
            if (!m_Approaching.Value && eta < b.mailWarnSeconds + 10f) m_Approaching.Value = true;
            float win = WindowSeconds; // [M6] amiral gemisi: daha uzun pencere, daha az karanlık toleransı
            if (!m_MailWindow && eta < win * 0.5f) { m_MailWindow = true; m_MailDark = 0f; m_MailFogSilent = 0f; }
            if (!m_MailWindow) return;
            var lh = Lighthouse.Instance;
            bool ok = lh != null ? lh.IsBeamFunctional : (nm != null && nm.LampOn);
            if (!ok) m_MailDark += dt;
            // [M3] sis: gemi geçerken sis düdüğü son ~8 sn içinde ötmüş olmalı; toplam sessizlik sınırı aşılırsa kayalara biner
            if (!FogManager.HornOkForPass) m_MailFogSilent += dt;
            if (m_MailFogSilent > FogManager.SilentFailSeconds && m_MailDark <= FailDarkSeconds)
            {
                m_Evaluated = true;
                StartCrashServer();
                if (nm != null) nm.BroadcastToast(Loc.Pack("toast.shipLost"), ToastKind.Danger);
                if (m_Manager != null) m_Manager.OnMailCrashServer(this);
                Debug.Log("[FENER] Posta gemisi sisi kaybetti: düdük çalınmadı");
                return;
            }
            if (m_MailDark > FailDarkSeconds)
            {
                m_Evaluated = true;
                StartCrashServer();
                if (m_Manager != null) m_Manager.OnMailCrashServer(this);
                return;
            }
            if (el >= m_PassElapsed.Value + win * 0.5f)
            {
                m_Evaluated = true;
                m_State.Value = ShipState.Passed; m_Approaching.Value = false;
                if (m_Manager != null) m_Manager.OnMailPassedServer(this);
            }
        }

        // sunucu
        Vector3[] m_Route;
        int m_Wp;
        ShipManager m_Manager;
        Vector3 m_RockPoint;
        bool m_Evaluated, m_HornPlayed;
        float m_CrashTimer;
        Vector3 m_Velocity;
        Vector3 m_HullBasePos;
        Quaternion m_HullBaseRot;

        public ShipState State => m_State.Value;
        /// <summary>Kontrol noktasına yaklaşıyor (HUD "Gemi yaklaşıyor").</summary>
        public bool IsApproaching => m_Approaching.Value && m_State.Value == ShipState.Sailing;
        /// <summary>Kontrol noktasına tahmini kalan sn.</summary>
        public float EtaSeconds
        {
            get
            {
                var nm = NightManager.Instance;
                if (m_Mail.Value && m_PassElapsed.Value >= 0f && nm != null) return Mathf.Max(0f, m_PassElapsed.Value - nm.NightElapsed); // [M1] yay: kesin saat
                return speed > 0.1f ? Vector3.Distance(FlatPos(transform.position), FlatPos(m_Checkpoint.Value)) / speed : 0f;
            }
        }
        public float Speed { get => speed; set => speed = Mathf.Max(0.5f, value); }
        public event Action<ShipState> OnStateChanged;

        static Vector3 FlatPos(Vector3 v) { v.y = 0f; return v; }

        void Awake()
        {
            if (hullVisual == null && transform.childCount > 0) hullVisual = transform.GetChild(0);
            if (hullVisual != null) { m_HullBasePos = hullVisual.localPosition; m_HullBaseRot = hullVisual.localRotation; }
            var nt = GetComponent<NetworkTransform>();
            if (nt != null) nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            m_State.OnValueChanged += HandleState;
            m_Approaching.OnValueChanged += HandleApproaching;
            m_Mail.OnValueChanged += HandleMail;
            m_Flagship.OnValueChanged += HandleFlagship; // [M6]
            ApplyMailLook();
        }

        public override void OnNetworkDespawn()
        {
            s_All.Remove(this);
            m_State.OnValueChanged -= HandleState;
            m_Approaching.OnValueChanged -= HandleApproaching;
            m_Mail.OnValueChanged -= HandleMail;
            m_Flagship.OnValueChanged -= HandleFlagship;
        }

        public override void OnDestroy() { s_All.Remove(this); base.OnDestroy(); }

        void HandleState(ShipState a, ShipState b)
        {
            if (b == ShipState.Crashing || b == ShipState.Wrecked)
            {
                if (shipLights != null) foreach (var l in shipLights) if (l != null) l.SetActive(false);
                if (flagshipLights != null) foreach (var l in flagshipLights) if (l != null) l.SetActive(false); // [M6]
            }
            if (b == ShipState.Wrecked) GameplayEvents.RaiseShipCrashed(this);
            try { OnStateChanged?.Invoke(b); } catch (Exception e) { Debug.LogException(e); }
        }

        void HandleApproaching(bool a, bool b) { if (b) GameplayEvents.RaiseShipApproaching(this); }

        /// <summary>SUNUCU: rotayı ve kontrol noktasını ata (spawn'dan hemen sonra).</summary>
        public void InitServer(ShipManager manager, Vector3[] route, Vector3 checkpoint, Vector3 rocks)
        {
            m_Manager = manager;
            m_Route = route;
            m_Wp = 1;
            m_RockPoint = rocks;
            m_Checkpoint.Value = checkpoint;
            if (route != null && route.Length > 1)
            {
                Vector3 d = route[1] - route[0]; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d.normalized);
                m_Velocity = d.normalized * speed;
            }
        }

        void Update()
        {
            if (!IsSpawned) return;
            AnimateHull();
            if (!IsServer) return;
            float dt = Time.deltaTime;
            switch (m_State.Value)
            {
                case ShipState.Sailing:
                case ShipState.Passed:
                    Sail(dt);
                    break;
                case ShipState.Crashing:
                    m_CrashTimer += dt;
                    Steer(m_RockPoint, speed * 0.8f, dt);
                    if (FlatDist(transform.position, m_RockPoint) < 6f || m_CrashTimer > 7f) WreckServer();
                    break;
                case ShipState.Wrecked:
                    if (NetworkManager.ServerTime.Time - m_WreckTime.Value > despawnAfterWreck) NetworkObject.Despawn(true);
                    break;
            }
        }

        void Sail(float dt)
        {
            if (m_Arc != null)
            {
                // [M1] posta gemisi: konum gece saatine bağlı (ufuk → rota başı → kayalık geçidi → rota sonu)
                var nm = NightManager.Instance;
                float el = nm != null ? nm.NightElapsed : 0f;
                float s = ArcDistance(el);
                if (!ArcPlace(s, dt, false)) { if (m_State.Value != ShipState.Sailing) NetworkObject.Despawn(true); return; }
                if (m_State.Value == ShipState.Sailing && !m_Evaluated) MailTick(dt);
                return;
            }
            if (m_Route == null || m_Route.Length == 0) return;
            if (m_Wp >= m_Route.Length) { NetworkObject.Despawn(true); return; }
            Vector3 target = m_Route[m_Wp];
            Steer(target, speed, dt);
            if (FlatDist(transform.position, target) < Mathf.Max(6f, speed * 1.2f)) m_Wp++;

            if (m_State.Value == ShipState.Sailing && !m_Evaluated && m_Mail.Value) { MailTick(dt); return; }
            if (m_State.Value == ShipState.Sailing && !m_Evaluated)
            {
                float eta = EtaSeconds;
                if (!m_Approaching.Value && eta < hornWarningSeconds + 25f) m_Approaching.Value = true;
                if (!m_HornPlayed && eta < hornWarningSeconds)
                {
                    m_HornPlayed = true;
                    Sfx.PlayNet(HornId, transform.position);
                }
                float r = m_Manager != null ? m_Manager.CheckpointRadius : 30f;
                if (FlatDist(transform.position, m_Checkpoint.Value) < r)
                {
                    m_Evaluated = true;
                    bool crash = m_Manager != null ? m_Manager.EvaluateServer(this) : false;
                    if (crash) StartCrashServer();
                    else { m_State.Value = ShipState.Passed; m_Approaching.Value = false; }
                }
            }
        }

        void Steer(Vector3 target, float spd, float dt)
        {
            Vector3 to = target - transform.position; to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            Vector3 desired = to.normalized * spd;
            m_Velocity = Vector3.Lerp(m_Velocity, desired, 1f - Mathf.Exp(-turnSharpness * dt));
            Vector3 p = transform.position + m_Velocity * dt;
            p.y = transform.position.y;
            transform.position = p;
            if (m_Velocity.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(m_Velocity.normalized), 1f - Mathf.Exp(-turnSharpness * dt));
        }

        static float FlatDist(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        /// <summary>SUNUCU: selam efektini herkese yayınla.</summary>
        public void SaluteServer(int bonus) { if (IsServer && IsSpawned) SaluteRpc(bonus); }

        [Rpc(SendTo.ClientsAndHost)]
        void SaluteRpc(int bonus) => GameplayEvents.RaiseShipSaluted(this, bonus);

        /// <summary>SUNUCU: kazayı başlat (kayalara yönel).</summary>
        public void StartCrashServer()
        {
            if (!IsServer || m_State.Value >= ShipState.Crashing) return;
            m_Approaching.Value = false;
            m_CrashTimer = 0f;
            m_State.Value = ShipState.Crashing;
            Sfx.PlayNet(HornId, transform.position);
        }

        void WreckServer()
        {
            if (m_State.Value == ShipState.Wrecked) return;
            m_WreckTime.Value = NetworkManager.ServerTime.Time;
            m_State.Value = ShipState.Wrecked;
            Sfx.PlayNet("ship_crash", transform.position);
            if (m_Manager != null) m_Manager.OnShipWreckedServer(this);
        }

        /// <summary>Tüm istemcilerde: kazada yan yatma ve batma.</summary>
        void AnimateHull()
        {
            if (hullVisual == null) return;
            var st = m_State.Value;
            if (st == ShipState.Crashing)
            {
                hullVisual.localRotation = Quaternion.Slerp(hullVisual.localRotation, m_HullBaseRot * Quaternion.Euler(-6f, 0f, crashTilt * 0.35f), Time.deltaTime * 1.5f);
            }
            else if (st == ShipState.Wrecked)
            {
                float t = Mathf.Clamp01((float)(NetworkManager.ServerTime.Time - m_WreckTime.Value) / Mathf.Max(1f, sinkSeconds));
                float e = 1f - (1f - t) * (1f - t);
                hullVisual.localRotation = Quaternion.Slerp(hullVisual.localRotation, m_HullBaseRot * Quaternion.Euler(-10f * e, 0f, crashTilt * Mathf.Lerp(0.6f, 1f, e)), Time.deltaTime * 2f);
                hullVisual.localPosition = m_HullBasePos + Vector3.down * sinkDepth * e;
            }
            else
            {
                // Hafif dalga sallantısı
                float s = Mathf.Sin(Time.time * 0.8f + GetInstanceID()) * 2.2f;
                float p = Mathf.Sin(Time.time * 0.55f + GetInstanceID() * 0.3f) * 1.2f;
                hullVisual.localRotation = m_HullBaseRot * Quaternion.Euler(p, 0f, s);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
