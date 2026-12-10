// [v0.15.1] Sezon kaydı doğrulaması (batchmode): sahte durum yaz → oku → karşılaştır, bozuk/eski sürüm/mantıksız kayıt yok sayılır,
// sil, test/batch modunda kayıt kapalı. Gerçek kayıt dosyasına dokunmaz (geçici yol).
// Çalıştır: tools/unity-run.ps1 -Method Fener.EditorTools.SeasonSaveTest.Run
using System;
using System.Collections.Generic;
using System.IO;
using Fener.Core;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools
{
    public static class SeasonSaveTest
    {
        static readonly List<string> s_Fail = new List<string>();
        static void Check(bool cond, string what) { if (!cond) { s_Fail.Add(what); Debug.LogError("[FENER] SeasonSaveTest HATA: " + what); } }

        public static void Run()
        {
            bool ok = false;
            try { ok = Execute(); }
            catch (Exception e) { Debug.LogError("[FENER] SeasonSaveTest istisna: " + e); }
            finally { SeasonSave.ForceEnabledForTest = false; SeasonSave.PathOverrideForTest = null; SeasonSave.InvalidatePeek(); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Execute()
        {
            s_Fail.Clear();
            string dir = Path.Combine(Path.GetTempPath(), "fener_seasonsave_test");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "season_save.json");
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);

            // 1) batch/test modunda kayıt KAPALI (gerçek oyuncu dosyasına yazılmaz)
            SeasonSave.PathOverrideForTest = path;
            SeasonSave.ForceEnabledForTest = false;
            Check(!SeasonSave.Enabled, "batchmode'da Enabled false olmalı");
            Check(!SeasonSave.Write(MakeFake()), "batchmode'da Write reddetmeli");
            Check(!File.Exists(path), "batchmode'da dosya oluşmamalı");

            SeasonSave.ForceEnabledForTest = true;
            // 2) yaz → oku → karşılaştır
            var a = MakeFake();
            Check(SeasonSave.Write(a), "Write başarısız");
            Check(File.Exists(path) && !File.Exists(path + ".tmp"), "atomik yazım: dosya var, .tmp kalmamalı");
            var b = SeasonSave.Load();
            Check(b != null, "Load null döndü");
            if (b != null)
            {
                Check(b.version == SeasonSave.CurrentVersion, "sürüm");
                Check(b.nightIndex == 3 && b.NightNumber == 4, "gece");
                Check(b.teamMoney == 340 && b.strikes == 1 && b.upgrades == 0x5, "kasa/ihtar/yükseltme");
                Check(b.seasonComplete == false && b.runNightsSucceeded == 3, "sonsuz/başarılı gece");
                Check(b.nightsPlayed == 4 && b.nightsFailed == 1 && b.totalEarned == 900 && b.totalShipsSaluted == 7 && b.totalShipsCrashed == 2, "sezon istatistikleri");
                Check(b.catapultHits == 5 && b.catapultMisses == 2, "mancınık toplamları");
                Check(Mathf.Approximately(b.depotLevel, 87.5f), "depo");
                Check(b.installs.Count == 2 && b.installs[0].id == "pipeline" && b.installs[0].points == "11010" && b.installs[1].points == "100", "kurulum noktaları");
                Check(b.installs[0].pending.Count == 2 && b.installs[0].pending[0] == 2, "bekleyen parçalar");
                Check(b.trees.Count == 5 && b.trees[1] == 255 && b.trees[2] == 104 && b.treeClearedNights[1] == 1, "ağaçlar");
                Check(!string.IsNullOrEmpty(b.savedAt), "kayıt zamanı");
            }
            SeasonSave.InvalidatePeek();
            Check(SeasonSave.HasSave && SeasonSave.Peek().NightNumber == 4, "Peek (ana menü)");

            // 3) sonsuz mod durumu
            var e = MakeFake(); e.nightIndex = 5; e.seasonComplete = true;
            SeasonSave.Write(e);
            var e2 = SeasonSave.Load();
            Check(e2 != null && e2.seasonComplete && e2.NightNumber == 6, "sonsuz mod kaydı");

            // 4) eski/yeni sürüm → yok sayılır
            File.WriteAllText(path, JsonUtility.ToJson(MakeFake()).Replace("\"version\":" + SeasonSave.CurrentVersion, "\"version\":999"));
            Check(SeasonSave.Load() == null, "uyumsuz sürüm yok sayılmalı");

            // 5) mantıksız değer (ihtar ≥ en çok) → yok sayılır
            var bad = MakeFake(); bad.strikes = 3;
            File.WriteAllText(path, JsonUtility.ToJson(bad));
            Check(SeasonSave.Load() == null, "3 ihtarlı kayıt yok sayılmalı");

            // 6) bozuk JSON → null + yedek, istisna yok
            File.WriteAllText(path, "{ bu bir kayıt değil");
            Check(SeasonSave.Load() == null, "bozuk kayıt null olmalı");
            Check(Directory.GetFiles(dir, "season_save.json.bozuk_*").Length > 0, "bozuk kayıt yedeklenmeli");
            File.WriteAllText(path, "");
            Check(SeasonSave.Load() == null, "boş dosya null olmalı");

            // 7) sil
            SeasonSave.Write(MakeFake());
            SeasonSave.Delete("test");
            Check(!File.Exists(path) && SeasonSave.Load() == null && !SeasonSave.HasSave, "Delete");

            // 8) yerelleştirme anahtarları
            foreach (var k in new[] { "season.where", "season.whereEndless", "season.detail", "season.continue", "season.newSeason", "season.fresh", "season.confirm", "season.confirmYes", "season.deleted", "season.toastLoaded", "season.toastLoadedEndless" })
                Check(Loc.Has(k), "Loc anahtarı yok: " + k);
            Check(Loc.F("season.where", 4).Contains("4"), "season.where biçimi");

            try { foreach (var f in Directory.GetFiles(dir)) File.Delete(f); Directory.Delete(dir); } catch { }
            if (s_Fail.Count == 0) { Debug.Log("[FENER] SeasonSaveTest OK (yaz/oku/sürüm/bozuk/sil/batch-kapalı)"); return true; }
            Debug.LogError($"[FENER] SeasonSaveTest BAŞARISIZ: {s_Fail.Count} hata");
            return false;
        }

        static SeasonSaveData MakeFake()
        {
            var d = new SeasonSaveData
            {
                nightIndex = 3, teamMoney = 340, strikes = 1, upgrades = 0x5, seasonComplete = false, runNightsSucceeded = 3,
                nightsPlayed = 4, nightsFailed = 1, totalEarned = 900, totalShipsSaluted = 7, totalShipsCrashed = 2,
                catapultHits = 5, catapultMisses = 2, depotLevel = 87.5f,
            };
            d.installs.Add(new SeasonInstallSave { id = "pipeline", points = "11010", pending = new List<int> { 2, 1 } });
            d.installs.Add(new SeasonInstallSave { id = "catapult", points = "100" });
            d.trees.AddRange(new[] { 0, 255, 104, 3, 0 });
            d.treeClearedNights.AddRange(new[] { 0, 1, 0, 0, 0 });
            return d;
        }
    }
}
