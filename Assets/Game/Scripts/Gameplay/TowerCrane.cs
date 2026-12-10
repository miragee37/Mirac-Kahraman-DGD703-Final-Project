// [M3] KULE VİNCİ (GDD İstasyon Kurulum Noktaları 2): batı uçurumu ↔ batı kumsalı. "crane" Installation (direk → bom → tambur).
// Tamamken: kumsaldaki platformda sepete eşya/varil/oyuncu konur, zil [E] çalınır (yukarıda çalar + yakındakilere bildirim);
// tepede tamburun SAĞ yarısı [E basılı tut] = sar (1 kişi 0.85 m/sn, 2 kişi 1.7 m/sn), SOL yarısı [E basılı tut] = sal (2.2 m/sn).
// Kimse tutmazsa: tepede mandal tutar; yolun ortasında sepet yavaşça geri kayar (0.45 m/sn). Halat boyu = sunucu NetworkVariable
// (geç katılan doğru görür); her eşte kanca/halat/tambur aynı formülle konumlanır. Sepetteki eşyaları SUNUCU, oyuncuyu SAHİBİ sepetle taşır.
// [OLAY YÖNETMENİ] yıpranma EventDirector'a KÜÇÜK talep (izin gelene dek halat sağlam); DebugSetFrayServer yönetmeni atlar.
// GDD madde 7: sarma süresi biriktikçe halat YIPRANIR (uyarılı, kırmızımsı halat + gıcırtı); yıpranmışken ~22 sn daha sarılırsa KOPAR
// (sepet düşer, tambur kilitli). İngiliz anahtarı elde, tambura [E basılı tut] 3.5 sn → onarılır.
// [0.15.2] DÖNDÜRME: bom (+halat/kanca/sepet) direk ekseninde döner (çalışma anında "Slew" pivotu altına alınır). Açı 0 = kumsal,
// StationAnchors.CraneSlewLand = kara boşaltma iskelesi (uçurum üstündeki düz zemin). Döndürme çarkı: sağ yarı karaya, sol yarı kumsala
// [E basılı tut]; yalnız sepet EN ÜSTTE (seyir yüksekliği, mandal) iken döner; sepet yalnız iki uçta indirilebilir (kumsal / iskele).
// Açı = sunucu NetworkVariable (geç katılan doğru görür); dönüşte sepetteki eşyalar (SUNUCU) ve oyuncu (SAHİBİ) birlikte döner.
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    [DefaultExecutionOrder(-40)]
    public class TowerCrane : NetworkBehaviour
    {
        public static TowerCrane Instance { get; private set; }

        public enum Fray : byte { Ok = 0, Frayed = 1, Snapped = 2 }

        [SerializeField] Installation installation;
        [SerializeField] Transform rope, hook, drum, pulley, bell, topPoint;
        [Tooltip("Kurulum tamamken açılan kontrol tetikleri")] [SerializeField] Collider[] controlColliders;
        [SerializeField] float raiseSpeed = 0.85f, lowerSpeed = 2.2f, slipSpeed = 0.45f, snapSpeed = 7f;
        [Tooltip("Yıpranmadan önce toplam sarma süresi (sn) aralığı")] [SerializeField] Vector2 wearLimit = new Vector2(80f, 150f);
        [Tooltip("Yıpranmışken bu kadar sn daha sarılırsa kopar")] [SerializeField] float frayToSnap = 22f;
        [Header("[0.15.2] Döndürme")]
        [SerializeField] Transform boom, slewWheel;
        [Tooltip("Bom dönüş hızı (derece/sn) ve ivmesi")] [SerializeField] float slewSpeed = 24f, slewAccel = 36f;

        readonly NetworkVariable<float> m_Rope = new NetworkVariable<float>(10f);
        readonly NetworkVariable<byte> m_Raisers = new NetworkVariable<byte>(0);
        readonly NetworkVariable<byte> m_Lowerers = new NetworkVariable<byte>(0);
        readonly NetworkVariable<byte> m_Fray = new NetworkVariable<byte>(0);
        readonly NetworkVariable<float> m_SlewNet = new NetworkVariable<float>(0f);
        readonly NetworkVariable<byte> m_SlewLandN = new NetworkVariable<byte>(0);
        readonly NetworkVariable<byte> m_SlewSeaN = new NetworkVariable<byte>(0);

        readonly HashSet<ulong> m_Raise = new HashSet<ulong>(), m_Lower = new HashSet<ulong>();
        readonly HashSet<ulong> m_SlewLandSet = new HashSet<ulong>(), m_SlewSeaSet = new HashSet<ulong>();
        float m_ServerSlew, m_SlewVel, m_ShownSlew = float.NaN, m_SlewSyncT, m_WheelAngle, m_SlewSpeedShown;
        Transform m_Base, m_SlewPivot;
        Quaternion m_WheelBase = Quaternion.identity;
        SoundHandle m_SlewLoop;
        bool m_WasSlewEnd = true;
        readonly List<ulong> m_Tmp = new List<ulong>();
        float m_ServerRope = -1f, m_Shown = -1f, m_Speed, m_DrumAngle, m_SyncT, m_Wear, m_FrayWear, m_WearLimit = 110f, m_BellCd, m_CreakT;
        bool m_WasAtTop = true, m_Inited;
        Quaternion m_DrumBase = Quaternion.identity, m_PulleyBase = Quaternion.identity;
        Renderer[] m_RopeRends;
        MaterialPropertyBlock m_Mpb;
        SoundHandle m_Loop;
        bool m_CollidersOn = true;

        public static float RopeMin => StationAnchors.CraneRopeMin;
        public static float RopeMax => StationAnchors.CraneRopeMax;
        public bool IsComplete => installation != null && installation.IsComplete;
        public float RopeLength => IsSpawned ? m_Rope.Value : RopeMax;
        public float ShownRope => m_Shown < 0f ? RopeLength : m_Shown;
        public bool IsAtTop => RopeLength <= RopeMin + 0.05f;
        /// <summary>Sepet bulunduğu uçta yere/iskeleye oturmuş (kumsal ya da kara iskelesi).</summary>
        public bool IsAtBottom => RopeLength >= RopeLimit - 0.05f;
        public Fray RopeState => (Fray)(IsSpawned ? m_Fray.Value : 0);
        public int Raisers => m_Raisers.Value;
        public int Lowerers => m_Lowerers.Value;
        public Vector3 DrumPos => drum != null ? drum.position : transform.position;
        public Vector3 BellPos => bell != null ? bell.position : transform.position;
        public Vector3 BasketPos => BasketBase(ShownRope, ShownSlew);

        // ---- [0.15.2] döndürme
        public static float SlewLand => StationAnchors.CraneSlewLand;
        public Vector3 SlewWheelPos => slewWheel != null ? slewWheel.position : DrumPos;
        /// <summary>Yetkili bom açısı (derece; 0 = kumsal, SlewLand = kara).</summary>
        public float SlewAngle => !IsSpawned ? 0f : (IsServer ? m_ServerSlew : m_SlewNet.Value);
        public float ShownSlew => float.IsNaN(m_ShownSlew) ? SlewAngle : m_ShownSlew;
        public bool SlewAtSea => Mathf.Abs(SlewAngle) < 0.5f;
        public bool SlewAtLand => Mathf.Abs(SlewAngle - SlewLand) < 0.5f;
        public int SlewersLand => m_SlewLandN.Value;
        public int SlewersSea => m_SlewSeaN.Value;
        /// <summary>Bom çevrilebilir mi: kurulu, halat sağlam/yıpranmış ve sepet en üstte (seyir yüksekliği).</summary>
        public bool CanSlew => IsComplete && RopeState != Fray.Snapped && RopeLength <= RopeMin + 0.06f;
        /// <summary>Sepet yalnız iki uçta indirilebilir.</summary>
        public bool CanLowerHere => SlewAtSea || SlewAtLand;
        /// <summary>Bulunulan açıda halatın en uzun boyu (kumsal platformu / kara iskelesi / arada = seyir yüksekliği).</summary>
        public float RopeLimit => LimitFor(SlewAngle);
        static float LimitFor(float a) => Mathf.Abs(a) < 0.5f ? RopeMax : Mathf.Abs(a - SlewLand) < 0.5f ? StationAnchors.CraneRopeLand : RopeMin;

        void Awake() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; StopLoop(); StopSlewLoop(); base.OnDestroy(); }

        void Init()
        {
            if (m_Inited) return;
            m_Inited = true;
            if (drum != null) m_DrumBase = drum.localRotation;
            if (pulley != null) m_PulleyBase = pulley.localRotation;
            if (slewWheel != null) m_WheelBase = slewWheel.localRotation;
            m_RopeRends = rope != null ? rope.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            m_Mpb = new MaterialPropertyBlock();
            // [0.15.2] döner pivot: "Installed" kökünde (direk ekseni = yerel orijin); bom + halat + kanca(sepet) altına alınır
            m_Base = hook != null && hook.parent != null ? hook.parent : transform;
            if (boom == null && m_Base != null) boom = m_Base.Find("Boom");
            var pv = new GameObject("Slew").transform;
            pv.SetParent(m_Base, false);
            pv.localPosition = Vector3.zero; pv.localRotation = Quaternion.identity; pv.localScale = Vector3.one;
            if (boom != null) boom.SetParent(pv, false);
            if (rope != null) rope.SetParent(pv, false);
            if (hook != null) hook.SetParent(pv, false);
            m_SlewPivot = pv;
            // [v0.15.2 JUICE] kanca+sepet GÖRSELİ halat/bom hareketinde sönümlü sallanır. Yalnız mesh kopyası döner: kanca transform'u,
            // sepet collider'ları (Basket), LoadPoint ve sepettekileri taşıyan mantık olduğu gibi kalır. Küçük açı: collider ile görsel ayrışmasın.
            Fener.Visual.PendulumSway.Attach(hook, 3f, 0.5f, 0.12f, 1.8f);
        }

        void ApplySlew(float a) { if (m_SlewPivot != null) m_SlewPivot.localRotation = Quaternion.Euler(0f, a, 0f); }
        Quaternion BasketRot(float a) => (m_Base != null ? m_Base.rotation : transform.rotation) * Quaternion.Euler(0f, a, 0f);

        public override void OnNetworkSpawn()
        {
            Instance = this;
            Init();
            if (IsServer)
            {
                m_ServerRope = RopeMax; m_Rope.Value = RopeMax;
                m_WearLimit = Random.Range(wearLimit.x, wearLimit.y);
                NightManager.OnRunResetServer += HandleReset;
            }
            if (IsServer) { m_ServerSlew = 0f; m_SlewVel = 0f; m_SlewNet.Value = 0f; }
            m_Shown = m_Rope.Value;
            Apply(m_Shown);
            m_ShownSlew = m_SlewNet.Value;
            ApplySlew(m_ShownSlew);
        }

        public override void OnNetworkDespawn() { NightManager.OnRunResetServer -= HandleReset; StopLoop(); StopSlewLoop(); }

        void HandleReset()
        {
            m_Raise.Clear(); m_Lower.Clear(); m_Raisers.Value = 0; m_Lowerers.Value = 0;
            m_ServerRope = RopeMax; m_Rope.Value = RopeMax;
            m_Fray.Value = 0; m_Wear = 0f; m_FrayWear = 0f;
            ClearSlewers(); m_ServerSlew = 0f; m_SlewVel = 0f; m_SlewNet.Value = 0f; // bom kumsala, sepet kumsal platformunda
        }

        void ClearSlewers() { m_SlewLandSet.Clear(); m_SlewSeaSet.Clear(); m_SlewLandN.Value = 0; m_SlewSeaN.Value = 0; }

        /// <summary>SUNUCU: döndürme çarkı tutma başla/bitir (land = karaya doğru).</summary>
        public void SlewHoldServer(ulong id, bool land, bool on)
        {
            if (!IsServer) return;
            m_SlewLandSet.Remove(id); m_SlewSeaSet.Remove(id);
            if (on && IsComplete && RopeState != Fray.Snapped) (land ? m_SlewLandSet : m_SlewSeaSet).Add(id);
            m_SlewLandN.Value = (byte)m_SlewLandSet.Count; m_SlewSeaN.Value = (byte)m_SlewSeaSet.Count;
        }

        /// <summary>SUNUCU (test/Playground): bom açısını doğrudan ayarla (sepet seyir yüksekliğine çekilir, uçta değilse).</summary>
        public void DebugSetSlewServer(float a)
        {
            if (!IsServer) return;
            m_ServerSlew = Mathf.Clamp(a, Mathf.Min(0f, SlewLand), Mathf.Max(0f, SlewLand)); m_SlewVel = 0f; m_SlewNet.Value = m_ServerSlew;
            float lim = LimitFor(m_ServerSlew);
            if (m_ServerRope > lim) { m_ServerRope = lim; m_Rope.Value = lim; }
        }

        void SlewTick(float dt)
        {
            // geçersiz tutanları ayıkla (uzaklaşan / düşen / hayalet)
            if (m_SlewLandSet.Count + m_SlewSeaSet.Count > 0)
            {
                m_Tmp.Clear();
                foreach (var id in m_SlewLandSet) if (BadSlewer(id)) m_Tmp.Add(id);
                foreach (var id in m_SlewSeaSet) if (BadSlewer(id)) m_Tmp.Add(id);
                if (m_Tmp.Count > 0) { foreach (var id in m_Tmp) { m_SlewLandSet.Remove(id); m_SlewSeaSet.Remove(id); } m_SlewLandN.Value = (byte)m_SlewLandSet.Count; m_SlewSeaN.Value = (byte)m_SlewSeaSet.Count; }
            }
            float lo = Mathf.Min(0f, SlewLand), hi = Mathf.Max(0f, SlewLand);
            if (!IsComplete) { if (m_SlewLandSet.Count + m_SlewSeaSet.Count > 0) ClearSlewers(); m_ServerSlew = 0f; m_SlewVel = 0f; }
            else
            {
                // yalnız sepet en üstteyken (seyir yüksekliği) döner; kopuk halatla kilitli
                bool can = RopeState != Fray.Snapped && m_ServerRope <= RopeMin + 0.06f;
                float dir = 0f;
                if (can) dir = Mathf.Sign(SlewLand) * ((m_SlewLandSet.Count > 0 ? 1f : 0f) - (m_SlewSeaSet.Count > 0 ? 1f : 0f));
                float target = dir * slewSpeed;
                // uca yaklaşırken yumuşak yavaşla
                float toEnd = target > 0f ? hi - m_ServerSlew : target < 0f ? m_ServerSlew - lo : 999f;
                if (toEnd < 12f) target *= Mathf.Clamp(toEnd / 12f, 0.25f, 1f);
                m_SlewVel = Mathf.MoveTowards(m_SlewVel, target, slewAccel * dt);
                float na = Mathf.Clamp(m_ServerSlew + m_SlewVel * dt, lo, hi);
                if (na <= lo + 1e-4f || na >= hi - 1e-4f) { if (Mathf.Abs(na - m_ServerSlew) < 1e-5f) m_SlewVel = 0f; }
                // uca 0.3°'den yakın ve kimse itmiyorsa tam uca otur (indirme kilidi açılsın)
                if (dir == 0f && Mathf.Abs(m_SlewVel) < 2f) { if (na - lo < 0.3f) na = lo; else if (hi - na < 0.3f) na = hi; }
                m_ServerSlew = na;
            }
            bool atEnd = Mathf.Abs(m_ServerSlew) < 0.5f || Mathf.Abs(m_ServerSlew - SlewLand) < 0.5f;
            if (atEnd && !m_WasSlewEnd) Sfx.PlayNet(Sfx.ImpactWood, slewWheel != null ? slewWheel.position : DrumPos); // uçta "tak"
            m_WasSlewEnd = atEnd;
            m_SlewSyncT -= dt;
            float d = Mathf.Abs(m_ServerSlew - m_SlewNet.Value);
            if (d > 0.02f && (m_SlewSyncT <= 0f || d > 3f || atEnd)) { m_SlewNet.Value = m_ServerSlew; m_SlewSyncT = 0.05f; }
        }

        bool BadSlewer(ulong id)
        {
            var p = PlayerController.Get(id);
            Vector3 w = slewWheel != null ? slewWheel.position : DrumPos;
            return p == null || p.IsGhost || (p.Ragdoll != null && p.Ragdoll.IsDown) || Vector3.Distance(p.transform.position, w) > 4f;
        }

        // ---------------------------------------------------------------- kontrol (SUNUCU)
        public void HoldServer(ulong id, bool raise, bool on)
        {
            if (!IsServer) return;
            var set = raise ? m_Raise : m_Lower;
            if (on && IsComplete && RopeState != Fray.Snapped) set.Add(id); else { m_Raise.Remove(id); m_Lower.Remove(id); }
            m_Raisers.Value = (byte)m_Raise.Count; m_Lowerers.Value = (byte)m_Lower.Count;
        }

        public void RingBellServer(ulong by)
        {
            if (!IsServer || !IsComplete || m_BellCd > 0f) return;
            m_BellCd = 1.5f;
            var p = PlayerController.Get(by);
            BellRpc(p != null ? p.Nickname : "");
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BellRpc(string nick)
        {
            Sfx.Play("crane_bell", BellPos);
            if (topPoint != null) Sfx.Play("crane_bell", topPoint.position, 0.75f);
            var me = PlayerController.Local;
            if (me == null || topPoint == null) return;
            if (Vector3.Distance(me.transform.position, topPoint.position) < 28f && Vector3.Distance(me.transform.position, BellPos) > 8f)
                GameplayEvents.RaiseToast(Loc.F("crane.bellToast", string.IsNullOrEmpty(nick) ? Loc.T("toast.someone") : nick), ToastKind.Info);
        }

        /// <summary>SUNUCU: halatı onar (yıpranmış / kopuk).</summary>
        public void RepairServer(ulong by)
        {
            if (!IsServer || RopeState == Fray.Ok) return;
            m_Fray.Value = 0; m_Wear = 0f; m_FrayWear = 0f;
            m_WearLimit = Random.Range(wearLimit.x, wearLimit.y);
            Sfx.PlayNet("wrench_tighten", DrumPos);
            var nm = NightManager.Instance;
            if (nm != null) { nm.BroadcastToast(Loc.Pack("crane.repaired"), ToastKind.Good); nm.RecordRepairServer(by); }
            Debug.Log("[FENER] Vinç: halat onarıldı");
        }

        /// <summary>SUNUCU (test): halat durumunu zorla.</summary>
        public void DebugSetFrayServer(Fray f) { if (IsServer) { m_Fray.Value = (byte)f; if (f == Fray.Snapped) { m_Raise.Clear(); m_Lower.Clear(); ClearSlewers(); } } }
        /// <summary>SUNUCU (test): halat boyunu ayarla.</summary>
        public void DebugSetRopeServer(float len) { if (IsServer) { m_ServerRope = Mathf.Clamp(len, RopeMin, LimitFor(m_ServerSlew)); m_Rope.Value = m_ServerRope; } }

        /// <summary>Kopunca sepetin düşeceği halat boyu: uçlarda platform/iskele, arada altındaki arazi.</summary>
        float SnapLimit(float a)
        {
            if (Mathf.Abs(a) < 0.5f || Mathf.Abs(a - SlewLand) < 0.5f) return LimitFor(a);
            Vector3 b = BasketBase(RopeMin, a);
            float g = IslandShape.MeshHeight(b.x, b.z);
            return Mathf.Clamp(StationAnchors.CraneRopeTop.y - (g + 0.05f + StationAnchors.CraneHookToBasket), RopeMin, RopeMax);
        }

        void ServerTick(float dt)
        {
            var nm = NightManager.Instance;
            if (m_BellCd > 0f) m_BellCd -= dt;
            // geçersiz tutanları ayıkla
            if (m_Raise.Count + m_Lower.Count > 0)
            {
                m_Tmp.Clear();
                foreach (var id in m_Raise) if (BadHolder(id)) m_Tmp.Add(id);
                foreach (var id in m_Lower) if (BadHolder(id)) m_Tmp.Add(id);
                if (m_Tmp.Count > 0) { foreach (var id in m_Tmp) { m_Raise.Remove(id); m_Lower.Remove(id); } m_Raisers.Value = (byte)m_Raise.Count; m_Lowerers.Value = (byte)m_Lower.Count; }
            }
            float r = m_ServerRope < 0f ? RopeMax : m_ServerRope;
            bool complete = IsComplete;
            bool raising = false;
            if (!complete) { r = RopeMax; if (m_Raise.Count + m_Lower.Count > 0) { m_Raise.Clear(); m_Lower.Clear(); m_Raisers.Value = 0; m_Lowerers.Value = 0; } }
            else if (RopeState == Fray.Snapped) r = Mathf.MoveTowards(r, SnapLimit(m_ServerSlew), snapSpeed * dt);
            else
            {
                float lim = LimitFor(m_ServerSlew); // [0.15.2] uçta platform/iskele; dönerken seyir yüksekliği (indirilemez)
                float v = 0f;
                if (m_Raise.Count > 0) v -= raiseSpeed * Mathf.Min(2, m_Raise.Count) * (m_Raise.Count > 2 ? 1.15f : 1f);
                if (m_Lower.Count > 0) v += lowerSpeed;
                if (m_Raise.Count == 0 && m_Lower.Count == 0 && r > RopeMin + 0.03f && r < lim) v = slipSpeed; // mandal yalnız tepede tutar
                float nr = Mathf.Clamp(r + v * dt, RopeMin, Mathf.Max(RopeMin, lim));
                raising = nr < r - 1e-5f && m_Raise.Count > 0;
                r = nr;
            }
            bool atTop = r <= RopeMin + 0.03f;
            if (atTop && !m_WasAtTop) Sfx.PlayNet(Sfx.ImpactWood, DrumPos); // mandal "klak"
            m_WasAtTop = atTop;

            // aşınma → yıpranma → kopma (yalnız gece; uyarılı)
            if (raising)
            {
                m_Wear += dt * FinaleDirector.FaultRate; // [M6] Büyük Final: halat daha çabuk yıpranır
                bool night = nm != null && nm.IsNight;
                if (RopeState == Fray.Ok && night && m_Wear >= m_WearLimit)
                {
                    // [OLAY YÖNETMENİ] "halat yıprandı" = KÜÇÜK talep; izin gelene dek halat sağlam kalır (aşınma birikir)
                    if (m_FrayTicket == null || m_FrayTicket.IsFinished)
                        m_FrayTicket = EventDirector.Request(EventKind.InstallWarning, EventSize.Small, FrayServer,
                            () => RopeState != Fray.Ok && IsComplete, 300f, 0, null, false, 180f);
                }
                else if (RopeState == Fray.Frayed)
                {
                    m_FrayWear += dt;
                    if (m_FrayWear >= frayToSnap) SnapServer();
                }
            }

            m_ServerRope = r;
            m_SyncT -= dt;
            if (Mathf.Abs(r - m_Rope.Value) > 0.01f && (m_SyncT <= 0f || Mathf.Abs(r - m_Rope.Value) > 0.25f || atTop || r >= LimitFor(m_ServerSlew) - 0.001f)) { m_Rope.Value = r; m_SyncT = 0.05f; }
            SlewTick(dt);
        }

        EventTicket m_FrayTicket;

        bool FrayServer()
        {
            if (RopeState != Fray.Ok || !IsComplete) return false;
            m_Fray.Value = (byte)Fray.Frayed; m_FrayWear = 0f;
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("crane.frayed"), ToastKind.Warning);
            Sfx.PlayNet("rope_creak", rope != null ? rope.position : DrumPos);
            Debug.Log("[FENER] Vinç: halat YIPRANDI (uyarı)");
            return true;
        }

        void SnapServer()
        {
            m_Fray.Value = (byte)Fray.Snapped;
            m_Raise.Clear(); m_Lower.Clear(); m_Raisers.Value = 0; m_Lowerers.Value = 0;
            ClearSlewers();
            Sfx.PlayNet("rope_snap", rope != null ? rope.position : DrumPos);
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("crane.snapped"), ToastKind.Danger);
            Debug.Log("[FENER] Vinç: halat KOPTU");
        }

        bool BadHolder(ulong id)
        {
            var p = PlayerController.Get(id);
            return p == null || p.IsGhost || (p.Ragdoll != null && p.Ragdoll.IsDown) || Vector3.Distance(p.transform.position, DrumPos) > 4.5f;
        }

        // ---------------------------------------------------------------- konum (herkeste)
        /// <summary>Sepet tabanı (dünya) verilen halat boyu ve bom açısında. Döner pivot "Installed" kökünün orijininde.</summary>
        Vector3 BasketBase(float len, float slew)
        {
            Init();
            Vector3 l = Quaternion.Euler(0f, slew, 0f) * (StationAnchors.CraneRopeTopLocal + Vector3.down * (len + StationAnchors.CraneHookToBasket));
            return (m_Base != null ? m_Base : transform).TransformPoint(l);
        }

        bool InBasket(Vector3 p, Vector3 basketBase, Quaternion rot)
        {
            Vector3 l = Quaternion.Inverse(rot) * (p - basketBase);
            return Mathf.Abs(l.x) < 0.68f && Mathf.Abs(l.z) < 0.68f && l.y > -0.2f && l.y < 2.2f;
        }

        void Apply(float len)
        {
            if (hook != null) hook.localPosition = StationAnchors.CraneRopeTopLocal + Vector3.down * len;
            if (rope != null) { var s = rope.localScale; s.y = Mathf.Max(0.05f, len); rope.localScale = s; }
        }

        void FixedUpdate()
        {
            if (!IsSpawned) return;
            Init();
            float dt = Time.fixedDeltaTime;
            if (IsServer) ServerTick(dt);
            float target = IsServer ? m_ServerRope : m_Rope.Value;
            if (target < 0f) target = RopeMax;
            float prev = m_Shown < 0f ? target : m_Shown;
            float next = IsServer ? target : Mathf.MoveTowards(prev, target, Mathf.Max(2.6f, Mathf.Abs(target - prev) * 6f) * dt);
            // [0.15.2] bom açısı: sunucu yetkili; istemci yumuşak izler
            float sTarget = SlewAngle;
            float sPrev = float.IsNaN(m_ShownSlew) ? sTarget : m_ShownSlew;
            float sNext = IsServer ? sTarget : Mathf.MoveTowards(sPrev, sTarget, Mathf.Max(slewSpeed * 1.4f, Mathf.Abs(sTarget - sPrev) * 6f) * dt);
            Vector3 oldB = BasketBase(prev, sPrev);
            Quaternion oldR = BasketRot(sPrev);
            Apply(next);
            ApplySlew(sNext);
            m_Shown = next; m_ShownSlew = sNext;
            Vector3 newB = BasketBase(next, sNext);
            Quaternion dq = BasketRot(sNext) * Quaternion.Inverse(oldR);
            bool turned = Mathf.Abs(sNext - sPrev) > 1e-4f;
            m_Speed = (prev - next) / dt; // + = yükseliyor
            m_SlewSpeedShown = (sNext - sPrev) / dt;
            if (((newB - oldB).sqrMagnitude < 1e-10f && !turned) || RopeState == Fray.Snapped) return; // kopunca taşımaz: içindekiler kendi düşer
            // sepettekileri taşı (öteleme + bom dönüşü): eşyalar sunucuda, yerel oyuncu sahibinde
            if (IsServer)
                foreach (var g in Grabbable.All)
                {
                    if (g == null || !g.IsSpawned || g.IsHeld || g.Body == null || g.Body.isKinematic) continue;
                    if (!InBasket(g.Body.position, oldB, oldR)) continue;
                    g.Body.position = newB + dq * (g.Body.position - oldB);
                    if (turned) { g.Body.rotation = dq * g.Body.rotation; g.Body.linearVelocity = dq * g.Body.linearVelocity; }
                }
            var me = PlayerController.Local;
            if (me != null && me.IsSpawned && !me.IsGhost && me.Body != null && !me.Body.isKinematic && InBasket(me.Body.position, oldB, oldR))
            {
                Vector3 np = newB + dq * (me.Body.position - oldB);
                float dy = np.y - me.Body.position.y;
                me.Body.position = np;
                if (dy > 0f) { var v = me.Body.linearVelocity; if (v.y < 0f) { v.y = 0f; me.Body.linearVelocity = v; } }
            }
        }

        void Update()
        {
            if (!IsSpawned) return;
            Init();
            bool complete = IsComplete;
            // [0.15.1] gerçek collider durumuna bak: baştan kurulu gelince (Playground / sezon kaydı) da açılsın
            if (controlColliders != null) foreach (var c in controlColliders) if (c != null && c.enabled != complete) c.enabled = complete;
            // tambur + makara dönüşü
            float dt = Time.deltaTime;
            m_DrumAngle += m_Speed * dt / 0.3f * Mathf.Rad2Deg;
            if (drum != null) drum.localRotation = m_DrumBase * Quaternion.AngleAxis(m_DrumAngle, Vector3.right);
            if (pulley != null) pulley.localRotation = m_PulleyBase * Quaternion.AngleAxis(-m_DrumAngle * 1.6f, Vector3.right);
            // halat görünüşü: yıpranınca kırmızımsı, kopunca gizli
            var st = RopeState;
            if (complete && rope != null && rope.gameObject.activeSelf == (st == Fray.Snapped)) rope.gameObject.SetActive(st != Fray.Snapped);
            if (m_RopeRends != null && m_Mpb != null)
                foreach (var rr in m_RopeRends)
                {
                    if (rr == null) continue;
                    rr.GetPropertyBlock(m_Mpb);
                    Color c = st == Fray.Frayed ? Color.Lerp(new Color(0.75f, 0.35f, 0.25f), new Color(1f, 0.55f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 5f)) : Color.white;
                    m_Mpb.SetColor("_BaseColor", c); m_Mpb.SetColor("_Color", c);
                    rr.SetPropertyBlock(m_Mpb);
                }
            // sesler: hareket ederken tambur döngüsü; yıpranmışken ara sıra gıcırtı
            bool moving = complete && st != Fray.Snapped && Mathf.Abs(m_Speed) > 0.12f;
            if (moving)
            {
                if (!m_Loop.IsValid || !m_Loop.IsPlaying) m_Loop = AudioManager.PlayAttached("crane_winch", drum != null ? drum : transform, true, 0.9f);
                if (m_Loop.IsValid) AudioManager.SetHandlePitch(m_Loop, Mathf.Clamp(0.75f + Mathf.Abs(m_Speed) * 0.3f, 0.8f, 1.5f));
            }
            else StopLoop();
            if (st == Fray.Frayed && moving)
            {
                m_CreakT -= dt;
                if (m_CreakT <= 0f) { m_CreakT = Random.Range(3f, 6f); Sfx.Play("rope_creak", BasketBase(ShownRope, ShownSlew) + Vector3.up * (StationAnchors.CraneHookToBasket + 2f), 0.8f); }
            }
            // [0.15.2] döndürme çarkı dönüşü + dişli/mandal döngüsü
            float sv = m_SlewSpeedShown;
            m_WheelAngle += sv * dt * 4f;
            if (slewWheel != null) slewWheel.localRotation = m_WheelBase * Quaternion.AngleAxis(-m_WheelAngle, Vector3.forward);
            if (complete && Mathf.Abs(sv) > 1.5f)
            {
                if (!m_SlewLoop.IsValid || !m_SlewLoop.IsPlaying) m_SlewLoop = AudioManager.PlayAttached("crank_ratchet", slewWheel != null ? slewWheel : transform, true, 0.75f);
                if (m_SlewLoop.IsValid) AudioManager.SetHandlePitch(m_SlewLoop, Mathf.Clamp(0.7f + Mathf.Abs(sv) / slewSpeed * 0.4f, 0.7f, 1.2f));
            }
            else StopSlewLoop();
        }

        void StopLoop() { if (m_Loop.IsValid) { m_Loop.Stop(0.2f); m_Loop = SoundHandle.None; } }
        void StopSlewLoop() { if (m_SlewLoop.IsValid) { m_SlewLoop.Stop(0.2f); m_SlewLoop = SoundHandle.None; } }
    }
}
