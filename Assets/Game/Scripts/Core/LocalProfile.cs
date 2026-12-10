// Her oyuncunun KENDİ yerel profili: takma ad, renk, şapka, açılan kozmetikler ve istatistikler.
// persistentDataPath/profile.json içinde saklanır; host'a bağlı değildir, asla kaybolmaz (bozuk dosya yedeklenir).
using System;
using System.Collections.Generic;
using System.IO;
using Fener.Core;
using UnityEngine;

namespace Fener.Core
{
    [Serializable]
    public class ProfileStats
    {
        public int nightsPlayed;
        public int nightsSucceeded;
        public int nightsFailed;
        public int seasonsCompleted;
        public int timesFired;
        public int knockouts;          // hayalet olma sayısı
        public int revivesGiven;       // başkasını diriltme
        public int ragdolls;           // yere serilme
        public int itemsDelivered;
        public int moneyEarned;
        public int itemsBroken;
        public float fuelPoured;
        public int repairsDone;
        public int shipsSaluted;
        public int ghostBoos;
        public int slaps;
        public float metersWalked;
    }

    [Serializable]
    public class LocalProfile
    {
        public const string FileName = "profile.json";
        public const int CurrentVersion = 1;
        public const int MaxNicknameLength = 20;

        public int version = CurrentVersion;
        public string nickname = "";
        public int colorIndex = 0;
        public int hatIndex = 0;           // -1 = şapkasız
        public List<int> unlockedHats = new List<int> { 0, 1 };
        public List<int> unlockedColors = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        public List<string> achievements = new List<string>();
        public ProfileStats stats = new ProfileStats();

        /// <summary>Profil kaydedildiğinde / değiştiğinde.</summary>
        public static event Action<LocalProfile> OnChanged;

        static LocalProfile s_Current;
        /// <summary>Komut satırı (-nickname) gibi kaydedilmeyen geçici takma ad. Boşsa profil adı kullanılır.</summary>
        public static string SessionNicknameOverride;

        /// <summary>[QA FIX] "-profile ad" komut satırı argümanı: aynı PC'de iki kopya ayrı profil dosyası kullanır (profile_ad.json).</summary>
        public static string FilePath
        {
            get
            {
                string name = FenerUtil.GetArg("-profile");
                if (!string.IsNullOrWhiteSpace(name))
                {
                    foreach (char ch in Path.GetInvalidFileNameChars()) name = name.Replace(ch, '_');
                    return Path.Combine(Application.persistentDataPath, "profile_" + name.Trim() + ".json");
                }
                return Path.Combine(Application.persistentDataPath, FileName);
            }
        }

        public static LocalProfile Current
        {
            get
            {
                if (s_Current == null)
                {
                    s_Current = Load();
                    // ModifyStats(save:false) ile biriken istatistikler çıkışta kaydedilir
                    Application.quitting -= SaveOnQuit;
                    Application.quitting += SaveOnQuit;
                }
                return s_Current;
            }
        }

        /// <summary>Ağ üzerinden gönderilecek ad (geçici geçersiz kılma dahil).</summary>
        public string EffectiveNickname
        {
            get
            {
                string n = !string.IsNullOrWhiteSpace(SessionNicknameOverride) ? SessionNicknameOverride : nickname;
                return SanitizeNickname(n);
            }
        }

        public static string SanitizeNickname(string n)
        {
            if (string.IsNullOrWhiteSpace(n)) return "Bekçi";
            n = n.Trim().Replace("\n", "").Replace("\r", "").Replace("\t", " ");
            if (n.Length > MaxNicknameLength) n = n.Substring(0, MaxNicknameLength);
            return n;
        }

        public static LocalProfile Load()
        {
            LocalProfile p = null;
            string path = FilePath;
            try
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    p = JsonUtility.FromJson<LocalProfile>(json);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FENER] Profil okunamadı, yedekleniyor: {e.Message}");
                try { File.Copy(path, path + ".bozuk_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"), true); } catch { }
                p = null;
            }
            if (p == null)
            {
                p = new LocalProfile();
                p.nickname = Loc.T("name.keeper") + UnityEngine.Random.Range(100, 999);
                p.colorIndex = UnityEngine.Random.Range(0, 8);
                string prof = FenerUtil.GetArg("-profile");
                if (!string.IsNullOrWhiteSpace(prof))
                {
                    // Adlandırılmış test profili: sabit (ada göre) renk/şapka, iki kopya birbirinden ayrılsın
                    int sum = 0; foreach (char ch in prof) sum += ch;
                    p.colorIndex = sum % 8; p.hatIndex = sum % 2;
                }
                p.Validate();
                p.Save();
            }
            p.Validate();
            return p;
        }

        public void Validate()
        {
            if (unlockedHats == null) unlockedHats = new List<int>();
            if (unlockedColors == null) unlockedColors = new List<int>();
            if (achievements == null) achievements = new List<string>();
            if (stats == null) stats = new ProfileStats();
            if (!unlockedHats.Contains(0)) unlockedHats.Add(0);
            for (int i = 0; i < 8; i++) if (!unlockedColors.Contains(i)) unlockedColors.Add(i);
            colorIndex = Mathf.Clamp(colorIndex, 0, 7);
            hatIndex = Mathf.Clamp(hatIndex, -1, 7);
            if (hatIndex >= 0 && !unlockedHats.Contains(hatIndex)) hatIndex = 0;
            nickname = SanitizeNickname(nickname);
            version = CurrentVersion;
        }

        /// <summary>Atomik kayıt: önce .tmp yazılır sonra yerine taşınır.</summary>
        public void Save()
        {
            try
            {
                string path = FilePath;
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(this, true));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch (Exception e)
            {
                // File.Replace bazı dosya sistemlerinde başarısız olabilir → doğrudan yaz.
                try { File.WriteAllText(FilePath, JsonUtility.ToJson(this, true)); }
                catch (Exception e2) { Debug.LogWarning($"[FENER] Profil kaydedilemedi: {e.Message} / {e2.Message}"); }
            }
            OnChanged?.Invoke(this);
        }

        public void SetNickname(string n) { nickname = SanitizeNickname(n); Save(); }
        public void SetColor(int index) { colorIndex = Mathf.Clamp(index, 0, 7); Save(); }
        public void SetHat(int index)
        {
            if (index >= 0 && !IsHatUnlocked(index)) return;
            hatIndex = Mathf.Clamp(index, -1, 7); Save();
        }
        public bool IsHatUnlocked(int index) => index < 0 || unlockedHats.Contains(index);
        /// <returns>true: yeni açıldı.</returns>
        public bool UnlockHat(int index)
        {
            if (index < 0 || index > 7 || unlockedHats.Contains(index)) return false;
            unlockedHats.Add(index); Save(); return true;
        }
        public bool HasAchievement(string id) => achievements.Contains(id);
        /// <returns>true: yeni kazanıldı.</returns>
        public bool GrantAchievement(string id)
        {
            if (string.IsNullOrEmpty(id) || achievements.Contains(id)) return false;
            achievements.Add(id); Save(); return true;
        }

        /// <summary>İstatistiği değiştirir. save=false ile toplu güncelleme yapıp sonra Save() çağırın.</summary>
        public void ModifyStats(Action<ProfileStats> change, bool save = true)
        {
            change?.Invoke(stats);
            if (save) Save();
        }

        static void SaveOnQuit() { if (s_Current != null) s_Current.Save(); }

        /// <summary>Test için: diskteki profili yeniden yükler.</summary>
        public static void Reload() { s_Current = Load(); OnChanged?.Invoke(s_Current); }
    }
}
