// Gameplay oynatma modu testi (batchmode): bellekte düz zeminli bir test sahnesi, geçici prefab'lar ve tek başına host kurar;
// gece döngüsü, yakıt, döküm, arıza/tamir, teslim, gemi selam/kaza, yengeç, martı, hortlak (ışıkta donma, yakalama), Ruh Çanı,
// şafak → sonuç → kulübe, dükkân, değiştirici oylaması ve ihtar/kovulma mantığını doğrular. Sahne kaydedilmez.
// Çalıştır: tools/unity-run.ps1 -Method Fener.EditorTools.GameplayTest.Run
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Fener.AI;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Network;
using Fener.Player;
using Fener.Voice;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fener.EditorTools
{
    [InitializeOnLoad]
    public static class GameplayTest
    {
        const string Key = "Fener.GameplayTest.Active";
        const string TempParent = "Assets/Game/Scripts/Editor/Gameplay";
        const string TempDir = TempParent + "/_GameplayTestTemp";
        const float GroundY = 2f;

        static readonly List<string> s_Fail = new List<string>();
        static IEnumerator s_Routine;
        static object s_Wait;
        static double s_WaitStart;
        static double s_StartTime;
        static bool s_Finished;
        static readonly List<ResultData> s_Results = new List<ResultData>();
        static PlayerController s_Player;
        static GameplayPrefabs s_Prefabs;

        static GameplayTest()
        {
            if (!SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += Tick;
        }

        // ================================================================ giriş
        public static void Run()
        {
            SessionState.SetBool(Key, true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!AssetDatabase.IsValidFolder(TempDir)) AssetDatabase.CreateFolder(TempParent, "_GameplayTestTemp");
            Save(BuildPlayer(), "Player");
            Save(BuildGameplayRoot(), "GameplayRoot");
            Save(BuildLighthouse(), "Lighthouse");
            Save(BuildDock(), "Dock");
            Save(BuildHub(), "Hub");
            Save(BuildGrabbable("FuelCan", new Vector3(0.35f, 0.5f, 0.25f), 2f, fuel: true), "FuelCan");
            Save(BuildGrabbable("Valuable_Vase", new Vector3(0.3f, 0.4f, 0.3f), 1.5f, fuel: false), "Valuable");
            Save(BuildTool<Lantern>("Lantern", true), "Lantern");
            Save(BuildTool<Wrench>("Wrench", false), "Wrench");
            Save(BuildTool<Fener.Items.Flare>("Flare", true), "Flare");
            Save(BuildWraith(), "Wraith");
            Save(BuildCrab(), "Crab");
            Save(BuildGull(), "Gull");
            Save(BuildBird(), "KeeperBird");
            Save(BuildShip(), "Ship");
            AssetDatabase.SaveAssets();
            Debug.Log("[FENER] GameplayTest: oynatma moduna giriliyor...");
            s_StartTime = EditorApplication.timeSinceStartup;
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode) return;
            s_Fail.Clear();
            s_Results.Clear();
            s_Finished = false;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            NightManager.OnNightResult -= OnResult;
            NightManager.OnNightResult += OnResult;
            s_Routine = Script();
            s_Wait = null;
        }

        static void OnResult(ResultData d) { s_Results.Add(d); }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (s_Finished) return;
            if (type == LogType.Exception) s_Fail.Add("İstisna: " + msg + "\n" + stack);
            else if (type == LogType.Error && !msg.Contains("GameplayTest HATA")) s_Fail.Add("Hata logu: " + msg);
        }

        static void Fail(string m) { s_Fail.Add(m); Debug.LogError("[FENER] GameplayTest HATA: " + m); }
        static void Check(bool cond, string m) { if (!cond) Fail(m); }
        static void Info(string m) => Debug.Log("[FENER] GameplayTest: " + m);

        static void Tick()
        {
            if (!SessionState.GetBool(Key, false) || s_Finished) return;
            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.timeSinceStartup - s_StartTime > 180) { Fail("Oynatma moduna girilemedi"); Finish(); }
                return;
            }
            if (s_Routine == null) return;
            double now = EditorApplication.timeSinceStartup;
            if (s_Wait is float secs) { if (now - s_WaitStart < secs) return; }
            else if (s_Wait is Until u) { if (!u.Done(now - s_WaitStart)) return; }
            try
            {
                if (!s_Routine.MoveNext()) { Finish(); return; }
                s_Wait = s_Routine.Current;
                s_WaitStart = now;
            }
            catch (Exception e) { Fail("Test istisnası: " + e); Finish(); }
        }

        sealed class Until
        {
            readonly Func<bool> m_Cond; readonly float m_Timeout; readonly string m_What;
            public Until(Func<bool> c, float timeout, string what) { m_Cond = c; m_Timeout = timeout; m_What = what; }
            public bool Done(double elapsed)
            {
                bool ok = false;
                try { ok = m_Cond(); } catch (Exception e) { Fail("Koşul istisnası (" + m_What + "): " + e.Message); return true; }
                if (ok) return true;
                if (elapsed > m_Timeout) { Fail("Zaman aşımı: " + m_What); return true; }
                return false;
            }
        }

        static void Finish()
        {
            if (s_Finished) return;
            s_Finished = true;
            SessionState.SetBool(Key, false);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            NightManager.OnNightResult -= OnResult;
            bool ok = s_Fail.Count == 0;
            if (ok) Debug.Log("[FENER] GameplayTest OK");
            else { Debug.Log($"[FENER] GameplayTest FAILED ({s_Fail.Count})"); foreach (var f in s_Fail) Debug.Log("[FENER]  - " + f); }
            NightManager.ProfileUpdatesEnabled = true;
            NightManager.DebugSuppressAllGhostFail = false;
            try { if (NetworkManager.Singleton != null) NetworkManager.Singleton.Shutdown(); } catch { }
            try { AssetDatabase.DeleteAsset(TempDir); } catch { }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        // ================================================================ senaryo
        static IEnumerator Script()
        {
            NightManager.ProfileUpdatesEnabled = false;
            var bal = ScriptableObject.Instantiate(GameBalance.Current);
            bal.repairGearSeconds = 1.5f; bal.repairGearTwoPlayerSeconds = 0.75f;
            bal.lighthouseOutFailSeconds = 2f;
            bal.nightDurationSeconds = 600f;
            GameBalance.Current = bal;

            SetupScene();
            yield return new Until(() => PlayerController.Local != null, 15f, "yerel oyuncu doğmadı");
            s_Player = PlayerController.Local;
            if (s_Player == null) yield break;
            Info("oyuncu doğdu " + s_Player.transform.position);
            yield return 1.0f;
            SpawnGameplayObjects();
            yield return 1.0f;

            var nm = NightManager.Instance;
            Check(nm != null && nm.IsSpawned, "NightManager yok");
            if (nm == null) yield break;
            Check(nm.Phase == GamePhase.Hub, "Başlangıç evresi Hub değil: " + nm.Phase);
            int lanterns = 0, wrenches = 0, flares = 0;
            foreach (var t in ToolItem.All) { if (t is Lantern) lanterns++; else if (t is Wrench) wrenches++; else if (t is Fener.Items.Flare) flares++; }
            Check(lanterns >= 1 && wrenches >= 2 && flares >= 1, $"Raf aletleri eksik (fener {lanterns}, anahtar {wrenches}, fişek {flares})");
            Check(ObjectiveTracker.Current.Count > 0, "Kulübede hedef listesi boş");

            // ---------------------------------------------------------- 1. gece
            Check(nm.StartNightServer(true), "Gece başlatılamadı");
            yield return 0.3f;
            Check(nm.Phase == GamePhase.Night, "Evre Night değil");
            Check(nm.Quota > 0, "Kota 0");
            Check(nm.Fuel > nm.MaxFuel - 0.5f, "Gece başında yakıt dolu değil: " + nm.Fuel);
            Check(Lighthouse.Instance != null && Lighthouse.Instance.IsLit && Lighthouse.Instance.IsRotating, "Fener yanmıyor/dönmüyor");
            int valuablesSpawned = CountValuables();
            Check(valuablesSpawned >= GameBalance.Current.GetValuableCount(1), "Değerli eşyalar doğmadı: " + valuablesSpawned);
            Check(CountFuel() >= GameBalance.Current.GetFuelCanCount(1), "Yakıt bidonları doğmadı: " + CountFuel());
            Check(KeeperBird.All.Count == 1, "Solo'da Bekçi Kuşu doğmadı");
            Info($"gece 1 başladı, kota {nm.Quota}, eşya {valuablesSpawned}, yakıt bidonu {CountFuel()}");

            float f0 = nm.ServerFuel;
            yield return 2.0f;
            Check(nm.ServerFuel < f0 - 0.2f, $"Yakıt azalmıyor ({f0} → {nm.ServerFuel})");
            Info($"yakıt azalıyor {f0:F2} → {nm.ServerFuel:F2}");

            // Yakıt dökme
            nm.DebugSetFuelServer(50f);
            var can = SpawnAt(s_Prefabs.fuelCan, s_Player.transform.position + s_Player.transform.forward * 1.2f + Vector3.up * 0.6f).GetComponent<Grabbable>();
            yield return 0.3f;
            Check(s_Player.Carry.GrabServer(can), "Bidon tutulamadı");
            yield return 0.3f;
            var intake = FuelIntake.Instance;
            Check(intake != null && intake.CanInteract(s_Player), "Yakıt ağzı etkileşime izin vermiyor");
            intake.OnHoldStartServer(s_Player.OwnerClientId);
            yield return 1.6f;
            intake.OnHoldEndServer(s_Player.OwnerClientId, false);
            Check(nm.ServerFuel > 58f, "Dökülen yakıt fenere geçmedi: " + nm.ServerFuel);
            yield return 0.3f;
            Check(can == null || !can.IsSpawned, "Boşalan bidon yok olmadı");
            Info("yakıt döküldü → " + nm.ServerFuel.ToString("F1"));

            // Arıza: dişli
            var gear = BreakdownDirector.Instance.TriggerServer(BreakdownType.GearJam);
            yield return 0.3f;
            Check(gear != null && gear.IsActive, "Dişli arızası başlamadı");
            Check(!Lighthouse.Instance.IsRotating, "Dişli sıkışıkken ışın dönüyor");
            ObjectiveTracker.ForceRefresh();
            Check(System.Linq.Enumerable.Any(ObjectiveTracker.Current, o => o.text.Contains("Dişli")), "Hedef listesinde dişli yok");
            float yawA = Lighthouse.Instance.BeamYaw;
            gear.OnHoldStartServer(s_Player.OwnerClientId);
            yield return new Until(() => !gear.IsActive, 5f, "dişli tamir edilemedi");
            Check(Lighthouse.Instance.IsRotating, "Tamirden sonra ışın dönmüyor");
            yield return 0.3f;
            Check(Mathf.Abs(Mathf.DeltaAngle(yawA, Lighthouse.Instance.BeamYaw)) > 1f, "Işın açısı değişmiyor");
            Info("dişli tamir edildi");

            // Arıza: sızıntı → kaygan birikinti + 2× tüketim
            var leak = (PipeLeak)BreakdownDirector.Instance.TriggerServer(BreakdownType.PipeLeak);
            yield return 0.2f;
            Check(leak != null && leak.IsActive && leak.Puddle != null && leak.Puddle.gameObject.activeInHierarchy, "Sızıntı birikintisi açılmadı");
            Check(GameplayModifiers.SlipperyQuery(leak.Puddle.transform.position), "Birikinti kaygan değil");
            leak.RepairServer(s_Player.OwnerClientId);
            yield return 0.2f;
            Check(!leak.Puddle.gameObject.activeInHierarchy, "Tamirden sonra birikinti kalktı değil");

            // Teslim
            var val = SpawnValuable(45, new Vector3(30f, GroundY + 1f, 30f));
            yield return 0.3f;
            var chest = DeliveryChest.Instance;
            val.Grabbable.TeleportServer(chest.transform.position + Vector3.up * 1f, Quaternion.identity);
            yield return new Until(() => val == null || !val.IsSpawned, 3f, "eşya teslim edilmedi");
            Check(nm.NightEarnings == 45, "Teslim kazancı yanlış: " + nm.NightEarnings);
            Info("teslim → kazanç " + nm.NightEarnings);

            // Hortlak: ışıkta donma
            var lantern = FindTool<Lantern>(false);
            Check(lantern != null && s_Player.Inventory.TryAddServer(lantern), "Fener envantere alınamadı");
            yield return 0.4f;
            lantern.SetOnServer(true);
            Lighthouse.Instance.SweepRange = 0.5f; // test: fener ışını hortlağı dondurmasın
            Vector3 fwd = FenerUtil.Flat(s_Player.Look.LookDirection).normalized;
            var wraith = SpawnAt(s_Prefabs.fogWraith, s_Player.transform.position + fwd * 7f).GetComponent<FogWraith>();
            yield return 2.6f;
            Vector3 wp = wraith.transform.position;
            Check(wraith.CheckLitNow(), "Fener hortlağı aydınlatmıyor");
            Check(wraith.IsFrozen, "Hortlak ışıkta donmadı");
            yield return 1.0f;
            Check(Vector3.Distance(wp, wraith.transform.position) < 0.2f, "Donmuş hortlak hareket etti");
            Info("hortlak ışıkta dondu");

            // Hortlak: karanlıkta yakalar
            NightManager.DebugSuppressAllGhostFail = true;
            lantern.SetOnServer(false);
            yield return new Until(() => s_Player.IsGhost, 12f, "hortlak oyuncuyu yakalamadı");
            Check(s_Player.IsGhost && PlayerLife.GhostCount == 1, "Oyuncu hayalet olmadı");
            Check(wraith.State == WraithState.Vanishing || wraith.State == WraithState.Appearing, "Hortlak yakaladıktan sonra kaybolmadı: " + wraith.State);
            Info("hortlak yakaladı → hayalet");
            wraith.NetworkObject.Despawn(true);

            // Ruh Çanı
            var bell = ReviveBell.Instance;
            s_Player.TeleportServer(bell.transform.position + Vector3.up * 0.6f);
            yield return 0.6f;
            Check(bell.GhostsInRoomCount == 1, "Hayalet lamba odasında görünmüyor");
            float fuelBefore = nm.ServerFuel;
            Check(bell.ReviveGhostServer(s_Player, ulong.MaxValue), "Ruh Çanı diriltmedi");
            yield return 0.6f;
            Check(!s_Player.IsGhost, "Ruh Çanı sonrası hâlâ hayalet");
            Check(Mathf.Abs((fuelBefore - nm.ServerFuel) - GameBalance.Current.reviveFuelCost) < 0.5f, $"Diriltme yakıt bedeli yanlış ({fuelBefore} → {nm.ServerFuel})");
            Info("Ruh Çanı diriltti");
            NightManager.DebugSuppressAllGhostFail = false;

            // [v0.15.1] Herkes hayalet → gece BİTMEZ: ~6 sn sonra kulübede otomatik diriliş, gece kazancından 25 × oyuncu kesinti
            s_Player.Life.KnockOutServer("test");
            yield return 0.5f;
            Check(nm.FaintPending && nm.Phase == GamePhase.Night, "Bayılma geri sayımı başlamadı / gece bitti");
            yield return new Until(() => !s_Player.IsGhost, 10f, "solo hayalet kulübede otomatik dirilmedi");
            Check(nm.Phase == GamePhase.Night, "Bayılma geceyi bitirdi");
            Check(nm.NightEarnings == 20, "Bayılma kesintisi yanlış: " + nm.NightEarnings);
            Info("solo bayılma → kulübede dirildi, kazanç " + nm.NightEarnings);

            // Başarısız gece (ihtar, %50) — artık elle bitirilir
            nm.EndNightServer(false, NightFailReason.AllGhosts);
            yield return new Until(() => nm.Phase == GamePhase.Results, 8f, "gece bitmedi");
            yield return 0.3f;
            Check(s_Results.Count == 1, "Sonuç verisi gelmedi");
            if (s_Results.Count > 0)
            {
                var r = s_Results[0];
                Check(!r.success && r.FailReason == NightFailReason.AllGhosts, "Sonuç sebebi yanlış: " + r.FailReason);
                Check(r.strikesAfter == 1 && nm.Strikes == 1, "İhtar 1 değil");
                Check(r.keptEarnings == 10 && nm.TeamMoney == 10 && r.faints == 1 && r.faintLost == 25,$"%50 kazanç korunmadı (kept {r.keptEarnings}, kasa {nm.TeamMoney})");
                Check(r.players != null && r.players.Length == 1 && r.players[0].deaths >= 1 && r.players[0].akceDelivered == 0, "Oyuncu istatistikleri yanlış");
                Check(r.ReportLines().Count > 4 && r.StampText == "İHTAR", "Rapor satırları/damga yanlış");
                Info("gece 1 başarısız: " + string.Join(" | ", r.ReportLines()));
            }
            Check(CountValuables() == 0 && CountFuel() == 0, "Gece sonunda artık eşyalar silinmedi");
            Check(!ModifierSystem.Instance.HasOffer, "Başarısız gecede değiştirici önerildi");

            nm.ContinueFromResultsServer();
            yield return 0.8f;
            Check(nm.Phase == GamePhase.Hub && nm.NightIndex == 1, "Sonuçtan kulübeye geçilmedi");
            Check(!s_Player.IsGhost, "Kulübede hayalet kaldı");

            // Dükkân
            nm.DebugAddMoneyServer(500);
            int money0 = nm.TeamMoney;
            Check(Shop.Instance.PurchaseServer(UpgradeType.BigTank, s_Player.OwnerClientId), "Büyük Fener Deposu alınamadı");
            Check(nm.HasUpgrade(UpgradeType.BigTank) && nm.TeamMoney == money0 - Shop.Instance.PriceOf(UpgradeType.BigTank), "Yükseltme/para yanlış");
            Check(!Shop.Instance.PurchaseServer(UpgradeType.BigTank, s_Player.OwnerClientId), "Aynı yükseltme iki kez alındı");
            Check(Shop.Instance.PurchaseServer(UpgradeType.SturdyBoots, s_Player.OwnerClientId) && PlayerController.NoSlip, "Sağlam Botlar uygulanmadı");
            Info("dükkân: kasa " + nm.TeamMoney);

            // ---------------------------------------------------------- 2. gece: gemi, yengeç, martı, şafak
            Check(nm.StartNightServer(true), "2. gece başlamadı");
            yield return 0.4f;
            Check(Mathf.Approximately(nm.MaxFuel, GameBalance.Current.maxFuel + GameBalance.Current.upgradeBigTankFuel), "Büyük depo azami yakıtı arttırmadı: " + nm.MaxFuel);

            var ship = ShipManager.Instance.SpawnShipServer();
            Check(ship != null, "Gemi doğmadı");
            yield return new Until(() => ship == null || ship.State != ShipState.Sailing, 6f, "gemi değerlendirilmedi");
            Check(nm.ShipsSaved == 1 && nm.NightEarnings >= GameBalance.Current.shipSaluteBonus, "Gemi selamlamadı (kazanç " + nm.NightEarnings + ")");
            Info("gemi selamladı");

            int beforeWreck = CountValuables();
            var gear2 = BreakdownDirector.Instance.TriggerServer(BreakdownType.GearJam);
            yield return 0.2f;
            var ship2 = ShipManager.Instance.SpawnShipServer();
            ship2.Speed = 30f;
            yield return new Until(() => ship2 != null && ship2.State == ShipState.Wrecked, 12f, "gemi kaza yapmadı");
            yield return 0.4f;
            Check(nm.ShipsCrashed == 1, "Kaza sayılmadı");
            int wreckLoot = CountValuables() - beforeWreck;
            Check(wreckLoot >= GameBalance.Current.wreckItemsMin && wreckLoot <= GameBalance.Current.wreckItemsMax, "Enkaz eşyası sayısı yanlış: " + wreckLoot);
            Info("gemi kaza yaptı, enkaz " + wreckLoot);
            gear2.RepairServer(s_Player.OwnerClientId);

            // Yengeç
            Vector3 pp = s_Player.transform.position;
            var crab = SpawnAt(s_Prefabs.crab, pp + s_Player.transform.right * 1.6f).GetComponent<Crab>();
            yield return new Until(() => crab.State == CrabState.Warn, 3f, "yengeç uyarmadı");
            yield return new Until(() => s_Player.Ragdoll.IsDown, 3f, "yengeç kıstırmadı");
            Info("yengeç kıstırdı");
            var hit = new HitInfo { direction = Vector3.forward, force = 6f, kind = HitKind.Kick, attackerClientId = s_Player.OwnerClientId, point = crab.transform.position };
            crab.OnHitServer(hit);
            Check(crab.State == CrabState.Launched, "Yengeç tekmeyle uçmadı");
            yield return new Until(() => !s_Player.Ragdoll.IsDown, 6f, "oyuncu ayağa kalkmadı");
            crab.NetworkObject.Despawn(true);

            // Martı
            var small = SpawnValuable(20, s_Player.transform.position + s_Player.transform.forward * 1.2f + Vector3.up * 0.5f);
            yield return 0.4f;
            Check(s_Player.Carry.GrabServer(small.Grabbable), "Küçük eşya tutulamadı");
            var gull = SpawnAt(s_Prefabs.seagull, s_Player.transform.position + new Vector3(8f, 12f, 0f)).GetComponent<Seagull>();
            gull.ResetCooldownServer();
            yield return new Until(() => gull.State == GullState.Warning, 4f, "martı uyarmadı");
            yield return new Until(() => small == null || !small.IsSpawned || small.Grabbable.IsExternallyControlled, 8f, "martı eşyayı kapmadı");
            Check(!s_Player.Carry.IsCarrying, "Martı kaptıktan sonra oyuncu hâlâ tutuyor");
            Info("martı eşyayı kaptı");
            gull.OnHitServer(new HitInfo { direction = Vector3.up, force = 3f, kind = HitKind.Slap });
            yield return 0.2f;
            Check(gull.State == GullState.Fleeing && !gull.IsCarrying, "Martı vurulunca eşyayı bırakıp kaçmadı");
            Check(small != null && !small.Grabbable.IsExternallyControlled, "Martının bıraktığı eşya serbest değil");

            // Şafak (başarılı)
            nm.AddEarningsServer(nm.Quota, s_Player.OwnerClientId, true);
            Check(nm.QuotaReached, "Kota dolu sayılmadı");
            nm.DebugSetElapsedServer(nm.NightDuration - 0.2f);
            yield return new Until(() => nm.Phase == GamePhase.Results, 3f, "şafak olmadı");
            yield return 0.3f;
            Check(s_Results.Count == 2 && s_Results[1].success, "2. gece başarılı sayılmadı");
            Check(nm.Strikes == 1, "Başarılı gece ihtar değiştirdi");
            Check(ModifierSystem.Instance.HasOffer, "Başarılı geceden sonra değiştirici önerilmedi");
            var awards = s_Results.Count > 1 ? s_Results[1].GetAwards() : new List<ResultAward>();
            Check(awards.Exists(a => a.title == "Altın Eller"), "Ödül listesi eksik");
            ModifierType offer1 = ModifierSystem.Instance.GetOffer(1);
            Info("gece 2 başarılı, öneriler: " + ModifierSystem.Instance.GetOffer(0) + ", " + offer1 + ", " + ModifierSystem.Instance.GetOffer(2));

            nm.ContinueFromResultsServer();
            yield return 0.5f;
            Check(nm.Phase == GamePhase.Hub && nm.NightIndex == 2, "2. geceden sonra kulübe/gece indeksi yanlış");
            Check(ModifierSystem.Instance.VoteServer(s_Player.OwnerClientId, 1), "Oy verilemedi");
            Check(ModifierSystem.Instance.GetVotes(1) == 1, "Oy sayılmadı");

            // ---------------------------------------------------------- 3. gece: değiştirici + kota tutmadı
            Check(nm.StartNightServer(true), "3. gece başlamadı");
            yield return 0.3f;
            Check(nm.ActiveModifier == offer1 && GameplayModifiers.AppliedModifier == offer1, "Oylanan değiştirici uygulanmadı: " + nm.ActiveModifier);
            if (offer1 == ModifierType.LowGravity) Check(Mathf.Approximately(PlayerController.GlobalGravityMultiplier, GameBalance.Current.modLowGravityMultiplier), "Düşük yerçekimi uygulanmadı");
            if (offer1 == ModifierType.GlassLike) Check(Mathf.Approximately(ValuableItem.FragilityMultiplier, GameBalance.Current.modGlassFragility), "Cam Gibi uygulanmadı");
            nm.DebugSetElapsedServer(nm.NightDuration - 0.2f);
            yield return new Until(() => nm.Phase == GamePhase.Results, 3f, "3. gece şafağı olmadı");
            yield return 0.3f;
            Check(s_Results.Count == 3 && !s_Results[2].success && s_Results[2].FailReason == NightFailReason.QuotaMissed, "Kota tutmayınca başarısız sayılmadı");
            Check(nm.Strikes == 2, "İhtar 2 değil");
            Check(nm.ActiveModifier == ModifierType.None && GameplayModifiers.AppliedModifier == ModifierType.None && Mathf.Approximately(PlayerController.GlobalGravityMultiplier, 1f), "Değiştirici gece sonunda sıfırlanmadı");

            nm.ContinueFromResultsServer();
            yield return 0.5f;

            // ---------------------------------------------------------- 4. gece: fener söner → 3. ihtar → kovuldunuz
            Check(nm.StartNightServer(true), "4. gece başlamadı");
            yield return 0.3f;
            nm.DebugSetFuelServer(0f);
            yield return 0.2f;
            Check(!nm.LampOn && !Lighthouse.Instance.IsLit, "Yakıt bitince fener sönmedi");
            yield return new Until(() => nm.Phase == GamePhase.GameOver, 5f, "fener sönünce gece bitmedi / kovulmadı");
            yield return 0.3f;
            Check(s_Results.Count == 4 && s_Results[3].fired && s_Results[3].FailReason == NightFailReason.LampOut && s_Results[3].StampText == "KOVULDUNUZ", "Kovulma sonucu yanlış");
            Info("3 ihtar → Kovuldunuz");
            nm.ContinueFromResultsServer();
            yield return 0.5f;
            Check(nm.Phase == GamePhase.Hub && nm.NightIndex == 0 && nm.Strikes == 0 && nm.TeamMoney == 0 && nm.OwnedUpgrades == 0, "Koşu sıfırlanmadı");
            Check(!PlayerController.NoSlip, "Koşu sıfırlanınca yükseltme etkisi kalktı değil");
            Info("koşu sıfırlandı");
            yield return 0.5f;
        }

        // ================================================================ sahne kurulumu (oynatma modunda)
        static void SetupScene()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground_Sand";
            ground.transform.localScale = new Vector3(160f, 1f, 160f);
            ground.transform.position = new Vector3(0f, GroundY - 0.5f, 0f);
            ground.layer = Layers.Environment;

            var sp = new GameObject("SpawnPoints");
            Group(sp, "Players", new Vector3(0f, GroundY + 0.05f, 0f), new Vector3(1.5f, GroundY + 0.05f, 0f));
            Group(sp, "Fuel", Ring(22f, 10));
            Group(sp, "Valuables", Ring(26f, 12));
            Group(sp, "Wraiths", Ring(45f, 6));
            Group(sp, "Crabs", new Vector3(20f, GroundY, -20f));
            Group(sp, "Gulls", new Vector3(30f, GroundY, 30f));
            Group(sp, "Tools", new Vector3(-8f, GroundY + 0.5f, 6f), new Vector3(-8.6f, GroundY + 0.5f, 6f), new Vector3(-9.2f, GroundY + 0.5f, 6f), new Vector3(-9.8f, GroundY + 0.5f, 6f));
            Group(sp, "WreckBeach", new Vector3(-30f, GroundY + 0.5f, 20f), new Vector3(-32f, GroundY + 0.5f, 22f), new Vector3(-28f, GroundY + 0.5f, 24f), new Vector3(-34f, GroundY + 0.5f, 18f));
            var routes = new GameObject("ShipRoutes");
            var main = new GameObject("Main"); main.transform.SetParent(routes.transform);
            foreach (var p in new[] { new Vector3(-62f, 0f, 70f), new Vector3(-20f, 0f, 70f), new Vector3(60f, 0f, 70f) })
            { var w = new GameObject("WP"); w.transform.SetParent(main.transform); w.transform.position = p; }

            var cabin = new GameObject("CabinSafeZone");
            cabin.transform.position = new Vector3(-20f, GroundY + 1f, -20f);
            var sc = cabin.AddComponent<SphereCollider>(); sc.radius = 4f; sc.isTrigger = true;
            cabin.AddComponent<SafeZone>();

            var root = new GameObject("NetworkRoot");
            root.SetActive(false);
            var nm = root.AddComponent<NetworkManager>();
            var utp = root.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig { NetworkTransport = utp };
            var cm = root.AddComponent<ConnectionManager>();
            foreach (var n in new[] { "Player", "GameplayRoot", "Lighthouse", "Dock", "Hub", "FuelCan", "Valuable", "Lantern", "Wrench", "Flare", "Wraith", "Crab", "Gull", "KeeperBird", "Ship" })
            {
                var p = Load(n);
                if (p == null) { Fail("Geçici prefab yüklenemedi: " + n); continue; }
                nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = p });
            }
            typeof(ConnectionManager).GetField("playerPrefab", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cm, Load("Player").GetComponent<NetworkObject>());
            typeof(ConnectionManager).GetField("processCommandLine", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cm, false);
            root.SetActive(true);

            s_Prefabs = ScriptableObject.CreateInstance<GameplayPrefabs>();
            s_Prefabs.fuelCan = Load("FuelCan");
            s_Prefabs.valuables.Add(new ValuableEntry { prefab = Load("Valuable"), weight = 1f });
            s_Prefabs.lantern = Load("Lantern"); s_Prefabs.wrench = Load("Wrench"); s_Prefabs.flare = Load("Flare");
            s_Prefabs.fogWraith = Load("Wraith"); s_Prefabs.crab = Load("Crab"); s_Prefabs.seagull = Load("Gull");
            s_Prefabs.keeperBird = Load("KeeperBird"); s_Prefabs.ship = Load("Ship");

            if (!cm.StartSolo(false)) Fail("StartSolo başarısız");
        }

        static void SpawnGameplayObjects()
        {
            var rootGo = UnityEngine.Object.Instantiate(Load("GameplayRoot"));
            var sd = rootGo.GetComponent<SpawnDirector>();
            sd.Prefabs = s_Prefabs;
            sd.AutoSpawnEnemies = false;
            rootGo.GetComponent<BreakdownDirector>().AutoSchedule = false;
            rootGo.GetComponent<ShipManager>().AutoSchedule = false;
            rootGo.GetComponent<RogueWave>().AutoSchedule = false;
            rootGo.GetComponent<NetworkObject>().Spawn();
            SpawnAt(Load("Lighthouse"), new Vector3(0f, GroundY, 0f));
            SpawnAt(Load("Dock"), new Vector3(6f, GroundY, -6f));
            SpawnAt(Load("Hub"), new Vector3(-6f, GroundY, -3f));
        }

        static GameObject SpawnAt(GameObject prefab, Vector3 pos)
        {
            var go = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity);
            go.GetComponent<NetworkObject>().Spawn(true);
            return go;
        }

        static ValuableItem SpawnValuable(int value, Vector3 pos)
        {
            var go = UnityEngine.Object.Instantiate(s_Prefabs.valuables[0].prefab, pos, Quaternion.identity);
            var v = go.GetComponent<ValuableItem>();
            v.SetValueServer(value);
            go.GetComponent<NetworkObject>().Spawn(true);
            return v;
        }

        static T FindTool<T>(bool held) where T : ToolItem
        {
            foreach (var t in ToolItem.All) if (t is T tt && t.IsHeld == held) return tt;
            return null;
        }

        static int CountValuables() { int n = 0; foreach (var g in Grabbable.All) if (g != null && g.IsSpawned && g.GetComponent<ValuableItem>() != null) n++; return n; }
        static int CountFuel() { int n = 0; foreach (var g in Grabbable.All) if (g != null && g.IsSpawned && g.GetComponent<FuelContainer>() != null) n++; return n; }

        static void Group(GameObject parent, string name, params Vector3[] pts)
        {
            var g = new GameObject(name); g.transform.SetParent(parent.transform);
            foreach (var p in pts) { var c = new GameObject("P"); c.transform.SetParent(g.transform); c.transform.position = p; }
        }

        static Vector3[] Ring(float r, int n)
        {
            var a = new Vector3[n];
            for (int i = 0; i < n; i++) { float t = i * Mathf.PI * 2f / n; a[i] = new Vector3(Mathf.Cos(t) * r, GroundY + 0.2f, Mathf.Sin(t) * r); }
            return a;
        }

        // ================================================================ geçici prefab'lar
        static void Save(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, $"{TempDir}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{TempDir}/{name}.prefab");

        static GameObject Child(GameObject parent, string name, Vector3 localPos, PrimitiveType? prim = null, Vector3? scale = null, bool trigger = false)
        {
            GameObject c = prim.HasValue ? GameObject.CreatePrimitive(prim.Value) : new GameObject();
            c.name = name;
            c.transform.SetParent(parent.transform, false);
            c.transform.localPosition = localPos;
            if (scale.HasValue) c.transform.localScale = scale.Value;
            if (trigger) { var col = c.GetComponent<Collider>(); if (col != null) col.isTrigger = true; }
            return c;
        }

        static GameObject BuildPlayer()
        {
            var go = new GameObject("PlayerTemplate");
            go.AddComponent<NetworkObject>();
            go.AddComponent<Rigidbody>();
            go.AddComponent<CapsuleCollider>();
            go.AddComponent<NetworkTransform>();
            var camRoot = new GameObject("CameraRoot").transform; camRoot.SetParent(go.transform, false); camRoot.localPosition = Vector3.up * 1.6f;
            var cam = new GameObject("Camera"); cam.transform.SetParent(camRoot, false); cam.AddComponent<Camera>(); cam.AddComponent<AudioListener>();
            var hand = new GameObject("HandAnchor").transform; hand.SetParent(camRoot, false); hand.localPosition = new Vector3(0.28f, -0.32f, 0.5f);
            var voice = new GameObject("Voice"); voice.transform.SetParent(go.transform, false); voice.transform.localPosition = Vector3.up * 1.6f;
            voice.AddComponent<AudioSource>(); voice.AddComponent<VoicePlayback>();
            go.AddComponent<PlayerController>();
            go.AddComponent<PlayerLook>();
            go.AddComponent<PlayerInteractor>();
            go.AddComponent<PlayerCarry>();
            go.AddComponent<PlayerRagdoll>();
            go.AddComponent<PlayerLife>();
            go.AddComponent<GhostPowers>();
            go.AddComponent<PlayerInventory>();
            go.AddComponent<PlayerCosmetics>();
            go.AddComponent<PlayerEmotes>();
            go.AddComponent<VoiceCapture>();
            return go;
        }

        static GameObject BuildGameplayRoot()
        {
            var go = new GameObject("GameplayRoot");
            go.AddComponent<NetworkObject>();
            go.AddComponent<NightManager>();
            go.AddComponent<ModifierSystem>();
            go.AddComponent<RogueWave>();
            go.AddComponent<SpawnDirector>();
            go.AddComponent<BreakdownDirector>();
            go.AddComponent<ShipManager>();
            go.AddComponent<OceanBounds>();
            return go;
        }

        static GameObject BuildLighthouse()
        {
            var go = new GameObject("Lighthouse");
            go.AddComponent<NetworkObject>();
            go.AddComponent<Lighthouse>();
            Child(go, "FuelIntake", new Vector3(-3f, 0.6f, 3f), PrimitiveType.Cube, Vector3.one * 0.5f).AddComponent<FuelIntake>();
            Child(go, "SpiritBell", new Vector3(0f, 0.5f, -12f), PrimitiveType.Cube, Vector3.one * 0.4f).AddComponent<ReviveBell>();
            Child(go, "GearCrank", new Vector3(3f, 0.6f, 3f), PrimitiveType.Cube, Vector3.one * 0.4f, true).AddComponent<GearJam>();
            Child(go, "Lens", new Vector3(3f, 1.4f, 3f), PrimitiveType.Cube, Vector3.one * 0.4f, true).AddComponent<SootyLens>();
            Child(go, "Pipe", new Vector3(-3f, 0.6f, -3f), PrimitiveType.Cube, Vector3.one * 0.4f, true).AddComponent<PipeLeak>();
            return go;
        }

        static GameObject BuildDock()
        {
            var go = new GameObject("Dock");
            go.AddComponent<NetworkObject>();
            go.AddComponent<DeliveryChest>();
            Child(go, "DepositVolume", new Vector3(0f, 1f, 0f), PrimitiveType.Cube, Vector3.one * 2f, true);
            Child(go, "FogHorn", new Vector3(3f, 0.6f, 0f), PrimitiveType.Cube, Vector3.one * 0.5f, true).AddComponent<FogHornBroken>();
            return go;
        }

        static GameObject BuildHub()
        {
            var go = new GameObject("Hub");
            go.AddComponent<NetworkObject>();
            Child(go, "ShiftBell", new Vector3(0f, 0.6f, 0f), PrimitiveType.Cube, Vector3.one * 0.4f).AddComponent<ShiftBell>();
            Child(go, "ShopBoard", new Vector3(-1.5f, 0.8f, 0f), PrimitiveType.Cube, new Vector3(1f, 0.8f, 0.1f)).AddComponent<Shop>();
            Child(go, "ReadyBoard", new Vector3(1.5f, 0.8f, 0f), PrimitiveType.Cube, new Vector3(1f, 0.8f, 0.1f)).AddComponent<ReadyBoard>();
            for (int i = 0; i < 3; i++) Child(go, "ModifierBoard" + i, new Vector3(-1.5f + 1.5f * i, 0.8f, 2f), PrimitiveType.Cube, new Vector3(0.9f, 0.7f, 0.1f)).AddComponent<ModifierBoard>().OptionIndex = i;
            return go;
        }

        static GameObject BuildGrabbable(string name, Vector3 size, float mass, bool fuel)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.localScale = size;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = mass;
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetworkTransform>();
            go.AddComponent<Grabbable>();
            if (fuel) go.AddComponent<FuelContainer>(); else go.AddComponent<ValuableItem>();
            return go;
        }

        static GameObject BuildTool<T>(string name, bool light) where T : ToolItem
        {
            var go = new GameObject(name);
            Child(go, "Visual", Vector3.zero, PrimitiveType.Cylinder, new Vector3(0.12f, 0.12f, 0.12f));
            if (light) { var l = new GameObject("Light"); l.transform.SetParent(go.transform, false); var lt = l.AddComponent<Light>(); lt.type = typeof(T) == typeof(Lantern) ? LightType.Spot : LightType.Point; }
            go.AddComponent<Rigidbody>();
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetworkTransform>();
            go.AddComponent<T>();
            return go;
        }

        static GameObject BuildWraith()
        {
            var go = new GameObject("FogWraith");
            Child(go, "Body", new Vector3(0f, 1.2f, 0f), PrimitiveType.Capsule, new Vector3(0.7f, 1.2f, 0.7f));
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetworkTransform>();
            go.AddComponent<AIMotor>();
            go.AddComponent<FogWraith>();
            return go;
        }

        static GameObject BuildCrab()
        {
            var go = new GameObject("Crab");
            Child(go, "Body", new Vector3(0f, 0.15f, 0f), PrimitiveType.Cube, new Vector3(0.5f, 0.25f, 0.35f));
            go.AddComponent<Rigidbody>();
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetworkTransform>();
            go.AddComponent<AIMotor>();
            go.AddComponent<Crab>();
            return go;
        }

        static GameObject BuildGull()
        {
            var go = new GameObject("Seagull");
            Child(go, "Body", Vector3.zero, PrimitiveType.Sphere, Vector3.one * 0.6f);
            go.AddComponent<Rigidbody>();
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetworkTransform>();
            go.AddComponent<Seagull>();
            return go;
        }

        static GameObject BuildBird()
        {
            var go = new GameObject("KeeperBird");
            Child(go, "Body", Vector3.zero, PrimitiveType.Sphere, Vector3.one * 0.3f);
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetworkTransform>();
            go.AddComponent<KeeperBird>();
            return go;
        }

        static GameObject BuildShip()
        {
            var go = new GameObject("Ship");
            Child(go, "Hull", new Vector3(0f, 1f, 0f), PrimitiveType.Cube, new Vector3(4f, 2f, 12f), true);
            go.AddComponent<NetworkObject>();
            go.AddComponent<NetworkTransform>();
            go.AddComponent<Ship>();
            return go;
        }
    }
}
