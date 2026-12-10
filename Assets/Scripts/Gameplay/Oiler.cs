// [M3] YAĞLAYICI (GDD İstasyon Kurulum Noktaları 6): lamba odası dişlisine yağ haznesi + damlatma borusu ("oiler" Installation, 2 parça).
// Tamamken: "Dişli Sıkıştı" arızasının seçilme ağırlığı ×0.25 (yağ azken ×0.6, kuruyunca ×1) ve dişli tamiri ×0.6 süre (BreakdownDirector/GearJam okur).
// GDD madde 7 ("idle'a dönmesin"): yağ geceleri yavaşça azalır (gece başına ~%45) → %25'in altında uyarılı "Yağ azaldı" olayı;
// [OLAY YÖNETMENİ] uyarı EventDirector'a KÜÇÜK talep; izin gelene dek yağ eşikte durur. SetOilServer (test) yönetmeni atlar.
// oyuncular lamba odasına bidon/varil taşır, hazneye bakıp [E basılı tut] → doldurur (OilerControl). SUNUCU yetkili, seviye NetworkVariable.
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class Oiler : NetworkBehaviour
    {
        public static Oiler Instance { get; private set; }

        [SerializeField] Installation installation;
        [Tooltip("Hazne seviye camı (pivot alt, Y ölçeği 0..1)")] [SerializeField] Transform oilLevel;
        [Tooltip("Damla noktası (dişlinin üstü)")] [SerializeField] Transform dripPoint;
        [Tooltip("Bir gecede (gece süresi boyunca) azalan yağ oranı")] [SerializeField] float drainPerNight = 0.45f;
        [Tooltip("Bu oranın altında 'yağ azaldı' uyarısı")] [SerializeField] float lowThreshold = 0.25f;
        [Tooltip("Boş hazneyi tam doldurmak için gereken yakıt birimi (bidon 12)")] [SerializeField] float fuelForFull = 8f;

        readonly NetworkVariable<float> m_Oil = new NetworkVariable<float>(1f);
        float m_ServerOil = 1f, m_Shown = -1f, m_DripT;
        bool m_LowWarned, m_EmptyWarned;

        public bool IsComplete => installation != null && installation.IsComplete;
        public float Oil01 => IsSpawned ? m_Oil.Value : 1f;
        public bool IsLow => IsComplete && Oil01 < lowThreshold;
        /// <summary>Kurulu ve içinde yağ var (dişliye etki ediyor).</summary>
        public bool IsWorking => IsComplete && Oil01 > 0.01f;
        public Vector3 TankPos => oilLevel != null ? oilLevel.position : transform.position + Vector3.up;

        /// <summary>BreakdownDirector: dişli arızasının seçilme ağırlığı çarpanı.</summary>
        public static float GearJamWeightMultiplier { get { var o = Instance; return o == null || !o.IsWorking ? 1f : (o.IsLow ? 0.6f : 0.25f); } }
        /// <summary>GearJam: tamir süresi çarpanı (yağlı dişli daha çabuk döner).</summary>
        public static float GearRepairTimeMultiplier { get { var o = Instance; return o != null && o.IsWorking ? 0.6f : 1f; } }

        void Awake() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            StationManager.OnInstallationCompleted += HandleCompleted;
            if (IsServer) { m_ServerOil = m_Oil.Value; NightManager.OnRunResetServer += HandleReset; }
        }

        public override void OnNetworkDespawn()
        {
            StationManager.OnInstallationCompleted -= HandleCompleted;
            NightManager.OnRunResetServer -= HandleReset;
        }

        void HandleCompleted(Installation inst)
        {
            if (!IsServer || inst == null || inst != installation) return;
            SetOilServer(1f); // yeni hazne dolu gelir
        }

        void HandleReset() { SetOilServer(1f); }

        /// <summary>SUNUCU: yağ seviyesini ayarla (test / doldurma).</summary>
        public void SetOilServer(float v)
        {
            if (!IsServer) return;
            m_ServerOil = Mathf.Clamp01(v);
            m_Oil.Value = m_ServerOil;
            if (m_ServerOil >= lowThreshold) m_LowWarned = false;
            if (m_ServerOil > 0.01f) m_EmptyWarned = false;
        }

        /// <summary>SUNUCU: elindeki kaptan hazneyi doldur. Alınan yakıt kadar dolar. Doldu mu?</summary>
        public bool RefillServer(Fener.Items.FuelContainer fc, ulong by)
        {
            if (!IsServer || fc == null || !IsComplete || fc.IsEmpty) return false;
            float want = (1f - m_ServerOil) * fuelForFull;
            if (want < 0.05f) return false;
            float got = fc.TakeFuelServer(want);
            if (got <= 0f) return false;
            SetOilServer(m_ServerOil + got / fuelForFull);
            Sfx.PlayNet("oil_glug", TankPos);
            var nm = NightManager.Instance;
            var p = Fener.Player.PlayerController.Get(by);
            if (nm != null) { nm.BroadcastToast(Loc.Pack("oil.refilled", p != null ? p.Nickname : Loc.K("toast.someone")), ToastKind.Good); nm.RecordRepairServer(by); }
            Debug.Log($"[FENER] Yağlayıcı dolduruldu: +{got:F1} yakıt → %{Mathf.RoundToInt(m_ServerOil * 100f)}");
            return true;
        }

        EventTicket m_LowTicket;

        void WarnLowServer()
        {
            if (m_LowWarned) return;
            m_LowWarned = true;
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("oil.low"), ToastKind.Warning);
            Sfx.PlayNet("rope_creak", TankPos);
            Debug.Log("[FENER] Yağlayıcı: yağ azaldı (uyarı)");
        }

        void Update()
        {
            // görsel (herkeste): seviye camı + ara sıra damla
            float o = IsComplete ? Oil01 : 0f;
            m_Shown = m_Shown < 0f ? o : Mathf.MoveTowards(m_Shown, o, Time.deltaTime * 0.5f);
            if (oilLevel != null) { var s = oilLevel.localScale; s.y = Mathf.Max(0.001f, m_Shown); oilLevel.localScale = s; }
            if (IsWorking && dripPoint != null)
            {
                m_DripT -= Time.deltaTime;
                if (m_DripT <= 0f)
                {
                    m_DripT = Random.Range(2.5f, 5f) / Mathf.Max(0.3f, o);
                    var pl = Fener.Player.PlayerController.Local;
                    if (pl != null && Vector3.Distance(pl.transform.position, dripPoint.position) < 7f) Sfx.Play("oil_drip", dripPoint.position, 0.5f);
                }
            }

            if (!IsSpawned || !IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight || !IsComplete || m_ServerOil <= 0f) return;
            float dur = Mathf.Max(60f, nm.NightDuration);
            float next = Mathf.Max(0f, m_ServerOil - drainPerNight * FinaleDirector.FaultRate / dur * Time.deltaTime); // [M6] Büyük Final: yağ daha çabuk biter
            // [OLAY YÖNETMENİ] "yağ azaldı" = KÜÇÜK talep (kurulum uyarısı). Yönetmen izin verene dek yağ eşikte bekler (uyarısız kurumasın).
            if (!m_LowWarned && next < lowThreshold && (m_LowTicket == null || m_LowTicket.IsFinished))
                m_LowTicket = EventDirector.Request(EventKind.InstallWarning, EventSize.Small,
                    () => { WarnLowServer(); return true; }, () => m_LowWarned && IsComplete, 600f, 0,
                    () => WarnLowServer(), false, 180f);
            if (!m_LowWarned && m_LowTicket != null && m_LowTicket.IsQueued && next < lowThreshold) next = Mathf.Min(m_ServerOil, lowThreshold);
            m_ServerOil = next;
            if (Mathf.Abs(m_ServerOil - m_Oil.Value) > 0.004f || m_ServerOil <= 0f) m_Oil.Value = m_ServerOil;
            if (!m_EmptyWarned && m_ServerOil <= 0.01f)
            {
                m_EmptyWarned = true;
                nm.BroadcastToast(Loc.Pack("oil.empty"), ToastKind.Warning);
                Debug.Log("[FENER] Yağlayıcı: kurudu");
            }
        }
    }
}
