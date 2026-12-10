// [M2] Kurulum noktası (kazık): belirli bir parça türü ister. Doğru parçayı taşıyan oyuncu noktaya bakıp [E basılı tut] ~2 sn →
// parça tüketilir, "Empty" (tebeşir/kazık/tabela) kapanır, "Installed" açılır, anahtar sesi. Durum sunucu yetkili NetworkVariable
// (geç katılan da doğru görür). Sezon boyu kalıcı; StationManager sezon sıfırlanınca boşaltır.
// Uzun boru: iki kişi taşırken herhangi biri [E] tutabilir (solo: tek kişi sürükleyip de takabilir).
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.UI;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class InstallPoint : NetworkBehaviour, IInteractable
    {
        [Tooltip("İstenen parça")]
        [SerializeField] StationPart part = StationPart.PipeShort;
        [Tooltip("Kurulmamışken görünen kök (tebeşir + kazık + tabela)")]
        [SerializeField] GameObject emptyRoot;
        [Tooltip("Kurulunca açılan kök (hat parçası)")]
        [SerializeField] GameObject installedRoot;
        [Tooltip("Akış görseli (Installed/Fuel) — Installation.SetFlowVisual açar")]
        [SerializeField] GameObject flowVisual;
        [Tooltip("Tabela yazısı çapası (ileri = tabelaya doğru)")]
        [SerializeField] Transform signAnchor;
        [Tooltip("Kurulmamışken açık etkileşim tetikleri (kurulunca kapanır)")]
        [SerializeField] Collider[] interactColliders;
        [Tooltip("Parça/oyuncu bu noktaya en fazla bu kadar uzak olabilir (m, yatay)")]
        [SerializeField] float installRadius = 4.5f;
        [Tooltip("[E] basılı tutma süresi (sn)")]
        [SerializeField] float holdSeconds = 2f;
        [Tooltip("[M2 mancınık] Kurulunca installedRoot ile birlikte açılan ek kökler (ör. kol + nişan çarkı)")]
        [SerializeField] GameObject[] extraInstalled;
        [Tooltip("[M2 mancınık] Önce bu nokta kurulu olmalı (ör. kol → çerçeve). Kurulana dek tetikler kapalı.")]
        [SerializeField] InstallPoint requires;
        [Tooltip("[M4 lamba hattı] Kurulunca emptyRoot ile birlikte kapanan ek kökler (ör. kolun diğer direklerinin etiketleri)")]
        [SerializeField] GameObject[] extraEmpty;

        readonly NetworkVariable<bool> m_Installed = new NetworkVariable<bool>(false);
        Installation m_Owner;
        TextMesh m_Sign;
        bool m_Flow;
        int m_SignCount = -1, m_SignTotal = -1;

        public StationPart Part => part;
        public bool IsInstalled => IsSpawned ? m_Installed.Value : false;
        public Installation Owner => m_Owner != null ? m_Owner : (m_Owner = GetComponentInParent<Installation>());
        public int Index => Owner != null ? Owner.IndexOf(this) : -1;
        public Vector3 Center => transform.position;
        public float InstallRadius => installRadius;

        public override void OnNetworkSpawn()
        {
            m_Installed.OnValueChanged += HandleChanged;
            ApplyVisuals();
        }

        public override void OnNetworkDespawn() { m_Installed.OnValueChanged -= HandleChanged; }

        void HandleChanged(bool a, bool b)
        {
            ApplyVisuals();
            bool played = b && !a && PlayInstallJuice();
            if (Owner != null) Owner.NotifyPointChanged(this, a, b);
            // [v0.15.2 JUICE] son parça: küçük kutlama (konfeti + parıltı + çan). Sunucunun "lamp_on" sesi ve tostu ayrıca çalar.
            if (played && Owner != null && Owner.IsComplete)
            {
                Vector3 c = Center + Vector3.up * 1.1f;
                Fener.Visual.JuiceFx.Celebrate(c);
                Sfx.Play("crane_bell", c, 0.7f, 1.35f);
                Sfx.Play("flare_pop", c, 0.3f, 1.4f);
            }
        }

        // ---------------------------------------------------------------- [v0.15.2 JUICE] takılma "pop"u (herkeste, yalnız görsel/ses)
        // Parça kökü küçükten taşarak yerine oturur + kıvılcım/toz + klik. Toplu değişimde (sezon kaydı yükleme, test "hepsini kur")
        // yalnız ilk nokta oynar. Geç katılan: NetworkVariable ilk değeri OnValueChanged tetiklemez → pop yok (doğru).
        static float s_LastJuiceTime = -10f;
        static int s_JuiceFrame = -1, s_JuiceThisFrame;
        float m_PopT = -1f;
        Vector3 m_PopBase = Vector3.one;
        bool m_PopChecked, m_PopSafe;
        /// <summary>Son "pop" anı (Time.time) — Installation kutlaması toplu kurulumu ayırt etmek için.</summary>
        public static float LastJuiceTime => s_LastJuiceTime;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetJuiceStatics() { s_LastJuiceTime = -10f; s_JuiceFrame = -1; s_JuiceThisFrame = 0; }

        bool PlayInstallJuice()
        {
            if (Time.frameCount != s_JuiceFrame) { s_JuiceFrame = Time.frameCount; s_JuiceThisFrame = 0; }
            s_JuiceThisFrame++;
            bool batch = s_JuiceThisFrame > 1 || Time.time - s_LastJuiceTime < 0.25f || Time.timeSinceLevelLoad < 3f;
            s_LastJuiceTime = Time.time;
            if (batch || Application.isBatchMode) return false;
            Vector3 c = Center;
            Fener.Visual.JuiceFx.InstallBurst(c + Vector3.up * 0.15f, 1f);
            Sfx.Play(Sfx.LanternClick, c + Vector3.up * 0.5f, 1f, 1.25f);
            Sfx.Play(Sfx.LanternClick, c + Vector3.up * 0.5f, 0.6f, 0.85f);
            // ölçek pop'u: kök fizik/ağ nesnesi taşımıyorsa (sepetteki eşyaları taşıyan kökleri ölçeklemeyiz)
            if (installedRoot != null)
            {
                if (!m_PopChecked)
                {
                    m_PopChecked = true;
                    m_PopBase = installedRoot.transform.localScale;
                    m_PopSafe = installedRoot.GetComponentInChildren<Rigidbody>(true) == null && installedRoot.GetComponentInChildren<NetworkObject>(true) == null;
                }
                if (m_PopSafe) m_PopT = 0f;
            }
            return true;
        }

        void StepPop(float dt)
        {
            if (m_PopT < 0f || installedRoot == null) return;
            m_PopT += dt;
            if (m_PopT > 0.7f) { m_PopT = -1f; installedRoot.transform.localScale = m_PopBase; return; }
            float k = Fener.Visual.JuiceFx.PopCurve(m_PopT);
            float xz = 1f + (1f - k) * 0.5f; // basıkken yayvan, uzarken ince
            installedRoot.transform.localScale = new Vector3(m_PopBase.x * xz, m_PopBase.y * k, m_PopBase.z * xz);
        }

        // tabela sayacı zıplaması (0/5 → 1/5): tabelası olan nokta sayaç artışını görünce yazı büyüyüp yaylanarak oturur
        float m_SignAge = -1f;
        Vector3 m_SignScale = Vector3.one;

        void StepSignPunch(float dt)
        {
            if (m_SignAge < 0f || m_Sign == null) return;
            m_SignAge += dt;
            if (m_SignAge > 0.8f) { m_SignAge = -1f; m_Sign.transform.localScale = m_SignScale; return; }
            float s = Fener.Visual.JuiceFx.PopCurve(m_SignAge, -0.5f);
            m_Sign.transform.localScale = m_SignScale * s;
        }

        // ---------------------------------------------------------------- sunucu API
        /// <summary>SUNUCU: kurulu/boş yap (parça tüketmeden; test, sezon sıfırlama).</summary>
        public void SetInstalledServer(bool v)
        {
            if (!IsServer || m_Installed.Value == v) return;
            m_Installed.Value = v;
        }

        static StationPartItem HeldPart(PlayerController p)
        {
            if (p == null || p.Carry == null) return null;
            var g = p.Carry.HeldItem;
            return g != null ? g.GetComponent<StationPartItem>() : null;
        }

        bool InZone(PlayerController p, StationPartItem it)
        {
            Vector3 c = Center;
            Vector3 a = p.transform.position - c; a.y = 0f;
            Vector3 b = it.transform.position - c; b.y = 0f;
            return a.magnitude <= installRadius + 0.5f && b.magnitude <= installRadius + 1.5f;
        }

        // ---------------------------------------------------------------- IInteractable
        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost || IsInstalled) return "";
            var it = HeldPart(viewer);
            string inst = Owner != null ? Owner.DisplayName : "";
            string need = StationCatalog.PartName(part);
            if (Owner != null && StationCatalog.DemoLocked(Owner.Id) && it == null) return Loc.F("st.pointFullOnly", inst); // [DEMO VİTRİNİ]
            if (!RequirementMet) return Loc.F("st.needFirst", StationCatalog.PartName(requires.Part));
            if (it == null) return Loc.F("st.point", inst, need);
            if (it.Part != part) return Loc.F("st.wrongPart", need);
            return Loc.T("p.holdE") + " " + Loc.F("st.install", need);
        }

        public bool CanInteract(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost || IsInstalled) return false;
            var it = HeldPart(viewer);
            return it != null && it.Part == part && RequirementMet && InZone(viewer, it);
        }

        /// <summary>Önkoşul noktası (varsa) kurulu mu?</summary>
        public bool RequirementMet => requires == null || requires.IsInstalled;

        public float HoldDuration => holdSeconds;

        public void OnInteractServer(ulong clientId)
        {
            if (!IsServer || IsInstalled) return;
            var p = PlayerController.Get(clientId);
            var it = HeldPart(p);
            if (it == null || it.Part != part || !RequirementMet || !InZone(p, it)) return;
            var g = it.Grabbable;
            if (g != null) g.ReleaseAllServer();
            var no = it.GetComponent<NetworkObject>();
            try { if (no != null && no.IsSpawned) no.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Parça despawn: " + e.Message); }
            m_Installed.Value = true;
            Sfx.PlayNet("wrench_tighten", Center + Vector3.up * 0.5f);
            Sfx.PlayNet(Sfx.ImpactMetal, Center + Vector3.up * 0.4f);
            if (NightManager.Instance != null) NightManager.Instance.RecordRepairServer(clientId);
            Debug.Log($"[FENER] Kurulum: {(Owner != null ? Owner.Id : "?")} noktası {Index} takıldı ({part}) → {(Owner != null ? Owner.InstalledCount : 0)}/{(Owner != null ? Owner.Total : 0)}");
        }

        // ---------------------------------------------------------------- görsel (herkeste)
        /// <summary>Akış görseli (yakıt camı ışıması). Yalnız kuruluyken görünür.</summary>
        public void SetFlowVisual(bool on)
        {
            m_Flow = on;
            if (flowVisual != null) { bool v = on && IsInstalled; if (flowVisual.activeSelf != v) flowVisual.SetActive(v); }
        }

        void ApplyVisuals()
        {
            bool inst = IsInstalled;
            if (emptyRoot != null && emptyRoot.activeSelf == inst) emptyRoot.SetActive(!inst);
            if (installedRoot != null && installedRoot.activeSelf != inst) installedRoot.SetActive(inst);
            if (extraInstalled != null) foreach (var g in extraInstalled) if (g != null && g.activeSelf != inst) g.SetActive(inst);
            if (extraEmpty != null) foreach (var g in extraEmpty) if (g != null && g.activeSelf == inst) g.SetActive(!inst);
            m_CollidersOn = !(!inst && RequirementMet);
            ApplyColliders();
            SetFlowVisual(m_Flow);
            m_SignCount = -1;
        }

        bool m_CollidersOn;
        void ApplyColliders()
        {
            bool on = !IsInstalled && RequirementMet;
            if (on == m_CollidersOn) return;
            m_CollidersOn = on;
            if (interactColliders != null) foreach (var c in interactColliders) if (c != null) c.enabled = on;
        }

        void Update()
        {
            if (requires != null) ApplyColliders();
            RefreshSign();
            float dt = Time.deltaTime;
            StepPop(dt);
            StepSignPunch(dt);
        }
        int m_SignLang = -1;

        /// <summary>Tabela: "Boru hattı / 2/5" (dil değişimi + sayaç). Edit modunda da çağrılabilir (sahne görüntüsü).</summary>
        public void RefreshSign()
        {
            if (signAnchor == null || Owner == null || IsInstalled) return;
            int n = Owner.InstalledCount, t = Owner.Total;
            int lang = (int)Loc.Language;
            if (m_Sign != null && n == m_SignCount && t == m_SignTotal && m_SignLang == lang) return;
            bool bumped = Application.isPlaying && m_Sign != null && m_SignCount >= 0 && n > m_SignCount && t == m_SignTotal; // [v0.15.2 JUICE]
            m_SignCount = n; m_SignTotal = t; m_SignLang = lang;
            if (m_Sign == null) { m_Sign = MakeSign(signAnchor, signMaterial); if (m_Sign != null) m_SignScale = m_Sign.transform.localScale; }
            if (m_Sign == null) return;
            if (bumped) m_SignAge = 0f;
            // [M2 UI] kısa ad (tabela ~0.44 m): "Boru hattı" / "Mancınık"; uzun adlar alana sığsın diye küçültülür
            string key = "st.short." + Owner.Id;
            string name = Loc.Has(key) ? Loc.T(key) : Owner.DisplayName;
            m_Sign.text = name + "\n" + (StationCatalog.DemoLocked(Owner.Id) ? Loc.T("st.signFullOnly") : n + "/" + t); // [DEMO VİTRİNİ]
            m_Sign.characterSize = SignCharSize * Mathf.Min(1f, 11f / Mathf.Max(1, name.Length));
        }

        [Tooltip("[M2 UI] Tabela boyası malzemesi (Fener/SignPaint: aydınlatmalı + sisli, yazı atlası alfa). Boşsa fontun malzemesi.")]
        [SerializeField] Material signMaterial;
        const float SignCharSize = 0.0058f; // tabela alt yarısı ~0.44×0.16 m: iki satır sığsın (sahne görüntüsüyle ayarlandı)
        static Material s_SignMatInstance; static Font s_SignMatFont;

        static TextMesh MakeSign(Transform anchor, Material paint)
        {
            var go = new GameObject("SignTextMesh");
            go.transform.SetParent(anchor, false);
            go.transform.localPosition = new Vector3(0f, -0.004f, -0.008f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, -1.5f); // elle boyanmış: hafif eğik
            var tm = go.AddComponent<TextMesh>();
            var f = FontProvider.Get(FontRole.Hand);
            var r = go.GetComponent<MeshRenderer>();
            if (f != null)
            {
                tm.font = f;
                if (paint != null)
                {
                    // fontun dinamik atlası değişebilir → paylaşılan örnek malzemeye her yeniden kurulumda yeni doku
                    if (s_SignMatInstance == null || s_SignMatFont != f)
                    {
                        s_SignMatInstance = new Material(paint) { name = "SignPaint (runtime)" };
                        s_SignMatFont = f;
                        Font.textureRebuilt += OnFontRebuilt;
                    }
                    s_SignMatInstance.mainTexture = f.material.mainTexture;
                    r.sharedMaterial = s_SignMatInstance;
                }
                else r.sharedMaterial = f.material;
            }
            tm.fontSize = 96; // büyük atlas = keskin kenar
            tm.characterSize = SignCharSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.lineSpacing = 0.82f;
            tm.fontStyle = FontStyle.Bold;
            tm.color = paint != null ? Color.white : new Color(0.16f, 0.11f, 0.07f, 1f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            return tm;
        }

        static void OnFontRebuilt(Font f)
        {
            if (f != null && f == s_SignMatFont && s_SignMatInstance != null) s_SignMatInstance.mainTexture = f.material.mainTexture;
        }
    }
}
