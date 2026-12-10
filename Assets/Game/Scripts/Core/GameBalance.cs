// Oyunun bütün denge sayıları (GDD bölüm 3/4): ölçekleme tablosu, oyuncu hareketi, taşıma fiziği, hayalet, aletler, ses.
// Assets/Game/Settings/GameBalance.asset olarak oluşturulur; GameBalance.Current ile her yerden okunur.
using UnityEngine;

namespace Fener.Core
{
    [CreateAssetMenu(fileName = "GameBalance", menuName = "Fener/Game Balance")]
    public class GameBalance : ScriptableObject
    {
        // ---------------------------------------------------------------- erişim
        static GameBalance s_Current;
        /// <summary>Aktif denge varlığı. Atanmamışsa Resources/GameBalance, o da yoksa varsayılan değerlerle bellek içi örnek.</summary>
        public static GameBalance Current
        {
            get
            {
                if (s_Current == null)
                {
                    s_Current = Resources.Load<GameBalance>("GameBalance");
                    if (s_Current == null)
                    {
                        s_Current = CreateInstance<GameBalance>();
                        s_Current.name = "GameBalance (varsayılan)";
                        s_Current.hideFlags = HideFlags.DontSave;
                    }
                }
                return s_Current;
            }
            set { s_Current = value; }
        }

        // ---------------------------------------------------------------- ölçekleme tablosu (index = oyuncu sayısı - 1)
        [Header("Ölçekleme tablosu (1..4 oyuncu)")]
        [Tooltip("Fener yakıt tüketimi /sn (1,2,3,4 oyuncu)")]
        public float[] fuelDrainPerSecond = { 0.20f, 0.26f, 0.32f, 0.38f };
        [Tooltip("Gece kotası çarpanı (1,2,3,4 oyuncu)")]
        public float[] quotaMultiplier = { 0.65f, 1.0f, 1.3f, 1.45f }; // [EKONOMİ 0.15] [0.15.2] 4P 1.6→1.45 (G5'te kota adadaki değerlinin ~%85'iydi)
        [Tooltip("1. gece Sis Hortlağı sayısı (1,2,3,4 oyuncu)")]
        public int[] wraithCountNight1 = { 1, 1, 2, 2 };
        [Tooltip("Gece başına doğan değerli eşya sayısı (1,2,3,4 oyuncu)")]
        public int[] valuableCount = { 8, 12, 15, 18 }; // [EKONOMİ 0.15]
        [Tooltip("Gece başına doğan yakıt bidonu sayısı (1,2,3,4 oyuncu)")]
        public int[] fuelCanCount = { 4, 5, 6, 7 }; // [0.15.1] bidon 3 kat doldu (36) → sayı yarıya (toplam yakıt ~1.5x, daha az yürüyüş)
        [Tooltip("Bekçi Kuşu bedava mı? (1,2,3,4 oyuncu) — solo'da bedava")]
        public bool[] keeperBirdFree = { true, false, false, false };

        // ---------------------------------------------------------------- gece / fener
        [Header("Gece ve Fener")]
        // [M1] gece 20 dk (10 dk iken 230 idi → ~2×). Kota ayrıca gece süresiyle ölçeklenir (Gece 3 = 25 dk → ×1.25).
        [Tooltip("Temel gece kotası ($), 20 dk'lık gece için")] public float baseQuota = 620f; // [EKONOMİ 0.15] 460 → 620
        [Tooltip("Her gece kotaya eklenen oran: quota = baseQuota * (1 + bu * nightIndex) * oyuncuÇarpanı * (süre / quotaDurationReference)")] public float quotaGrowthPerNight = 0.5f; // [EKONOMİ 0.15] 0.4 → 0.5
        [Tooltip("Kota süre referansı (sn): bu süreden uzun gecelerde kota orantılı artar")] public float quotaDurationReference = 1200f;
        [Tooltip("Sonsuz mod / tanımsız gece süresi (gerçek saniye) 22:00 → 06:00")] public float nightDurationSeconds = 1200f;
        [Tooltip("[M1] Sezon gecelerinin süresi (gerçek sn): Gece 1, 2, 3. Sonrası (sonsuz mod) nightDurationSeconds")]
        public float[] nightDurations = { 1200f, 1200f, 1500f, 1500f, 1500f }; // [M5] Gece 4 (Kör Gece) 25 dk · [M6] Gece 5 (Büyük Final) 25 dk
        [Tooltip("[M1] Eşya/yakıt/telgraf sayılarının referans gece süresi (sn) — eski 10 dk'lık gece")] public float spawnDurationReference = 600f;
        [Tooltip("Gece başlangıç saati (oyun saati)")] public float nightStartHour = 22f;
        [Tooltip("Gece bitiş saati (oyun saati, ertesi gün)")] public float nightEndHour = 6f;
        [Tooltip("Fener en fazla yakıt")] public float maxFuel = 100f;
        [Tooltip("Gece başında fener yakıtı")] public float startFuel = 100f;
        [Tooltip("Fener kaç sn kesintisiz sönük kalırsa gece başarısız")] public float lighthouseOutFailSeconds = 20f;
        [Tooltip("Boru sızıntısı arızasında yakıt tüketim çarpanı")] public float leakDrainMultiplier = 2f;
        [Tooltip("Aynı anda en fazla arıza")] public int maxSimultaneousBreakdowns = 2;
        [Tooltip("İki arıza arası en kısa süre (sn)")] public float breakdownIntervalMin = 50f;  // [TEMPO 0.15.5] 60 → 50
        [Tooltip("İki arıza arası en uzun süre (sn)")] public float breakdownIntervalMax = 95f;  // [TEMPO 0.15.5] 120 → 95
        [Tooltip("Cam isli iken fener ışık çarpanı")] public float dirtyGlassLightFactor = 0.5f;
        [Tooltip("Gece yarısından sonra eklenen hortlak sayısı")] public int wraithExtraAfterMidnight = 1;
        [Tooltip("En fazla hortlak sayısı")] public int wraithMax = 5;

        [Header("Tamir süreleri (sn)")]
        [Tooltip("Dişli Sıkıştı (tek kişi)")] public float repairGearSeconds = 6f;
        [Tooltip("Dişli Sıkıştı (iki kişi)")] public float repairGearTwoPlayerSeconds = 3f;
        [Tooltip("Cam İsli")] public float repairGlassSeconds = 4f;
        [Tooltip("Boru Sızıntısı — İngiliz anahtarı ile")] public float repairLeakWithWrenchSeconds = 3f;
        [Tooltip("Boru Sızıntısı — anahtarsız")] public float repairLeakSeconds = 8f;
        [Tooltip("Sis Düdüğü Bozuk")] public float repairFoghornSeconds = 5f;
        [Tooltip("Yağlı Dişliler yükseltmesi: dişli arızası olasılığı azaltma oranı")] public float oiledGearsReduction = 0.4f;

        [Header("Dirilme / ceza")]
        [Tooltip("Ruh Çanı basılı tutma süresi (sn)")] public float reviveHoldSeconds = 4f;
        [Tooltip("Dirilme başına fenerden düşen yakıt")] public float reviveFuelCost = 8f;
        [Tooltip("Başarısız gecede korunan kazanç oranı")] public float failKeepEarningsFraction = 0.5f;
        [Tooltip("Kaç ihtarda kovulursunuz")] public int maxStrikes = 3;
        [Tooltip("Sezon kaç gece ([M6] 5: Gece 4 = Kör Gece, Gece 5 = Büyük Final)")] public int seasonNights = 5;

        [Header("Gemiler")]
        [Tooltip("Gece başına en az küçük (bonus) gemi")] public int shipsPerNightMin = 2;
        [Tooltip("Gece başına en fazla küçük (bonus) gemi")] public int shipsPerNightMax = 4;
        [Tooltip("Gemi selam bonusu ($)")] public int shipSaluteBonus = 80; // [EKONOMİ 0.15] selam > kaza
        [Tooltip("Kazada kıyıya vuran en az enkaz")] public int wreckItemsMin = 1; // [EKONOMİ 0.15] gemi batırma teşviki kalktı (4–8 → 1–2)
        [Tooltip("Kazada kıyıya vuran en fazla enkaz")] public int wreckItemsMax = 2;

        [Header("Ekonomi")]
        [Tooltip("Değerli eşya en düşük değer ($)")] public int valuableMinValue = 15;
        [Tooltip("Değerli eşya en yüksek değer ($)")] public int valuableMaxValue = 250;
        [Tooltip("Kırılganlık: bu hızın (m/sn) altındaki çarpmalar değer düşürmez")] public float fragilitySafeSpeed = 2f;

        [Header("Yükseltmeler")]
        [Tooltip("Büyük Fener Deposu: +max yakıt")] public float upgradeBigTankFuel = 25f;
        [Tooltip("Uzun Ömürlü Pil: el feneri pil çarpanı")] public float upgradeBatteryMultiplier = 2f;
        [Tooltip("İşaret Fişeği Paketi: her gece başında takıma ek fişek")] public int upgradeFlarePackCount = 2;
        [Tooltip("Sağlam Botlar: koşu hız çarpanı")] public float upgradeBootsSpeedMultiplier = 1.15f;

        [Header("Değiştiriciler")]
        [Tooltip("Ay Işığı: kota çarpanı")] public float modMoonlightQuota = 0.85f;
        [Tooltip("Düşük Yerçekimi: yerçekimi çarpanı (zıplama ≈ ×2 yükseklik)")] public float modLowGravityMultiplier = 0.5f;
        [Tooltip("Martı İstilası: martı çarpanı")] public int modGullInvasionCount = 3;
        [Tooltip("Martı İstilası: kota çarpanı")] public float modGullInvasionQuota = 0.8f;
        [Tooltip("Cam Gibi: kırılganlık çarpanı")] public float modGlassFragility = 2f;
        [Tooltip("Cam Gibi: değer çarpanı")] public float modGlassValue = 1.6f;
        [Tooltip("Kalın Sis: ek hortlak")] public int modThickFogWraiths = 2;
        [Tooltip("Kalın Sis: kazanç çarpanı")] public float modThickFogEarnings = 1.5f;
        [Tooltip("Bol Yakıt: yakıt bidonu çarpanı")] public float modPlentyFuel = 1.5f;
        [Tooltip("Bol Yakıt: kota çarpanı")] public float modPlentyFuelQuota = 1.2f;

        // ---------------------------------------------------------------- oyuncu
        [Header("Oyuncu hareketi")]
        [Tooltip("Yürüme hızı (m/sn)")] public float walkSpeed = 4.2f;
        [Tooltip("Koşma hızı (m/sn)")] public float sprintSpeed = 6.8f;
        [Tooltip("Çömelme hızı (m/sn)")] public float crouchSpeed = 2.0f;
        [Tooltip("Zıplama yüksekliği (m), normal yerçekiminde")] public float jumpHeight = 1.15f;
        [Tooltip("Yerde ivmelenme (m/sn²)")] public float groundAcceleration = 45f;
        [Tooltip("Havada kontrol oranı (0-1)")] [Range(0f, 1f)] public float airControl = 0.35f;
        [Tooltip("Kaygan zeminde kontrol oranı (0-1)")] [Range(0f, 1f)] public float slipperyControl = 0.12f;
        [Tooltip("Yürünebilir en dik eğim (derece)")] public float maxSlopeAngle = 48f;
        [Tooltip("Ek yerçekimi çarpanı (oyuncu daha 'ağır' hissetsin)")] public float playerGravityScale = 1.6f;
        [Tooltip("Stamina (koşma saniyesi)")] public float staminaMax = 5f;
        [Tooltip("Stamina dolum hızı (/sn)")] public float staminaRegen = 1.2f;
        [Tooltip("Stamina bittikten sonra tekrar koşmak için gereken oran")] [Range(0f, 1f)] public float staminaResumeFraction = 0.3f;
        [Tooltip("Bu yükseklikten (m) fazla düşüş → yere serilme")] public float fallKnockdownHeight = 6f;
        [Tooltip("Yere serilme (flop) süresi (sn)")] public float knockdownDuration = 2f;
        [Tooltip("Etkileşim/tutma menzili (m)")] public float interactRange = 3f;
        [Tooltip("Varsayılan görüş alanı (FOV)")] public float defaultFov = 75f;

        [Header("Taşıma fiziği")]
        [Tooltip("Yay sertliği (1/sn²)")] public float carrySpring = 200f;
        [Tooltip("Sönümleme (1/sn)")] public float carryDamper = 22f;
        [Tooltip("En fazla tutma ivmesi (m/sn²), hafif eşya")] public float carryMaxAcceleration = 140f;
        [Tooltip("Bu kütlenin üstünde tutma ivmesi kütleyle azalır (kg)")] public float carryMassReference = 10f;
        [Tooltip("Varsayılan tutma mesafesi (m)")] public float carryHoldDistance = 1.7f;
        [Tooltip("Hedeften bu kadar (m) uzak kalırsa eşya elden kayar")] public float carryBreakDistance = 3.6f;
        [Tooltip("En az fırlatma hızı (m/sn)")] public float throwMinSpeed = 3f;
        [Tooltip("En fazla fırlatma hızı (m/sn)")] public float throwMaxSpeed = 14f;
        [Tooltip("Tam güç için LMB basılı tutma süresi (sn)")] public float throwChargeTime = 1f;
        [Tooltip("Ağır eşya kütle eşiği (kg) — requiresTwo")] public float heavyMassThreshold = 40f;
        [Tooltip("İki kişi ağır eşya taşırken hız çarpanı")] public float twoPersonCarrySpeed = 0.8f;
        [Tooltip("Tek kişi ağır eşyayı sürüklerken hız çarpanı")] public float singleDragSpeed = 0.45f;
        [Tooltip("Tek kişi ağır eşyayı sürüklerken yatay ivme (m/sn²)")] public float singleDragAcceleration = 10f;
        [Tooltip("[SOLO] Sürüklemede en az yatay çekiş ivmesi (m/sn²; singleDragAcceleration küçükse bu kullanılır)")] public float dragPullAcceleration = 14f;
        [Tooltip("[SOLO] Sürüklemede tutulan ucun ayağa göre yüksekliği (m)")] public float dragGripHeight = 0.75f;
        [Tooltip("[SOLO] Sürüklemede tutulan uca en fazla kaldırma (ağırlık oranı): uzun eşya / kompakt eşya")] public float dragLiftLong = 0.62f;
        [Tooltip("[SOLO] Kompakt eşyada (varil, sandık) tutulan uca kaldırma (ağırlık oranı)")] public float dragLiftCompact = 0.38f;
        [Tooltip("[SOLO] Tek başına oturumda iki kişilik eşyayı kaldırıp taşırken hız çarpanı")] public float soloHeavyCarrySpeed = 0.5f;
        [Tooltip("[SOLO] Tek başına ağır taşırken yürürken stamina harcama (birim/sn)")] public float soloHeavyStaminaDrain = 0.3f;
        [Tooltip("[SOLO] Tek başına ağır taşırken tutma noktası ne kadar aşağıda (m)")] public float soloHeavyHoldDrop = 0.35f;
        [Tooltip("Eşya oyuncuya bu hızdan (m/sn) hızlı çarparsa yere serer")] public float itemKnockdownSpeed = 9f;
        [Tooltip("Oyuncuyu yere sermek için en az eşya kütlesi (kg)")] public float itemKnockdownMinMass = 2f;

        [Header("Hayalet")]
        [Tooltip("Hayalet uçuş hızı (m/sn)")] public float ghostFlySpeed = 8.5f;
        [Tooltip("İt (LMB) bekleme süresi (sn)")] public float ghostPushCooldown = 8f;
        [Tooltip("İt gücü (impulse, kg·m/sn)")] public float ghostPushImpulse = 9f;
        [Tooltip("İt menzili (m)")] public float ghostPushRange = 6f;
        [Tooltip("Korkut (RMB) bekleme süresi (sn)")] public float ghostBooCooldown = 15f;
        [Tooltip("Korkut etki yarıçapı (m)")] public float ghostBooRadius = 9f;
        [Tooltip("Korkut hortlağı dondurma süresi (sn)")] public float ghostBooWraithFreeze = 2f;
        [Tooltip("İşaret (Q) görünme süresi (sn)")] public float pingDuration = 6f;
        [Tooltip("İşaret bekleme süresi (sn)")] public float pingCooldown = 1f;
        [Tooltip("Bu kadar veya daha fazla hayalet varken bekleme süreleri yarıya iner")] public int ghostCooldownHalveAt = 2;

        [Header("Aletler")]
        [Tooltip("El feneri koni açısı (derece, tam açı)")] public float lanternConeAngle = 25f;
        [Tooltip("El feneri menzili (m)")] public float lanternRange = 18f;
        [Tooltip("El feneri pil süresi (sn)")] public float lanternBatterySeconds = 120f;
        [Tooltip("El feneri şarj hızı (pil saniyesi / sn)")] public float lanternRechargeRate = 12f;
        [Tooltip("Fişek yanma süresi (sn)")] public float flareBurnSeconds = 25f;
        [Tooltip("Fişek ışık yarıçapı (m)")] public float flareRadius = 9f;
        [Tooltip("Fişek fırlatma hızı (m/sn)")] public float flareThrowSpeed = 11f;
        [Tooltip("Gece başı oyuncu başı fişek")] public int flaresPerPlayer = 1;
        [Tooltip("Kulübede her gece doğan anahtar sayısı")] public int wrenchesPerNight = 2;
        [Tooltip("İngiliz anahtarı vuruş gücü (impulse)")] public float wrenchImpulse = 7f;
        [Tooltip("İngiliz anahtarı menzili (m)")] public float wrenchRange = 2.3f;
        [Tooltip("İngiliz anahtarı bekleme (sn)")] public float wrenchCooldown = 0.6f;
        [Tooltip("Tokat gücü (impulse)")] public float slapImpulse = 3.5f;
        [Tooltip("Tokat menzili (m)")] public float slapRange = 1.9f;
        [Tooltip("Tokat bekleme (sn)")] public float slapCooldown = 0.45f;

        // [TELGRAF+OMUZ] Koşarken boş elle LMB → omuz atma
        [Header("Omuz atma")]
        [Tooltip("Omuz menzili (m)")] public float bashRange = 1.8f;
        [Tooltip("Sunucu doğrulaması: hedefe en fazla açı (derece)")] public float bashMaxAngle = 70f;
        [Tooltip("Bekleme (sn)")] public float bashCooldown = 4f;
        [Tooltip("[OMUZ v2] Omuz hamlesinde oyuncunun en fazla ileri kayma yolu (m). Hamle hız eklemez, koşudan yumuşakça yavaşlatır.")] public float bashLungeDistance = 0.7f;
        [Tooltip("Harcanan stamina oranı (0-1, en fazla stamina'nın)")] [Range(0f, 1f)] public float bashStaminaCost = 0.4f;
        [Tooltip("Vurulan oyuncuya verilen hız (m/sn, koşu yönünde)")] public float bashPlayerForce = 7.5f;
        [Tooltip("Vurulan oyuncunun yerde kalma süresi (sn)")] public float bashKnockdownSeconds = 1.5f;
        [Tooltip("Yaratık/eşyaya vuruş gücü (impulse)")] public float bashImpulse = 9f;
        [Tooltip("Iskalayınca tökezleyip düşme olasılığı")] [Range(0f, 1f)] public float bashMissFallChance = 0.35f;
        [Tooltip("Iskalayıp düşenin yerde kalma süresi (sn)")] public float bashMissFallSeconds = 0.8f;

        // [M1] Posta gemisi yayı (GDD "ÇEKİRDEK DÖNGÜ v3"): gece başında ufukta belirir, bütün gece yaklaşır, gecenin
        // finalinde kayalık geçidinden geçer. Geçiş anı gecenin oranı olarak (0.8 × 20 dk = 16. dk ≈ 04:25).
        [Header("Posta gemisi")]
        [Tooltip("[M1] 1. posta gemisinin geçiş anı (gecenin oranı): Gece 1, 2, 3")] public float[] mailPassFractions = { 0.8f, 0.8f, 0.76f, 0.8f, 0.35f }; // [M5] Gece 4: ay kısmen geri geldikten sonra · [M6] Gece 5: 1. posta gemisi erken
        [Tooltip("[M1] 2. posta gemisinin geçiş anı (gecenin oranı, 0 = yok): Gece 1, 2, 3 (Gece 3: iki gemi, farklı yönlerden)")] public float[] mailSecondPassFractions = { 0f, 0f, 0.84f, 0f, 0.6f };
        [Tooltip("[M1] Sonsuz mod: 1. / 2. gemi geçiş oranı (0 = yok)")] public Vector2 endlessMailPassFractions = new Vector2(0.76f, 0.84f);
        [Tooltip("[M1] Ufuk noktası: rota başından denize doğru ek mesafe (m)")] public float mailHorizonDistance = 520f;
        [Tooltip("[M1] Posta gemisi gece başından kaç sn sonra ufukta belirir")] public float mailAppearDelay = 4f;
        [Tooltip("Ödül (akçe, kazanç çarpanıyla)")] public int mailShipReward = 200;
        [Tooltip("Geçiş penceresi (sn): fener yanık + ışın dönüyor olmalı")] public float mailWindowSeconds = 40f;
        [Tooltip("Pencerede bu kadar sn (toplam) ışık yoksa gemi kayalara biner")] public float mailFailDarkSeconds = 4f;
        [Tooltip("Uyarı (telgraf + korna) geçişe kaç sn kala")] public float mailWarnSeconds = 60f;
        [Tooltip("Posta gemisi son yaklaşma hızı (m/sn): rota başından kayalığa ve sonrası")] public float mailShipSpeed = 6f;

        // [M6] Gece 5 "BÜYÜK FİNAL": iki posta gemisi (mailPassFractions/mailSecondPassFractions[4]) + amiral gemisi; üç perde sırayla.
        [Header("[M6] Büyük Final (sezonun son gecesi)")]
        [Tooltip("Amiral gemisinin kayalık geçişi (gecenin oranı)")] public float finaleFlagshipFraction = 0.88f;
        [Tooltip("Amiral gemisi son yaklaşma hızı = mailShipSpeed × bu (daha yavaş)")] public float flagshipSpeedFactor = 0.65f;
        [Tooltip("Amiral gemisi geçiş penceresi = mailWindowSeconds × bu (daha uzun ışık ister)")] public float flagshipWindowFactor = 1.5f;
        [Tooltip("Amiral gemisi karanlık toleransı = mailFailDarkSeconds × bu (daha az affeder)")] public float flagshipFailDarkFactor = 0.5f;
        [Tooltip("Sanat yoksa yer tutucu: normal gemi görseli × bu")] public float flagshipScale = 1.6f;
        [Tooltip("Amiral gemisi ödülü (akçe, kazanç çarpanıyla)")] public int flagshipReward = 500;
        [Tooltip("Perde başlangıçları (gecenin oranı): 1 dev dalgalar, 2 sis dalgası, 3 fırtına")] public float[] finaleActFractions = { 0.2f, 0.4f, 0.64f };
        [Tooltip("Perde 1: dev dalga sayısı ve aralığı (sn)")] public int finaleWaveCount = 3;
        [Tooltip("Perde 1: dalgalar arası (sn)")] public float finaleWaveGap = 30f;
        [Tooltip("Kurulum arızaları bu gece bu kat sık (jeneratör tıkanma, boru eklemi, vinç halatı, yağlayıcı, oto düdük yayı)")] public float finaleInstallFaultRate = 1.7f;

        // [TELGRAF+OMUZ] Müdürlük telgraf görevleri (isteğe bağlı, süreli, cezasız)
        [Header("Telgraf görevleri")]
        [Tooltip("Gece başına en az telgraf")] public int telegramsMin = 3;   // [TEMPO 0.15.5] 2 → 3 (tür başına gecede bir kez → en çok 6)
        [Tooltip("Gece başına en fazla telgraf")] public int telegramsMax = 5; // [TEMPO 0.15.5] 4 → 5
        [Tooltip("İlk telgraf gece başından en erken (sn)")] public float telegramFirstDelay = 15f; // [TEMPO 0.15.5] 35 → 15 (ilk iş ≤30 sn)
        [Tooltip("[TEMPO 0.15.5] İlk telgrafa eklenen rastgele (0..bu sn)")] public float telegramFirstJitter = 12f;
        [Tooltip("[TEMPO 0.15.5] Oyuncu sayısına göre ek telgraf (1,2,3,4 oyuncu)")] public int[] telegramExtraByPlayers = { 0, 0, 1, 2 };
        [Tooltip("Aynı anda en fazla açık telgraf")] public int telegramMaxActive = 2;
        [Tooltip("Ödül çarpanı: oyuncu başına ek (2 kişi = ×(1+bu))")] public float telegramRewardPerExtraPlayer = 0.2f;
        [Tooltip("Telgrafın nadir şapka ödülü olasılığı")] [Range(0f, 1f)] public float telegramHatChance = 0.1f;
        [Tooltip("Ödüller (akçe): Eski Çan, Kırılgan Teslimat, Kuyu Kovası, Enkaz Sandığı, Hortlak Işığı, Martı Ganimeti")]
        public int[] telegramRewards = { 100, 80, 60, 150, 50, 50, 130 }; // 7.: Varil Seferi (yük arabası)
        [Tooltip("Süreler (sn), aynı sırayla")]
        public float[] telegramDurations = { 200f, 210f, 150f, 260f, 160f, 100f, 280f };
        [Tooltip("Kırılgan Teslimat: kaç kırılgan eşya (2 kişi; 3+ kişide +1)")] public int telegramFragileCount = 2;
        [Tooltip("Kırılgan sayılan en az kırılganlık")] public float telegramFragileMin = 1.5f;
        [Tooltip("Hortlak Işığı: toplam ışıkta tutma (sn)")] public float telegramWraithLitSeconds = 10f;
        [Tooltip("Kuyu çıkrığı: çevirme süresi (sn, gereken kişi sayısıyla)")] public float telegramWinchSeconds = 4f;

        // [TEMPO 0.15.5] Olay Yönetmeni + arıza temposu — TEK YER. Hedef (2P): ilk iş ≤30 sn, iki iş arası ort. ~45 sn, en uzun ~90 sn
        // (posta gemisi final sessizliği hariç), aynı anda en çok 3 yönetmen işi. Ölçüm: docs/progress/pacing_0.15.5.md
        [Header("[TEMPO 0.15.5] Olay yönetmeni")]
        [Tooltip("BÜYÜK olay bitince yeni BÜYÜK olaya sakin pencere, solo (sn)")] public float tempoBigCalmSolo = 50f;
        [Tooltip("BÜYÜK olay bitince yeni BÜYÜK olaya sakin pencere, 4 oyuncu (sn)")] public float tempoBigCalmFull = 30f;
        [Tooltip("Sakin pencereye ± oynama (sn)")] public float tempoBigCalmJitter = 6f;
        [Tooltip("Sakin pencere alt/üst sınır (sn)")] public Vector2 tempoBigCalmClamp = new Vector2(20f, 60f);
        [Tooltip("KÜÇÜK iş (arıza/telgraf/kurulum uyarısı) bitince yeni küçük işe ara, solo (sn)")] public float tempoSmallGapSolo = 15f;
        [Tooltip("KÜÇÜK iş bitince yeni küçük işe ara, 4 oyuncu (sn)")] public float tempoSmallGapFull = 6f;
        [Tooltip("Bir tür bitince DİĞER türe ara (sn)")] public float tempoCrossGap = 6f;
        [Tooltip("İki işin başlangıçları arası en az (sn) — aynı anda patlamasın")] public float tempoStartGap = 6f;
        [Tooltip("Aynı anda en çok KÜÇÜK iş (1,2,3,4 oyuncu) — büyük olay sürerken de açık")] public int[] tempoSmallSlots = { 2, 2, 3, 3 };
        [Tooltip("Aynı anda en çok yönetmen işi (büyük + küçük) — kaos ama boğulma değil")] public int tempoMaxConcurrent = 3;
        [Tooltip("Kurulum uyarısı (yağ/yay/halat/jeneratör/boru) küçük slotu en çok bu kadar sn tutar (iş sürer, slot boşalır)")] public float tempoInstallWarningHold = 45f;
        [Tooltip("Gece başı ilk arızaya en az bekleme (sn)")] public float breakdownFirstDelay = 25f;
        [Tooltip("İlk arızaya eklenen rastgele (0..bu sn)")] public float breakdownFirstJitter = 12f;
        [Tooltip("Arıza aralığı çarpanı (1,2,3,4 oyuncu) — daha çok el = daha çok iş")] public float[] breakdownPlayerIntervalScale = { 1.1f, 1f, 0.85f, 0.75f };
        [Tooltip("Gece sonuna doğru arıza aralığı çarpanı (gece başı 1 → şafak bu; tempo gece içinde hafifçe artar)")] public float breakdownLateNightFactor = 0.85f;
        [Tooltip("3+ oyuncuda aynı anda ek arıza")] public int breakdownExtraSimultaneous3P = 1;

        /// <summary>[TEMPO 0.15.5] Oyuncu sayısına göre aynı anda en fazla arıza.</summary>
        public int MaxBreakdowns(int playerCount) => maxSimultaneousBreakdowns + (playerCount >= 3 ? Mathf.Max(0, breakdownExtraSimultaneous3P) : 0);
        static T ByPlayers<T>(T[] arr, int pc, T fallback) => arr != null && arr.Length > 0 ? arr[Mathf.Clamp(pc - 1, 0, arr.Length - 1)] : fallback;
        /// <summary>[TEMPO 0.15.5] Aynı anda en çok küçük iş.</summary>
        public int TempoSmallSlots(int pc) => Mathf.Max(1, ByPlayers(tempoSmallSlots, pc, 2));
        /// <summary>[TEMPO 0.15.5] Arıza aralığı oyuncu çarpanı.</summary>
        public float BreakdownPlayerScale(int pc) => Mathf.Max(0.3f, ByPlayers(breakdownPlayerIntervalScale, pc, 1f));
        /// <summary>[TEMPO 0.15.5] Ek telgraf (oyuncu sayısı).</summary>
        public int TelegramExtra(int pc) => Mathf.Max(0, ByPlayers(telegramExtraByPlayers, pc, 0));

        [Header("Sesli sohbet")]
        [Tooltip("Mikrofon örnekleme hızı (Hz)")] public int voiceCaptureRate = 16000;
        [Tooltip("Ağ kodek örnekleme hızı (Hz) — 8000 = μ-law 64 kbps")] public int voiceCodecRate = 8000;
        [Tooltip("Çerçeve süresi (ms)")] public int voiceFrameMs = 20;
        [Tooltip("Ses en yakın mesafe (m) — bu mesafeye kadar tam ses")] public float voiceMinDistance = 2f;
        [Tooltip("Ses en uzak mesafe (m)")] public float voiceMaxDistance = 25f;
        [Tooltip("Jitter tamponu (ms)")] public int voiceJitterMs = 100;
        [Tooltip("Hayalet sesi low-pass kesim frekansı (Hz)")] public float ghostVoiceLowpass = 1100f;
        [Tooltip("Duvar arkası low-pass kesim frekansı (Hz)")] public float occludedVoiceLowpass = 2200f;
        [Tooltip("Açık mikrofonda konuşma bittikten sonra iletimi sürdürme (sn)")] public float voiceHangoverSeconds = 0.35f;

        // ---------------------------------------------------------------- yardımcılar
        public static int ScaleIndex(int playerCount) => Mathf.Clamp(playerCount, 1, 4) - 1;

        static T Pick<T>(T[] arr, int playerCount, T fallback)
        {
            if (arr == null || arr.Length == 0) return fallback;
            int i = Mathf.Clamp(ScaleIndex(playerCount), 0, arr.Length - 1);
            return arr[i];
        }

        public float GetFuelDrain(int playerCount) => Pick(fuelDrainPerSecond, playerCount, 0.26f);
        public float GetQuotaMultiplier(int playerCount) => Pick(quotaMultiplier, playerCount, 1f);
        public int GetWraithCountNight1(int playerCount) => Pick(wraithCountNight1, playerCount, 1);
        public int GetValuableCount(int playerCount) => Pick(valuableCount, playerCount, 14);
        public int GetFuelCanCount(int playerCount) => Pick(fuelCanCount, playerCount, 10);
        public bool IsKeeperBirdFree(int playerCount) => Pick(keeperBirdFree, playerCount, false);

        /// <summary>Gece kotası. nightIndex 0 tabanlı (ilk gece = 0). [M1] Uzun gecelerde (Gece 3 = 25 dk) süreyle orantılı artar.</summary>
        public float GetQuota(int nightIndex, int playerCount, float modifierMultiplier = 1f)
            => baseQuota * (1f + quotaGrowthPerNight * Mathf.Max(0, nightIndex)) * GetQuotaMultiplier(playerCount) * modifierMultiplier
               * Mathf.Max(0.25f, GetNightDuration(nightIndex) / Mathf.Max(1f, quotaDurationReference));

        /// <summary>[M1] Gece süresi (gerçek sn). Sezon geceleri nightDurations'tan, sonrası (sonsuz mod) nightDurationSeconds.</summary>
        public float GetNightDuration(int nightIndex)
        {
            if (nightDurations != null && nightIndex >= 0 && nightIndex < nightDurations.Length && nightIndex < seasonNights && nightDurations[nightIndex] > 0f)
                return nightDurations[nightIndex];
            return Mathf.Max(10f, nightDurationSeconds);
        }

        /// <summary>[M1] Gece başı eşya/yakıt/telgraf sayısı çarpanı: gece süresi / eski 10 dk referansı.</summary>
        public float SpawnDurationFactor(float nightSeconds) => Mathf.Clamp(nightSeconds / Mathf.Max(1f, spawnDurationReference), 0.25f, 4f);

        /// <summary>[M1] Bu gecenin posta gemisi geçiş anları (gecenin oranı). İkinci değer 0 → tek gemi.</summary>
        public Vector2 GetMailPassFractions(int nightIndex)
        {
            if (nightIndex >= seasonNights) return endlessMailPassFractions;
            float a = mailPassFractions != null && mailPassFractions.Length > 0 ? mailPassFractions[Mathf.Clamp(nightIndex, 0, mailPassFractions.Length - 1)] : 0.8f;
            float c = mailSecondPassFractions != null && nightIndex >= 0 && nightIndex < mailSecondPassFractions.Length ? mailSecondPassFractions[nightIndex] : 0f;
            return new Vector2(a, c);
        }

        /// <summary>Kırılganlık hasarı: fragility * max(0, hız - güvenliHız)^2.</summary>
        public float GetImpactDamage(float fragility, float impactSpeed)
        {
            float over = Mathf.Max(0f, impactSpeed - fragilitySafeSpeed);
            return fragility * over * over;
        }

        public int VoiceCaptureFrameSamples => Mathf.Max(1, voiceCaptureRate * voiceFrameMs / 1000);
        public int VoiceCodecFrameSamples => Mathf.Max(1, voiceCodecRate * voiceFrameMs / 1000);

        void OnValidate()
        {
            FixLen(ref fuelDrainPerSecond, 0.26f);
            FixLen(ref quotaMultiplier, 1f);
            FixLen(ref wraithCountNight1, 1);
            FixLen(ref valuableCount, 14);
            FixLen(ref fuelCanCount, 10);
            FixLen(ref keeperBirdFree, false);
        }

        static void FixLen<T>(ref T[] arr, T fill)
        {
            if (arr != null && arr.Length == 4) return;
            var n = new T[4];
            for (int i = 0; i < 4; i++) n[i] = (arr != null && i < arr.Length) ? arr[i] : (arr != null && arr.Length > 0 ? arr[arr.Length - 1] : fill);
            arr = n;
        }
    }
}
