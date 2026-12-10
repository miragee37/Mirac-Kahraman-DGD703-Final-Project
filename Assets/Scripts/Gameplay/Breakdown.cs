// Arıza temel sınıfı (GDD 3): [E basılı tut] ile tamir; ilerleme sunucuda birikir ve yarıda bırakılınca kaybolmaz.
// İki kişi aynı anda tutarsa hızlanır. Basılı tutma süre aşımı, uzaklaşma ve bayılma sunucuda denetlenir. Alarm sesi + Türkçe bildirim.
using System;
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public abstract class Breakdown : NetworkBehaviour, IHoldInteractable
    {
        static readonly List<Breakdown> s_All = new List<Breakdown>();
        /// <summary>Sahnedeki bütün arıza noktaları (her istemcide).</summary>
        public static IReadOnlyList<Breakdown> All => s_All;

        /// <summary>Bu türden etkin bir arıza var mı?</summary>
        public static bool IsTypeActive(BreakdownType t)
        {
            for (int i = 0; i < s_All.Count; i++) { var b = s_All[i]; if (b != null && b.IsActive && b.Type == t) return true; }
            return false;
        }
        public static int ActiveCount { get { int n = 0; foreach (var b in s_All) if (b != null && b.IsActive) n++; return n; } }
        public static Breakdown Find(BreakdownType t) { foreach (var b in s_All) if (b != null && b.Type == t) return b; return null; }

        [Header("Arıza")]
        [Tooltip("Arızanın görüldüğü yer (bildirim ve hedef metni, ör. \"lamba odası\")")]
        [SerializeField] protected string locationName = "";
        [Tooltip("Etkileşim collider'ı (arıza yokken kapatılır ki başka şeyleri engellemesin). Boşsa çocuklarda aranır.")]
        [SerializeField] protected Collider interactCollider;
        [Tooltip("Arıza varken açılan objeler (duman, kıvılcım, isli cam, birikinti...)")]
        [SerializeField] protected GameObject[] brokenVisuals;
        [Tooltip("Sağlamken açılan objeler")]
        [SerializeField] protected GameObject[] workingVisuals;
        [Tooltip("Alarm ve tamir seslerinin çıktığı nokta (boşsa bu nesne)")]
        [SerializeField] protected Transform soundPoint;
        [Tooltip("İki kişi aynı anda tamir ederken hız çarpanı")]
        [SerializeField] protected float twoPersonSpeedMultiplier = 1.5f;
        [Tooltip("Tamir sürerken döngü sesi (ör. crank_ratchet, wipe). Boşsa aralıklı tik sesi çalar.")]
        [SerializeField] protected string repairLoopSfx = "";
        [Tooltip("Döngü sesi yoksa aralıklı çalan tamir sesi")]
        [SerializeField] protected string repairTickSfx = "wrench_tighten";
        [Tooltip("Tamir bitince çalan ses")]
        [SerializeField] protected string repairDoneSfx = "wrench_tighten";
        [Tooltip("İstemcide tamamlanınca sunucuda bu ilerlemenin üstündeyse kabul et (gecikme payı)")]
        [Range(0.3f, 1f)] [SerializeField] float completeTolerance = 0.6f;

        readonly NetworkVariable<bool> m_Active = new NetworkVariable<bool>(false);
        readonly NetworkVariable<float> m_Progress = new NetworkVariable<float>(0f);
        readonly NetworkVariable<int> m_HolderCount = new NetworkVariable<int>(0);

        readonly Dictionary<ulong, float> m_Holders = new Dictionary<ulong, float>();
        readonly List<ulong> m_Tmp = new List<ulong>();
        float m_ServerProgress, m_TickTimer, m_SyncTimer;
        SoundHandle m_Loop;

        public abstract BreakdownType Type { get; }
        public virtual string DisplayName => BreakdownCatalog.Name(Type);
        public string LocationName => Loc.Name(locationName);
        /// <summary>HUD hedef metni ("Dişli sıkıştı — lamba odası").</summary>
        public abstract string ObjectiveText { get; }
        /// <summary>İpucundaki fiil ("Kolu çevir").</summary>
        protected virtual string RepairVerb => Loc.T("bd.verb");
        /// <summary>Bu oyuncu tek başına kaç sn'de tamir eder?</summary>
        public abstract float RepairSecondsFor(PlayerController holder);
        /// <summary>İpucuna eklenecek ek bilgi (ör. "anahtarla daha hızlı").</summary>
        protected virtual string ExtraHint(PlayerController viewer) => "";

        public bool IsActive => m_Active.Value;
        /// <summary>[LEFTOVERS] Etkileşim tetiği (test/işaret için).</summary>
        public Collider InteractCollider => interactCollider;
        public float Progress01 => m_Progress.Value;
        public int HolderCount => m_HolderCount.Value;
        public Vector3 SoundPos => soundPoint != null ? soundPoint.position : transform.position;
        public event Action<bool> OnActiveChanged;

        protected virtual void Awake()
        {
            if (interactCollider == null) interactCollider = GetComponentInChildren<Collider>(true);
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            m_Active.OnValueChanged += HandleActiveChanged;
            m_HolderCount.OnValueChanged += HandleHoldersChanged;
            ApplyVisuals(m_Active.Value);
        }

        public override void OnNetworkDespawn()
        {
            s_All.Remove(this);
            m_Active.OnValueChanged -= HandleActiveChanged;
            m_HolderCount.OnValueChanged -= HandleHoldersChanged;
            StopLoop();
        }

        public override void OnDestroy() { s_All.Remove(this); StopLoop(); base.OnDestroy(); }

        void HandleActiveChanged(bool a, bool b)
        {
            ApplyVisuals(b);
            OnActiveStateChangedLocal(b);
            if (b) GameplayEvents.RaiseBreakdownStarted(this); else { GameplayEvents.RaiseBreakdownRepaired(this); StopLoop(); }
            try { OnActiveChanged?.Invoke(b); } catch (Exception e) { Debug.LogException(e); }
        }

        void HandleHoldersChanged(int a, int b)
        {
            if (string.IsNullOrEmpty(repairLoopSfx)) return;
            if (b > 0 && m_Active.Value)
            {
                if (!m_Loop.IsValid || !m_Loop.IsPlaying) m_Loop = AudioManager.PlayAttached(repairLoopSfx, soundPoint != null ? soundPoint : transform, true, 0.9f);
                if (m_Loop.IsValid) AudioManager.SetHandlePitch(m_Loop, b >= 2 ? 1.12f : 1f); // [v0.13 ses] iki kişi daha hızlı çevirir
            }
            else StopLoop();
        }

        void StopLoop() { if (m_Loop.IsValid) { m_Loop.Stop(0.15f); m_Loop = SoundHandle.None; } }

        protected virtual void ApplyVisuals(bool broken)
        {
            if (interactCollider != null) interactCollider.enabled = broken;
            if (brokenVisuals != null) foreach (var g in brokenVisuals) if (g != null) g.SetActive(broken);
            if (workingVisuals != null) foreach (var g in workingVisuals) if (g != null) g.SetActive(!broken);
        }

        /// <summary>Tüm istemcilerde: etkin durum değişti (alt sınıf görselleri için).</summary>
        protected virtual void OnActiveStateChangedLocal(bool active) { }
        /// <summary>SUNUCU: arıza başladı.</summary>
        protected virtual void OnActivatedServer() { }
        /// <summary>SUNUCU: arıza giderildi.</summary>
        protected virtual void OnRepairedServer() { }

        // ---------------------------------------------------------------- IInteractable
        public virtual string GetPrompt(PlayerController viewer)
        {
            if (!IsSpawned || !m_Active.Value || viewer == null) return "";
            if (viewer.IsGhost) return Loc.F("bd.ghostView", DisplayName);
            string pct = m_Progress.Value > 0.01f ? (Loc.IsTurkish ? $" (%{Mathf.RoundToInt(m_Progress.Value * 100f)})" : $" ({Mathf.RoundToInt(m_Progress.Value * 100f)}%)") : "";
            string help = m_HolderCount.Value == 1 ? Loc.T("bd.help") : "";
            return $"{Loc.T("p.holdE")} {RepairVerb}: {DisplayName}{pct}{help}{ExtraHint(viewer)}";
        }

        public virtual bool CanInteract(PlayerController viewer)
        {
            var nm = NightManager.Instance;
            return IsSpawned && m_Active.Value && viewer != null && !viewer.IsGhost && (nm == null || nm.IsNight);
        }

        /// <summary>İstemci: yerel oyuncu için kalan tamir süresi (ilerleme çubuğu).</summary>
        public float HoldDuration
        {
            get
            {
                var local = PlayerController.Local;
                float secs = local != null ? RepairSecondsFor(local) : 5f;
                int expected = Mathf.Max(1, m_HolderCount.Value + (IsLocalCounted() ? 0 : 1));
                float rate = 1f / Mathf.Max(0.1f, secs) * (expected >= 2 ? twoPersonSpeedMultiplier : 1f);
                return Mathf.Max(0.3f, (1f - m_Progress.Value) / rate);
            }
        }

        bool IsLocalCounted()
        {
            var local = PlayerController.Local;
            return local != null && local.Interactor != null && local.Interactor.IsHoldingInteract && ReferenceEquals(local.Interactor.CurrentInteractable, this);
        }

        public void OnHoldStartServer(ulong clientId)
        {
            if (!IsServer || !m_Active.Value) return;
            var p = PlayerController.Get(clientId);
            if (!CanInteract(p)) return;
            m_Holders[clientId] = Time.time;
            m_HolderCount.Value = m_Holders.Count;
        }

        public void OnHoldEndServer(ulong clientId, bool completed)
        {
            if (!IsServer) return;
            if (m_Holders.Remove(clientId)) m_HolderCount.Value = m_Holders.Count;
        }

        public void OnInteractServer(ulong clientId)
        {
            if (!IsServer || !m_Active.Value) return;
            if (m_ServerProgress >= completeTolerance) RepairServer(clientId);
        }

        // ---------------------------------------------------------------- sunucu
        void Update()
        {
            if (!IsSpawned || !IsServer || !m_Active.Value) return;
            if (m_Holders.Count == 0) return;
            float dt = Time.deltaTime;

            // Tutanları doğrula (bayıldı, ayrıldı, uzaklaştı, süre aşımı)
            m_Tmp.Clear();
            float best = 0f;
            foreach (var kv in m_Holders)
            {
                var p = PlayerController.Get(kv.Key);
                float secs = p != null ? RepairSecondsFor(p) : 1f;
                bool far = p != null && Vector3.Distance(p.transform.position, transform.position) > 7f;
                bool timeout = Time.time - kv.Value > secs * 2f + 4f;
                if (p == null || p.IsGhost || far || timeout || (p.Ragdoll != null && p.Ragdoll.IsDown)) { m_Tmp.Add(kv.Key); continue; }
                best = Mathf.Max(best, 1f / Mathf.Max(0.1f, secs));
            }
            foreach (var id in m_Tmp) m_Holders.Remove(id);
            if (m_HolderCount.Value != m_Holders.Count) m_HolderCount.Value = m_Holders.Count;
            if (m_Holders.Count == 0) return;

            float rate = best * (m_Holders.Count >= 2 ? twoPersonSpeedMultiplier : 1f);
            m_ServerProgress = Mathf.Min(1f, m_ServerProgress + rate * dt);
            m_SyncTimer -= dt;
            if (m_SyncTimer <= 0f || m_ServerProgress >= 1f) { m_SyncTimer = 0.1f; m_Progress.Value = m_ServerProgress; }

            if (string.IsNullOrEmpty(repairLoopSfx) && !string.IsNullOrEmpty(repairTickSfx))
            {
                m_TickTimer -= dt;
                if (m_TickTimer <= 0f) { m_TickTimer = 0.75f; Sfx.PlayNet(repairTickSfx, SoundPos); }
            }

            if (m_ServerProgress >= 1f)
            {
                ulong first = ulong.MaxValue;
                foreach (var id in m_Holders.Keys) { first = id; break; }
                RepairServer(first);
            }
        }

        /// <summary>SUNUCU: arızayı başlat.</summary>
        public bool ActivateServer()
        {
            if (!IsServer || !IsSpawned || m_Active.Value) return false;
            m_ServerProgress = 0f; m_Progress.Value = 0f;
            m_Holders.Clear(); m_HolderCount.Value = 0;
            m_Active.Value = true;
            Sfx.PlayNet("breakdown_alarm", SoundPos);
            if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(ObjectiveText, ToastKind.Warning);
            OnActivatedServer();
            return true;
        }

        /// <summary>SUNUCU: arızayı gider (tamir eden oyuncular istatistik alır).</summary>
        public void RepairServer(ulong byClient = ulong.MaxValue)
        {
            if (!IsServer || !m_Active.Value) return;
            var nm = NightManager.Instance;
            if (nm != null)
            {
                if (m_Holders.Count > 0) foreach (var id in m_Holders.Keys) nm.RecordRepairServer(id);
                else nm.RecordRepairServer(byClient);
            }
            m_Holders.Clear(); m_HolderCount.Value = 0;
            m_ServerProgress = 1f; m_Progress.Value = 1f;
            m_Active.Value = false;
            if (!string.IsNullOrEmpty(repairDoneSfx)) Sfx.PlayNet(repairDoneSfx, SoundPos);
            if (nm != null) nm.BroadcastToast(Loc.Pack("toast.repaired", Loc.K(BreakdownCatalog.Key(Type))), ToastKind.Good);
            OnRepairedServer();
        }

        /// <summary>SUNUCU: gece sonunda sessizce sıfırla.</summary>
        public void ResetServer()
        {
            if (!IsServer) return;
            m_Holders.Clear();
            if (IsSpawned) { m_HolderCount.Value = 0; m_Progress.Value = 0f; }
            m_ServerProgress = 0f;
            if (IsSpawned && m_Active.Value) { m_Active.Value = false; OnRepairedServer(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
