// [v0.15.1] SEZON KAYDI / CHECKPOINT: host'un bilgisayarında tek kayıt yuvası (persistentDataPath/season_save.json, LocalProfile kalıbı:
// .tmp yaz → yerine taşı). Her ŞAFAKTA (gece sonucu belirlenince) NightManager yazar; 3. ihtarda (kovuldunuz) silinir; sezon bitince
// (5. gece şafağı) kayıt sonsuz mod durumuna geçer (seasonComplete + gece ≥ 5). Ana menü "Sezona devam et — N. gece" seçilirse
// ContinueRequested açılır, sunucu NightManager doğarken kaydı yükler (Gameplay/SeasonSaveWorld dünya durumunu kurar).
// Demo / Playground / batch / test argümanlarında (-autotest, -autohost, -startnight …) kayıt ne okunur ne yazılır.
// Sürüm alanı uyuşmayan ya da bozuk kayıt güvenle yok sayılır (bozuk dosya .bozuk_ tarihli yedeklenir).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Fener.Core
{
    [Serializable]
    public class SeasonInstallSave
    {
        public string id = "";
        /// <summary>Nokta sırasıyla kurulu mu: "10110" (1 = kurulu).</summary>
        public string points = "";
        /// <summary>Ismarlanmış ama takılmamış parçalar (açılmamış sandık + yerde duran), StationPart bayt değeri.</summary>
        public List<int> pending = new List<int>();
    }

    [Serializable]
    public class SeasonSaveData
    {
        public int version = SeasonSave.CurrentVersion;
        public string savedAt = "";
        public string appVersion = "";
        // çekirdek (NightManager)
        public int nightIndex;            // 0 tabanlı: yüklenince bu gecenin kulübe evresinden başlanır
        public int teamMoney;
        public int strikes;
        public int upgrades;              // UpgradeCatalog bit maskesi
        public bool seasonComplete;       // sonsuz mod açıldı mı
        public int runNightsSucceeded;    // sezon mektubu istatistiği
        // sezon istatistikleri (rapor / mektup)
        public int nightsPlayed;
        public int nightsFailed;
        public int totalEarned;
        public int totalShipsSaluted;
        public int totalShipsCrashed;
        public int catapultHits, catapultMisses;
        // dünya
        public float depotLevel;
        public List<SeasonInstallSave> installs = new List<SeasonInstallSave>();
        public List<int> trees = new List<int>();          // TreeFelling durum baytı (0 ayakta … 255 kütük)
        public List<int> treeClearedNights = new List<int>();

        public int NightNumber => nightIndex + 1;

        /// <summary>Mantıksız değerleri reddeder (bozuk/elle oynanmış kayıt).</summary>
        public bool IsSane(int maxStrikes)
        {
            if (version != SeasonSave.CurrentVersion) return false;
            if (nightIndex < 0 || nightIndex > 98) return false;
            if (teamMoney < 0 || teamMoney > 10000000) return false;
            if (strikes < 0 || (maxStrikes > 0 && strikes >= maxStrikes)) return false;
            if (installs == null) installs = new List<SeasonInstallSave>();
            if (trees == null) trees = new List<int>();
            if (treeClearedNights == null) treeClearedNights = new List<int>();
            foreach (var i in installs) if (i != null && i.pending == null) i.pending = new List<int>();
            if (float.IsNaN(depotLevel) || depotLevel < 0f) depotLevel = 0f;
            return true;
        }
    }

    public static class SeasonSave
    {
        public const string FileName = "season_save.json";
        /// <summary>Kayıt biçimi sürümü. Alan anlamı değişirse artırın → eski kayıtlar yok sayılır.</summary>
        public const int CurrentVersion = 1;

        /// <summary>Ana menü: host başlatılırken "Sezona devam et" seçili (sunucu NightManager doğunca kaydı yükler, sonra kapanır).</summary>
        public static bool ContinueRequested;
        /// <summary>Test kancası (editör doğrulaması): true iken Enabled argüman/batch kontrolünü atlar.</summary>
        public static bool ForceEnabledForTest;
        /// <summary>Test kancası: dosya yolu geçersiz kılma (boşsa varsayılan).</summary>
        public static string PathOverrideForTest;

        static SeasonSaveData s_Peek;
        static bool s_PeekValid;

        static readonly string[] s_TestArgs =
        {
            "-autotest", "-autohost", "-autojoin", "-autosolo", "-autohostrelay", "-autojoincode",
            "-startnight", "-nightseconds", "-stationkit", "-noseasonsave",
        };

        /// <summary>Bu süreçte sezon kaydı okunur/yazılır mı? Demo, Playground, batch, test argümanları → hayır.</summary>
        public static bool Enabled
        {
            get
            {
                if (ForceEnabledForTest) return true;
                if (Demo.IsDemo || Playground.IsActive || Application.isBatchMode) return false;
                if (Environment.GetEnvironmentVariable("FENER_AUTOTEST") == "1") return false;
                foreach (var a in s_TestArgs) if (FenerUtil.HasArg(a)) return false;
                return true;
            }
        }

        public static string FilePath
        {
            get
            {
                if (!string.IsNullOrEmpty(PathOverrideForTest)) return PathOverrideForTest;
                string name = FenerUtil.GetArg("-profile");
                if (!string.IsNullOrWhiteSpace(name))
                {
                    foreach (char ch in Path.GetInvalidFileNameChars()) name = name.Replace(ch, '_');
                    return Path.Combine(Application.persistentDataPath, "season_save_" + name.Trim() + ".json");
                }
                return Path.Combine(Application.persistentDataPath, FileName);
            }
        }

        /// <summary>Diskteki geçerli kayıt (yoksa / bozuksa / sürüm eskiyse null). Ana menü için önbellekli.</summary>
        public static SeasonSaveData Peek()
        {
            if (!Enabled) return null;
            if (!s_PeekValid) { s_Peek = Load(); s_PeekValid = true; }
            return s_Peek;
        }

        public static bool HasSave => Peek() != null;

        /// <summary>Kaydı okur. Bozuk/eski → null (bozuk dosya yedeklenir, oyun açılır).</summary>
        public static SeasonSaveData Load()
        {
            string path = FilePath;
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                var d = JsonUtility.FromJson<SeasonSaveData>(json);
                if (!json.Contains("\"version\"")) { Debug.LogWarning("[FENER] Sezon kaydında sürüm alanı yok → yok sayıldı."); return null; }
                int maxStrikes = GameBalance.Current != null ? GameBalance.Current.maxStrikes : 3;
                if (d == null || !d.IsSane(maxStrikes))
                {
                    Debug.LogWarning($"[FENER] Sezon kaydı yok sayıldı (sürüm {(d != null ? d.version : -1)} / beklenen {CurrentVersion}, ya da değerler geçersiz).");
                    return null;
                }
                return d;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FENER] Sezon kaydı okunamadı, yedekleniyor: {e.Message}");
                try { File.Copy(path, path + ".bozuk_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"), true); } catch { }
                return null;
            }
        }

        /// <summary>Atomik kayıt: önce .tmp yazılır sonra yerine taşınır.</summary>
        public static bool Write(SeasonSaveData d)
        {
            if (d == null || !Enabled) return false;
            d.version = CurrentVersion;
            d.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            d.appVersion = Application.version;
            string path = FilePath;
            string json = JsonUtility.ToJson(d, true);
            bool ok = false;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
                ok = true;
            }
            catch (Exception e)
            {
                // File.Replace bazı dosya sistemlerinde (OneDrive vb.) başarısız olabilir → doğrudan yaz.
                try { File.WriteAllText(path, json); ok = true; }
                catch (Exception e2) { Debug.LogWarning($"[FENER] Sezon kaydı yazılamadı: {e.Message} / {e2.Message}"); }
            }
            s_PeekValid = false;
            if (ok) Debug.Log($"[FENER] Sezon kaydı yazıldı: {d.NightNumber}. gece, kasa {d.teamMoney}, ihtar {d.strikes}, kurulum {d.installs.Count} ({path})");
            return ok;
        }

        /// <summary>Kaydı siler (kovuldunuz / ana menü "Yeni sezon").</summary>
        public static void Delete(string why)
        {
            s_PeekValid = false; s_Peek = null;
            if (!Enabled) return;
            string path = FilePath;
            try
            {
                bool had = File.Exists(path);
                if (had) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
                if (had) Debug.Log($"[FENER] Sezon kaydı silindi ({why}).");
            }
            catch (Exception e) { Debug.LogWarning($"[FENER] Sezon kaydı silinemedi: {e.Message}"); }
        }

        /// <summary>Ana menü önbelleğini tazele (oyundan menüye dönüşte).</summary>
        public static void InvalidatePeek() { s_PeekValid = false; s_Peek = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ContinueRequested = false; ForceEnabledForTest = false; PathOverrideForTest = null; s_Peek = null; s_PeekValid = false; }
    }
}
