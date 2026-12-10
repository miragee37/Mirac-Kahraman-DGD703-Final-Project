// [M3] Kaya düşmesi (GDD Gece 2 + ilke A): gecenin ~%30'unda uyarı ("tepeden taş sesi") → 4 sn sonra 3 kaya ambar ağılının batı çit
// boşluğuna düşer (gürleme, toz, yakındakilere kamera sarsıntısı) ve ambar yolunu kapatır. Her kaya N kazma vuruşunda (varsayılan 6;
// iki kişi vurursa iki kat hızlı) Rubble'a (collider'sız moloz) döner; 2. kayanın içinden değerli eşya çıkar (ValuableSocket).
// Kayalar o gece kırılana dek kalır, gece sonunda/kulübede kalkar. Gece 2'den önce yoktur. Sonsuz modda her gece %35 olasılık.
// [OLAY YÖNETMENİ] Zamanı gelince EventDirector'a BÜYÜK (öncelikli) talep; TriggerServer (test) yönetmeni atlar.
// Sunucu yetkili: kaya başına NetworkVariable<byte> (0 yok, 1..N sağlam/kalan vuruş, 255 moloz) → geç katılan doğru görür.
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class Rockfall : NetworkBehaviour
    {
        public static Rockfall Instance { get; private set; }
        /// <summary>Test: otomatik tetiklemeyi kapatır.</summary>
        public static bool DebugDisableAuto;

        public const byte Gone = 0, RubbleState = 255;

        [Tooltip("Kaya kökleri (sanat Rockfall_1..3: Intact / Rubble / DustPoint / ValuableSocket)")]
        [SerializeField] Transform[] boulders = new Transform[3];
        [Tooltip("Bir kayayı kırmak için kazma vuruşu")]
        [SerializeField] int hitsToBreak = 6;
        [Tooltip("Gece 2: tetiklenme anı (gece süresinin oranı)")]
        [Range(0f, 1f)] [SerializeField] float night2At = 0.3f;
        [Tooltip("Sonsuz mod: gece başına olasılık")]
        [Range(0f, 1f)] [SerializeField] float endlessChance = 0.35f;
        [Tooltip("Uyarı ile düşüş arası (sn)")]
        [SerializeField] float warnLead = 4f;
        [Tooltip("Düşüş animasyonu: başlangıç yüksekliği (m) / süre (sn)")]
        [SerializeField] float fallHeight = 7f, fallTime = 0.6f;

        readonly NetworkVariable<byte> m_S0 = new NetworkVariable<byte>(Gone);
        readonly NetworkVariable<byte> m_S1 = new NetworkVariable<byte>(Gone);
        readonly NetworkVariable<byte> m_S2 = new NetworkVariable<byte>(Gone);

        Transform[] m_Intact, m_Rubble, m_Dust, m_Socket;
        Vector3[] m_IntactBase;
        float[] m_FallT;
        float m_TriggerAt = -1f;
        bool m_Warned;

        public int Count => boulders != null ? Mathf.Min(3, boulders.Length) : 0;
        public int HitsToBreak => Mathf.Max(1, hitsToBreak);
        public byte State(int i) => S(i).Value;
        public bool IsIntact(int i) { byte s = State(i); return s != Gone && s != RubbleState; }
        public bool IsRubble(int i) => State(i) == RubbleState;
        public bool AnyIntact { get { for (int i = 0; i < Count; i++) if (IsIntact(i)) return true; return false; } }
        public bool HasFallen { get { for (int i = 0; i < Count; i++) if (State(i) != Gone) return true; return false; } }
        /// <summary>Kalan vuruş (sağlamken).</summary>
        public int HitsLeft(int i) => IsIntact(i) ? State(i) : 0;
        public Vector3 Center(int i) => m_Dust != null && m_Dust[i] != null ? m_Dust[i].position : (boulders[i] != null ? boulders[i].position + Vector3.up : Vector3.zero);
        public Transform Boulder(int i) => boulders[i];
        /// <summary>Sunucu: tetiklenme zamanı (gece sn; -1 bu gece yok).</summary>
        public float TriggerAt => m_TriggerAt;

        NetworkVariable<byte> S(int i) => i == 0 ? m_S0 : (i == 1 ? m_S1 : m_S2);

        void Awake()
        {
            int n = Count;
            m_Intact = new Transform[n]; m_Rubble = new Transform[n]; m_Dust = new Transform[n]; m_Socket = new Transform[n];
            m_IntactBase = new Vector3[n]; m_FallT = new float[n];
            for (int i = 0; i < n; i++)
            {
                m_FallT[i] = 1f;
                var b = boulders[i]; if (b == null) continue;
                m_Intact[i] = b.Find("Intact"); m_Rubble[i] = b.Find("Rubble"); m_Dust[i] = b.Find("DustPoint"); m_Socket[i] = b.Find("ValuableSocket");
                if (m_Intact[i] != null) m_IntactBase[i] = m_Intact[i].localPosition;
                var bb = b.GetComponent<RockfallBoulder>(); if (bb != null) bb.Bind(this, i);
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_S0.OnValueChanged += (a, b) => OnStateChanged(0, a, b);
            m_S1.OnValueChanged += (a, b) => OnStateChanged(1, a, b);
            m_S2.OnValueChanged += (a, b) => OnStateChanged(2, a, b);
            for (int i = 0; i < Count; i++) Apply(i);
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnNightEndedServer += HandleNightEnded;
                NightManager.OnHubStartedServer += ClearServer;
                NightManager.OnRunResetServer += ClearServer;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            NightManager.OnHubStartedServer -= ClearServer;
            NightManager.OnRunResetServer -= ClearServer;
        }

        // ---------------------------------------------------------------- sunucu: zamanlama
        void HandleNightStarted()
        {
            ClearServer();
            m_TriggerAt = -1f; m_Warned = false;
            var nm = NightManager.Instance;
            if (nm == null || DebugDisableAuto) return;
            if (nm.NightIndex == 1) m_TriggerAt = nm.NightDuration * night2At;
            else if (nm.IsEndless)
            {
                var rng = new System.Random(nm.NightSeed ^ 0x5EED);
                if (rng.NextDouble() < endlessChance) m_TriggerAt = nm.NightDuration * (0.25f + (float)rng.NextDouble() * 0.3f);
            }
            if (m_TriggerAt > 0f) Debug.Log($"[FENER] Kaya düşmesi bu gece {m_TriggerAt:F0}. sn'de");
        }

        void HandleNightEnded(bool success) { ClearServer(); m_TriggerAt = -1f; }

        void Update()
        {
            if (IsSpawned && IsServer) ServerTick();
            AnimateFall();
        }

        void ServerTick()
        {
            if (m_TriggerAt <= 0f) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;
            float el = nm.NightElapsed;
            if (!m_Warned)
            {
                // [OLAY YÖNETMENİ] zamanı gelince BÜYÜK talep (öncelikli); izin gelince uyarı → warnLead sn sonra düşüş
                if (el >= m_TriggerAt - warnLead && (m_Ticket == null || m_Ticket.IsFinished))
                    m_Ticket = EventDirector.Request(EventKind.Rockfall, EventSize.Big, StartDirected,
                        () => m_TriggerAt > 0f || AnyIntact, queueWait, 10, () => { m_TriggerAt = -1f; Debug.Log("[FENER] Kaya düşmesi bu gece sığmadı (yönetmen)"); },
                        false, occupySeconds);
                return;
            }
            if (el >= m_TriggerAt) { m_TriggerAt = -1f; FallServer(); }
        }

        [Tooltip("[Olay yönetmeni] Kuyrukta en çok bekleme (sn)")] [SerializeField] float queueWait = 300f;
        [Tooltip("[Olay yönetmeni] Kırılmayan kayalar BÜYÜK slotu en çok bu kadar sn tutar")] [SerializeField] float occupySeconds = 180f;
        EventTicket m_Ticket;

        bool StartDirected()
        {
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight || m_TriggerAt <= 0f) return false;
            m_Warned = true; WarnServer();
            m_TriggerAt = nm.NightElapsed + warnLead;
            return true;
        }

        void WarnServer()
        {
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("rock.warn"), ToastKind.Warning);
            Sfx.PlayNet("rock_rumble", Count > 1 ? Center(1) + Vector3.up * 8f : transform.position);
        }

        /// <summary>SUNUCU / test: kaya düşmesini başlatır (immediate=false: önce uyarı, warnLead sn sonra düşer).</summary>
        public void TriggerServer(bool immediate)
        {
            if (!IsServer) return;
            var nm = NightManager.Instance;
            if (immediate || nm == null || !nm.IsNight) { m_TriggerAt = -1f; FallServer(); return; }
            // zorla yol: yönetmeni atlar (uyarı şimdi, düşüş warnLead sn sonra)
            m_Warned = true; WarnServer();
            m_TriggerAt = nm.NightElapsed + warnLead;
        }

        void FallServer()
        {
            if (!IsServer) return;
            for (int i = 0; i < Count; i++)
            {
                if (boulders[i] == null) continue;
                ClearSpaceServer(i);
                S(i).Value = (byte)Mathf.Clamp(HitsToBreak, 1, 254);
            }
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("rock.fell"), ToastKind.Warning);
            Sfx.PlayNet("rock_rumble", Center(Mathf.Min(1, Count - 1)));
            Debug.Log("[FENER] Kaya düşmesi: ambar yolu kapandı");
        }

        /// <summary>SUNUCU: tüm kayaları kaldırır (gece sonu, kulübe, sezon sıfırlama, test).</summary>
        public void ClearServer()
        {
            if (!IsServer) return;
            for (int i = 0; i < Count; i++) S(i).Value = Gone;
        }

        /// <summary>Kayanın düşeceği yerdeki oyuncu ve eşyaları kayanın dışına (gelen tarafa) iter — içine gömülmesinler.</summary>
        void ClearSpaceServer(int i)
        {
            Vector3 c = boulders[i].position;
            float r = StationAnchors.RockfallDefs[i].radius + 0.5f;
            foreach (var pc in PlayerController.All)
            {
                if (pc == null || pc.IsGhost) continue;
                Vector3 d = pc.transform.position - c;
                if (Mathf.Abs(d.y) > 4f) continue;
                Vector3 f = FenerUtil.Flat(d);
                if (f.magnitude > r) continue;
                Vector3 dir = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.left;
                pc.TeleportServer(Ground(c + dir * (r + 0.8f)) + Vector3.up * 0.1f);
            }
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld) continue;
                Vector3 d = g.transform.position - c;
                if (Mathf.Abs(d.y) > 4f) continue;
                Vector3 f = FenerUtil.Flat(d);
                if (f.magnitude > r) continue;
                Vector3 dir = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.left;
                g.TeleportServer(Ground(c + dir * (r + 0.8f)) + Vector3.up * 0.6f, g.transform.rotation);
            }
        }

        static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, p.y + 20f, p.z), Vector3.down, out var hit, 60f, (1 << Layers.Default) | (1 << Layers.Environment), QueryTriggerInteraction.Ignore))
                return hit.point;
            return p;
        }

        // ---------------------------------------------------------------- sunucu: vuruş
        /// <summary>SUNUCU (SwingTool): isabet noktası bir sağlam kayadaysa vuruşu işler. pickaxe=false (balta) → yalnız ses, hasar yok.</summary>
        public bool TryHitServer(Vector3 point, PlayerController holder, bool pickaxe)
        {
            if (!IsServer) return false;
            int best = -1; float bd = 0.9f;
            for (int i = 0; i < Count; i++)
            {
                if (!IsIntact(i) || m_Intact[i] == null) continue;
                var col = m_Intact[i].GetComponentInChildren<Collider>();
                if (col == null) continue;
                float d = Vector3.Distance(col.ClosestPoint(point), point);
                if (d < bd) { bd = d; best = i; }
            }
            if (best < 0) return false;
            if (!pickaxe) { Sfx.PlayNet("pick_hit_rock", point); return true; }
            int left = State(best) - 1;
            if (left <= 0) BreakServer(best, holder);
            else S(best).Value = (byte)left;
            return true;
        }

        /// <summary>SUNUCU / test: kayayı hemen kırar.</summary>
        public void BreakServer(int i, PlayerController by = null)
        {
            if (!IsServer || !IsIntact(i)) return;
            S(i).Value = RubbleState;
            var nm = NightManager.Instance;
            if (i == StationAnchors.RockfallValuableIndex) SpawnValuableServer(i);
            if (nm != null) nm.BroadcastToast(Loc.Pack(AnyIntact ? "rock.broken" : "rock.cleared"), ToastKind.Info);
            Debug.Log($"[FENER] Kaya {i + 1} kırıldı{(by != null ? " (" + by.Nickname + ")" : "")}");
        }

        void SpawnValuableServer(int i)
        {
            var sd = SpawnDirector.Instance;
            var gp = sd != null ? sd.Prefabs : null;
            if (gp == null) return;
            var nm = NightManager.Instance;
            var rng = new System.Random(nm != null ? nm.NightSeed ^ 0x40C : 7);
            GameObject prefab = null;
            for (int k = 0; k < 6 && prefab == null; k++)
            {
                var p = gp.PickValuable(nm != null ? nm.NightIndex : 1, rng, true);
                var rb = p != null ? p.GetComponent<Rigidbody>() : null;
                if (p != null && (rb == null || rb.mass <= 12f)) prefab = p; // kayanın içinden fıçı/sandık çıkmasın
            }
            if (prefab == null) return;
            Vector3 pos = (m_Socket[i] != null ? m_Socket[i].position : Center(i)) + Vector3.up * 0.25f;
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
            if (no != null)
            {
                var g = no.GetComponent<Grabbable>();
                if (g != null) { g.MarkEnvPushServer(); g.AddImpulseServer(new Vector3(-1.2f, 2.2f, 0f) * Mathf.Max(1f, g.Mass * 0.5f), null); }
                if (nm != null) nm.BroadcastToast(Loc.Pack("rock.valuable"), ToastKind.Info);
            }
        }

        // ---------------------------------------------------------------- görsel (herkes)
        void Apply(int i)
        {
            byte s = State(i);
            if (m_Intact[i] != null) m_Intact[i].gameObject.SetActive(s != Gone && s != RubbleState);
            if (m_Rubble[i] != null) m_Rubble[i].gameObject.SetActive(s == RubbleState);
            if (s == Gone || s == RubbleState) { m_FallT[i] = 1f; if (m_Intact[i] != null) m_Intact[i].localPosition = m_IntactBase[i]; }
        }

        void OnStateChanged(int i, byte prev, byte cur)
        {
            Apply(i);
            Vector3 c = Center(i);
            if (prev == Gone && cur != Gone && cur != RubbleState)
            {
                m_FallT[i] = 0f; AnimateFall();
                return;
            }
            if (cur == RubbleState && prev != Gone)
            {
                ParticlePresets.SpawnBreakBurst(c, new Color(0.42f, 0.42f, 0.44f), 40);
                Sfx.Play("rock_break", c);
                ShakeNear(c, 14f, 0.45f);
                return;
            }
            if (cur != Gone && cur != RubbleState && cur < prev)
            {
                ParticlePresets.SpawnBreakBurst(c + Vector3.up * 0.2f, new Color(0.5f, 0.5f, 0.5f), 8);
                Sfx.Play("pick_hit_rock", c);
            }
        }

        void AnimateFall()
        {
            if (m_FallT == null) return;
            for (int i = 0; i < m_FallT.Length; i++)
            {
                if (m_FallT[i] >= 1f || m_Intact[i] == null) continue;
                float delay = i * 0.18f; // kayalar sırayla iner
                m_FallT[i] = Mathf.Min(1f, m_FallT[i] + Time.deltaTime / Mathf.Max(0.05f, fallTime + delay));
                float t = Mathf.Clamp01((m_FallT[i] * (fallTime + delay) - delay) / fallTime);
                m_Intact[i].localPosition = m_IntactBase[i] + Vector3.up * fallHeight * (1f - t * t);
                if (m_FallT[i] >= 1f)
                {
                    m_Intact[i].localPosition = m_IntactBase[i];
                    Vector3 c = Center(i);
                    ParticlePresets.SpawnBreakBurst(c - Vector3.up * 0.6f, new Color(0.55f, 0.5f, 0.42f), 30);
                    Sfx.Play("rock_break", c, 0.7f, 0.8f);
                    ShakeNear(c, 25f, 0.6f);
                }
            }
        }

        static void ShakeNear(Vector3 c, float radius, float max)
        {
            var me = PlayerController.Local;
            if (me == null || me.Look == null) return;
            float d = Vector3.Distance(me.transform.position, c);
            if (d < radius) me.Look.AddShake(Mathf.Lerp(max, 0.1f, d / radius));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; DebugDisableAuto = false; }
    }
}
