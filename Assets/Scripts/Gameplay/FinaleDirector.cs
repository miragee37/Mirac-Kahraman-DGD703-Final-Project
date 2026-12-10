// [M6] Gece 5 "BÜYÜK FİNAL" (GDD §3 "5 GECE ÖNERİSİ"): sezonun son gecesi, 25 dk.
// Gemi yayı ShipManager'da: iki posta gemisi (mailPassFractions[4] / mailSecondPassFractions[4]) + AMİRAL GEMİSİ (finaleFlagshipFraction).
// Bu sınıf (SUNUCU, ağ durumu yok, ShipManager nesnesinde yaşar) üç PERDEYİ sırayla açar; her biri kısa telgrafla duyurulur ve
// EventDirector.Scenario ile BÜYÜK slotu tutar (perdeden önce HoldBig ile yer açılır; final sessizliğine denk gelirse bekler):
//   Perde 1 = dev dalgalar (RogueWave.WarnServer, finaleWaveCount tane, finaleWaveGap arayla, farklı yönlerden)
//   Perde 2 = sis dalgası (FogManager.StartFinaleFogServer: sis seti + tam dalga, düdük gerekir; dalga bitince sis kalkar)
//   Perde 3 = fırtına (StormManager.StartFinaleStormServer: toplanır → tepe → durgun → orta; amiral geçişinde final tepesi)
// Kurulum arızaları bu gece FaultRate kat sık (Generator/PipelineBreak/TowerCrane/Oiler/AutoFogHorn; hepsi yine uyarılı, yönetmenin KÜÇÜK talepleri).
// Rapor: ResultData.finale + finaleShips (2 bit × 3 gemi). Playground F4: amiral gemisi çağır, perde 1/2/3 (ForceActServer, yönetmeni atlar).
using Fener.Core;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class FinaleDirector : MonoBehaviour
    {
        public static FinaleDirector Instance { get; private set; }

        public const byte ShipNone = 0, ShipSailing = 1, ShipPassed = 2, ShipCrashed = 3;

        /// <summary>Bu gece indeksi Büyük Final mi (sezonun son gecesi, sezon ≥ 5 gece, demo değil).</summary>
        public static bool IsFinaleIndex(int nightIndex)
        {
            var b = GameBalance.Current;
            return b != null && b.seasonNights >= 5 && nightIndex == b.seasonNights - 1 && !Demo.IsDemo;
        }

        /// <summary>Şu an Büyük Final gecesi mi (sunucu + istemci).</summary>
        public static bool IsFinaleNight { get { var nm = NightManager.Instance; return nm != null && nm.IsNight && IsFinaleIndex(nm.NightIndex); } }

        /// <summary>Kurulum arıza hızı çarpanı (1 = normal; finalde finaleInstallFaultRate).</summary>
        public static float FaultRate => IsFinaleNight ? Mathf.Max(1f, GameBalance.Current.finaleInstallFaultRate) : 1f;

        public static void EnsureOn(GameObject host)
        {
            if (Instance != null || host == null) return;
            if (host.GetComponent<FinaleDirector>() == null) host.AddComponent<FinaleDirector>();
        }

        enum Act : byte { Waiting, Running, Done, Skipped }
        readonly Act[] m_Act = new Act[3];
        readonly float[] m_ActAt = new float[3];
        readonly bool[] m_Held = new bool[3];
        readonly EventTicket[] m_Ticket = new EventTicket[3];
        readonly byte[] m_Ships = new byte[3];
        bool m_Finale, m_IntroTold, m_FlagTold;
        int m_WavesLeft; float m_NextWaveT, m_WaveAngle;

        const float HoldLead = 75f;      // perdeden bu kadar sn önce yeni büyük talep açılmaz
        const float LateGiveUp = 150f;   // perde bu kadar sn gecikirse (final sessizliği vb.) atlanır
        const float FlagTellAhead = 150f; // amiral gemisi telgrafı geçişe kaç sn kala

        static bool IsServer => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && NetworkManager.Singleton.IsListening;

        /// <summary>SUNUCU: bu gece Büyük Final mi (rapor için).</summary>
        public bool ActiveServer => m_Finale;
        /// <summary>SUNUCU: 3 geminin durumu 2 bit × 3 (yuva 0, 1 posta; 2 amiral).</summary>
        public byte PackedShipsServer => (byte)((m_Ships[0] & 3) | ((m_Ships[1] & 3) << 2) | ((m_Ships[2] & 3) << 4));

        void Awake() { if (Instance != null && Instance != this) { Destroy(this); return; } Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            NightManager.OnNightStartedServer += HandleNightStarted;
            NightManager.OnNightEndedServer += HandleNightEnded;
        }

        void OnDisable()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
        }

        void ResetState()
        {
            for (int i = 0; i < 3; i++) { m_Act[i] = Act.Waiting; m_Held[i] = false; m_Ticket[i] = null; m_Ships[i] = ShipNone; }
            m_IntroTold = false; m_FlagTold = false; m_WavesLeft = 0;
        }

        void HandleNightStarted()
        {
            ResetState();
            var nm = NightManager.Instance;
            m_Finale = IsServer && nm != null && IsFinaleIndex(nm.NightIndex);
            if (!m_Finale) return;
            var b = GameBalance.Current;
            float dur = Mathf.Max(60f, nm.NightDuration);
            for (int i = 0; i < 3; i++)
            {
                float f = b.finaleActFractions != null && i < b.finaleActFractions.Length ? b.finaleActFractions[i] : 0.2f + 0.22f * i;
                m_ActAt[i] = Mathf.Clamp01(f) * dur;
            }
            Debug.Log($"[FENER] BÜYÜK FİNAL gecesi: perdeler {m_ActAt[0]:F0} / {m_ActAt[1]:F0} / {m_ActAt[2]:F0} sn, arıza ×{FaultRate:F1}");
        }

        void HandleNightEnded(bool success) { m_WavesLeft = 0; }

        /// <summary>SUNUCU: Büyük Final gemi durumunu kaydet (ShipManager çağırır). slot 0/1 posta, 2 amiral.</summary>
        public static void RecordShipServer(int slot, byte state)
        {
            var d = Instance;
            if (d == null || slot < 0 || slot > 2) return;
            // battı/geçti kesin; "yolda" yalnız boşsa yazılır
            if (state == ShipSailing && d.m_Ships[slot] != ShipNone) return;
            d.m_Ships[slot] = state;
        }

        /// <summary>SUNUCU: amiral gemisi telgrafı (saat).</summary>
        public static void AnnounceFlagshipServer(float hour)
        {
            if (Instance != null) Instance.m_FlagTold = true;
            Telegraph(Loc.Pack("fin.tg.flag", NightManager.ClockTextForHour(hour)));
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("fin.toast.flag"), ToastKind.Warning);
            Sfx.PlayNet("finale_act", nm != null ? nm.LighthousePosition : Vector3.zero); // [Ses M4–M6] amiral telgrafı vurgusu
        }

        // ---------------------------------------------------------------- test (Playground F4): yönetmeni atlar
        /// <summary>SUNUCU: perdeyi şimdi zorla başlat (0..2). Gece değilse bir şey yapmaz.</summary>
        public bool ForceActServer(int i)
        {
            if (!IsServer || i < 0 || i > 2) return false;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return false;
            bool ok = StartAct(i);
            if (ok) m_Act[i] = Act.Running;
            return ok;
        }

        // ---------------------------------------------------------------- sunucu
        // [M6 sanat] Props/M6/FinalDecor (iskele + fener süsü): Gece 5 gecesi ve raporu boyunca açık, başka zaman kapalı.
        // Tüm istemcilerde yerel; NightManager NetworkVariable'larından okunur → geç katılan da doğru görür.
        GameObject m_Decor; bool m_DecorSearched; int m_DecorState = -1; float m_DecorRetry;

        void SyncDecor()
        {
            var nm = NightManager.Instance;
            bool want = nm != null && nm.IsSpawned && IsFinaleIndex(nm.NightIndex) && (nm.IsNight || nm.Phase == GamePhase.Results);
            if (m_Decor == null)
            {
                if (m_DecorSearched && (m_DecorRetry -= Time.deltaTime) > 0f) return;
                m_DecorSearched = true; m_DecorRetry = 5f;
                var grp = GameObject.Find(StationAnchors.M6GroupPath);
                var t = grp != null ? grp.transform.Find(StationAnchors.FinalDecorName) : null;
                if (t == null) return;
                m_Decor = t.gameObject; m_DecorState = -1;
            }
            int s = want ? 1 : 0;
            if (s == m_DecorState) return;
            m_DecorState = s;
            if (m_Decor.activeSelf != want) m_Decor.SetActive(want);
        }

        void Update()
        {
            SyncDecor();
            if (!IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;
            float dt = Time.deltaTime;
            TickWaves(dt, nm);
            if (!m_Finale) return;
            float el = nm.NightElapsed;

            if (!m_IntroTold && el > 8f)
            {
                m_IntroTold = true;
                var sm = ShipManager.Instance;
                float fp = sm != null ? sm.FlagshipPassTime : -1f;
                Telegraph(Loc.Pack("fin.tg.intro", fp > 0f ? NightManager.ClockTextForHour(nm.HourForElapsed(fp)) : "05:00"));
                nm.BroadcastToast(Loc.Pack("fin.toast.intro"), ToastKind.Warning);
            }
            if (!m_FlagTold)
            {
                var sm = ShipManager.Instance;
                float fp = sm != null ? sm.FlagshipPassTime : -1f;
                if (fp > 0f && fp - el <= FlagTellAhead && fp - el > 0f) AnnounceFlagshipServer(nm.HourForElapsed(fp));
            }

            for (int i = 0; i < 3; i++)
            {
                switch (m_Act[i])
                {
                    case Act.Waiting:
                        // sıra: önceki perde hâlâ sürüyorsa bekle (perdeler üst üste binmez)
                        if (i > 0 && m_Act[i - 1] == Act.Running) break;
                        if (!m_Held[i] && el >= m_ActAt[i] - HoldLead) { m_Held[i] = true; EventDirector.HoldBig(HoldLead + 5f); }
                        if (el < m_ActAt[i]) break;
                        if (el > m_ActAt[i] + LateGiveUp || nm.SecondsUntilDawn < 120f) { m_Act[i] = Act.Skipped; Debug.Log($"[FENER] Büyük Final: perde {i + 1} sığmadı, atlandı"); break; }
                        if (EventDirector.InFinalQuiet) break;
                        int k = i;
                        var t = EventDirector.Scenario(KindOf(i), () => StartAct(k), () => ActBusy(k), 240f);
                        if (t.Started) { m_Ticket[i] = t; m_Act[i] = Act.Running; }
                        else if (t.State != EventTicket.TicketState.Dropped || (EventDirector.Suppress && !EventDirector.Bypass))
                        { m_Act[i] = Act.Skipped; Debug.Log($"[FENER] Büyük Final: perde {i + 1} başlatılamadı (sistem yok/meşgul), atlandı"); }
                        break;
                    case Act.Running:
                        if (!ActBusy(i)) { m_Act[i] = Act.Done; if (m_Ticket[i] != null) m_Ticket[i].End(); Debug.Log($"[FENER] Büyük Final: perde {i + 1} bitti"); }
                        break;
                }
            }
        }

        static EventKind KindOf(int i) => i == 0 ? EventKind.RogueWave : i == 1 ? EventKind.FogWave : EventKind.StormPeak;

        bool StartAct(int i)
        {
            var nm = NightManager.Instance;
            var b = GameBalance.Current;
            switch (i)
            {
                case 0:
                    if (RogueWave.Instance == null || !RogueWave.Instance.IsSpawned) return false;
                    m_WavesLeft = Mathf.Max(1, b.finaleWaveCount);
                    m_NextWaveT = 4f; // önce telgraf, sonra dalganın kendi 5 sn uyarısı
                    m_WaveAngle = Random.Range(0f, 360f);
                    Telegraph(Loc.Pack("fin.tg.act1"));
                    if (nm != null) nm.BroadcastToast(Loc.Pack("fin.toast.act1"), ToastKind.Danger);
                    break;
                case 1:
                    if (FogManager.Instance == null || !FogManager.Instance.StartFinaleFogServer()) return false;
                    Telegraph(Loc.Pack("fin.tg.act2"));
                    break;
                case 2:
                    if (StormManager.Instance == null || !StormManager.Instance.StartFinaleStormServer()) return false;
                    Telegraph(Loc.Pack("fin.tg.act3"));
                    if (nm != null) nm.BroadcastToast(Loc.Pack("fin.toast.act3"), ToastKind.Danger);
                    break;
                default: return false;
            }
            Sfx.PlayNet("finale_act", nm != null ? nm.LighthousePosition : Vector3.zero); // [Ses M4–M6] perde telgraf vurgusu (2B, herkeste)
            Debug.Log($"[FENER] Büyük Final: PERDE {i + 1} başladı");
            return true;
        }

        bool ActBusy(int i)
        {
            switch (i)
            {
                case 0: return m_WavesLeft > 0 || (RogueWave.Instance != null && RogueWave.Instance.IsIncoming);
                case 1: return FogManager.Instance != null && FogManager.Instance.FinaleFogActive;
                case 2: return StormManager.Instance != null && StormManager.Instance.FinaleStormBusy;
            }
            return false;
        }

        void TickWaves(float dt, NightManager nm)
        {
            if (m_WavesLeft <= 0) return;
            var rw = RogueWave.Instance;
            if (rw == null || !rw.IsSpawned) { m_WavesLeft = 0; return; }
            if (rw.IsIncoming) return;
            if (nm.SecondsUntilDawn < 10f) { m_WavesLeft = 0; return; }
            m_NextWaveT -= dt;
            if (m_NextWaveT > 0f) return;
            rw.WarnServer(m_WaveAngle);
            m_WaveAngle += 120f + Random.Range(-35f, 35f); // her dalga başka kıyıdan
            m_WavesLeft--;
            m_NextWaveT = Mathf.Max(8f, GameBalance.Current.finaleWaveGap);
        }

        static void Telegraph(string packed)
        {
            var sm = StationManager.Instance;
            if (sm != null && sm.IsSpawned) sm.TelegraphServer(packed);
            else if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(packed, ToastKind.Info);
        }
    }
}
