// [POLISH] Ad değişikliği ("Fener Bekçileri" → "Keep It Lit!" → "Beacon Keepers") göçü. Ürün adı değişince Unity'nin
//  - persistentDataPath'i (LocalLow\Fener Ekibi\<ürün>) ve
//  - PlayerPrefs kayıt defteri anahtarı (HKCU\Software\Fener Ekibi\<ürün>)
// değişir. İlk açılışta eski profil dosyaları (profile*.json) yeni klasörde yoksa kopyalanır; eski PlayerPrefs değerleri
// (ses, ayarlar, dil, son IP...) yeni anahtarda yoksa PlayerPrefs API'siyle yazılır. Bir kez çalışır ("fener.migratedFromV1").
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Fener.Core
{
    public static class LegacyMigration
    {
        // Eski ürün adları, en yeniden eskiye (2026-11-26: "Keep It Lit!" → "Beacon Keepers"). Her biri sırayla denenir;
        // zaten var olan dosya/anahtar üzerine yazılmadığı için en yeni değer kazanır.
        public static readonly string[] OldProducts = { "Keep It Lit!", "Fener Bekçileri" };
        const string DoneKey = "fener.migratedFromV1";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Run()
        {
            if (Application.isEditor) return;
            foreach (var old in OldProducts)
            {
                if (Application.productName == old) continue;
                try { MigrateProfiles(old); } catch (Exception e) { Debug.LogWarning("[FENER] Profil göçü atlandı: " + e.Message); }
            }
            try
            {
                if (PlayerPrefs.GetInt(DoneKey, 0) == 0)
                {
                    int n = 0;
                    foreach (var old in OldProducts) if (Application.productName != old) n += MigratePrefs(old);
                    PlayerPrefs.SetInt(DoneKey, 1); PlayerPrefs.Save();
                    if (n > 0) Debug.Log($"[FENER] Eski ayarlar taşındı: {n} değer");
                }
            }
            catch (Exception e) { Debug.LogWarning("[FENER] Ayar göçü atlandı: " + e.Message); }
        }

        static void MigrateProfiles(string OldProduct)
        {
            string now = Application.persistentDataPath;
            var parent = Directory.GetParent(now);
            if (parent == null) return;
            string old = Path.Combine(parent.FullName, OldProduct);
            if (!Directory.Exists(old)) return;
            Directory.CreateDirectory(now);
            int n = 0;
            foreach (var f in Directory.GetFiles(old, "profile*.json"))
            {
                string dst = Path.Combine(now, Path.GetFileName(f));
                if (File.Exists(dst)) continue;
                File.Copy(f, dst);
                n++;
            }
            if (n > 0) Debug.Log($"[FENER] Eski profil taşındı: {n} dosya ({old} → {now})");
        }

        // ------------------------------------------------------------------ PlayerPrefs (Windows kayıt defteri)
#if UNITY_STANDALONE_WIN
        static readonly UIntPtr HKCU = new UIntPtr(0x80000001u);
        const int KEY_READ = 0x20019, ERROR_NO_MORE_ITEMS = 259;
        const uint REG_BINARY = 3, REG_DWORD = 4, REG_QWORD = 11;

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegOpenKeyExW(UIntPtr hKey, string subKey, int options, int sam, out UIntPtr result);
        [DllImport("advapi32.dll")] static extern int RegCloseKey(UIntPtr hKey);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegEnumValueW(UIntPtr hKey, int index, StringBuilder name, ref int nameLen, IntPtr reserved, out uint type, byte[] data, ref int dataLen);

        static int MigratePrefs(string OldProduct)
        {
            string sub = "Software\\" + Application.companyName + "\\" + OldProduct;
            if (RegOpenKeyExW(HKCU, sub, 0, KEY_READ, out var key) != 0) return 0;
            int count = 0;
            try
            {
                for (int i = 0; i < 4096; i++)
                {
                    var name = new StringBuilder(512); int nameLen = name.Capacity;
                    var data = new byte[8192]; int dataLen = data.Length;
                    int r = RegEnumValueW(key, i, name, ref nameLen, IntPtr.Zero, out uint type, data, ref dataLen);
                    if (r == ERROR_NO_MORE_ITEMS) break;
                    if (r != 0) continue;
                    string n = name.ToString();
                    int h = n.LastIndexOf("_h", StringComparison.Ordinal);
                    if (h <= 0) continue;
                    n = n.Substring(0, h);
                    // Sadece oyunun kendi ayarları (Unity/servis/ekran anahtarları değil)
                    if (n.IndexOf("unity", StringComparison.OrdinalIgnoreCase) >= 0 || n.StartsWith("Screenmanager", StringComparison.Ordinal) || n == DoneKey) continue;
                    if (PlayerPrefs.HasKey(n)) continue;
                    // Unity: int → 4 baytlık REG_DWORD; float → REG_DWORD türünde 8 baytlık double; string → REG_BINARY (UTF-8 + 0).
                    if ((type == REG_DWORD || type == REG_QWORD) && dataLen >= 8) { PlayerPrefs.SetFloat(n, (float)BitConverter.ToDouble(data, 0)); count++; }
                    else if (type == REG_DWORD && dataLen >= 4) { PlayerPrefs.SetInt(n, BitConverter.ToInt32(data, 0)); count++; }
                    else if (type == REG_BINARY)
                    {
                        int len = dataLen; while (len > 0 && data[len - 1] == 0) len--;
                        PlayerPrefs.SetString(n, Encoding.UTF8.GetString(data, 0, len)); count++;
                    }
                }
            }
            finally { RegCloseKey(key); }
            return count;
        }
#else
        static int MigratePrefs(string OldProduct) => 0;
#endif
    }
}
