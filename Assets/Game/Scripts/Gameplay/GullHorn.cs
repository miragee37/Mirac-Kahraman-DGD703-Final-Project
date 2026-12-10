// [M3] MARTI DÜDÜĞÜ (absürt kurulum "gullhorn": tünek kutusu + puarlı korna). Kurulunca kutuda bir martı yaşar. Elinde şiş (balık /
// sucuk; çiğ, pişmiş, yanık fark etmez) olan oyuncu yem tablasına [E] → martı yemi yer, tüneğe geçer ve ~60 sn boyunca ~2.6 sn'de bir
// kauçuk puarı gagalar → korna "HONK" (FogManager.MarkHornServer: sisli geçiş sayacı yenilenir). Arada ıskalar (gagası puarı kaçırır).
// Risk: her beslemede %15 martı yemi kapıp 20 sn uçar gider (kornasız); bunların üçte birinde yakındaki küçük bir eşyayı da götürüp
// adanın içine bırakır. "Martı yemi kaptı!". Martı görseli ağsız (Seagull_Visual kopyası); durum NetworkVariable + sunucu zamanı.
// StationSystems ağ nesnesinin altında (kendi NetworkObject'i yok).
using Fener.Audio;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class GullHorn : NetworkBehaviour, IInteractable
    {
        public enum GullState : byte { Home = 0, Eating = 1, Honking = 2, Away = 3 }

        [SerializeField] Installation installation;
        [SerializeField] Transform gull;          // görsel (ağsız)
        [SerializeField] Transform[] wings;       // WingL, WingR (yerel Z'de çırpar)
        [SerializeField] Transform gullEntry;     // kutu içi (evde)
        [SerializeField] Transform gullPerch;     // korna yanındaki tünek
        [SerializeField] Transform feedPoint;     // yem tablası
        [SerializeField] Transform peckTarget;    // puarın üstü
        [SerializeField] Transform bulb;          // pivot taban, Y ezilir
        [SerializeField] Transform hornMouth;
        [SerializeField] GameObject feedVisual;   // tabladaki yem (yerken görünür) — boşsa yok
        [Tooltip("Yem tablası [E] tetikleri (kurulum bitmeden kapalı)")]
        [SerializeField] Collider[] feedColliders;
        [Tooltip("Besleme başına korna süresi (sn)")] [SerializeField] float honkSeconds = 60f;
        [Tooltip("Gagalama aralığı (sn)")] [SerializeField] float peckInterval = 2.6f;
        [Tooltip("Gagalamada ıskalama olasılığı")] [Range(0f, 1f)] [SerializeField] float missChance = 0.12f;
        [Tooltip("Beslemede yemi kapıp kaçma olasılığı")] [Range(0f, 1f)] [SerializeField] float stealChance = 0.15f;
        [Tooltip("Kaçınca kaç sn yok")] [SerializeField] float awaySeconds = 20f;
        [Tooltip("Görsel ölçek")] [SerializeField] float gullScale = 0.55f;

        readonly NetworkVariable<byte> m_State = new NetworkVariable<byte>(0);
        readonly NetworkVariable<double> m_StateAt = new NetworkVariable<double>(0);   // durum başlangıcı (sunucu zamanı)
        readonly NetworkVariable<double> m_HonkUntil = new NetworkVariable<double>(0);
        float m_PeckTimer;
        bool m_ForceSteal, m_ForceNoSteal;
        // istemci
        float m_Squash, m_PeckAnim, m_Flap;
        Vector3 m_FromPos; Quaternion m_FromRot = Quaternion.identity;
        GullState m_VisState = GullState.Home;
        bool m_CollOn = true;

        public static GullHorn Instance { get; private set; }
        public bool IsComplete => installation != null && installation.IsComplete;
        public GullState State => (GullState)m_State.Value;
        public int HonkCountServer { get; private set; }
        public int StealCountServer { get; private set; }
        public Vector3 FeedPosition => feedPoint != null ? feedPoint.position : transform.position + Vector3.up;
        double Now => NetworkManager != null ? NetworkManager.ServerTime.Time : Time.timeAsDouble;

        void Awake() { Instance = this; }
        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (gull != null) { m_FromPos = gull.position; m_FromRot = gull.rotation; }
        }
        public override void OnNetworkDespawn() { if (Instance == this) Instance = null; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        // ---------------------------------------------------------------- IInteractable (yem)
        static Skewer HeldFood(PlayerController p) => p != null && p.Inventory != null ? p.Inventory.EquippedTool as Skewer : null;

        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost || !IsComplete) return "";
            if (State == GullState.Away) return Loc.T("gh.away");
            if (State == GullState.Eating) return Loc.T("gh.eating");
            var food = HeldFood(viewer);
            if (food == null) return Loc.T(State == GullState.Honking ? "gh.needFoodHonking" : "gh.needFood");
            return Loc.T(State == GullState.Honking ? "gh.feedMore" : "gh.feed");
        }

        public bool CanInteract(PlayerController viewer)
            => viewer != null && !viewer.IsGhost && IsComplete && State != GullState.Away && State != GullState.Eating && HeldFood(viewer) != null
               && Vector3.Distance(viewer.transform.position, FeedPosition) < 4f;

        public float HoldDuration => 0f;

        public void OnInteractServer(ulong clientId)
        {
            if (!IsServer || !IsComplete) return;
            var p = PlayerController.Get(clientId);
            if (!CanInteract(p)) return;
            var food = HeldFood(p);
            bool burnt = food.State == SkewerState.Burnt;
            food.DropServer(FeedPosition, Quaternion.identity, Vector3.zero);
            try { if (food.NetworkObject != null && food.NetworkObject.IsSpawned) food.NetworkObject.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Martı yemi despawn: " + e.Message); }
            FeedServer(clientId, burnt);
        }

        /// <summary>SUNUCU: martıyı besle (yem tüketilmiş say). Test kancası da bunu çağırır.</summary>
        public void FeedServer(ulong feeder, bool burnt = false)
        {
            if (!IsServer || !IsComplete || State == GullState.Away) return;
            bool steal = m_ForceSteal || (!m_ForceNoSteal && Random.value < stealChance);
            m_ForceSteal = false;
            Sfx.PlayNet("gull_caw", FeedPosition);
            if (steal)
            {
                StealCountServer++;
                SetState(GullState.Away);
                // Publisher (2026-12-01): martılar eşya kaçırmasın — sadece yemi kapar, eşyalara dokunmaz.
                string what = Fener.AI.Seagull.StealFromPlayers &&Random.value < 0.34f ? StealNearbyItemServer() : null;
                var nm = NightManager.Instance;
                if (nm != null) nm.BroadcastToast(what != null ? Loc.Pack("gh.toast.stoleItem", what) : Loc.Pack("gh.toast.stole"), ToastKind.Warning);
                Sfx.PlayNet("gull_flap", FeedPosition);
                Debug.Log($"[FENER] Martı düdüğü: martı yemi kaptı ({(what ?? "yalnız yem")})");
                return;
            }
            double until = Now + 1.2 + honkSeconds;
            m_HonkUntil.Value = System.Math.Max(m_HonkUntil.Value, until);
            if (State != GullState.Honking) { SetState(GullState.Eating); m_PeckTimer = 0.6f; }
            if (burnt && NightManager.Instance != null) NightManager.Instance.ToastToClient(feeder, Loc.Pack("gh.toast.burnt"), ToastKind.Info);
            Debug.Log("[FENER] Martı düdüğü: martı beslendi");
        }

        /// <summary>SUNUCU test kancası: bir sonraki besleme kaçma mı olsun (true) / hiç kaçmasın (null → normal).</summary>
        public void DebugStealNextServer(bool? steal) { m_ForceSteal = steal == true; m_ForceNoSteal = steal == false; }

        void SetState(GullState s) { m_State.Value = (byte)s; m_StateAt.Value = Now; }

        string StealNearbyItemServer()
        {
            Grabbable best = null; float bd = 7f;
            Vector3 c = transform.position;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || !g.IsSmall || g.Mass > 4f) continue;
                if (g.GetComponent<StationPartItem>() != null) continue;
                float d = Vector3.Distance(g.transform.position, c);
                if (d < bd) { bd = d; best = g; }
            }
            if (best == null) return null;
            // adanın içine (kurulumun -Z yönü = denizden uzak) 10–16 m, zemine bırak
            Vector3 dir = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * -transform.forward; dir.y = 0f;
            Vector3 p = c + dir.normalized * Random.Range(10f, 16f) + Vector3.up * 40f;
            if (Physics.Raycast(p, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > 1.0f) p = hit.point + Vector3.up * 0.4f;
            else p = c + Vector3.up * 0.6f - transform.forward * 3f;
            best.TeleportServer(p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            return string.IsNullOrEmpty(best.DisplayName) ? best.name : best.DisplayName;
        }

        // ---------------------------------------------------------------- sunucu döngüsü
        void Update()
        {
            if (IsSpawned && IsServer) ServerTick(Time.deltaTime);
            ClientVisuals(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            if (!IsComplete) { if (State != GullState.Home) SetState(GullState.Home); return; }
            double now = Now, el = now - m_StateAt.Value;
            switch (State)
            {
                case GullState.Eating:
                    if (el > 1.2) SetState(GullState.Honking);
                    break;
                case GullState.Honking:
                    if (now > m_HonkUntil.Value) { SetState(GullState.Home); break; }
                    m_PeckTimer -= dt;
                    if (m_PeckTimer <= 0f)
                    {
                        m_PeckTimer = peckInterval * Random.Range(0.9f, 1.15f);
                        bool miss = Random.value < missChance;
                        if (!miss)
                        {
                            HonkCountServer++;
                            var fm = FogManager.Instance;
                            if (fm != null) fm.MarkHornServer();
                        }
                        PeckRpc(miss);
                    }
                    break;
                case GullState.Away:
                    if (el > awaySeconds) { SetState(GullState.Home); Sfx.PlayNet("gull_caw", FeedPosition); }
                    break;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PeckRpc(bool miss)
        {
            m_PeckAnim = 1f;
            Vector3 at = hornMouth != null ? hornMouth.position : transform.position + Vector3.up * 1.5f;
            if (miss) { AudioManager.Play("gull_caw", at, 0.8f, Random.Range(1.05f, 1.2f)); return; }
            m_Squash = 1f;
            AudioManager.Play("gull_honk", at, 1f, Random.Range(0.94f, 1.08f));
        }

        // ---------------------------------------------------------------- görünüş (her istemci)
        void ClientVisuals(float dt)
        {
            bool feedOn = IsSpawned && IsComplete;
            if (feedOn != m_CollOn)
            {
                m_CollOn = feedOn;
                if (feedColliders != null) foreach (var c in feedColliders) if (c != null) c.enabled = feedOn;
            }
            m_Squash = Mathf.MoveTowards(m_Squash, 0f, dt * 3.2f);
            m_PeckAnim = Mathf.MoveTowards(m_PeckAnim, 0f, dt * 3.5f);
            if (bulb != null) bulb.localScale = new Vector3(1f + 0.25f * m_Squash, 1f - 0.45f * m_Squash, 1f + 0.25f * m_Squash);
            if (feedVisual != null) { bool v = IsSpawned && State == GullState.Eating; if (feedVisual.activeSelf != v) feedVisual.SetActive(v); }
            if (gull == null) return;
            bool show = IsSpawned && IsComplete;
            if (gull.gameObject.activeSelf != show) gull.gameObject.SetActive(show);
            if (!show) return;
            if (gull.localScale.x != gullScale) gull.localScale = Vector3.one * gullScale;

            var st = IsSpawned ? State : GullState.Home;
            if (st != m_VisState) { m_VisState = st; m_FromPos = gull.position; m_FromRot = gull.rotation; }
            float el = IsSpawned && NetworkManager != null ? (float)(NetworkManager.ServerTime.Time - m_StateAt.Value) : 0f;
            Vector3 seaDir = transform.forward;
            Vector3 targetPos; Quaternion targetRot; bool flying = false;
            switch (st)
            {
                case GullState.Eating:
                    targetPos = Pt(feedPoint) + Vector3.up * 0.02f;
                    targetRot = Quaternion.LookRotation(Flat(Pt(feedPoint) - Pt(gullEntry), seaDir));
                    break;
                case GullState.Honking:
                    targetPos = Pt(gullPerch);
                    targetRot = Quaternion.LookRotation(Flat(Pt(peckTarget) - Pt(gullPerch), seaDir));
                    break;
                case GullState.Away:
                {
                    // denize doğru yükselip uzaklaşır, son 3 sn'de döner
                    float aw = awaySeconds;
                    float outT = Mathf.Clamp01(el / 3f), backT = Mathf.Clamp01((el - (aw - 3f)) / 3f);
                    Vector3 far = transform.position + seaDir * 30f + Vector3.up * 12f + transform.right * 6f;
                    Vector3 home = Pt(gullEntry);
                    targetPos = el < aw - 3f ? Vector3.Lerp(m_FromPos, far, Smooth(outT)) : Vector3.Lerp(far, home, Smooth(backT));
                    targetRot = Quaternion.LookRotation(el < aw - 3f ? Flat(far - m_FromPos, seaDir) : Flat(home - far, -seaDir));
                    flying = true;
                    gull.SetPositionAndRotation(targetPos, Quaternion.Slerp(gull.rotation, targetRot, 1f - Mathf.Exp(-6f * dt)));
                    Flap(dt, true);
                    return;
                }
                default:
                    targetPos = Pt(gullEntry);
                    targetRot = Quaternion.LookRotation(seaDir);
                    break;
            }
            // durum geçişi: 0.6 sn'lik zıplama yayı
            float k = Mathf.Clamp01(el / 0.6f);
            Vector3 pos = Vector3.Lerp(m_FromPos, targetPos, Smooth(k)) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.35f);
            flying = k < 1f && (m_FromPos - targetPos).sqrMagnitude > 0.01f;
            Quaternion rot = Quaternion.Slerp(m_FromRot, targetRot, Smooth(k));
            // gagalama: öne eğil; yerken de kafa sallar; evde hafif soluk
            float pitch = st == GullState.Honking ? 38f * Mathf.Sin(m_PeckAnim * Mathf.PI)
                        : st == GullState.Eating ? 25f * Mathf.Abs(Mathf.Sin(el * 9f))
                        : 3f * Mathf.Sin(Time.time * 1.7f);
            gull.SetPositionAndRotation(pos, rot * Quaternion.Euler(pitch, 0f, 0f));
            Flap(dt, flying);
        }

        void Flap(float dt, bool on)
        {
            if (wings == null) return;
            m_Flap += dt * (on ? 18f : 0f);
            float a = on ? Mathf.Sin(m_Flap) * 40f : 0f;
            for (int i = 0; i < wings.Length; i++) if (wings[i] != null) wings[i].localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? a : -a);
        }

        Vector3 Pt(Transform t) => t != null ? t.position : transform.position + Vector3.up * 1.3f;
        static float Smooth(float t) => t * t * (3f - 2f * t);
        static Vector3 Flat(Vector3 v, Vector3 fallback) { v.y = 0f; return v.sqrMagnitude > 0.0001f ? v.normalized : (fallback.sqrMagnitude > 0.0001f ? fallback : Vector3.forward); }
    }
}
