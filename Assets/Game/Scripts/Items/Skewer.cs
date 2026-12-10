// [ŞİŞ] Kamp ateşi easter egg'i: sepetten alınan balık/sucuk şiş (alet gibi elde tutulur, oturarak da). Ucu (Tip) yanan ateşin
// üstündeyken sunucu pişirir: ~8 sn çiğ → kızarmış, ~10 sn daha → kömür (SmokePoint'ten duman). Hâl = Raw/Cooked/Burnt çocuklarından biri açık.
// [LMB] Ye: kızarmış → ~60 sn stamina takviyesi; çiğ → "ıyy"; yanık → öksürük + yüz is içinde (~20 sn). Değersiz, gece sonunda silinir.
using Fener.Audio;
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Items
{
    public enum SkewerState : byte { Raw = 0, Cooked = 1, Burnt = 2 }

    public class Skewer : ToolItem
    {
        [Header("Şiş (builder bağlar)")]
        [SerializeField] GameObject raw;
        [SerializeField] GameObject cooked;
        [SerializeField] GameObject burnt;
        [Tooltip("Yemeğin merkezi: ateşe uzaklık buradan ölçülür")]
        [SerializeField] Transform tip;
        [SerializeField] Transform smokePoint;

        [Header("Pişirme")]
        [Tooltip("Çiğ → kızarmış (sn)")] [SerializeField] float cookSeconds = 8f;
        [Tooltip("Kızarmış → kömür (sn)")] [SerializeField] float burnSeconds = 10f;
        [Tooltip("Uç, ateş merkezine yatayda en fazla bu kadar yakın olmalı (m; ateş yarıçapıyla da sınırlı)")]
        [SerializeField] float cookReach = 1.6f;

        readonly NetworkVariable<byte> m_State = new NetworkVariable<byte>(0);
        readonly NetworkVariable<bool> m_Cooking = new NetworkVariable<bool>(false);
        float m_Progress; // sunucu: 0..1 çiğ, 1..2 kızarmış, ≥2 kömür
        bool m_Eaten;
        SoundHandle m_Sizzle;
        ParticleSystem m_Smoke;

        public override ToolType Type => ToolType.Other;
        public SkewerState State => (SkewerState)m_State.Value;
        public bool IsCooking => m_Cooking.Value;
        /// <summary>Sunucu: pişme ilerlemesi (0..2).</summary>
        public float Progress => m_Progress;
        public Vector3 TipPosition => tip != null ? tip.position : transform.position + transform.forward * 0.7f;
        public override string UseHint => Loc.T(State == SkewerState.Cooked ? "sk.useCooked" : State == SkewerState.Burnt ? "sk.useBurnt" : "sk.useRaw");

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            m_State.OnValueChanged += OnStateChanged;
            ApplyState();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            m_State.OnValueChanged -= OnStateChanged;
            if (m_Sizzle.IsValid) m_Sizzle.Stop(0.1f);
            m_Sizzle = SoundHandle.None;
        }

        void OnStateChanged(byte a, byte b) => ApplyState();

        void ApplyState()
        {
            var s = State;
            if (raw != null) raw.SetActive(s == SkewerState.Raw);
            if (cooked != null) cooked.SetActive(s == SkewerState.Cooked);
            if (burnt != null) burnt.SetActive(s == SkewerState.Burnt);
            if (s == SkewerState.Burnt && m_Smoke == null && smokePoint != null)
            {
                m_Smoke = Fener.Visual.ParticlePresets.CreateChimneySmoke(smokePoint);
                var main = m_Smoke.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
                var em = m_Smoke.emission; em.rateOverTime = 9f;
                var sh = m_Smoke.shape; sh.radius = 0.03f;
                var vel = m_Smoke.velocityOverLifetime;
                vel.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.1f); vel.y = new ParticleSystem.MinMaxCurve(0.1f, 0.3f); vel.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            }
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && !m_Eaten) CookTick(Time.deltaTime);

            // cızırtı döngüsü (herkeste)
            bool sizzle = m_Cooking.Value;
            if (sizzle && !m_Sizzle.IsValid) m_Sizzle = AudioManager.PlayAttached("skewer_sizzle", tip != null ? tip : transform, true, 0.8f);
            else if (!sizzle && m_Sizzle.IsValid) { m_Sizzle.Stop(0.3f); m_Sizzle = SoundHandle.None; }
        }

        void CookTick(float dt)
        {
            var fire = Campfire.Instance;
            bool inFire = false;
            if (fire != null && fire.IsLit)
            {
                Vector3 d = TipPosition - fire.Center; float dy = d.y; d.y = 0f;
                inFire = d.magnitude <= Mathf.Min(cookReach, Mathf.Max(0.8f, fire.Radius)) && dy > -0.4f && dy < 1.8f;
            }
            if (m_Cooking.Value != inFire) m_Cooking.Value = inFire;
            if (!inFire) return;
            if (m_Progress < 1f) m_Progress += dt / Mathf.Max(0.5f, cookSeconds);
            else m_Progress += dt / Mathf.Max(0.5f, burnSeconds);
            var s = m_Progress >= 2f ? SkewerState.Burnt : m_Progress >= 1f ? SkewerState.Cooked : SkewerState.Raw;
            if ((byte)s != m_State.Value)
            {
                m_State.Value = (byte)s;
                Debug.Log($"[FENER] Şiş {name}: {s}");
            }
        }

        /// <summary>SUNUCU: test kancası (pişme ilerlemesini doğrudan ayarla).</summary>
        public void DebugSetProgressServer(float p)
        {
            if (!IsServer) return;
            m_Progress = Mathf.Clamp(p, 0f, 2.5f);
            m_State.Value = (byte)(m_Progress >= 2f ? SkewerState.Burnt : m_Progress >= 1f ? SkewerState.Cooked : SkewerState.Raw);
        }

        // ---------------------------------------------------------------- yeme
        protected override void OnUsePrimaryOwner(PlayerController owner)
        {
            if (m_Eaten) return;
            SendUse(0, owner.transform.position, owner.transform.forward);
        }

        protected override void OnUseServer(PlayerController holder, byte action, Vector3 origin, Vector3 direction, GameObject target, Vector3 point)
        {
            if (m_Eaten || holder == null) return;
            m_Eaten = true;
            var st = State;
            m_Cooking.Value = false;
            var basket = SkewerBasket.Instance;
            if (basket != null) basket.OnEatenServer(holder, st);
            DropServer(transform.position, transform.rotation, Vector3.zero);
            try { NetworkObject.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Şiş despawn: " + e.Message); }
        }

        // ---------------------------------------------------------------- [v0.13] ateşe uzatma pozu
        float m_FireBlend; // 0 = boşta pozu, 1 = uç alevlerin üstünde (yumuşatılmış; her istemcide + sunucuda aynı hesap → TipPosition tutarlı)
        static readonly Vector3 GripLocal = new Vector3(0f, 0f, 0.09f);

        /// <summary>Balık mı sucuk mu (HUD ikonu).</summary>
        public bool IsSucuk => displayName != null && displayName.IndexOf("ucuk", System.StringComparison.OrdinalIgnoreCase) >= 0;
        /// <summary>0..1: şiş ateşe uzatılmış poza ne kadar geçti.</summary>
        public float FireBlend => m_FireBlend;

        protected override void GetHeldPose(Transform anchor, PlayerController holder, bool onBelt, out Vector3 pos, out Quaternion rot)
        {
            base.GetHeldPose(anchor, holder, onBelt, out pos, out rot);
            if (onBelt || holder == null) { m_FireBlend = 0f; return; }
            // Yanan ateşe yakınken (≤ ~2.6 m) ve ona doğru bakarken el uzanır, çubuk ucu (yemek) alevlerin üstüne iner.
            var fire = Campfire.Instance;
            float want = 0f; Vector3 target = Vector3.zero;
            if (fire != null && fire.IsLit)
            {
                Vector3 c = fire.Center;
                var look = holder.Look;
                Vector3 eye = look != null ? look.LookOrigin : holder.transform.position + Vector3.up * 1.5f;
                Vector3 to = c - eye; to.y = 0f;
                float dist = to.magnitude;
                Vector3 fwd = look != null ? look.LookDirection : holder.transform.forward; fwd.y = 0f;
                float ang = dist > 0.05f && fwd.sqrMagnitude > 1e-4f ? Vector3.Angle(fwd, to) : 0f;
                want = (1f - Mathf.InverseLerp(2.6f, 3.4f, dist)) * (1f - Mathf.InverseLerp(45f, 75f, ang));
                // [v0.14] merkezden oyuncuya doğru alevlerin ÖN kenarı, alçakta: yemek parlak alev çekirdeğinin ve ışığın
                // ÖNÜNDE kalır (ekranda nişangâhın biraz altında, koyu odunların önünde) → çubuk + yemek ateşe karşı okunur.
                // Pişirme menzili (yatay ≤ min(cookReach, max(0.8, R)), dy −0.4..1.8) değişmedi; 0.85 m hep içinde.
                float reach = Mathf.Min(cookReach, Mathf.Max(0.8f, fire.Radius));
                // + sağ ele doğru yana ve biraz yukarı: nişangâhın altındaki HUD ipucu kutusu (ekran ortası, ~%38–42 yükseklik)
                // yemeği örtmesin; yemek alevlerin sağ-ön kenarına, kutunun üstüne düşer.
                float lat = Mathf.Min(0.42f, (reach - 0.1f) * 0.45f);
                float inset = Mathf.Min(Mathf.Min(0.85f, Mathf.Sqrt(Mathf.Max(0.01f, (reach - 0.1f) * (reach - 0.1f) - lat * lat))), Mathf.Max(0.3f, dist - 0.9f));
                Vector3 toN = dist > 0.05f ? to / dist : Vector3.zero;
                Vector3 right = Vector3.Cross(Vector3.up, toN);
                target = c - toN * inset + right * lat + Vector3.up * 0.36f;
            }
            m_FireBlend = Mathf.MoveTowards(m_FireBlend, want, Time.deltaTime * 2.5f);
            if (m_FireBlend <= 0.001f) return;
            float shaft = (tip != null ? transform.InverseTransformPoint(tip.position).z : 0.72f) - GripLocal.z;
            Vector3 hand = pos + rot * GripLocal;
            Vector3 d = target - hand; float len = d.magnitude;
            if (len < 0.05f) return;
            // kol uzanır: el hedefe doğru en fazla 0.55 m kayar (kalan mesafeyi çubuk karşılar)
            Vector3 hand2 = hand + d / len * Mathf.Clamp(len - shaft, 0f, 0.55f);
            Vector3 dir = target - hand2;
            if (dir.sqrMagnitude < 1e-4f) return;
            Quaternion r2 = Quaternion.LookRotation(dir.normalized, Vector3.up);
            Vector3 p2 = hand2 - r2 * GripLocal;
            float w = Mathf.SmoothStep(0f, 1f, m_FireBlend);
            pos = Vector3.Lerp(pos, p2, w);
            rot = Quaternion.Slerp(rot, r2, w);
        }

        protected override void OnVisibilityChanged(bool visible)
        {
            if (m_Smoke != null) m_Smoke.gameObject.SetActive(visible);
        }
    }
}
