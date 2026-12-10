// [M3] Sallanan el aleti temeli (Kazma, Balta): LMB → geriye kalkış + iniş; vuruş anında (iniş ortası) sahip istemci gözden kısa
// küre ışını atar (menzil ~2.4 m), isabeti sunucuya yollar. Sunucu: kaya düşmesi kayası → Rockfall; ağ nesnesi (yengeç/martı/eşya) →
// İngiliz anahtarı gibi itme; ağaç (Balta) → OnTreeHitServer. Kulübe rafına değil bodrum rafına konur (Cellar), rafta kinematik durur.
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using UnityEngine;

namespace Fener.Items
{
    public abstract class SwingTool : ToolItem
    {
        public const byte ActSwing = 0, ActHit = 1, ActTree = 2;

        [Header("Sallama")]
        [Tooltip("Sallama süresi (sn)")] [SerializeField] protected float swingDuration = 0.5f;
        [Tooltip("İniş açısı (derece)")] [SerializeField] protected float swingAngle = 80f;
        [Tooltip("İki vuruş arası en kısa süre (sn)")] [SerializeField] protected float cooldown = 0.65f;
        [Tooltip("Vuruş menzili (m, gözden)")] [SerializeField] protected float range = 2.5f;
        [Tooltip("Vuruş noktası (sanat: StrikePoint)")] [SerializeField] protected Transform strikePoint;
        [Tooltip("Yengeç/martı/eşya itme kuvveti")] [SerializeField] protected float impulse = 6f;

        [Header("[v0.15.2 JUICE] Vuruş hissi (yalnız yerel görsel)")]
        [Tooltip("İsabette elde alet + kamera kısa donması (sn). Time.timeScale'e dokunulmaz.")] [SerializeField] protected float hitStopTime = 0.05f;
        [Tooltip("İsabette kameranın aşağı dürtülmesi (derece)")] [SerializeField] protected float hitPunch = 1.6f;
        [Tooltip("Kalkışta geriye çekilme (anticipation) açısı (derece)")] [SerializeField] protected float windupAngle = 50f;
        [Tooltip("Boşa sallamada ileri savrulma (follow-through) fazlası (derece)")] [SerializeField] protected float followThrough = 14f;
        [Tooltip("İsabette geri tepme (derece)")] [SerializeField] protected float recoilAngle = 22f;

        float m_SwingT = 1f;
        float m_LastUse = -10f;
        bool m_PendingImpact;
        PlayerController m_Owner;
        bool m_Recoil;          // son vuruş bir şeye çarptı (geri tepme pozu)
        float m_HitStopUntil = -1f;

        const float ImpactAt = 0.55f;

        public float Range => range;
        public Vector3 StrikePosition => strikePoint != null ? strikePoint.position : transform.position;
        /// <summary>Bu alet kaya kırar mı (Kazma: evet).</summary>
        public virtual bool BreaksRock => false;
        /// <summary>Son sahip vuruşunun sonucu (test): 0 yok, 1 ağ nesnesi/kaya, 2 ağaç, 3 statik yüzey.</summary>
        public int LastLocalImpact { get; private set; }

        protected override void LateUpdate()
        {
            if (m_SwingT < 1f && Time.time >= m_HitStopUntil) // [JUICE] hit-stop: alet vuruş pozunda kısa donar
            {
                m_SwingT = Mathf.Min(1f, m_SwingT + Time.deltaTime / Mathf.Max(0.05f, swingDuration));
                if (m_PendingImpact && m_SwingT >= ImpactAt) { m_PendingImpact = false; ImpactOwner(); }
            }
            base.LateUpdate();
        }

        /// <summary>[v0.15.2 JUICE] Kalkış/anticipation (0–0.38, hızlı kalkıp tepede asılı kalır) → ivmelenen iniş (0.38–0.55, vuruş anı)
        /// → isabette geri tepme / boşta ileri savrulma (follow-through) → yaylanarak dinlenme pozuna dönüş.</summary>
        protected override void GetHeldPose(Transform anchor, PlayerController holder, bool onBelt, out Vector3 pos, out Quaternion rot)
        {
            base.GetHeldPose(anchor, holder, onBelt, out pos, out rot);
            if (onBelt || m_SwingT >= 1f) return;
            float t = m_SwingT, a, roll;
            if (t < 0.38f)
            {
                float u = t / 0.38f;
                float e = 1f - (1f - u) * (1f - u) * (1f - u); // ease-out: hızla kalk, tepede bekle
                a = -windupAngle * e;
                roll = -8f * e;
            }
            else if (t < ImpactAt)
            {
                float u = (t - 0.38f) / (ImpactAt - 0.38f);
                float e = u * u; // ease-in: giderek hızlanan iniş
                a = Mathf.Lerp(-windupAngle, swingAngle, e);
                roll = Mathf.Lerp(-8f, 6f, e);
            }
            else
            {
                float u = (t - ImpactAt) / (1f - ImpactAt);
                a = Mathf.Lerp(swingAngle, 0f, Mathf.SmoothStep(0f, 1f, u));
                if (m_Recoil) a -= recoilAngle * Mathf.Sin(Mathf.Clamp01(u / 0.3f) * Mathf.PI);
                else a += followThrough * Mathf.Sin(Mathf.Clamp01(u / 0.4f) * Mathf.PI);
                a += 5f * Mathf.Sin(u * Mathf.PI * 3f) * (1f - u) * (1f - u) * Mathf.Clamp01(u * 3f); // dinlenirken küçük yaylanma
                roll = Mathf.Lerp(6f, 0f, Mathf.SmoothStep(0f, 1f, u));
            }
            rot = Quaternion.AngleAxis(roll, anchor.forward) * Quaternion.AngleAxis(a, anchor.right) * rot;
            pos += anchor.forward * 0.14f * Mathf.Clamp01(a / Mathf.Max(1f, swingAngle))
                 + anchor.up * 0.07f * Mathf.Clamp01(-a / Mathf.Max(1f, windupAngle))
                 - anchor.forward * 0.04f * Mathf.Clamp01(-a / Mathf.Max(1f, windupAngle));
            if (Time.time < m_HitStopUntil) // donma anında titreşim (sert yüzeye gömülme hissi)
            {
                float tt = Time.time;
                pos += anchor.right * (Mathf.Sin(tt * 95f) * 0.006f) + anchor.up * (Mathf.Cos(tt * 81f) * 0.004f);
            }
        }

        protected override void OnUsePrimaryOwner(PlayerController owner)
        {
            if (Time.time - m_LastUse < cooldown) return;
            m_LastUse = Time.time;
            m_SwingT = 0f;
            m_Recoil = false;
            m_PendingImpact = true;
            m_Owner = owner;
            SendUse(ActSwing, owner.transform.position, owner.transform.forward);
        }

        static readonly RaycastHit[] s_RockHits = new RaycastHit[16];

        void ImpactOwner()
        {
            var owner = m_Owner;
            if (owner == null || !owner.IsOwner || !IsHeld || HolderClientId != owner.OwnerClientId) return;
            var look = owner.Look;
            Vector3 origin = look != null ? look.LookOrigin : owner.transform.position + Vector3.up * 1.5f;
            Vector3 dir = look != null ? look.LookDirection : owner.transform.forward;
            LastLocalImpact = 0;
            if (!owner.RaycastFromEyes(range, out RaycastHit hit, 0.2f)) return;
            var col = hit.collider;
            // [QA 0.15] önde tabela/tetik (ör. kurulum tabelası) olsa da ışın üzerindeki kaya önceliklidir
            if (col.GetComponentInParent<Rockfall>() == null && Rockfall.Instance != null)
            {
                int n = Physics.RaycastNonAlloc(origin, dir, s_RockHits, range + 0.5f, Layers.InteractMask, QueryTriggerInteraction.Ignore);
                float bestD = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    var h = s_RockHits[i];
                    if (h.collider == null || h.distance >= bestD || h.collider.GetComponentInParent<Rockfall>() == null) continue;
                    bestD = h.distance; hit = h; col = h.collider;
                }
            }
            if (col.GetComponentInParent<Rockfall>() != null ||col.GetComponentInParent<Unity.Netcode.NetworkObject>() != null)
            {
                LastLocalImpact = 1;
                SendUse(ActHit, origin, dir, col.gameObject, hit.point);
                if (look != null) look.AddShake(0.22f);
                LocalImpactJuice(hit.point, hit.normal, ClassifyImpact(col));
                return;
            }
            if (OnStaticImpactOwner(owner, hit, origin, dir))
            {
                LocalImpactJuice(hit.point, hit.normal, LastLocalImpact == 2 ? Fener.Visual.HitFx.KindWood : ClassifyImpact(col));
                return;
            }
            LastLocalImpact = 3;
            if (look != null) look.AddShake(0.12f);
            LocalImpactJuice(hit.point, hit.normal, ClassifyImpact(col));
        }

        // ---------------------------------------------------------------- [v0.15.2 JUICE] vuruş hissi (yerel)
        /// <summary>Çarpılan yüzeyin türü (parçacık/his seçimi): kaya → kıvılcım+taş kıymığı, ağaç/ahşap → odun kıymığı, canlı/eşya → toz, kum → toz.</summary>
        protected static byte ClassifyImpact(Collider col)
        {
            if (col == null) return Fener.Visual.HitFx.KindDust;
            if (col.GetComponentInParent<Rockfall>() != null) return Fener.Visual.HitFx.KindRock;
            if (Axe.TreeRoot(col) != null) return Fener.Visual.HitFx.KindWood;
            if (col.GetComponentInParent<Unity.Netcode.NetworkObject>() != null) return Fener.Visual.HitFx.KindSoft;
            string n = col.gameObject.name;
            if (n.IndexOf("rock", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("stone", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("kaya", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("cliff", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return Fener.Visual.HitFx.KindRock;
            switch (Fener.Audio.FootstepSurface.GetSurface(col))
            {
                case Fener.Audio.SurfaceType.Stone: return Fener.Visual.HitFx.KindRock;
                case Fener.Audio.SurfaceType.Wood: return Fener.Visual.HitFx.KindWood;
                default: return Fener.Visual.HitFx.KindDust;
            }
        }

        /// <summary>SAHİP: isabet anı — parçacık, hit-stop (sert yüzeyde), kamera dürtmesi, geri tepme pozu.</summary>
        void LocalImpactJuice(Vector3 point, Vector3 normal, byte kind)
        {
            Fener.Visual.HitFx.ToolImpact(point, normal, kind);
            bool hard = kind == Fener.Visual.HitFx.KindRock || kind == Fener.Visual.HitFx.KindWood || kind == Fener.Visual.HitFx.KindMetal;
            m_Recoil = hard;
            float stop = hard ? hitStopTime : hitStopTime * 0.5f;
            if (stop > 0f)
            {
                m_HitStopUntil = Time.time + stop;
                Fener.Visual.CameraShake.HitStop(stop);
            }
            Fener.Visual.CameraShake.Punch(hard ? hitPunch : hitPunch * 0.5f, Random.Range(-0.5f, 0.5f));
        }

        /// <summary>Uzak istemciler: başkasının vuruşunda kıvılcım/kıymık + aletin kısa donması (yalnız görsel).</summary>
        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        void ImpactFxRpc(Vector3 point, Vector3 normal, byte kind)
        {
            var h = Holder;
            if (h != null && h.IsOwner) return; // tutan zaten yerelde oynattı
            if (Camera.main != null && (Camera.main.transform.position - point).sqrMagnitude > 60f * 60f) return;
            Fener.Visual.HitFx.ToolImpact(point, normal, kind);
            bool hard = kind == Fener.Visual.HitFx.KindRock || kind == Fener.Visual.HitFx.KindWood;
            m_Recoil = hard;
            if (hard) m_HitStopUntil = Time.time + hitStopTime;
        }

        /// <summary>SUNUCU: herkese vuruş efekti (yön: noktadan tutan oyuncuya).</summary>
        void BroadcastImpactFx(PlayerController holder, Vector3 point, byte kind)
        {
            if (!IsServer || !IsSpawned) return;
            Vector3 n = holder != null ? (holder.transform.position + Vector3.up * 1.4f - point) : Vector3.up;
            ImpactFxRpc(point, n.sqrMagnitude > 1e-4f ? n.normalized : Vector3.up, kind);
        }

        /// <summary>SAHİP: ağ nesnesi olmayan yüzeye vuruş. true = işlendi (Balta: ağaç).</summary>
        protected virtual bool OnStaticImpactOwner(PlayerController owner, RaycastHit hit, Vector3 origin, Vector3 dir) => false;

        protected void MarkTreeImpact() { LastLocalImpact = 2; }

        protected override void OnUseServer(PlayerController holder, byte action, Vector3 origin, Vector3 direction, GameObject target, Vector3 point)
        {
            if (action == ActSwing) { BroadcastUseFx(ActSwing); return; }
            Vector3 eye = holder.transform.position + Vector3.up * 1.5f;
            if (Vector3.Distance(eye, point) > range + 2.5f) return;
            if (action == ActTree) { OnTreeHitServer(holder, point); BroadcastImpactFx(holder, point, Fener.Visual.HitFx.KindWood); return; }
            // kaya düşmesi
            var rf = Rockfall.Instance;
            if (rf != null && rf.TryHitServer(point, holder, BreaksRock)) { BroadcastImpactFx(holder, point, Fener.Visual.HitFx.KindRock); return; }
            // [M4] kesilebilir ağaç (TreeFelling; yalnız balta keser)
            var tf = TreeFelling.Instance;
            if (tf != null && tf.TryHitServer(point, holder, Type == ToolType.Axe)) { BroadcastImpactFx(holder, point, Fener.Visual.HitFx.KindWood); return; }
            if (target == null) return;
            if (!HitResolver.InRange(holder.transform.position + Vector3.up * 1.2f, target, point, range)) return;
            var info = new HitInfo { point = point, direction = direction, force = impulse, attackerClientId = holder.OwnerClientId, kind = HitKind.Other };
            if (HitResolver.ApplyServer(target, info, 1.0f)) { Sfx.PlayNet(Sfx.WrenchHit, point); BroadcastImpactFx(holder, point, Fener.Visual.HitFx.KindSoft); }
        }

        /// <summary>SUNUCU: ağaca vuruş (Balta geçersiz kılar).</summary>
        protected virtual void OnTreeHitServer(PlayerController holder, Vector3 point) { }

        protected override void OnUseFx(byte action) { if (action == ActSwing) { m_SwingT = 0f; m_Recoil = false; } }

        // ---------------------------------------------------------------- bodrum rafı
        /// <summary>SUNUCU: rafa koyar; alınana kadar kinematik (rafta asılı durur).</summary>
        public void PlaceOnRackServer(Vector3 pos, Quaternion rot)
        {
            if (!IsServer) return;
            DropServer(pos, rot, Vector3.zero);
            if (m_Body != null) { m_Body.isKinematic = true; m_Body.linearVelocity = Vector3.zero; }
        }

        /// <summary>Test: sahip istemcide hemen vuruş (sallama animasyonu dahil).</summary>
        public void DebugSwingOwner(PlayerController owner) { m_LastUse = -10f; OnUsePrimaryOwner(owner); }
    }
}
