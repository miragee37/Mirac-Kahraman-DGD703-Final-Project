// "VARDİYA RAPORU" verisi: gece sonunda sunucu hesaplar, RPC ile herkese yollar (NightManager.OnNightResult).
// Oyuncu başına komik istatistikler ve ödül satırları (En Sakar, Yakıt Hamalı...) burada hesaplanır.
using System.Collections.Generic;
using Fener.Core;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Bir oyuncunun bir gecelik istatistikleri.</summary>
    public struct PlayerNightStats : INetworkSerializable
    {
        public ulong clientId;
        public FixedString64Bytes name;
        public int itemsBroken;
        public int deaths;
        public float fuelPoured;
        public int akceDelivered;
        public int itemsDelivered;
        public float longestFall;
        public int revivesGiven;
        public int repairs;
        public int bashes;          // [TELGRAF+OMUZ] omuzla yere serdiği
        public int launches;        // [M2] mancınıkla fırlatıldığı (NightPlayerLaunches)
        public int skewersCooked;   // [ŞİŞ] yediği kızarmış şiş
        public int skewersBurnt;    // [ŞİŞ] yediği kömür (yanık şiş)
        public int betNet;          // [İDDİA] mancınık iddiası net akçe (+/−)

        public string Name => name.ToString();

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref clientId);
            s.SerializeValue(ref name);
            s.SerializeValue(ref itemsBroken);
            s.SerializeValue(ref deaths);
            s.SerializeValue(ref fuelPoured);
            s.SerializeValue(ref akceDelivered);
            s.SerializeValue(ref itemsDelivered);
            s.SerializeValue(ref longestFall);
            s.SerializeValue(ref revivesGiven);
            s.SerializeValue(ref repairs);
            s.SerializeValue(ref bashes);
            s.SerializeValue(ref launches);
            s.SerializeValue(ref skewersCooked);
            s.SerializeValue(ref skewersBurnt);
            s.SerializeValue(ref betNet); // [İDDİA]
        }
    }

    /// <summary>Sonuç ekranındaki tek bir komik ödül satırı.</summary>
    public struct ResultAward
    {
        public string title;       // "En Sakar"
        public string playerName;
        public ulong clientId;
        public string valueText;   // "3 eşya kırdı"
    }

    public struct ResultData : INetworkSerializable
    {
        public bool success;
        public byte failReason;          // NightFailReason
        public int nightIndex;           // 0 tabanlı (biten gece)
        public int earnings;             // gecenin toplam kazancı
        public int keptEarnings;         // takım kasasına giren (başarısızsa %50)
        public int quota;
        public int teamMoneyAfter;
        public int strikesAfter;
        public int maxStrikes;
        public bool fired;               // 3. ihtar → Kovuldunuz
        public bool seasonCompleted;     // bu gece 5. geceydi ve başarıldı
        public bool endless;             // sezon sonrası sonsuz mod
        public int shipsSaluted;
        public int shipsCrashed;
        public int itemsDelivered;
        public int itemsBroken;
        public int revives;
        public int faints;               // [v0.15.1] yaşayan kalmadı → kulübede otomatik diriliş sayısı
        public int faintLost;            // [v0.15.1] bayılma kesintisi (akçe, gece kazancından)
        public int repairs;
        public float fuelPoured;
        public byte modifier;            // ModifierType
        public float nightSeconds;       // gecenin sürdüğü gerçek saniye
        public int telegramsDone;        // [TELGRAF+OMUZ] tamamlanan / yayınlanan telgraf
        public int telegramsTotal;
        public byte mailState;           // [POSTA] MailState
        public int catapultHits;         // [M2] varil mancınığı: ağa düşen / ıska
        public int catapultMisses;
        public uint stationsBuiltMask; // [M4 UI] bu gece tamamlanan kurulumlar, bit = StationCatalog.AllIds sırası (eski FixedString128 id listesi taşabiliyordu)
        public bool eclipse;             // [M5] Kör Gece: bu gece ay tutuldu mu
        public int eclipseDarkSeconds;   // [M5] zifiri karanlıkta geçen sn
        public byte sosCalls, sosAnswered, sosFound, sosTotal; // [M5] telsiz SOS: çağrı / açılan, enkaz eşyası teslim / toplam
        public int sosBonus;             // [M5] SOS ikramiyesi (akçe)
        public bool finale;              // [M6] Büyük Final gecesi
        public byte finaleShips;         // [M6] 2 bit × 3: posta I, posta II, amiral (FinaleDirector.Ship*)
        public int runNightsOk;          // [M6] koşuda başarıyla tutulan gece (sezon mektubu istatistiği)
        public PlayerNightStats[] players;

        public NightFailReason FailReason => (NightFailReason)failReason;
        public ModifierType Modifier => (ModifierType)modifier;
        public int NightNumber => nightIndex + 1;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref success);
            s.SerializeValue(ref failReason);
            s.SerializeValue(ref nightIndex);
            s.SerializeValue(ref earnings);
            s.SerializeValue(ref keptEarnings);
            s.SerializeValue(ref quota);
            s.SerializeValue(ref teamMoneyAfter);
            s.SerializeValue(ref strikesAfter);
            s.SerializeValue(ref maxStrikes);
            s.SerializeValue(ref fired);
            s.SerializeValue(ref seasonCompleted);
            s.SerializeValue(ref endless);
            s.SerializeValue(ref shipsSaluted);
            s.SerializeValue(ref shipsCrashed);
            s.SerializeValue(ref itemsDelivered);
            s.SerializeValue(ref itemsBroken);
            s.SerializeValue(ref revives);
            s.SerializeValue(ref repairs);
            s.SerializeValue(ref fuelPoured);
            s.SerializeValue(ref modifier);
            s.SerializeValue(ref nightSeconds);
            s.SerializeValue(ref telegramsDone);
            s.SerializeValue(ref telegramsTotal);
            s.SerializeValue(ref mailState);
            s.SerializeValue(ref catapultHits);
            s.SerializeValue(ref catapultMisses);
            s.SerializeValue(ref stationsBuiltMask);
            s.SerializeValue(ref eclipse); s.SerializeValue(ref eclipseDarkSeconds); // [M5]
            s.SerializeValue(ref sosCalls); s.SerializeValue(ref sosAnswered); s.SerializeValue(ref sosFound); s.SerializeValue(ref sosTotal); s.SerializeValue(ref sosBonus);
            s.SerializeValue(ref finale); s.SerializeValue(ref finaleShips); s.SerializeValue(ref runNightsOk); // [M6]
            s.SerializeValue(ref faints); s.SerializeValue(ref faintLost); // [v0.15.1]
            int n = players != null ? players.Length : 0;
            s.SerializeValue(ref n);
            if (s.IsReader) players = new PlayerNightStats[n];
            for (int i = 0; i < n; i++) players[i].NetworkSerialize(s);
        }

        // ---------------------------------------------------------------- UI yardımcıları
        /// <summary>Damga yazısı: "BAŞARILI", "İHTAR" veya "KOVULDUNUZ".</summary>
        public string StampText => Loc.T(success ? "res.stampOk" : (fired ? "res.stampFired" : "res.stampStrike"));

        /// <summary>Raporun başlığı: "VARDİYA RAPORU — 3. GECE".</summary>
        public string Header => Loc.F("res.header", NightNumber);

        /// <summary>[M2 UI] "Boru hattı, Mancınık" (bu gece kurulanlar; yoksa boş).</summary>
        public string BuiltTonightText
        {
            get
            {
                if (stationsBuiltMask == 0) return "";
                var names = new List<string>();
                foreach (var id in StationCatalog.IdsOf(stationsBuiltMask)) names.Add(Loc.T("st.short." + id).Replace(' ', '\u00A0')); // [M3 UI] ad satır sonunda bölünmesin ("Oto. / düdük")
                // [M4 UI] 11 kurulumun hepsi aynı gece biterse satır rapor kâğıdından taşmasın: ilk 6 ad + "+N"
                const int maxNames = 6;
                if (names.Count > maxNames) { int extra = names.Count - maxNames; names.RemoveRange(maxNames, extra); return string.Join(", ", names) + " +" + extra; }
                return string.Join(", ", names);
            }
        }

        /// <summary>[M5] Kör Gece rapor satırı (ay kaç dk zifiri + telsiz SOS sonucu).</summary>
        public string EclipseLine
        {
            get
            {
                int min = Mathf.Max(0, Mathf.RoundToInt(eclipseDarkSeconds / 60f));
                if (sosTotal > 0) return Loc.F("res.eclipseSos", min, sosFound, sosTotal, sosBonus);
                if (sosCalls > 0) return Loc.F("res.eclipseMissed", min);
                return Loc.F("res.eclipse", min);
            }
        }

        /// <summary>[M6] Büyük Final gemi durumu (yuva 0, 1 posta; 2 amiral).</summary>
        public byte FinaleShip(int slot) => (byte)((finaleShips >> (slot * 2)) & 3);

        static string FinaleWord(byte st) => Loc.T(st == 2 ? "fin.ship.ok" : st == 3 ? "fin.ship.lost" : "fin.ship.none");

        /// <summary>[M6] "Büyük Final: posta I geçti · posta II geçti · amiral gemisi geçti."</summary>
        public string FinaleLine => Loc.F("res.finale", FinaleWord(FinaleShip(0)), FinaleWord(FinaleShip(1)), FinaleWord(FinaleShip(2)));

        /// <summary>[M6] Sezon sonu mektubuna eklenen istatistik paragrafı.</summary>
        public string SeasonStatsText => Loc.F("fin.letterStats", Mathf.Max(runNightsOk, NightNumber), strikesAfter, teamMoneyAfter, shipsSaluted)
                                         + (finale && FinaleShip(2) == 2 ? "\n" + Loc.T("fin.letterFlag") : "");

        /// <summary>Daktilo ile satır satır yazılacak rapor satırları.</summary>
        public List<string> ReportLines()
        {
            var l = new List<string>();
            if (Modifier != ModifierType.None) l.Add(Loc.F("res.mod", ModifierCatalog.Name(Modifier)));
            l.Add(Loc.F("res.delivered", earnings, quota));
            if (finale) l.Add(FinaleLine); // [M6] Büyük Final: 3 geminin durumu (posta satırı yerine)
            else if (mailState == (byte)MailState.Passed) l.Add(Loc.T("res.mailOk"));
            else if (mailState == (byte)MailState.Crashed) l.Add(Loc.T("res.mailLost"));
            l.Add(Loc.F("res.ships", shipsSaluted, shipsCrashed));
            l.Add(Loc.F("res.items", itemsDelivered, itemsBroken));
            l.Add(Loc.F("res.fuel", Mathf.RoundToInt(fuelPoured), repairs, revives));
            if (faints > 0) l.Add(Loc.F("res.faints", faints, faintLost)); // [v0.15.1]
            if (telegramsTotal > 0) l.Add(Loc.F("res.telegrams", telegramsDone, telegramsTotal));
            string built = BuiltTonightText;
            if (built.Length > 0) l.Add(Loc.F("res.built", built)); // [M2 UI]
            if (catapultHits + catapultMisses > 0) l.Add(Loc.F("res.catapult", catapultHits, catapultMisses));
            if (eclipse) l.Add(EclipseLine); // [M5] Kör Gece
            if (success) l.Add(Loc.F("res.kept", keptEarnings));
            else
            {
                l.Add(Loc.F("res.reason", FailReasonText.Get(FailReason)));
                l.Add(Loc.F("res.half", keptEarnings));
            }
            l.Add(Loc.F("res.team", teamMoneyAfter));
            l.Add(Loc.F("res.strikes", strikesAfter, maxStrikes));
            if (seasonCompleted) l.Add(Loc.T("res.season"));
            if (fired) l.Add(Loc.T("res.firedLine"));
            else if (!success)
            {
                // [A-LİSTESİ] Başarısız gece = aynı gece tekrar (gece numarası ilerlemez, kota değişmez)
                l.Add(Loc.F("res.retry", NightNumber));
                if (maxStrikes > 0 && strikesAfter == maxStrikes - 1) l.Add(Loc.T("res.retryLast"));
            }
            return l;
        }

        /// <summary>Komik ödüller (en az bir değeri olan oyuncular için).</summary>
        public List<ResultAward> GetAwards()
        {
            var list = new List<ResultAward>();
            if (players == null || players.Length == 0) return list;
            AddAward(list, Loc.T("aw.launch"), p => p.launches, v => Loc.F("aw.launchV", v.ToString("0", Loc.Culture))); // [M2] mancınık (ilk sırada: en fazla 4 satır gösterilir)
            AddAward(list, Loc.T("aw.bet"), p => p.betNet, v => Loc.F("aw.betV", v.ToString("0", Loc.Culture))); // [İDDİA] en kârlı iddiacı (yalnız artıdaysa)
            AddAward(list, Loc.T("aw.cook"), p => p.skewersCooked, v => Loc.F("aw.cookV", v.ToString("0", Loc.Culture))); // [ŞİŞ] easter egg: nadir, öne
            AddAward(list, Loc.T("aw.coal"), p => p.skewersBurnt, v => Loc.F("aw.coalV", v.ToString("0", Loc.Culture)));
            AddAward(list, Loc.T("aw.clumsy"), p => p.itemsBroken, v => Loc.F("aw.clumsyV", v.ToString("0", Loc.Culture)));
            AddAward(list, Loc.T("aw.haunt"), p => p.deaths, v => Loc.F("aw.hauntV", v.ToString("0", Loc.Culture)));
            AddAward(list, Loc.T("aw.porter"), p => p.fuelPoured, v => Loc.F("aw.porterV", v.ToString("0", Loc.Culture)));
            AddAward(list, Loc.T("aw.gold"), p => p.akceDelivered, v => Loc.F("aw.goldV", v.ToString("0", Loc.Culture)));
            AddAward(list, Loc.T("aw.flyer"), p => p.longestFall, v => Loc.F("aw.flyerV", v.ToString("0.0", Loc.Culture)), 2.5f);
            AddAward(list, Loc.T("aw.mech"), p => p.repairs, v => Loc.F("aw.mechV", v.ToString("0", Loc.Culture)));
            AddAward(list, Loc.T("aw.reviver"), p => p.revivesGiven, v => Loc.F("aw.reviverV", v.ToString("0", Loc.Culture)));
            AddAward(list, Loc.T("aw.bash"), p => p.bashes, v => Loc.F("aw.bashV", v.ToString("0", Loc.Culture))); // [TELGRAF+OMUZ]
            return list;
        }

        void AddAward(List<ResultAward> list, string title, System.Func<PlayerNightStats, float> value, System.Func<float, string> text, float min = 0.5f)
        {
            int best = -1; float bv = min;
            for (int i = 0; i < players.Length; i++)
            {
                float v = value(players[i]);
                if (v >= bv && (best < 0 || v > bv)) { best = i; bv = v; }
            }
            if (best < 0) return;
            list.Add(new ResultAward { title = title, playerName = players[best].Name, clientId = players[best].clientId, valueText = text(bv) });
        }

        /// <summary>Bu istemcinin istatistikleri (yoksa false).</summary>
        public bool TryGetPlayer(ulong clientId, out PlayerNightStats stats)
        {
            if (players != null)
                for (int i = 0; i < players.Length; i++)
                    if (players[i].clientId == clientId) { stats = players[i]; return true; }
            stats = default;
            return false;
        }
    }
}
