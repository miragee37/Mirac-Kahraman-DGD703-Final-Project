// [v0.15.1] Elde tutma hissi: tek kişilik küçük/orta eşya (çantaya girenler + tek kişilik değerliler) elde taşınırken
// GÖRSEL bir kopya (yalnız MeshFilter+MeshRenderer, collider yok) sahibinin kamerasında fener gibi sağ altta, diğer oyuncularda
// karakterin sağ elinde çizilir; gerçek eşya fizikte (sunucu yetkili tutma noktası, çarpışma/fırlatma/dökme aynı) kalır ama
// renderer'ları forceRenderingOff ile gizlenir (enabled'a dokunulmaz: [CEP] gizleme mantığıyla çakışmaz).
// Juice: kamera dönüşüne gecikmeli sallanma, yürüme/koşu sallanması, zıplama/iniş yaylanması, ele gelişte "pop",
// fırlatma şarjında geri çekme + fırlatışta ileri savurma, [E] kullanımında ileri itiş, bidon dökerken eğilme, duvara yaklaşınca geri çekilme.
// Bırakınca kopya 0.15 sn'de gerçek eşyanın konumuna kayar, sonra gerçek eşya görünür. Tamamen yerel; ağ trafiği yok.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.Player
{
    [DefaultExecutionOrder(250)]
    public class HeldItemView : MonoBehaviour
    {
        /// <summary>Elde (kamerada/elde) tutulan eşya mı? İki kişilik, kurulum parçası, beden, araba: hayır (fizikli taşıma).</summary>
        public static bool IsHandHeld(Grabbable g)
        {
            if (g == null || g.RequiresTwo) return false;
            if (g.IsPocketable) return true;
            return g.GetComponent<ValuableItem>() != null && g.GetComponent<StationPartItem>() == null && g.ApproxRadius <= 0.75f;
        }

        const float ReleaseTime = 0.15f, PopTime = 0.3f, KickTime = 0.24f;
        static readonly int s_WallMask = (1 << Layers.Default) | (1 << Layers.Environment);

        PlayerController m_Pc;
        PlayerCarry m_Carry;
        PlayerEmotes m_Emotes;
        Transform m_HandR;

        Grabbable m_Item;
        GameObject m_Proxy;
        readonly List<Renderer> m_Src = new List<Renderer>();
        readonly List<MeshRenderer> m_Dst = new List<MeshRenderer>();
        readonly List<Renderer> m_Hidden = new List<Renderer>();
        MaterialPropertyBlock m_Mpb;
        Vector3 m_PivotFp, m_PivotTp, m_LongAxis;
        bool m_Elongated, m_IsOwnerView;
        float m_FpScale = 1f, m_HalfDepth, m_MatTimer;

        // release blend
        Grabbable m_RelItem;
        float m_RelT;
        Vector3 m_RelPos; Quaternion m_RelRot; float m_RelScale;

        // juice state
        Vector3 m_CurPos; Quaternion m_CurRot = Quaternion.identity; float m_CurScale = 1f;
        float m_PopT = 1f, m_ThrowT = 1f, m_UseT = 1f;
        Vector2 m_Sway; float m_LastYaw, m_LastPitch; bool m_HasLast;
        float m_BobPhase, m_Sprint01, m_Pour01, m_Pull01;
        float m_SpY, m_SpV;
        bool m_WasGrounded = true;
        float m_LastFuel = -1f, m_LastPourTime = -10f;
        FuelContainer m_Fuel;

        public Grabbable ShownItem => m_Proxy != null ? m_Item : null;

        // [v0.15.5] test/teşhis: canlı görünümler (eldeki kopya + bırakma geçişi kopyası)
        static readonly List<HeldItemView> s_Views = new List<HeldItemView>();
        /// <summary>Sahnede kalan görsel kopya sayısı (elde + bırakma geçişi).</summary>
        public static int LiveCopyCount
        {
            get { int n = 0; foreach (var v in s_Views) if (v != null) { if (v.m_Proxy != null) n++; if (v.m_RelProxy != null) n++; } return n; }
        }
        /// <summary>Bu eşyanın görsel kopyası (elde ya da bırakma geçişinde) hâlâ çiziliyor mu?</summary>
        public static bool HasCopyOf(Grabbable g)
        {
            if (ReferenceEquals(g, null)) return false;
            foreach (var v in s_Views)
                if (v != null && ((v.m_Proxy != null && ReferenceEquals(v.m_Item, g)) || (v.m_RelProxy != null && ReferenceEquals(v.m_RelItem, g)))) return true;
            return false;
        }

        // [v0.15.5 FIX "eşya havada kaldı"] eşya despawn olunca (teslim sandığı, ateş, kırılma) kopya AYNI KAREDE yok edilir.
        // Önceden yalnız LateUpdate'te "m_Item != g" ile anlaşılıyordu: Unity'nin sahte-null karşılaştırmasında yok edilmiş eşya
        // null'a EŞİT sayıldığından (eldeki null, yok edilmiş m_Item de "null") değişim hiç görülmüyor, kopya son pozunda
        // (birinci şahıs el noktası = sandığın üst köşesi, eğik) dünyada asılı kalıyordu.
        void HandleItemDespawned(Grabbable g)
        {
            if (ReferenceEquals(g, null)) return;
            if (ReferenceEquals(g, m_Item)) Teardown();
            if (ReferenceEquals(g, m_RelItem)) EndRelease();
        }

        void Awake()
        {
            m_Pc = GetComponent<PlayerController>();
            m_Carry = GetComponent<PlayerCarry>();
            m_Emotes = GetComponent<PlayerEmotes>();
            m_Mpb = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            if (m_Pc == null) m_Pc = GetComponent<PlayerController>();
            if (m_Pc != null) m_Pc.OnLanded += HandleLanded;
            PlayerCarry.OnAnyThrow += HandleAnyThrow;
            Grabbable.OnAnyDespawned += HandleItemDespawned;
            if (!s_Views.Contains(this)) s_Views.Add(this);
        }

        void OnDisable()
        {
            if (m_Pc != null) m_Pc.OnLanded -= HandleLanded;
            PlayerCarry.OnAnyThrow -= HandleAnyThrow;
            Grabbable.OnAnyDespawned -= HandleItemDespawned;
            s_Views.Remove(this);
            if (m_Pc != null && m_Pc.Interactor != null && m_HookedInteractor) { m_Pc.Interactor.OnInteracted -= HandleInteracted; m_HookedInteractor = false; }
            EndRelease(); Teardown();
        }

        void OnDestroy() { s_Views.Remove(this); EndRelease(); Teardown(); }

        bool m_HookedInteractor;
        void HandleInteracted(IInteractable i) { if (m_Proxy != null) m_UseT = 0f; }
        void HandleLanded(float fall) { m_SpV -= Mathf.Clamp(0.35f + fall * 0.12f, 0.35f, 1.8f); }
        void HandleAnyThrow(PlayerController who, Grabbable g) { if (who == m_Pc && m_Proxy != null) m_ThrowT = 0f; }

        /// <summary>SAHİP: fırlatma anında (sunucu cevabı beklenmeden) ileri savurma.</summary>
        public void PlayThrowLocal() { if (m_Proxy != null) m_ThrowT = 0f; }

        void LateUpdate()
        {
            if (m_Pc == null || m_Carry == null) return;
            if (!m_HookedInteractor && m_Pc.IsOwner && m_Pc.Interactor != null) { m_Pc.Interactor.OnInteracted += HandleInteracted; m_HookedInteractor = true; }
            float dt = Time.deltaTime;

            var g = m_Carry.HeldItem;
            bool want = g != null && g.IsSpawned && !g.IsPocketed && !g.IsExternallyControlled && g.HolderCount == 1 && !m_Pc.IsGhost && IsHandHeld(g);
            if (!want) g = null;

            // [v0.15.5] referans karşılaştırması (yok edilmiş eşya Unity'de "== null" olur → değişim kaçmasın)
            if (!ReferenceEquals(m_Item, g))
            {
                if (m_Proxy != null) BeginRelease();
                else if (!ReferenceEquals(m_Item, null)) Teardown();
                if (g != null) Build(g);
            }
            // güvenlik: kopyanın eşyası yok/ağdan kalkmış/cepte → kopya kalmasın
            if (m_Proxy != null && (m_Item == null || !m_Item.IsSpawned || m_Item.IsPocketed)) Teardown();

            UpdateRelease(dt);
            if (m_Proxy == null || m_Item == null) return;

            // kaynak renderer'ları izle (açık/kapalı, malzeme, property block)
            m_MatTimer -= dt;
            bool mats = m_MatTimer <= 0f;
            if (mats) m_MatTimer = 0.3f;
            for (int i = 0; i < m_Src.Count; i++)
            {
                var s = m_Src[i]; var d = m_Dst[i];
                if (s == null || d == null) continue;
                bool on = s.enabled && s.gameObject.activeInHierarchy;
                if (d.enabled != on) d.enabled = on;
                if (mats) d.sharedMaterials = s.sharedMaterials;
                if (s.HasPropertyBlock()) { s.GetPropertyBlock(m_Mpb); d.SetPropertyBlock(m_Mpb); }
                if (!s.forceRenderingOff) { s.forceRenderingOff = true; if (!m_Hidden.Contains(s)) m_Hidden.Add(s); }
            }

            bool owner = m_Pc.IsOwner && m_Pc.Look != null;
            if (owner != m_IsOwnerView) { m_IsOwnerView = owner; ApplyShadowMode(); }
            UpdateJuice(dt);
            if (owner) PoseFirstPerson(dt);
            else PoseThirdPerson(dt);
            m_Proxy.transform.SetPositionAndRotation(m_CurPos, m_CurRot);
            m_Proxy.transform.localScale = Vector3.one * m_CurScale;
        }

        // ---------------------------------------------------------------- kurulum
        void Build(Grabbable g)
        {
            Teardown();
            if (m_RelItem == g) EndRelease(); // aynı eşya hemen geri alındı: geçiş kopyası atılır (gizleme aşağıda yeniden kurulur)
            m_Item = g;
            var root = g.transform;
            m_Proxy = new GameObject("HeldView_" + g.name);
            m_Proxy.layer = Layers.Item;
            bool any = false; Bounds lb = default;
            Matrix4x4 w2l = root.worldToLocalMatrix;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (r is MeshRenderer mr)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        Matrix4x4 rel = w2l * r.localToWorldMatrix;
                        var go = new GameObject(r.name);
                        go.layer = Layers.Item;
                        go.transform.SetParent(m_Proxy.transform, false);
                        go.transform.localPosition = rel.GetColumn(3);
                        go.transform.localRotation = rel.rotation;
                        go.transform.localScale = rel.lossyScale;
                        go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                        var d = go.AddComponent<MeshRenderer>();
                        d.sharedMaterials = r.sharedMaterials;
                        d.lightProbeUsage = LightProbeUsage.BlendProbes;
                        d.reflectionProbeUsage = ReflectionProbeUsage.Off;
                        d.enabled = r.enabled && r.gameObject.activeInHierarchy;
                        m_Src.Add(r); m_Dst.Add(d);
                        // yerel sınırlar (kök uzayında)
                        var mb = mf.sharedMesh.bounds;
                        for (int k = 0; k < 8; k++)
                        {
                            Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                            Vector3 p = rel.MultiplyPoint3x4(c);
                            if (!any) { lb = new Bounds(p, Vector3.zero); any = true; } else lb.Encapsulate(p);
                        }
                    }
                }
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; m_Hidden.Add(r); }
            }
            if (!any) lb = new Bounds(Vector3.zero, Vector3.one * 0.3f);

            // biçim: uzun eşya (dal, odun, dürbün, şişe) çapraz tutulur; tıknaz eşya dik
            Vector3 sz = lb.size;
            float maxD = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
            float midD = sz.x + sz.y + sz.z - maxD - Mathf.Min(sz.x, Mathf.Min(sz.y, sz.z));
            m_Elongated = maxD > midD * 1.9f && maxD > 0.25f;
            m_LongAxis = sz.x >= sz.y && sz.x >= sz.z ? Vector3.right : (sz.y >= sz.z ? Vector3.up : Vector3.forward);
            m_FpScale = Mathf.Clamp((m_Elongated ? 0.5f : 0.32f) / Mathf.Max(0.01f, maxD), 0.4f, 1f);
            m_HalfDepth = (m_Elongated ? midD : maxD) * 0.5f;

            var grip = FindDeep(root, "Grip");
            if (grip != null)
            {
                m_PivotFp = m_PivotTp = root.InverseTransformPoint(grip.position);
            }
            else
            {
                m_PivotFp = lb.center;
                // 3. şahıs: tıknaz eşya üst kısmından tutulur (elden sarkar), uzun eşya ortadan
                m_PivotTp = m_Elongated ? lb.center : new Vector3(lb.center.x, lb.max.y - sz.y * 0.3f, lb.center.z);
            }

            m_Fuel = g.GetComponent<FuelContainer>();
            m_LastFuel = m_Fuel != null ? m_Fuel.Fuel : -1f;
            m_PopT = 0f; m_ThrowT = 1f; m_UseT = 1f; m_Pour01 = 0f; m_Pull01 = 0f; m_SpY = 0f; m_SpV = 0f; m_HasLast = false;
            m_IsOwnerView = m_Pc.IsOwner && m_Pc.Look != null;
            ApplyShadowMode();
            m_HandR = m_Emotes != null && m_Emotes.RightHand != null ? m_Emotes.RightHand : transform.Find("Visual/HandR");
            // ilk kare: eşyanın gerçek konumundan ele "gelsin"
            m_CurPos = root.position; m_CurRot = root.rotation; m_CurScale = 1f;
            m_Proxy.transform.SetPositionAndRotation(m_CurPos, m_CurRot);
        }

        void ApplyShadowMode()
        {
            // birinci şahısta gölge kapalı (kameranın önündeki kopya dünyaya tuhaf gölge düşürmesin)
            var mode = m_IsOwnerView ? ShadowCastingMode.Off : ShadowCastingMode.On;
            foreach (var d in m_Dst) if (d != null) d.shadowCastingMode = mode;
        }

        static Transform FindDeep(Transform t, string n)
        {
            if (t.name == n) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindDeep(t.GetChild(i), n); if (r != null) return r; }
            return null;
        }

        void Teardown()
        {
            if (m_Proxy != null) Destroy(m_Proxy);
            m_Proxy = null;
            RestoreHidden(m_Hidden);
            m_Src.Clear(); m_Dst.Clear();
            m_Item = null; m_Fuel = null;
        }

        static void RestoreHidden(List<Renderer> list)
        {
            foreach (var r in list) if (r != null) r.forceRenderingOff = false;
            list.Clear();
        }

        // ---------------------------------------------------------------- bırakma geçişi
        GameObject m_RelProxy;
        readonly List<Renderer> m_RelHidden = new List<Renderer>();

        void BeginRelease()
        {
            EndRelease();
            var item = m_Item;
            bool blend = item != null && item.IsSpawned && !item.IsPocketed && m_Proxy != null;
            if (!blend) { Teardown(); return; }
            m_RelItem = item; m_RelT = 0f;
            m_RelProxy = m_Proxy; m_Proxy = null;
            m_RelHidden.AddRange(m_Hidden); m_Hidden.Clear();
            m_RelPos = m_CurPos; m_RelRot = m_CurRot; m_RelScale = m_CurScale;
            m_Src.Clear(); m_Dst.Clear();
            m_Item = null; m_Fuel = null;
            foreach (var r in m_RelProxy.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        }

        void UpdateRelease(float dt)
        {
            if (m_RelProxy == null) return;
            if (m_RelItem == null || !m_RelItem.IsSpawned || m_RelItem.IsPocketed) { EndRelease(); return; }
            m_RelT += dt;
            float k = Mathf.Clamp01(m_RelT / ReleaseTime);
            k = k * k * (3f - 2f * k);
            var t = m_RelItem.transform;
            m_RelProxy.transform.SetPositionAndRotation(Vector3.Lerp(m_RelPos, t.position, k), Quaternion.Slerp(m_RelRot, t.rotation, k));
            m_RelProxy.transform.localScale = Vector3.one * Mathf.Lerp(m_RelScale, 1f, k);
            if (m_RelT >= ReleaseTime) EndRelease();
        }

        void EndRelease()
        {
            if (m_RelProxy != null) Destroy(m_RelProxy);
            m_RelProxy = null; m_RelItem = null;
            // aynı eşya hemen yeniden ele geldiyse gizli kalsın
            for (int i = m_RelHidden.Count - 1; i >= 0; i--) { var r = m_RelHidden[i]; if (r != null && !m_Hidden.Contains(r)) r.forceRenderingOff = false; }
            m_RelHidden.Clear();
        }

        // ---------------------------------------------------------------- juice
        void UpdateJuice(float dt)
        {
            m_PopT = Mathf.Min(1f, m_PopT + dt / PopTime);
            m_ThrowT = Mathf.Min(1f, m_ThrowT + dt / KickTime);
            m_UseT = Mathf.Min(1f, m_UseT + dt / KickTime);

            // zıplama/iniş yayı
            bool grounded = m_Pc.IsGrounded;
            if (m_WasGrounded && !grounded && m_Pc.Velocity.y > 1f) m_SpV -= 0.6f;
            m_WasGrounded = grounded;
            float acc = -240f * m_SpY - 15f * m_SpV;
            m_SpV += acc * dt; m_SpY += m_SpV * dt;
            m_SpY = Mathf.Clamp(m_SpY, -0.12f, 0.08f);

            // koşu
            m_Sprint01 = FenerUtil.Damp(m_Sprint01, m_Pc.IsSprinting && grounded ? 1f : 0f, 8f, dt);
            float sp = m_Pc.PlanarSpeed;
            float walk = GameBalance.Current.walkSpeed;
            if (grounded && sp > 0.3f) m_BobPhase += dt * Mathf.PI * 2f * 0.95f * Mathf.Clamp(sp / Mathf.Max(0.1f, walk), 0.6f, 1.8f);

            // dökme: sahipte basılı [E] + bidon, herkeste bidon yakıtı azalıyorsa
            if (m_Fuel != null)
            {
                float f = m_Fuel.Fuel;
                if (m_LastFuel >= 0f && f < m_LastFuel - 0.0005f) m_LastPourTime = Time.time;
                m_LastFuel = f;
            }
            bool pouring = m_Fuel != null && (Time.time - m_LastPourTime < 0.6f
                || (m_Pc.IsOwner && m_Pc.Interactor != null && m_Pc.Interactor.IsHoldingInteract && !m_Fuel.IsEmpty));
            m_Pour01 = FenerUtil.Damp(m_Pour01, pouring ? 1f : 0f, 7f, dt);
        }

        static float EaseOutBack(float t) { const float c1 = 1.9f, c3 = c1 + 1f; float u = t - 1f; return 1f + c3 * u * u * u + c1 * u * u; }
        static float Kick(float t) => t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI) * (1f - t * 0.3f);

        void PoseFirstPerson(float dt)
        {
            var look = m_Pc.Look;
            Transform cam = look.Camera != null ? look.Camera.transform : look.CameraRoot;
            if (cam == null) { PoseThirdPerson(dt); return; }

            // kamera dönüşüne gecikmeli sallanma
            float yaw = look.Yaw, pitch = look.Pitch;
            if (m_HasLast)
            {
                float dy = Mathf.DeltaAngle(m_LastYaw, yaw), dp = pitch - m_LastPitch;
                m_Sway += new Vector2(-dy, -dp) * 0.3f;
            }
            m_LastYaw = yaw; m_LastPitch = pitch; m_HasLast = true;
            m_Sway = Vector2.ClampMagnitude(Vector2.Lerp(m_Sway, Vector2.zero, 1f - Mathf.Exp(-9f * dt)), 7f);

            float walk01 = Mathf.Clamp01(m_Pc.PlanarSpeed / Mathf.Max(0.1f, GameBalance.Current.walkSpeed));
            if (!m_Pc.IsGrounded) walk01 *= 0.3f;
            float amp = 0.009f * walk01 + 0.012f * m_Sprint01;
            Vector3 bob = new Vector3(Mathf.Cos(m_BobPhase) * amp, -Mathf.Abs(Mathf.Sin(m_BobPhase)) * amp * 1.3f, 0f);

            float pop = EaseOutBack(m_PopT);
            float charge = m_Carry.ThrowCharge01;
            float kt = Kick(m_ThrowT), ku = Kick(m_UseT);

            // temel el noktası (kamera uzayı): fener gibi sağ alt
            Vector3 hand = new Vector3(0.25f, -0.28f, 0.42f + m_HalfDepth * m_FpScale * 0.6f);
            hand += bob;
            hand += new Vector3(0.03f, -0.035f, -0.02f) * m_Sprint01;
            hand += new Vector3(0f, m_SpY, 0f);
            hand += new Vector3(0f, -0.2f, -0.06f) * (1f - pop);
            hand += new Vector3(0.02f, 0.04f, -0.12f) * charge;
            hand += new Vector3(-0.06f, 0.04f, 0.3f) * kt;
            hand += new Vector3(-0.05f, 0.02f, 0.22f) * ku;
            hand += new Vector3(-0.1f, 0.07f, 0.1f) * m_Pour01;
            hand += new Vector3(m_Sway.x * 0.003f, m_Sway.y * 0.003f, 0f);

            // duvar: önü kapalıysa eşya geri ve aşağı çekilir
            Vector3 camPos = cam.position;
            Vector3 handW = camPos + cam.rotation * hand;
            Vector3 to = handW - camPos;
            float reach = to.magnitude + m_HalfDepth * m_FpScale + 0.08f;
            float pull = 0f;
            if (Physics.SphereCast(camPos, 0.07f, to.normalized, out var hit, reach, s_WallMask, QueryTriggerInteraction.Ignore))
                pull = Mathf.Clamp01((reach - hit.distance) / Mathf.Max(0.05f, reach - 0.12f));
            m_Pull01 = Mathf.Lerp(m_Pull01, pull, 1f - Mathf.Exp(-(pull > m_Pull01 ? 30f : 8f) * dt));
            hand += new Vector3(-0.02f, -0.1f, -0.2f) * m_Pull01;

            // dönüş
            Quaternion kind = m_Elongated
                ? Quaternion.FromToRotation(m_LongAxis, new Vector3(-0.5f, 0.35f, 1f).normalized)
                : Quaternion.Euler(6f, -22f, 0f);
            float roll = Mathf.Sin(m_BobPhase) * 2.2f * walk01 + m_Sway.x * 0.6f;
            Quaternion juice = Quaternion.Euler(
                m_Sway.y * 0.8f + 8f * m_Sprint01 + 25f * (1f - pop) - 16f * charge + 28f * kt + 30f * ku + 22f * m_Pour01 - 20f * m_Pull01 - m_SpY * 60f,
                m_Sway.x * 0.8f - 12f * m_Sprint01,
                roll + 70f * m_Pour01);
            Quaternion rot = cam.rotation * juice * kind;

            float scale = m_FpScale * Mathf.LerpUnclamped(0.55f, 1f, pop);
            Vector3 handWorld = camPos + cam.rotation * hand;
            Vector3 pos = handWorld - rot * (m_PivotFp * scale);

            // ele gelişte gerçek konumdan hızlıca gelsin (ilk kareler)
            float follow = m_PopT < 1f ? Mathf.Lerp(0.35f, 1f, m_PopT) : 1f;
            m_CurPos = follow >= 1f ? pos : Vector3.Lerp(m_CurPos, pos, follow);
            m_CurRot = follow >= 1f ? rot : Quaternion.Slerp(m_CurRot, rot, follow);
            m_CurScale = follow >= 1f ? scale : Mathf.Lerp(m_CurScale, scale, follow);
        }

        void PoseThirdPerson(float dt)
        {
            Transform hand = m_HandR;
            float pitch = m_Pc.Look != null ? m_Pc.Look.Pitch : 0f;
            Quaternion body = Quaternion.Euler(pitch * 0.3f, transform.eulerAngles.y, 0f);
            Vector3 handPos = hand != null ? hand.position + body * new Vector3(0f, -0.02f, 0.05f) : transform.position + body * new Vector3(0.3f, 1.05f, 0.35f);
            float pop = EaseOutBack(m_PopT);
            float kt = Kick(m_ThrowT);
            Quaternion kind = m_Elongated
                ? Quaternion.FromToRotation(m_LongAxis, new Vector3(-0.3f, 0.25f, 1f).normalized)
                : Quaternion.Euler(0f, -20f, 0f);
            Quaternion rot = body * Quaternion.Euler(20f * (1f - pop) + 35f * kt + 22f * m_Pour01, 0f, 60f * m_Pour01) * kind;
            float scale = Mathf.LerpUnclamped(0.6f, 1f, pop);
            Vector3 pos = handPos + body * new Vector3(0f, 0f, 0.25f * kt) - rot * (m_PivotTp * scale);
            float k = m_PopT < 1f ? Mathf.Lerp(0.3f, 1f, m_PopT) : 1f - Mathf.Exp(-40f * dt);
            m_CurPos = Vector3.Lerp(m_CurPos, pos, k);
            m_CurRot = Quaternion.Slerp(m_CurRot, rot, k);
            m_CurScale = Mathf.Lerp(m_CurScale, scale, k);
        }
    }
}
