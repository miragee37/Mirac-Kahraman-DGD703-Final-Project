// [QA] Tam döngü iki kişilik otomatik test (sadece -autotest -autotest-full ile; normal oyunda çalışmaz).
// Host + istemci birlikte: çanla gece başlar → iki kişilik varil taşıma → istemci bidon döker, host değerli eşyayı teslim sandığına taşır →
// istemci boru arızasını tamir eder → host lamba odasında istemciyi (test kancasıyla) bayıltır → hayalet lamba odasına uçar → host Ruh Çanı'nı çalar →
// (-autotest-fastnight ile) şafak → sonuç ekranı → kulübe. Her adım iki tarafta "[FENER] AutoPlaytest [rol] ADIM ..." satırı yazar.
// "-autotest-scenario disconnect": istemci gece ortasında ayrılır, host devam eder.
using System.Collections;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Network;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest
    {
        void Step(string s) => Log("ADIM " + s);
        void Ok(string s) => Log("OK " + s);

        bool m_AllowUi;
        int m_IdleLosses;

        /// <summary>Beklenmedik açık arayüzü (mola/ayarlar) loglar ve Esc ile kapatır.</summary>
        IEnumerator UiGuard()
        {
            float open = 0f;
            while (!IsFinished)
            {
                var nm = NightManager.Instance;
                bool expected = m_AllowUi || (nm != null && (nm.Phase == GamePhase.Results || nm.Phase == GamePhase.GameOver));
                if (InputBlocker.IsBlocked && !expected)
                {
                    open += 0.5f;
                    if (open >= 1.5f)
                    {
                        Log($"UYARI: beklenmeyen açık arayüz [{InputBlocker.Describe()}] → Esc");
                        yield return Tap(Key.Escape);
                        open = 0f;
                    }
                }
                else open = 0f;
                yield return new WaitForSecondsRealtime(0.5f);
            }
        }

        IEnumerator WaitFor(System.Func<bool> cond, float timeout)
        {
            float t = 0f;
            while (!cond() && t < timeout) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator HoldE(Vector3 lookAt, System.Func<bool> done, float timeout)
        {
            for (int i = 0; i < 8; i++) { Look(lookAt); yield return null; }
            SetKeys(Key.E);
            float t = 0f;
            while (t < timeout && !done()) { Look(lookAt); t += Time.deltaTime; yield return null; }
            Release();
            yield return null;
        }

        // ================================================================== [Kapılar] v0.11
        static HingedDoor NearestDoor(Vector3 p, float maxDist)
        {
            HingedDoor best = null; float bd = maxDist;
            foreach (var d in HingedDoor.All)
            {
                if (d == null || !d.IsSpawned) continue;
                float dist = Vector3.Distance(p, d.ClosedLeafCenter);
                if (dist < bd) { bd = dist; best = d; }
            }
            return best;
        }

        /// <summary>Kapalı kapının önüne yürür, kanada bakıp [E] ile açar (açıksa hiçbir şey yapmaz).</summary>
        IEnumerator OpenDoorE(HingedDoor door, string label)
        {
            if (door == null || door.IsOpen || Me == null) yield break;
            Vector3 c = door.ClosedLeafCenter;
            Vector3 fwd = door.transform.forward; fwd.y = 0f; fwd.Normalize();
            float side = Vector3.Dot(Me.transform.position - c, fwd) >= 0f ? 1f : -1f;
            Vector3 stand = c + fwd * side * 1.25f; stand.y = Me.transform.position.y;
            yield return WalkTo(stand, 0.35f, 8f, false, "kapı önü (" + label + ")");
            for (int i = 0; i < 10; i++) { Look(c); yield return null; }
            Log($"kapı ipucu ({label}): '{Me.Interactor.CurrentPrompt}'");
            for (int k = 0; k < 3 && !door.IsOpen; k++)
            {
                Look(c);
                yield return Tap(Key.E);
                yield return WaitFor(() => door.IsOpen, 1.2f);
            }
            if (door.IsOpen) Ok($"KAPI [E] ile açıldı: {label}");
            else Fail($"kapı [E] ile açılamadı: {label} (kilitli={door.Locked}, ipucu '{Me.Interactor.CurrentPrompt}')");
            yield return new WaitForSeconds(0.9f); // kanat dönsün
        }

        /// <summary>Kulübe kapısı kilitli + kapalı mı (ağdan görülen durum)?</summary>
        void CheckCabinLocked(string who, string when)
        {
            var d = HingedDoor.CabinDoor;
            if (d == null) { Fail($"{who}: kulübe kapısı (hubLock) yok"); return; }
            string prompt = d.GetPrompt(Me);
            bool ok = d.Locked && !d.IsOpen && !d.CanInteract(Me) && prompt == Loc.T("door.locked");
            if (ok) Ok($"{who}: KULÜBE KAPISI KİLİTLİ ({when}) — '{prompt}'");
            else Fail($"{who}: kulübe kapısı kilitli değil ({when}): kilitli={d.Locked}, açık={d.IsOpen}, ipucu '{prompt}'");
        }

        IEnumerator CheckCabinOpenedAtNight(string who)
        {
            var d = HingedDoor.CabinDoor;
            if (d == null) { Fail($"{who}: kulübe kapısı (hubLock) yok"); yield break; }
            yield return WaitFor(() => d.IsOpen && !d.Locked, 5f);
            if (d.IsOpen && !d.Locked) Ok($"{who}: gece başlayınca kulübe kapısı AÇILDI (kilit kalktı)");
            else Fail($"{who}: gece başladı ama kulübe kapısı açılmadı (kilitli={d.Locked}, açık={d.IsOpen})");
        }

        static Grabbable FindBarrel(Vector3 near, float maxDist)
        {
            Grabbable best = null; float bd = maxDist;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || !g.RequiresTwo) continue;
                float d = Vector3.Distance(near, g.transform.position);
                if (d < bd) { bd = d; best = g; }
            }
            return best;
        }

        static ValuableItem NearestValuable(Vector3 from, float maxDist)
        {
            ValuableItem best = null; float bd = float.MaxValue;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.RequiresTwo) continue;
                var v = g.GetComponent<ValuableItem>();
                if (v == null) continue;
                // kırılgan eşyaları ceza puanıyla sona at (test teslimi ölçsün, kırılmayı değil)
                float raw = Vector3.Distance(from, g.transform.position);
                if (raw > maxDist) continue;
                float d = raw + v.Fragility * 60f;
                if (d < bd) { bd = d; best = v; }
            }
            return best;
        }

        // Barrel carry noktaları (kulübe önü kumluk → iskele başı)
        static Vector3 BarrelSpawn => IslandAnchors.Ground(1.4f, -77.2f) + Vector3.up * 0.6f;
        static Vector3 BarrelGoal => IslandAnchors.Ground(0.2f, -82.5f);

        /// <summary>[İFADE KAMERASI] Gerçek girdi yolu (Z tuşu): kamera karakterin önüne geçmeli, ifade bitince gözlere dönmeli.</summary>
        IEnumerator EmoteCamTest()
        {
            Step("1b host: ifade kamerası (Z)");
            var me = Me;
            if (me == null || me.Look == null || me.Look.Camera == null) { Fail("ifade kamerası: yerel oyuncu/kamera yok"); yield break; }
            Release();
            yield return new WaitForSeconds(0.5f);
            var cam = me.Look.Camera.transform;
            float EyeDist() => Vector3.Distance(cam.position, me.Look.LookOrigin);
            float d0 = EyeDist();
            yield return Tap(Key.Z);
            yield return new WaitForSeconds(0.7f);
            float d1 = EyeDist();
            Vector3 toMe = me.transform.position + Vector3.up * 1.2f - cam.position;
            float facing = Vector3.Dot(cam.forward, toMe.normalized);
            float front = Vector3.Dot(me.transform.forward, (cam.position - me.transform.position).normalized);
            Log($"ifade kamerası: önce göz-kamera {d0:F2} m, ifadede {d1:F2} m, kameradan bana bakış {facing:F2}, gövde önü {front:F2}");
            if (d1 > 0.45f && facing > 0.8f && front > 0.3f) Ok("ifade kamerası karakterin önünde, karaktere bakıyor");
            else Fail($"ifade kamerası önden geçmedi (mesafe {d1:F2}, bakış {facing:F2}, ön {front:F2})");
            yield return Shot("emotecam");
            yield return WaitFor(() => EyeDist() < 0.12f, 6f);
            float d2 = EyeDist();
            if (d2 < 0.12f) Ok($"ifade kamerası birinci şahsa döndü ({d2:F2} m)");
            else Fail($"ifade kamerası birinci şahsa dönmedi ({d2:F2} m)");
        }

        // ================================================================== [M2] kamp ateşi: dal al, ateşe fırlat, seviye artmalı
        IEnumerator CampfireTest()
        {
            Step("3b host: kamp ateşi — dalı al, ateşe at");
            var cf = Campfire.Instance;
            var prefabs = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            if (cf == null || prefabs == null || prefabs.branch == null) { Fail("kamp ateşi / dal prefab'ı yok"); yield break; }
            Vector3 c = cf.Center;
            Vector3 east = new Vector3(1f, 0f, 0.12f).normalized;
            Vector3 bp = IslandAnchors.Ground(c.x + east.x * 3.4f, c.z + east.z * 3.4f) + Vector3.up * 0.35f;
            var no = SpawnDirector.SpawnNetworkPrefab(prefabs.branch, bp, Quaternion.Euler(0f, 90f, 0f));
            var g = no != null ? no.GetComponent<Grabbable>() : null;
            if (g == null) { Fail("dal doğurulamadı"); yield break; }
            cf.DebugSetLevelServer(0.4f);
            yield return Go(bp, 1.2f, 40f, true, "dala");
            yield return GrabTarget(g);
            if (!Me.Carry.IsCarrying) yield break;
            yield return WalkTo(c + east * 2.3f, 0.35f, 8f, false, "ateşin yanına");
            for (int i = 0; i < 20; i++) { Look(c + Vector3.up * 0.15f); yield return null; }
            string prompt = Me.Interactor.CurrentPrompt;
            float before = cf.Level;
            yield return ClickLeft(); // kısa tık = en düşük hızla fırlat
            yield return WaitFor(() => cf.Level > before + 0.05f, 5f);
            if (cf.Level > before + 0.05f) Ok($"KAMP ATEŞİ: dal atıldı, seviye {before:F2} → {cf.Level:F2} (ipucu '{prompt}')");
            else Fail($"kamp ateşi seviyesi artmadı ({before:F2} → {cf.Level:F2}, dal {(g != null && g.IsSpawned ? g.transform.position.ToString() : "yok")}, ateş {c})");
            yield return Shot("campfire");
            if (Me.Carry.IsCarrying) Me.Carry.RequestDrop();
            yield return SkewerTest();
        }

        // ================================================================== [ŞİŞ] sepetten şiş al → ateşte kızart → ye → stamina takviyesi
        IEnumerator SkewerTest()
        {
            Step("3c host: şiş — sepetten al, ateşte kızart, ye");
            var basket = SkewerBasket.Instance; var cf = Campfire.Instance;
            if (basket == null || cf == null) { Fail("şiş sepeti / kamp ateşi yok"); yield break; }
            yield return new WaitForSeconds(0.3f);
            if (Me.Carry.IsCarrying) { Me.Carry.RequestDrop(); yield return new WaitForSeconds(0.3f); }
            Vector3 c = cf.Center, b = basket.TakePosition;
            Vector3 away = b - c; away.y = 0f; away.Normalize();
            yield return WalkTo(IslandAnchors.Ground(b.x + away.x * 1.1f, b.z + away.z * 1.1f), 0.35f, 10f, false, "şiş sepetine");
            Skewer sk = null;
            for (int k = 0; k < 3 && sk == null; k++)
            {
                for (int i = 0; i < 10; i++) { Look(b); yield return null; }
                if (k == 0) Log($"sepet ipucu: '{Me.Interactor.CurrentPrompt}'");
                yield return Tap(Key.E);
                yield return WaitFor(() => Me.Inventory.FindTool<Skewer>() != null, 1.5f);
                sk = Me.Inventory.FindTool<Skewer>();
                if (sk == null) yield return new WaitForSeconds(3.2f); // bekleme süresi
            }
            if (sk == null) { Fail($"şiş alınamadı (ipucu '{Me.Interactor.CurrentPrompt}')"); yield break; }
            Ok($"ŞİŞ alındı: {sk.name} ({sk.State})");
            yield return WaitFor(() => Me.Inventory.EquippedTool == sk, 2f);
            if (Me.Inventory.EquippedTool != sk) Me.Inventory.Select(Me.Inventory.IndexOf(sk));
            // [v0.13] fener (slot) yakılıp şişe geçilince fener gizlenmeli + sönmeli; yalnız şiş görünür
            var lan = Me.Inventory.FindTool<Lantern>();
            if (lan == null && Me.Inventory.HasFreeSlot)
            {
                var pfs = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
                var lno = pfs != null && pfs.lantern != null ? SpawnDirector.SpawnNetworkPrefab(pfs.lantern, Me.transform.position + Vector3.up * 1.2f, Quaternion.identity) : null;
                var nl = lno != null ? lno.GetComponent<Lantern>() : null;
                if (nl != null) Me.Inventory.TryAddServer(nl);
                yield return WaitFor(() => Me.Inventory.FindTool<Lantern>() != null, 2f);
                lan = Me.Inventory.FindTool<Lantern>();
            }
            if (lan != null)
            {
                Me.Inventory.Select(Me.Inventory.IndexOf(lan));
                yield return WaitFor(() => Me.Inventory.EquippedTool == lan, 2f);
                if (!lan.IsOn) lan.RequestToggle();
                yield return WaitFor(() => lan.IsOn, 2f);
                bool wasOn = lan.IsOn;
                Me.Inventory.Select(Me.Inventory.IndexOf(sk));
                yield return WaitFor(() => Me.Inventory.EquippedTool == sk && !lan.IsOn, 2f);
                yield return null; yield return null;
                if (Me.Inventory.EquippedTool == sk && sk.IsVisible && !lan.IsVisible && !lan.IsOn)
                    Ok($"SLOT: fener (slot {Me.Inventory.IndexOf(lan) + 1}, yanıktı={wasOn}) → şiş (slot {Me.Inventory.IndexOf(sk) + 1}): fener gizli + söndü, şiş görünür");
                else Fail($"slot geçişi: seçili={Me.Inventory.SelectedSlot}, şiş görünür={sk.IsVisible}, fener görünür={lan.IsVisible}, fener açık={lan.IsOn}");
            }
            else Log("slot testi atlandı: fener yok / slot dolu");
            Vector3 east = new Vector3(1f, 0f, 0.12f).normalized;
            yield return WalkTo(c + east * 1.9f, 0.3f, 10f, false, "ateşin başına");
            float t0 = Time.time;
            while (Time.time - t0 < 14f && sk != null && sk.State == SkewerState.Raw) { Look(c + Vector3.up * 0.1f); yield return null; }
            if (sk == null || sk.State != SkewerState.Cooked) { Fail($"şiş kızarmadı ({(sk != null ? sk.State + ", ilerleme " + sk.Progress.ToString("F2") + ", uç " + sk.TipPosition + ", ateş " + c : "yok")})"); yield break; }
            Ok($"ŞİŞ kızardı: {Time.time - t0:F1} sn (ateşe uzatma pozu {sk.FireBlend:F2}, uç {sk.TipPosition}, ateş {c})");
            yield return Shot("skewer_cooked");
            {
                var cam = Camera.main; int en = 0, vis = 0, all = 0;
                foreach (var r in sk.GetComponentsInChildren<Renderer>(true)) { all++; if (r.enabled && r.gameObject.activeInHierarchy) en++; if (r.isVisible) vis++; }
                Log($"şiş görünüm: kamera={(cam != null ? cam.name : "yok")}, uç vp={(cam != null ? cam.WorldToViewportPoint(sk.TipPosition).ToString("F2") : "-")}, kök vp={(cam != null ? cam.WorldToViewportPoint(sk.transform.position).ToString("F2") : "-")}, renderer {en}/{all} açık, {vis} görünür, katman {LayerMask.LayerToName(sk.gameObject.layer)} maskede={(cam != null && (cam.cullingMask & (1 << sk.gameObject.layer)) != 0)}");
            }
            int eaten = SkewerBasket.EatenCountServer;
            yield return ClickLeft();
            yield return WaitFor(() => SkewerBasket.EatenCountServer > eaten, 3f);
            yield return new WaitForSeconds(0.2f);
            if (SkewerBasket.EatenCountServer > eaten && SkewerBasket.LastEatenState == SkewerState.Cooked && Me.HasStaminaBoost)
                Ok($"ŞİŞ yendi: kızarmış → stamina takviyesi {Me.StaminaBoostUntil - Time.time:F0} sn");
            else Fail($"şiş yeme: yendi={SkewerBasket.EatenCountServer > eaten}, hâl={SkewerBasket.LastEatenState}, takviye={Me.HasStaminaBoost}");
        }

        // ================================================================== [M2] kurulum sistemi: eksik parçalar (test sandığı) → 1 kısa boru tak → kalanı test kancası → depo fenere akar
        IEnumerator StationTest()
        {
            Step("7a host: istasyon — eksik parça sandığı (test), parça sınırı, 1 kısa boru tak, kalanı test kancasıyla, depo → fener akışı");
            var sm = StationManager.Instance; var depot = FuelDepot.Instance; var nm = NightManager.Instance;
            var prefabs = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            if (sm == null || depot == null || prefabs == null) { Fail("istasyon: StationManager / FuelDepot / prefab yok"); yield break; }
            var pipe = sm.Get(StationCatalog.Pipeline);
            if (pipe == null || pipe.Total != 5) { Fail($"istasyon: boru hattı kurulumu yok ya da 5 nokta değil ({(pipe != null ? pipe.Total : 0)})"); yield break; }
            if (pipe.InstalledCount != 0) Log($"uyarı: boru hattı zaten {pipe.InstalledCount}/5");

            // [GDD 2b] parça parça: test kancası eksik (takılı + bekleyen dışı) parçaları tek sandıkta doğurur → aç → parçalar;
            // sonra "gerekenden fazla ısmarlanamaz" kuralı: kısa boru artık alınamamalı (Enough)
            var made = new System.Collections.Generic.List<NetworkObject>();
            int expect = sm.StillNeededOf(pipe, StationPart.PipeShort) + sm.StillNeededOf(pipe, StationPart.PipeLong);
            var crate = sm.DebugSpawnMissingPartsServer(StationCatalog.Pipeline);
            if (expect > 0 && crate == null) Fail("istasyon: eksik parça sandığı doğmadı");
            else if (crate != null)
            {
                made = crate.OpenServer();
                if (made.Count == expect) Ok($"PARÇA SANDIĞI açıldı: {made.Count} parça çıktı @ {crate.transform.position}");
                else Fail($"parça sandığından {made.Count} parça çıktı ({expect} bekleniyordu)");
            }
            yield return null;
            var blk = sm.PartBlockOf(StationCatalog.Pipeline, StationPart.PipeShort, out string blkWhy);
            if (blk == StationManager.PartBlock.Enough) Ok($"PARÇA SINIRI: kısa boru alınamaz ({blkWhy}), sahip {sm.OwnedOf(pipe, StationPart.PipeShort)}/{pipe.NeededOf(StationPart.PipeShort)}");
            else Fail($"parça sınırı çalışmadı: {blk} ({blkWhy}), sahip {sm.OwnedOf(pipe, StationPart.PipeShort)}/{pipe.NeededOf(StationPart.PipeShort)}");

            // 1. kazık (kısa boru): yanına kısa boru doğur, bot alır, kazığa bakıp [E] basılı tutar
            var pt = pipe.Points[0];
            Vector3 stake = pt.Center;
            Vector3 dir = Quaternion.Euler(0f, StationAnchors.PipeStakeYaw(0), 0f) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            if (Vector3.Dot(side, depot.transform.position - stake) > 0f) side = -side;
            Vector3 back = Me.transform.position;
            Vector3 pp = IslandAnchors.Ground(stake.x + side.x * 2.2f, stake.z + side.z * 2.2f) + Vector3.up * 0.4f;
            var pno = SpawnDirector.SpawnNetworkPrefab(prefabs.PartPrefab(StationPart.PipeShort), pp, Quaternion.LookRotation(dir));
            var pg = pno != null ? pno.GetComponent<Grabbable>() : null;
            if (pg == null) { Fail("istasyon: kısa boru doğurulamadı"); yield break; }
            Vector3 hp = IslandAnchors.Ground(stake.x + side.x * 3.6f, stake.z + side.z * 3.6f) + Vector3.up * 0.15f;
            Me.TeleportServer(hp, Quaternion.LookRotation(-side));
            yield return new WaitForSeconds(1.0f);
            yield return GrabTarget(pg);
            if (!Me.Carry.IsCarrying) { Fail("istasyon: kısa boru tutulamadı"); }
            else
            {
                yield return WalkTo(stake + side * 1.5f, 0.35f, 8f, false, "kazığın yanına");
                Vector3 lookAt = stake + Vector3.up * 0.3f;
                for (int i = 0; i < 12; i++) { Look(lookAt); yield return null; }
                Log($"kazık ipucu: '{Me.Interactor.CurrentPrompt}' (yapılabilir={Me.Interactor.PromptActionable})");
                yield return HoldE(lookAt, () => pt.IsInstalled, 6f);
                yield return WaitFor(() => pt.IsInstalled, 2f);
                if (pt.IsInstalled && pipe.InstalledCount >= 1) Ok($"KURULUM: kısa boru [E] ile takıldı → {pipe.InstalledCount}/{pipe.Total}, parça tüketildi={(pno == null || !pno.IsSpawned)}");
                else Fail($"kısa boru takılmadı (sayı {pipe.InstalledCount}/{pipe.Total}, ipucu '{Me.Interactor.CurrentPrompt}')");
                yield return new WaitForSeconds(0.6f);
                for (int i = 0; i < 10; i++) { Look(stake + Vector3.up * 0.4f); yield return null; }
                yield return Shot("pipe_installed");
            }
            if (Me.Carry.IsCarrying) Me.Carry.RequestDrop();

            // kalanlar test kancasıyla → tamam; depo → fener akışı
            sm.DebugCompleteServer(StationCatalog.Pipeline);
            yield return WaitFor(() => pipe.IsComplete, 3f);
            if (pipe.IsComplete && sm.CompletedThisNight.Contains(StationCatalog.Pipeline)) Ok($"BORU HATTI tamam ({sm.HudText}, bu gece: {string.Join(",", sm.CompletedThisNight)})");
            else Fail($"boru hattı tamamlanmadı ({pipe.InstalledCount}/{pipe.Total})");
            nm.DebugSetFuelServer(nm.MaxFuel * 0.5f);
            depot.DebugSetLevelServer(60f);
            yield return new WaitForSeconds(0.5f);
            float f0 = nm.Fuel, d0 = depot.Level;
            yield return new WaitForSeconds(5f);
            float f1 = nm.Fuel, d1 = depot.Level;
            Log($"akış: fener {f0:F1} → {f1:F1}, depo {d0:F1} → {d1:F1}, akıyor={depot.IsFlowing}");
            if (depot.IsFlowing && d1 < d0 - 1.5f && f1 > f0 + 0.5f) Ok($"DEPO → FENER akış: depo {d0:F1} → {d1:F1}, fener {f0:F1} → {f1:F1}");
            else Fail($"depo fenere akmadı (depo {d0:F1} → {d1:F1}, fener {f0:F1} → {f1:F1}, akıyor={depot.IsFlowing})");
            Me.Look.SetPitch(10f);
            for (int i = 0; i < 10; i++) { Look(stake + dir * 3f + Vector3.up * 0.4f); yield return null; }
            yield return Shot("pipeline_flow");

            // temizlik: sandıktan çıkan parçalar (kurulum bitti), bot geri döner
            foreach (var no in made) if (no != null && no.IsSpawned) { var g = no.GetComponent<Grabbable>(); if (g != null) g.ReleaseAllServer(); no.Despawn(true); }
            Me.TeleportServer(back);
            yield return new WaitForSeconds(1.0f);
        }

        // ================================================================== [M2] varil mancınığı: test kancasıyla kurulu → varil sepete → varsayılan nişanla ateş → ağa düşer, fener yakıtı artar
        IEnumerator CatapultTest()
        {
            Step("7a2 host: varil mancınığı — kurulum (test kancası), varil sepete, varsayılan nişan, ateş → ağ → fener");
            var sm = StationManager.Instance; var nm = NightManager.Instance; var cat = BarrelCatapult.Instance;
            var prefabs = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            if (sm == null || cat == null || prefabs == null) { Fail("mancınık: StationManager / BarrelCatapult / prefab yok"); yield break; }
            var inst = sm.Get(StationCatalog.Catapult);
            if (inst == null || inst.Total != 3) { Fail($"mancınık kurulumu yok ya da 3 nokta değil ({(inst != null ? inst.Total : 0)})"); yield break; }
            sm.DebugCompleteServer(StationCatalog.Catapult);
            yield return WaitFor(() => cat.IsComplete, 3f);
            if (!cat.IsComplete) { Fail("mancınık tamamlanmadı"); yield break; }
            Ok($"MANCINIK kuruldu ({inst.InstalledCount}/3, {sm.HudText})");
            nm.DebugSetFuelServer(nm.MaxFuel * 0.4f);
            float fuel0 = nm.Fuel;
            var no = SpawnDirector.SpawnNetworkPrefab(prefabs.fuelBarrel, cat.SeatPosition + Vector3.up * 1.5f, Quaternion.identity);
            var fc = no != null ? no.GetComponent<FuelContainer>() : null;
            yield return new WaitForSeconds(0.3f);
            if (fc == null || !(cat.LoadedContainer == fc || cat.LoadServer(fc, Me.OwnerClientId))) { Fail("mancınık: varil sepete konamadı"); yield break; }
            BarrelCatapult.DebugNoWind = true;
            cat.SetAimServer(0f); cat.SetPowerServer(BarrelCatapult.PowerDefault);
            // izleme noktası: ağın yanı
            Vector3 lp = cat.LandingPoint.position;
            Vector3 toCat = cat.transform.position - lp; toCat.y = 0f; toCat.Normalize();
            Vector3 lat = Vector3.Cross(Vector3.up, toCat);
            Vector3 back = Me.transform.position;
            Vector3 view = IslandAnchors.Ground(lp.x + lat.x * 6f + toCat.x * 4f, lp.z + lat.z * 6f + toCat.z * 4f) + Vector3.up * 0.15f;
            Me.TeleportServer(view, Quaternion.LookRotation(FenerUtil.Flat(lp - view)));
            yield return new WaitForSeconds(1.2f);
            int hits0 = cat.NightHits, miss0 = cat.NightMisses;
            if (!cat.FireServer(Me.OwnerClientId)) { Fail("mancınık ateşlenemedi"); BarrelCatapult.DebugNoWind = false; yield break; }
            // uçuşta: varili izle, ağa girince ekran
            float t = 0f; bool shotTaken = false;
            var g = fc.Grabbable;
            while (t < 9f && cat.NightHits == hits0 && cat.NightMisses == miss0)
            {
                if (g != null && g.IsSpawned) Look(t < 2.2f ? g.transform.position : lp);
                if (!shotTaken && g != null && g.IsSpawned && cat.InNet(g.transform.position)) { shotTaken = true; yield return Shot("catapult_net"); continue; }
                t += Time.deltaTime; yield return null;
            }
            BarrelCatapult.DebugNoWind = false;
            yield return new WaitForSeconds(0.3f);
            if (cat.NightHits > hits0 && nm.Fuel > fuel0 + 5f) Ok($"MANCINIK İSABET: varil ağa düştü, fener {fuel0:F1} → {nm.Fuel:F1} (isabet {cat.NightHits}, ıska {cat.NightMisses})");
            else Fail($"mancınık ıskaladı/dökülmedi: isabet {cat.NightHits - hits0}, ıska {cat.NightMisses - miss0}, fener {fuel0:F1} → {nm.Fuel:F1}, varil {(g != null && g.IsSpawned ? g.transform.position.ToString() : "yok")}, ağ {lp}");
            if (!shotTaken) yield return Shot("catapult_net");
            Me.TeleportServer(back);
            yield return new WaitForSeconds(1.0f);
        }

        // ================================================================== [M2] mancınıkla OYUNCU fırlatma: host [E] ile sepete oturur → ateş → ağa uçar → kontrol geri gelir
        IEnumerator CatapultRiderTest()
        {
            Step("7a3 host: mancınıkla oyuncu fırlatma — [E] sepete otur, ateş, uç, in, kontrol geri gelsin");
            var cat = BarrelCatapult.Instance;
            if (cat == null || !cat.IsComplete) { Fail("oyuncu fırlatma: mancınık kurulu değil"); yield break; }
            yield return WaitFor(() => !cat.IsFiring && !cat.IsLoaded, 6f);
            Vector3 back = Me.transform.position;
            Vector3 stand = cat.UnboardPosition;
            Me.TeleportServer(stand, Quaternion.LookRotation(FenerUtil.Flat(cat.SeatPosition - stand)));
            yield return new WaitForSeconds(1.0f);
            Vector3 seatLook = cat.SeatPosition;
            for (int i = 0; i < 12; i++) { Look(seatLook); yield return null; }
            string prompt = Me.Interactor.CurrentPrompt;
            for (int k = 0; k < 3 && !cat.HasRider; k++) { Look(seatLook); yield return Tap(Key.E); yield return WaitFor(() => cat.HasRider, 1.2f); }
            if (cat.HasRider) Ok($"SEPETE OTURMA [E] ile (ipucu '{prompt}')");
            else { Log($"UYARI: [E] ile sepete binilemedi (ipucu '{prompt}') → test kancası BoardServer"); cat.BoardServer(Me.OwnerClientId); }
            yield return WaitFor(() => CatapultRider.Local != null && CatapultRider.Local.IsSeated, 3f);
            var rider = CatapultRider.Local;
            if (rider == null || !rider.IsSeated) { Fail("oyuncu sepete oturamadı"); yield break; }
            float seatErr = Vector3.Distance(Me.transform.position, cat.RiderFeetPosition);
            if (seatErr < 0.3f) Ok($"sepette kilitli (sapma {seatErr:F2} m, ipucu '{Me.Interactor.CurrentPrompt}')");
            else Fail($"sepette değil: sapma {seatErr:F2} m");

            int launches0 = cat.NightPlayerLaunches;
            BarrelCatapult.DebugNoWind = true;
            cat.SetAimServer(0f); cat.SetPowerServer(BarrelCatapult.PowerDefault);
            if (!cat.FireServer(Me.OwnerClientId)) { Fail("oyunculu mancınık ateşlenemedi"); BarrelCatapult.DebugNoWind = false; yield break; }
            yield return WaitFor(() => rider.InFlight, 3f);
            if (!rider.InFlight) { Fail("oyuncu fırlatılmadı"); BarrelCatapult.DebugNoWind = false; yield break; }
            Vector3 start = Me.transform.position; float maxY = start.y;
            float tt = 0f;
            while (tt < 0.9f) { maxY = Mathf.Max(maxY, Me.transform.position.y); tt += Time.deltaTime; yield return null; }
            Log($"uçuşta: konum {Me.transform.position}, takip kamerası={rider.ChaseCamActive}");
            yield return Shot("catapult_player_flight");
            tt = 0f;
            while (rider.InFlight && tt < 16f) { maxY = Mathf.Max(maxY, Me.transform.position.y); tt += Time.deltaTime; yield return null; }
            BarrelCatapult.DebugNoWind = false;
            yield return new WaitForSeconds(0.4f);
            Vector3 lp = cat.LandingPoint.position;
            float dNet = Vector3.Distance(FenerUtil.Flat(Me.transform.position), FenerUtil.Flat(lp));
            bool control = !Me.IsGhost && !(Me.Ragdoll != null && Me.Ragdoll.IsDown) && !Me.ExternalControl && !Me.Body.isKinematic && !rider.InFlight;
            string where = rider.LastLanding == 1 ? "AĞ" : rider.LastLanding == 2 ? "YER" : rider.LastLanding == 3 ? "DENİZ" : "?";
            Log($"iniş: {where}, ağa yatay uzaklık {dNet:F1} m, tepe {maxY - start.y:F1} m yükseldi, kontrol={control}, hayalet={Me.IsGhost}");
            if (control && rider.LastLanding == 1 && dNet < 4f) Ok($"OYUNCU FIRLATMA: ağa düştü ({dNet:F1} m), sersemleme bitti, kontrol geri geldi");
            else if (control && rider.LastLanding == 2) { Ok($"OYUNCU FIRLATMA: yere indi (ağa {dNet:F1} m), hasarsız, kontrol geri geldi"); Log("UYARI: varsayılan nişanla ağı ıskaladı"); }
            else Fail($"oyuncu fırlatma sonucu kötü: iniş {where}, ağa {dNet:F1} m, kontrol={control}");
            if (cat.NightPlayerLaunches > launches0) Ok($"fırlatma sayacı {launches0} → {cat.NightPlayerLaunches}");
            else Fail("NightPlayerLaunches artmadı");
            Me.TeleportServer(back);
            yield return new WaitForSeconds(1.0f);
        }

        // ================================================================== HOST
        IEnumerator FullHost()
        {
            var nm = NightManager.Instance;
            Step("1 host: istemcinin hazır olması bekleniyor");
            yield return WaitFor(() => nm.AllReady, 30f);
            Log($"hazır: {nm.ReadyCount}/{nm.PlayerCount}");
            // Belirlenimci test: düşman ve otomatik arıza kapalı (adımlar sırayla, rastgele yakalanma yok)
            if (SpawnDirector.Instance != null) SpawnDirector.Instance.AutoSpawnEnemies = false;
            if (BreakdownDirector.Instance != null) BreakdownDirector.Instance.AutoSchedule = false;
            // [M1] posta gemisi gerçek akışla gece başında ufukta belirir; test, onarımlardan sonra geceyi geçişe kadar hızlı sarar
            if (RogueWave.Instance != null) RogueWave.Instance.AutoSchedule = false; // dalga eşyaları gerçekten savurur (hasar sayımı temiz kalsın)
            // [LEFTOVERS] "durduk yere -X akçe": hiç taşınmamış eşyalarda gece boyunca değer kaybı olmamalı
            Fener.Items.ValuableItem.OnValueLost += (v, lost) =>
            {
                bool near = false; // oyuncu ya da arabanın çarptığı eşya meşru hasar alır
                if (v != null) { foreach (var p in PlayerController.All) if (p != null && Vector3.Distance(p.transform.position, v.transform.position) < 3.5f) near = true; foreach (var hc in HandCart.All) if (hc != null && Vector3.Distance(hc.transform.position, v.transform.position) < 3.5f) near = true; }
                if (!near && v != null && v.Grabbable != null && v.Grabbable.LastHolderClientId == ulong.MaxValue) { m_IdleLosses++; Log($"UYARI: dokunulmamış eşya değer kaybetti: {v.name} -{lost} @ {v.transform.position}"); }
            };
            Log("test: düşman doğumu ve otomatik arızalar kapalı");
            yield return new WaitForSeconds(1.5f);
            yield return EmoteCamTest();
            HingedDoor.DebugBypassHubLock = false;
            Step("1c host: kulübe kapısı çandan önce kilitli");
            CheckCabinLocked("host", "çandan önce");
            Step("2 host: Vardiya Çanı");
            yield return RingShiftBell();
            yield return new WaitForSeconds(1.0f);
            if (!nm.IsNight) { Log("gece başlamadı, çan tekrar (zorla)"); yield return Tap(Key.E); }
            yield return WaitFor(() => nm.IsNight, 10f);
            if (!nm.IsNight) { Fail("gece başlamadı"); yield break; }
            Ok($"GECE başladı: gece {nm.NightNumber}, kota {nm.Quota}, yakıt {nm.Fuel:F1}/{nm.MaxFuel:F0}, süre {nm.NightDuration:F0} sn");
            EconomyNightStart(); // [4P QA] EKONOMİ satırı için sayaçlar (AutoPlaytestExtra.cs)
            yield return CheckCabinOpenedAtNight("host");
            nm.DebugSetFuelServer(nm.MaxFuel * 0.6f);
            Log("test: yakıt %60'a indirildi (istemci dökebilsin)");
            StartCoroutine(WatchFuelRise(nm));
            yield return CheckMailArc("host");
            yield return new WaitForSeconds(1f);
            yield return Shot("night_cabin");

            // ---- iki kişilik varil
            Step("3 host: iki kişilik varil (test için kulübe önüne doğuruldu)");
            var prefabs = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            NetworkObject barrelNo = prefabs != null ? SpawnDirector.SpawnNetworkPrefab(prefabs.fuelBarrel, BarrelSpawn, Quaternion.Euler(0f, 90f, 0f)) : null;
            if (barrelNo == null) Fail("varil doğurulamadı");
            yield return OpenDoorE(HingedDoor.CabinDoor, "kulübe");
            yield return WalkPath(new[] { IslandAnchors.CabinDoor + Vector3.forward * 1.2f, IslandAnchors.CabinDoor, IslandAnchors.CabinDoor + new Vector3(-1.2f, 0f, -1.6f) }, 0.6f, false, "kapı");
            if (barrelNo != null) yield return TwoPersonCarry(barrelNo.GetComponent<Grabbable>(), -1);
            yield return CampfireTest();

            // ---- değerli eşya → teslim sandığı
            Step("4 host: değerli eşyayı Teslim Sandığı'na taşı");
            var chest = DeliveryChest.Instance;
            var val = NearestValuable(chest != null ? chest.transform.position : IslandAnchors.DockStart, 160f);
            if (chest == null) Fail("DeliveryChest yok");
            else if (val == null) Fail("teslim için yakında değerli eşya yok (160 m)");
            else
            {
                int before = nm.NightEarnings;
                var valG = val.Grabbable; // [v0.15.5] teslim sonrası "havada kalma" kontrolü için
                Log($"eşya hedefi: {val.Grabbable.DisplayName} ({val.Value} akçe) @ {val.transform.position}");
                yield return Go(val.transform.position, 1.4f, 60f, true, "eşyaya");
                yield return GrabTarget(val.Grabbable);
                Vector3 cp = chest.transform.position;
                Vector3 fromLand = (IslandAnchors.DockStart - cp); fromLand.y = 0f; fromLand.Normalize();
                yield return Go(cp + fromLand * 1.6f, 0.4f, 60f, true, "sandığa");
                // eşyayı sandığın tam üstünde tut (tutma mesafesi ~1.7 m), otursun, sonra bırak (RMB = RequestDrop)
                float tt = 0f;
                while (tt < 1.8f) { Look(cp + Vector3.up * 1.0f); tt += Time.deltaTime; yield return null; }
                yield return Shot("chest_carry");
                if (val != null && val.IsSpawned) Log($"bırakma anı: eşya {val.transform.position}, sandık {cp}, sandıkta mı={chest.Contains(val.Grabbable.Body.worldCenterOfMass)}");
                if (Me.Carry.IsCarrying) Me.Carry.RequestDrop();
                yield return WaitFor(() => nm.NightEarnings > before, 6f);
                if (nm.NightEarnings > before) Ok($"TESLİM: kazanç {before} → {nm.NightEarnings}");
                else Fail($"teslim edilmedi (kazanç {nm.NightEarnings}, eşya {(val != null && val.IsSpawned ? val.transform.position.ToString() : "yok")})");
                yield return CheckNotStuckAfterRelease(valG, "teslim");
                yield return Shot("delivered");
            }

            // ---- ağaç çarpışması: en yakın çamın gövdesine doğru 4 sn yürü, gövde eksenine en yakın mesafeyi ölç
            yield return TreeCollisionTest();

            // ---- fenere git, istemcinin dökmesini bekle, arıza çıkar
            Step("5 host: fenere yürü");
            float fuelLow = nm.Fuel;
            yield return Go(IslandAnchors.LighthouseDoor + new Vector3(0f, 0f, -2.5f), 1.0f, 90f, true, "fener kapısına");
            Step("6 host: istemcinin yakıt dökmesi bekleniyor");
            yield return WaitFor(() => m_FuelRose, 150f);
            Log(m_FuelRose ? $"istemci yakıt döktü: yakıt {nm.Fuel:F1}" : "istemci yakıt dökmedi (150 sn)");
            yield return new WaitForSeconds(2f);
            Step("7 host: boru arızası tetiklendi (istemci tamir edecek)");
            var leak = BreakdownDirector.Instance != null ? BreakdownDirector.Instance.TriggerServer(BreakdownType.PipeLeak) : null;
            if (leak == null) Fail("PipeLeak tetiklenemedi");
            else
            {
                yield return WaitFor(() => !leak.IsActive, 75f);
                if (leak.IsActive) Fail("boru arızası 75 sn'de tamir edilmedi"); else Ok("boru arızası tamir edildi (istemci)");
            }

            yield return StationTest();
            yield return CatapultTest();
            yield return CatapultRiderTest();
            yield return CellarRockfallTest(); // [M3]
            yield return InstallsM3Test(); // [M3] yağlayıcı + vinç + zipline (AutoPlaytestInstallsM3.cs)

            // ---- [TELGRAF+OMUZ] telgraf (kuyu çıkrığı, iki el) + omuz atma
            Step("7b host: telgraf — Kuyu Kovası (iki kişi çıkrık)");
            yield return WinchTelegramTest(true);
            yield return BashTestHost();
            yield return CartTestHost();

            // ---- kuleye tırman, istemciyi bayılt, Ruh Çanı
            Step("8 host: kuleye tırman");
            yield return OpenDoorE(NearestDoor(IslandAnchors.LighthouseDoor, 6f), "fener");
            yield return ClimbTower();
            if (Me.transform.position.y > IslandAnchors.LighthouseTop.y - 1f)
            {
                Step("8b host: lamba odası arızaları (mercek isi + dişli), korkuluk dışından");
                yield return RepairBreakdownTest(BreakdownType.SootyLens, true);
                yield return RepairBreakdownTest(BreakdownType.GearJam, true);
            }
            // [POSTA] posta gemisi: fener sağlamken çıkar, şafaktan önce geçmesini bekle
            if (ShipManager.Instance != null)
            {
                // [M1] 20 dk beklememek için gece, posta gemisinin geçişine 75 sn kalaya hızlı sarılır (gemi konumu saate bağlı)
                var pts = ShipManager.Instance.MailPassTimes;
                if (pts.Count == 0) Fail("posta gemisi planı yok");
                // [QA 0.15.1] sisli gecede (Gece 2) gemi sis düdüğü çalmadan geçemez (oyun kuralı): burada sarılırsa bot kuledeyken batar.
                // Sisli gecede posta gemisi 11c2'de düdük başında karşılanır.
                else if (FogManager.IsFoggy) Step("8c host: SİSLİ GECE — posta gemisi hızlı sarılmadı, 11c2'de sis düdüğüyle karşılanacak");
                else
                {
                    float target = pts[0] - 75f;
                    if (nm.NightElapsed < target) nm.DebugSetElapsedServer(target);
                    Step($"8c host: gece posta gemisine hızlı sarıldı ({nm.ClockText}, geçiş {nm.MailClockText})");
                    Ship ms = null; foreach (var s in Ship.All) if (s != null && s.IsMail) ms = s;
                    if (ms != null) Log($"posta gemisi: ETA {ms.EtaSeconds:F0} sn, kayalığa {Vector3.Distance(ms.transform.position, IslandAnchors.ShipRocks):F0} m");
                }
            }
            var other = OtherPlayer();
            var bell = ReviveBell.Instance;
            if (other != null && bell != null && Me.transform.position.y > IslandAnchors.LighthouseTop.y - 1f)
            {
                Vector3 bp = bell.transform.position;
                Vector3 inward = IslandAnchors.LighthouseTop - bp; inward.y = 0f; inward.Normalize();
                yield return WalkTo(bp + inward * 0.55f, 0.3f, 8f, false, "Ruh Çanı'nın önü");
                Step("9 host: istemci test kancasıyla bayıltılıyor (KnockOutServer)");
                other.Life.KnockOutServer("autotest");
                yield return WaitFor(() => other.IsGhost, 5f);
                Log($"istemci hayalet: {other.IsGhost} (hayalet {PlayerLife.GhostCount}/{PlayerController.All.Count}, hepsi={PlayerLife.AllGhosts})");
                // [4P QA] yalnız ana istemci düşmeli; "herkes baygın" (gece İHTARLA biter) tetiklenmemeli
                if (PlayerLife.AllGhosts) Fail($"hayalet adımı herkesi baygın bıraktı ({PlayerLife.GhostCount}/{PlayerController.All.Count}) → gece ihtarla biterdi");
                Step("10 host: hayaletin lamba odasına gelmesi bekleniyor");
                yield return WaitFor(() => bell.GhostsInRoomCount > 0, 90f);
                if (bell.GhostsInRoomCount == 0) Fail("hayalet lamba odasına gelmedi");
                else
                {
                    yield return Shot("ghost_in_room");
                    Step("11 host: Ruh Çanı çalınıyor (E basılı)");
                    Log($"çan ipucu: '{Me.Interactor.CurrentPrompt}'");
                    yield return HoldE(bp + Vector3.up * 1.4f, () => !other.IsGhost, 15f);
                    if (other.IsGhost) Fail("Ruh Çanı istemciyi diriltmedi"); else Ok("DİRİLTME: istemci dirildi");
                    yield return Shot("revived");
                }
            }
            else Fail("Ruh Çanı adımı atlandı (lamba odasına çıkılamadı ya da istemci/çan yok)");
            if (Me.transform.position.y > IslandAnchors.LighthouseTop.y - 1f) { Step("11b host: merdivenden in (tavan payı)"); yield return new WaitForSeconds(6f); yield return DescendTower(); }
            Step("11c host: sis düdüğü arızası (iskele ucu)");
            yield return RepairBreakdownTest(BreakdownType.FogHornBroken, false);
            yield return FogHornTest(); // [M3] sisli geçiş: el sis düdüğü (AutoPlaytestFog.cs)
            yield return HornInstallsTest(); // [M3] otomatik düdük + martı düdüğü (AutoPlaytestHorns.cs)
            yield return StormColdTest(); // [M4] fırtına + soğuk barı (AutoPlaytestStorm.cs)

            // ---- şafak → sonuç → kulübe
            yield return RemainingMailShipsTest(); // [QA 0.15.1] çok gemili gece (Gece 3 / final): kalan gemiler sırayla (AutoPlaytestFog.cs)
            if (m_IdleLosses == 0) Ok("DOKUNULMAMIŞ eşyalarda değer kaybı yok (gece boyunca)"); else Fail($"dokunulmamış eşyalarda {m_IdleLosses} değer kaybı");
            Step("12 host: şafak");
            if (m_FastNight) { nm.DebugSetElapsedServer(nm.NightDuration - 6f); Log("test: -autotest-fastnight → gece sonuna atlandı"); }
            yield return WaitFor(() => nm.Phase == GamePhase.Results || nm.Phase == GamePhase.GameOver, m_FastNight ? 30f : nm.SecondsUntilDawn + 30f);
            EconomyLine(); // [4P QA] "EKONOMİ: oyuncu N, kota Y, kazanç X, ..." (AutoPlaytestExtra.cs)
            if (nm.Phase != GamePhase.Results) Fail("sonuç evresine geçilmedi: " + nm.Phase);
            else
            {
                string resText = NightManager.HasLastResult ? NightManager.LastResult.Header + " / " + NightManager.LastResult.StampText : "-";
                Ok($"SONUÇ ekranı: {resText}, kazanç {nm.NightEarnings}/{nm.Quota}, ihtar {nm.Strikes}");
                yield return new WaitForSeconds(3f);
                yield return Shot("results");
                yield return new WaitForSeconds(3f);
                Step("13 host: devam → kulübe");
                nm.RequestContinue();
                yield return WaitFor(() => nm.Phase == GamePhase.Hub, 15f);
                if (nm.Phase != GamePhase.Hub) Fail("kulübeye dönülmedi: " + nm.Phase);
                else
                {
                    Ok($"KULÜBE: gece {nm.NightNumber}, kasa {nm.TeamMoney}");
                    yield return WaitFor(() => HingedDoor.CabinDoor == null || !HingedDoor.CabinDoor.IsOpen, 4f);
                    CheckCabinLocked("host", "şafaktan sonra");
                    yield return new WaitForSeconds(3f);
                    yield return Shot("hub_after_night");
                    // oturak testi kulübe dışında: yalnız bu adım için kilit kaldırılır, bot kapıyı [E] ile açar
                    HingedDoor.DebugBypassHubLock = true;
                    Log("test: DebugBypassHubLock = true (oturak testi kulübe dışında)");
                    yield return OpenDoorE(HingedDoor.CabinDoor, "kulübe (kulübe evresi, test kilidi kaldırıldı)");
                    Step("14 host: bank + fotoğraf; sonra istemcinin oturuşunu gözle");
                    yield return SeatAndPhotoTest();
                    yield return WatchOtherSit(90f);
                }
            }
            yield return Finishline();
        }

        IEnumerator TreeCollisionTest()
        {
            Step("4b host: ağaç çarpışma testi");
            Transform tree = null; float bd = 40f; int total = 0, solid = 0, navInside = 0;
            foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (!mf.name.StartsWith("PineTree") && !mf.name.StartsWith("DeadTree")) continue;
                total++;
                var cap = mf.GetComponent<CapsuleCollider>();
                if (cap != null && cap.enabled && mf.gameObject.layer == Layers.Environment) solid++;
                Vector3 p = mf.transform.position;
                if (UnityEngine.AI.NavMesh.SamplePosition(p + Vector3.up * 0.3f, out var nh, 0.6f, UnityEngine.AI.NavMesh.AllAreas)
                    && FenerUtil.Flat(nh.position - p).magnitude < 0.25f) navInside++;
                float d = Vector3.Distance(Me.transform.position, p);
                if (d < bd && d > 4f && Mathf.Abs(p.y - Me.transform.position.y) < 3f) { bd = d; tree = mf.transform; }
            }
            Log($"ağaçlar: {total}, katman 12 + kapsül collider: {solid}, gövdesinde NavMesh olan: {navInside}");
            if (solid < total) Fail($"collider'sız ağaç: {total - solid}");
            if (navInside > 0) Fail($"NavMesh {navInside} ağacın gövdesinden geçiyor");
            if (tree == null) { Log("yakında ağaç yok, yürüme testi atlandı"); yield break; }
            Vector3 tp = tree.position;
            yield return Go(tp + FenerUtil.Flat(Me.transform.position - tp).normalized * 4f, 0.6f, 20f, false, "ağacın önüne");
            float minD = float.MaxValue, t = 0f;
            while (t < 4f)
            {
                Vector3 d = tp - Me.transform.position; d.y = 0f;
                Me.Look.SetYaw(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); Me.Look.SetPitch(5f);
                SetKeys(Key.W);
                minD = Mathf.Min(minD, d.magnitude);
                t += Time.deltaTime; yield return null;
            }
            Release();
            var cc = tree.GetComponent<CapsuleCollider>();
            float trunk = cc != null ? cc.radius * tree.lossyScale.x : 0.3f;
            Log($"AĞAÇ: {tree.name} gövde yarıçapı {trunk:F2} m; oyuncu gövde eksenine en fazla {minD:F2} m yaklaştı");
            yield return Shot("tree_bump");
            if (minD < trunk + 0.25f) Fail($"oyuncu ağacın içine girdi ({minD:F2} m < {trunk + 0.25f:F2})"); else Ok("ağaç çarpışması doğru (oyuncu gövdeden geçmedi)");
        }

        // ================================================================== [LEFTOVERS] arıza onarımı (lamba odası korkuluk dışından)
        /// <summary>Arızayı tetikle, stand noktasına git, tetiğe bakıp E basılı tut. lampRoom: korkuluk dışında (r 1.6) dur.</summary>
        IEnumerator RepairBreakdownTest(BreakdownType type, bool lampRoom)
        {
            var bdir = BreakdownDirector.Instance;
            var bd = bdir != null ? bdir.TriggerServer(type) : null;
            if (bd == null) { Fail($"{type} tetiklenemedi"); yield break; }
            yield return new WaitForSeconds(0.4f);
            var col = bd.InteractCollider;
            Vector3 tp = col != null ? col.bounds.center : bd.transform.position + Vector3.up;
            Vector3 stand;
            if (lampRoom)
            {
                Vector3 c = IslandAnchors.LighthouseTop;
                Vector3 dir = FenerUtil.Flat(tp - c);
                if (dir.sqrMagnitude < 0.04f) dir = FenerUtil.Flat(Me.transform.position - c); // mercek merkezde: bulunduğun yandan
                dir.Normalize();
                stand = c + dir * 1.65f;
                yield return WalkTo(stand, 0.3f, 10f, false, $"{type} önüne");
            }
            else
            {
                stand = tp;
                if (type == BreakdownType.FogHornBroken)
                {
                    // iskele: NavMesh kara tarafında bitiyor → iskele başına git, iskele boyunca düz yürü
                    // [BLOK1] kule içindeki NavMesh dış adayla bağlı değil (yol PathPartial'dı): önce kapıdan dışarı çık
                    if (FenerUtil.Flat(Me.transform.position - IslandAnchors.LighthouseBase).magnitude < 7f)
                    {
                        yield return WalkTo(IslandAnchors.LighthouseDoor, 0.5f, 8f, false, "kule kapısı");
                        yield return WalkTo(IslandAnchors.LighthouseDoor + new Vector3(0f, 0f, -2.5f), 0.6f, 6f, false, "kule dışı");
                    }
                    yield return Go(IslandAnchors.DockStart, 1.5f, 60f, true, "iskele başı");
                    yield return WalkTo(IslandAnchors.DockEnd, 1.5f, 30f, true, "iskele ucu");
                    yield return WalkTo(tp, 1.6f, 10f, false, $"{type} önüne");
                }
                else yield return Go(tp, 1.8f, 60f, true, $"{type} önüne");
            }
            for (int i = 0; i < 10; i++) { Look(tp); yield return null; }
            string prompt = Me.Interactor.CurrentPrompt;
            Log($"{type} ipucu: '{prompt}' (mesafe {Vector3.Distance(Me.transform.position, tp):F1})");
            yield return HoldE(tp, () => !bd.IsActive, 25f);
            if (bd.IsActive) Fail($"{type} onarılamadı (ipucu '{prompt}', ilerleme {bd.Progress01:P0})"); else Ok($"ARIZA ONARILDI: {type}");
        }

        // ================================================================== [LEFTOVERS] yük arabası
        static Vector3 TestCartPos => IslandAnchors.Ground(IslandAnchors.Well.x + 6f, IslandAnchors.Well.z - 2f) + Vector3.up * 0.45f;

        static HandCart NearestCart(Vector3 p)
        {
            HandCart best = null; float bd = 40f;
            foreach (var c in HandCart.All) if (c != null && c.IsSpawned) { float d = Vector3.Distance(c.transform.position, p); if (d < bd) { bd = d; best = c; } }
            return best;
        }

        IEnumerator GrabCartHandle(HandCart cart, int h)
        {
            float x = h == 0 ? -0.4f : 0.4f;
            for (int attempt = 0; attempt < 3 && cart.PusherOf(h) != Me.OwnerClientId; attempt++)
            {
                yield return WalkTo(cart.transform.TransformPoint(new Vector3(x, 0f, -2.6f)), 0.3f, 8f, false, "sap " + h);
                for (int i = 0; i < 12; i++) { Look(cart.transform.TransformPoint(new Vector3(x, 0.95f, -1.6f))); yield return null; }
                Log($"sap ipucu: '{Me.Interactor.CurrentPrompt}' (hedef {(Me.Interactor.CurrentTarget != null ? Me.Interactor.CurrentTarget.name : "-")}, araba devrik={cart.IsTipped}, yukarı={Vector3.Dot(cart.transform.up, Vector3.up):F2})");
                yield return Tap(Key.E);
                yield return WaitFor(() => cart.PusherOf(h) == Me.OwnerClientId, 2f);
            }
            if (cart.PusherOf(h) == Me.OwnerClientId) Ok($"YÜK ARABASI: sap {h} tutuldu"); else Fail($"yük arabası sapı {h} tutulamadı");
        }

        IEnumerator PushCart(HandCart cart, float secs)
        {
            Vector3 fwd = FenerUtil.Flat(cart.transform.forward).normalized;
            float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            for (float t = 0f; t < secs; t += Time.deltaTime) { Me.Look.SetYaw(yaw); Me.Look.SetPitch(10f); SetKeys(Key.W); yield return null; }
            Release();
        }

        IEnumerator CartTestHost()
        {
            Step("7d host: yük arabası (istemci biner, tek kişi itme, sonra iki kişi)");
            var other = OtherPlayer();
            var gp = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            var no = gp != null ? SpawnDirector.SpawnNetworkPrefab(gp.handCart, TestCartPos, Quaternion.Euler(0f, 90f, 0f)) : null;
            var cart = no != null ? no.GetComponent<HandCart>() : null;
            if (cart == null || other == null) { Fail("yük arabası doğurulamadı"); yield break; }
            Log($"test arabası: {cart.transform.position}");
            yield return WaitFor(() => other.IsSeated, 35f);
            if (!other.IsSeated) Fail("istemci arabaya binmedi"); else Ok("istemci arabada oturuyor (host görüyor)");
            yield return GrabCartHandle(cart, 0);
            // [v0.15.4] sapa bağlı sürüş: host yürümez, W ile sürer (tek kişi hedef 3.4 m/sn)
            Vector3 s1 = cart.transform.position;
            yield return PushCart(cart, 2.5f);
            float d1 = FenerUtil.Flat(cart.transform.position - s1).magnitude;
            Log($"tek kişi sürüş: {d1:F1} m / 2.5 sn, binen oturuyor={other.IsSeated}, sürücü kilitli={(SeatRider.Local != null && SeatRider.Local.IsRiding)}");
            if (d1 < 3.0f) Fail($"araba tek kişiyle sürülmedi ({d1:F1} m)"); else Ok($"ARABA SÜRÜLDÜ (tek kişi, W) {d1:F1} m");
            if (other.IsSeated) Ok("binen araba giderken koltukta kaldı");
            yield return Shot("cart_rider");
            // [BLOK1] itme bitince araba birkaç metre süzülüp host'u sap menzilinden (2.6 m) çıkarabiliyor → sapı yeniden tut
            for (float tw = 0f; tw < 40f && cart.PusherCount < 2; tw += 0.25f)
            {
                if (cart.PusherOf(0) != Me.OwnerClientId) { Log("host sapı bıraktı (araba süzüldü), yeniden tutuyor"); yield return GrabCartHandle(cart, 0); }
                yield return new WaitForSeconds(0.25f);
            }
            if (cart.PusherCount < 2) { Fail("istemci ikinci sapı tutmadı"); yield break; }
            Vector3 s2 = cart.transform.position;
            yield return PushCart(cart, 2.5f);
            float d2 = FenerUtil.Flat(cart.transform.position - s2).magnitude;
            // [v0.15.4] iki kişi hedef 4.25 m/sn (+%25); istemci W'ye birkaç kare geç basabilir → pay %5
            if (d2 > d1 * 1.05f && d2 > 3.0f) Ok($"ARABA SÜRÜLDÜ (iki kişi, W) {d2:F1} m (tek kişi {d1:F1} m)"); else Fail($"iki kişi sürüş hızlı değil ({d2:F1} m, tek {d1:F1} m)");
            yield return Shot("cart_two");
            yield return WaitFor(() => cart.PusherCount == 0, 6f); // istemci bırakır, host da bırakır
            if (cart.PusherOf(0) == Me.OwnerClientId) { for (int i = 0; i < 8; i++) { Look(cart.transform.TransformPoint(new Vector3(-0.4f, 0.8f, -1.45f))); yield return null; } yield return Tap(Key.E); }
            yield return CartBarrelPlaceTest(cart, gp);
        }

        /// <summary>[v0.15.2] "varili arabaya E ile koy → araba ve varil fırladı" regresyonu: sunucuda varil tutulur, PlaceAssist ile
        /// kasaya yerleştirilir; 2 sn boyunca araba/varil hızı düşük kalmalı, araba devrilmemeli, varil kasada kalmalı.</summary>
        IEnumerator CartBarrelPlaceTest(HandCart cart, GameplayPrefabs gp)
        {
            Step("7d2 host: varil [E] ile yük arabasına yerleştirilir (fırlama regresyonu)");
            if (cart == null || !cart.IsSpawned || gp == null || gp.fuelBarrel == null) { Fail("varil-araba testi kurulamadı"); yield break; }
            if (cart.IsTipped) { cart.RightServer(); yield return new WaitForSeconds(0.5f); }
            if (Me.Carry.IsCarrying) Me.Carry.ReleaseServer(Vector3.zero);
            // host'u arabanın yanına al, varili önüne doğur ve tut
            Vector3 side = cart.transform.TransformPoint(new Vector3(-1.6f, 0f, 0.05f));
            yield return WalkTo(side, 0.4f, 8f, false, "arabanın yanı (varil)");
            Vector3 toCart = FenerUtil.Flat(cart.transform.position - Me.transform.position);
            if (toCart.sqrMagnitude < 0.01f) toCart = Vector3.forward;
            Me.Look.SetYaw(Mathf.Atan2(toCart.x, toCart.z) * Mathf.Rad2Deg);
            var bno = SpawnDirector.SpawnNetworkPrefab(gp.fuelBarrel, Me.transform.position + toCart.normalized * 0.9f + Vector3.up * 0.6f, Quaternion.identity);
            var barrel = bno != null ? bno.GetComponent<Grabbable>() : null;
            if (barrel == null) { Fail("varil-araba testi: varil doğurulamadı"); yield break; }
            yield return new WaitForSeconds(0.4f);
            if (!Me.Carry.GrabServer(barrel)) { Fail("varil-araba testi: varil tutulamadı"); bno.Despawn(true); yield break; }
            yield return new WaitForSeconds(0.6f);
            bool placed = PlaceAssist.ExecuteServer(Me, barrel, PlaceKind.HandCart, cart.NetworkObject);
            if (!placed) { Fail($"varil-araba testi: PlaceAssist reddetti (mesafe {FenerUtil.Flat(cart.transform.position - Me.transform.position).magnitude:F1} m)"); if (Me.Carry.IsCarrying) Me.Carry.ReleaseServer(Vector3.zero); if (bno.IsSpawned) bno.Despawn(true); yield break; }
            float maxCart = 0f, maxBarrel = 0f, maxAng = 0f; bool tipped = false;
            for (float t = 0f; t < 2.4f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                if (cart == null || barrel == null) break;
                maxCart = Mathf.Max(maxCart, cart.Body.linearVelocity.magnitude);
                maxAng = Mathf.Max(maxAng, cart.Body.angularVelocity.magnitude);
                if (!barrel.IsBeingPlaced && !barrel.Body.isKinematic) maxBarrel = Mathf.Max(maxBarrel, (barrel.Body.linearVelocity - cart.Body.linearVelocity).magnitude);
                tipped |= cart.IsTipped;
            }
            Vector3 l = cart != null && barrel != null ? cart.transform.InverseTransformPoint(barrel.Body.worldCenterOfMass) : Vector3.one * 99f;
            bool inBed = Mathf.Abs(l.x) < 0.65f && Mathf.Abs(l.z) < 0.85f && l.y > 0.4f && l.y < 2f;
            Log($"varil-araba: araba en çok {maxCart:F2} m/sn, açısal {maxAng:F2} rad/sn, varil (arabaya göre) {maxBarrel:F2} m/sn, devrik={tipped}, varil yerel {l}");
            yield return Shot("cart_barrel");
            if (!tipped && maxCart < 2.5f && maxBarrel < 3f && maxAng < 3f && inBed) Ok($"VARİL ARABAYA YERLEŞTİ: fırlama yok (araba ≤{maxCart:F1} m/sn, varil ≤{maxBarrel:F1} m/sn)");
            else Fail($"varil arabaya konunca fırladı/devrildi: araba {maxCart:F1} m/sn, açısal {maxAng:F1}, varil {maxBarrel:F1} m/sn, devrik={tipped}, kasada={inBed}");
            if (barrel != null && barrel.IsSpawned) bno.Despawn(true);
        }

        IEnumerator CartTestClient()
        {
            Step("4d istemci: yük arabasına bin, sonra ikinci sapı tut");
            HandCart cart = null;
            yield return WaitFor(() => (cart = NearestCart(TestCartPos)) != null, 25f);
            if (cart == null) { Fail("istemci: test arabası görülmedi"); yield break; }
            yield return new WaitForSeconds(1.5f); // otursun
            for (int attempt = 0; attempt < 3 && !Me.IsSeated; attempt++)
            {
                yield return WalkTo(cart.transform.TransformPoint(new Vector3(1.4f, 0f, 0.1f)), 0.3f, 10f, false, "arabanın yanı");
                for (int i = 0; i < 10; i++) { Look(cart.transform.TransformPoint(new Vector3(0f, 0.7f, 0.1f))); yield return null; }
                Log($"araba binme ipucu: '{Me.Interactor.CurrentPrompt}'");
                yield return Tap(Key.E);
                yield return WaitFor(() => Me.IsSeated, 2f);
            }
            if (!Me.IsSeated) { Fail("istemci: arabaya binemedi"); yield break; }
            Ok($"istemci: ARABAYA BİNDİ (koltuk {Me.SeatId})");
            Vector3 s = cart.transform.position;
            yield return WaitFor(() => FenerUtil.Flat(cart.transform.position - s).magnitude > 1.2f, 30f);
            var seat = SeatPoint.Get(Me.SeatId);
            float off = seat != null ? Vector3.Distance(Me.transform.position, seat.FeetPosition) : -1f;
            if (Me.IsSeated && off >= 0f && off < 0.4f) Ok($"istemci: araba giderken koltukta ({off:F2} m)"); else Fail($"istemci: arabada kalamadı (oturuyor={Me.IsSeated}, uzaklık {off:F2})");
            yield return Shot("cart_ride_view");
            yield return new WaitForSeconds(6f); // [BLOK1] host tek kişi itmeyi bitirsin (host sapı bırakmaz)
            yield return WaitFor(() => cart.PusherOf(0) != ulong.MaxValue, 10f);
            SetKeys(Key.W); yield return WaitFor(() => !Me.IsSeated, 2f); Release();
            yield return GrabCartHandle(cart, 1);
            yield return PushCart(cart, 3.2f); // [v0.15.4] W ile sürer (host 2.5 sn ölçer)
            for (int i = 0; i < 8; i++) { Look(cart.transform.TransformPoint(new Vector3(0.4f, 0.8f, -1.45f))); yield return null; }
            if (cart.PusherOf(1) == Me.OwnerClientId) yield return Tap(Key.E);
        }

        // ================================================================== [TELGRAF+OMUZ] telgraf + omuz testleri
        static bool FindActiveTelegram(TelegramType ty, out TelegramState t)
        {
            t = default; var td = TelegramDirector.Instance; if (td == null) return false;
            for (int i = 0; i < td.Count; i++) { var s = td.Get(i); if (s.IsActive && s.Type == ty) { t = s; return true; } }
            return false;
        }

        static TelegramStatus TelegramStatusOf(byte uid)
        {
            var td = TelegramDirector.Instance; if (td == null) return TelegramStatus.Failed;
            for (int i = 0; i < td.Count; i++) { var s = td.Get(i); if (s.uid == uid) return s.Status; }
            return TelegramStatus.Failed;
        }

        IEnumerator WinchTelegramTest(bool host)
        {
            var td = TelegramDirector.Instance; var nm = NightManager.Instance;
            if (td == null) { Fail("TelegramDirector yok"); yield break; }
            if (host && !FindActiveTelegram(TelegramType.WellBucket, out _))
                Log("test: Kuyu Kovası telgrafı yayınlandı → " + td.IssueServer(TelegramType.WellBucket));
            yield return WaitFor(() => FindActiveTelegram(TelegramType.WellBucket, out _), 150f); // [M2] host önce istasyon + 2 mancınık adımı (~45 sn) + [M3] bodrum/kaya (~25 sn) + [M3] vinç/zipline (~30 sn) koşar
            if (!FindActiveTelegram(TelegramType.WellBucket, out var tel)) { Fail("Kuyu Kovası telgrafı görülmedi"); yield break; }
            byte uid = tel.uid;
            Ok($"TELGRAF alındı: {TelegramDirector.NameText(tel)} — şerit '{TelegramDirector.StripText(tel)}', not '{td.ObjectiveText(tel)}', ödül {tel.reward}");
            yield return new WaitForSeconds(0.6f);
            bool inNote = false; foreach (var o in ObjectiveTracker.Current) if (o.id == "tg_" + uid) inNote = true;
            if (inNote) Ok("telgraf görev notunda (geri sayımlı)"); else Fail("telgraf görev notunda yok");
            yield return Shot("telegram_strip");
            int before = nm.NightEarnings;
            Vector3 w = IslandAnchors.Well;
            Vector3 stand = w + (host ? new Vector3(-1.3f, 0f, -1.3f) : new Vector3(1.3f, 0f, 1.3f));
            yield return Go(stand, 0.4f, 70f, true, "kuyuya");
            if (Vector3.Distance(FenerUtil.Flat(Me.transform.position), FenerUtil.Flat(stand)) > 1.2f) yield return WalkTo(stand, 0.4f, 8f, false, "kuyuya (düz)");
            // [QA 0.15.1] telgraf olay yönetmeninden erken (host istasyon/mancınık/bodrum adımlarındayken) gelebilir: istemci kuyuya
            // ~60 sn önce varıp 50 sn'lik çevirme süresini tek başına tüketiyordu. İki el gerekir → ortak kuyunun başına gelene dek bekle.
            yield return WaitFor(() => { var o = OtherPlayer(); return o != null && !o.IsGhost && Vector3.Distance(FenerUtil.Flat(o.transform.position), FenerUtil.Flat(w)) < 3.5f; }, 180f);
            { var o = OtherPlayer(); Log($"çıkrık: ortak kuyuda {(o != null && Vector3.Distance(FenerUtil.Flat(o.transform.position), FenerUtil.Flat(w)) < 3.5f)}"); }
            if (TelegramStatusOf(uid) != TelegramStatus.Active)
            {
                // beklerken süresi dolduysa (doğal telgraf) host yenisini yayınlar; iki taraf da yeni uid'e geçer
                if (host && !FindActiveTelegram(TelegramType.WellBucket, out _)) Log("test: Kuyu Kovası telgrafı süresi doldu → yeniden yayınlandı " + td.IssueServer(TelegramType.WellBucket));
                yield return WaitFor(() => FindActiveTelegram(TelegramType.WellBucket, out _), 10f);
                if (FindActiveTelegram(TelegramType.WellBucket, out var tel2)) uid = tel2.uid;
            }
            for (int i = 0; i < 10; i++) { Look(w + Vector3.up * 1.2f); yield return null; }
            Log($"çıkrık ipucu: '{Me.Interactor.CurrentPrompt}'");
            yield return HoldE(w + Vector3.up * 1.2f, () => TelegramStatusOf(uid) != TelegramStatus.Active, 50f);
            var st = TelegramStatusOf(uid);
            if (st == TelegramStatus.Done) Ok($"TELGRAF TAMAM: kova çıktı (kazanç {before} → {nm.NightEarnings}, telgraf {td.DoneCount}/{td.IssuedCount})");
            else Fail("Kuyu Kovası telgrafı tamamlanmadı: " + st);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("telegram_done");
        }

        IEnumerator BashTestHost()
        {
            Step("7c host: koşarak omuz at (istemciye)");
            var other = OtherPlayer();
            if (other == null || other.Ragdoll == null) { Fail("omuz: istemci yok"); yield break; }
            Me.Inventory.Select(-1);
            if (Me.Carry.IsCarrying) Me.Carry.RequestDrop();
            yield return new WaitForSeconds(4f); // istemci açığa çekilsin
            bool hit = false;
            for (int attempt = 0; attempt < 4 && !hit && other != null; attempt++)
            {
                yield return WaitFor(() => !Me.Ragdoll.IsDown, 5f);
                Vector3 op = other.transform.position;
                // kuyuya göre teğet doğrultudan yaklaş (koşu yolu kuyunun içinden geçmesin)
                Vector3 radial = FenerUtil.Flat(op - IslandAnchors.Well); if (radial.sqrMagnitude < 0.01f) radial = Vector3.forward; radial.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, radial);
                yield return WalkTo(op + side * 7f + radial * 0.5f, 0.6f, 10f);
                yield return new WaitForSeconds(attempt == 0 ? 0.3f : 2f);
                yield return WaitFor(() => Me.Stamina01 > 0.7f && Me.Inventory.BashReady, 8f);
                float t = 0f; bool swung = false;
                while (t < 5f)
                {
                    Vector3 d = FenerUtil.Flat(other.transform.position - Me.transform.position);
                    Me.Look.SetYaw(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); Me.Look.SetPitch(5f);
                    SetKeys(Key.W, Key.LeftShift);
                    if (d.magnitude < 1.6f && Me.IsSprinting) { yield return ClickLeft(); swung = true; break; }
                    t += Time.deltaTime; yield return null;
                }
                yield return WaitFor(() => other == null || other.Ragdoll.IsDown, 1.5f);
                Release();
                hit = other != null && other.Ragdoll.IsDown;
                Log($"omuz denemesi {attempt}: vuruldu={swung}, isabet={hit}, ben yerde={Me.Ragdoll.IsDown}, stamina {Me.Stamina01:P0}");
            }
            if (!hit) { Fail("omuz isabet etmedi (4 deneme)"); yield break; }
            Ok("OMUZ: istemci yere serildi (host görüyor)");
            yield return new WaitForSeconds(0.4f);
            Look(other.transform.position + Vector3.up * 0.8f);
            yield return Shot("bash_hit");
            yield return WaitFor(() => other == null || !other.Ragdoll.IsDown, 8f);
            if (other != null && !other.Ragdoll.IsDown) Ok("istemci ayağa kalktı (host görüyor)"); else Fail("istemci yerden kalkmadı");
            yield return WaitFor(() => !Me.Ragdoll.IsDown, 5f);
        }

        IEnumerator BashTestClient()
        {
            Step("4c istemci: omuz bekleniyor (yerinde)");
            Me.Inventory.Select(-1);
            // kuyudan açıkta bir yere çekil (host teğet doğrultuda koşup gelecek)
            yield return WalkTo(IslandAnchors.Well + new Vector3(4.2f, 0f, 4.2f), 0.5f, 8f, false, "omuz yeri");
            Release();
            float t = 0f;
            while (t < 75f && !Me.Ragdoll.IsDown) { t += Time.deltaTime; yield return null; }
            if (!Me.Ragdoll.IsDown) { Fail("istemci: omuz gelmedi (75 sn)"); yield break; }
            Ok("istemci: OMUZLA yere serildi");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("bashed_stars");
            yield return WaitFor(() => !Me.Ragdoll.IsDown, 8f);
            if (Me.Ragdoll.IsDown) Fail("istemci: yerden kalkamadı"); else Ok("istemci: AYAĞA KALKTI");
        }

        // ================================================================== [LEFTOVERS] bank/sandalye + fotoğraf modu
        static BenchSeat NearestFreeSeat(Vector3 from, float maxDist)
        {
            BenchSeat best = null; float bd = maxDist;
            foreach (var bs in FindObjectsByType<BenchSeat>(FindObjectsSortMode.None))
            {
                if (bs == null || !bs.name.StartsWith("Bench") || !bs.CanInteract(Me)) continue; // sandalyeler masanın önünde: bank
                float d = Vector3.Distance(from, bs.transform.position);
                if (d < bd) { bd = d; best = bs; }
            }
            return best;
        }

        /// <summary>Oturur, etrafa bakar, P ile fotoğraf çeker (PNG Resimler\Beacon Keepers'ta olmalı), W ile kalkar.</summary>
        IEnumerator SeatAndPhotoTest()
        {
            Step("oturma + fotoğraf testi");
            var bench = NearestFreeSeat(Me.transform.position, 40f);
            if (bench == null) { Fail("yakında boş bank/sandalye yok (40 m)"); yield break; }
            Vector3 bp = bench.transform.position;
            Vector3 front = -bench.transform.forward; front.y = 0f; if (front.sqrMagnitude < 0.01f) front = Vector3.forward; front.Normalize();
            // kulübe içindeysek önce kapıdan çık (veranda korkuluğu NavMesh yolunu kısmi bırakıyordu)
            if (Vector3.Distance(Me.transform.position, IslandAnchors.CabinInterior) < 5.5f)
            {
                yield return OpenDoorE(HingedDoor.CabinDoor, "kulübe (oturak)");
                yield return WalkPath(new[] { IslandAnchors.CabinDoor + Vector3.forward * 1.2f, IslandAnchors.CabinDoor, IslandAnchors.CabinDoor + new Vector3(0f, 0f, -2.2f) }, 0.6f, false, "kapı (oturak)");
            }
            yield return Go(bp + front * 1.1f, 0.35f, 25f, false, "oturağa (" + bench.name + ")");
            if (Vector3.Distance(FenerUtil.Flat(Me.transform.position), FenerUtil.Flat(bp + front * 1.1f)) > 1.2f)
                yield return WalkTo(bp + front * 1.1f, 0.35f, 10f, false, "oturağa (düz)");
            for (int i = 0; i < 10; i++) { Look(bp + Vector3.up * 0.45f); yield return null; }
            Log($"oturak ipucu: '{Me.Interactor.CurrentPrompt}'");
            yield return Tap(Key.E);
            yield return WaitFor(() => Me.IsSeated, 3f);
            if (!Me.IsSeated) { Fail("oturulamadı: " + bench.name); yield break; }
            Ok($"OTURDU: {bench.name} koltuk {Me.SeatId}, göz yüksekliği {Me.EyeHeight:F2}");
            // etrafa bak (oturduğu yerden kalkmamalı)
            float yaw0 = Me.Look != null ? Me.transform.eulerAngles.y : 0f;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                Me.Look.SetYaw(yaw0 + Mathf.Sin(t * 2.4f) * 70f); Me.Look.SetPitch(Mathf.Sin(t * 1.7f) * 20f);
                yield return null;
            }
            if (!Me.IsSeated) Fail("etrafa bakarken kalktı");
            yield return Shot("seated");
            // fotoğraf (P)
            string dir = Fener.UI.PhotoMode.Folder;
            System.DateTime since = System.DateTime.Now.AddSeconds(-1);
            int before = System.IO.Directory.Exists(dir) ? System.IO.Directory.GetFiles(dir, Fener.UI.PhotoMode.FilePrefix + "*.png").Length : 0;
            // [LEFTOVERS] özçekim: P aç → kısa poz (Z el sallama) → P çek → Esc çık
            yield return Tap(Key.P);
            yield return new WaitForSeconds(0.5f);
            bool selfie = Fener.UI.PhotoMode.SelfieActive;
            if (selfie) Ok("ÖZÇEKİM modu açıldı"); else Fail("özçekim modu açılmadı");
            yield return Tap(Key.Z);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("selfie_view");
            yield return Tap(Key.P);
            string found = null;
            for (float t = 0f; t < 6f && found == null; t += Time.unscaledDeltaTime)
            {
                if (System.IO.Directory.Exists(dir))
                    foreach (var f in System.IO.Directory.GetFiles(dir, Fener.UI.PhotoMode.FilePrefix + "*.png"))
                        if (System.IO.File.GetLastWriteTime(f) >= since && new System.IO.FileInfo(f).Length > 1000) { found = f; break; }
                yield return null;
            }
            if (found != null) Ok($"FOTOĞRAF kaydedildi: {found} ({new System.IO.FileInfo(found).Length / 1024} KB, önce {before} dosya)");
            else Fail("fotoğraf PNG'si oluşmadı: " + dir);
            yield return new WaitForSeconds(0.6f);
            yield return Tap(Key.Escape);
            yield return new WaitForSeconds(0.4f);
            if (Fener.UI.PhotoMode.SelfieActive) Fail("Esc özçekimden çıkarmadı"); else Ok("özçekimden Esc ile çıkıldı (mola açılmadı: " + !InputBlocker.IsBlocked + ")");
            if (InputBlocker.IsBlocked) yield return Tap(Key.Escape);
            yield return new WaitForSeconds(0.4f);
            // kalk (W)
            SetKeys(Key.W);
            yield return WaitFor(() => !Me.IsSeated, 2f);
            Release();
            if (Me.IsSeated) Fail("W ile kalkılamadı"); else Ok($"KALKTI → {Me.transform.position}");
            yield return WalkTo(bp + front * 1.6f + bench.transform.right * 2.6f, 0.5f, 5f); // önü boşalt (diğer oyuncu otursun)
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>Diğer oyuncunun oturduğunu (ağ SeatId + konum + görsel çökme) gözler.</summary>
        IEnumerator WatchOtherSit(float timeout)
        {
            var other = OtherPlayer();
            if (other == null) { Fail("oturanı gözleme: diğer oyuncu yok"); yield break; }
            yield return WaitFor(() => other == null || other.IsSeated, timeout);
            if (other == null || !other.IsSeated) { Fail("diğer oyuncunun oturduğu görülmedi"); yield break; }
            yield return new WaitForSeconds(0.8f);
            var seat = SeatPoint.Get(other.SeatId);
            var vis = other.transform.Find("Visual");
            float dist = seat != null ? Vector3.Distance(FenerUtil.Flat(seat.FeetPosition), FenerUtil.Flat(other.transform.position)) : -1f;
            float drop = vis != null ? vis.localPosition.y : 0f;
            Log($"diğeri oturuyor: koltuk {other.SeatId}, koltuğa uzaklık {dist:F2} m, görsel y {drop:F2}");
            if (seat == null || dist > 0.6f || drop < 0.15f) Fail($"diğer oyuncu oturmuş görünmüyor (uzaklık {dist:F2}, görsel {drop:F2})");
            else Ok("diğer oyuncu OTURMUŞ görünüyor");
            Look(other.transform.position + Vector3.up * 0.9f);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("other_seated");
            yield return WaitFor(() => other == null || !other.IsSeated, 30f);
        }

        bool m_FuelRose;
        IEnumerator WatchFuelRise(NightManager nm)
        {
            float low = nm.Fuel;
            while (nm != null && nm.IsNight)
            {
                if (!m_FuelRose && nm.Fuel > low + 2f) { m_FuelRose = true; Log($"yakıt artışı görüldü: {low:F1} → {nm.Fuel:F1}"); }
                low = Mathf.Min(low, nm.Fuel);
                // uzun test sırasında fener sönmesin (test kancası; dökme ölçümünden sonra)
                if (m_FuelRose && nm.Fuel < nm.MaxFuel * 0.25f) { nm.DebugSetFuelServer(nm.MaxFuel * 0.6f); Log("test: yakıt %60'a tamamlandı"); }
                yield return null;
            }
        }

        /// <summary>İki kişilik taşıma. side: -1 host (solda), +1 istemci (sağda).</summary>
        IEnumerator TwoPersonCarry(Grabbable barrel, int side)
        {
            if (barrel == null) { Fail("varil yok"); yield break; }
            Vector3 bp = barrel.transform.position;
            Vector3 toGoal = BarrelGoal - bp; toGoal.y = 0f; toGoal.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, toGoal);
            Vector3 stand = bp + right * (1.1f * side) - toGoal * 0.3f;
            yield return Go(stand, 0.35f, 25f, false, "varilin yanına");
            yield return GrabTarget(barrel);
            Step($"varil tutuldu, ikinci kişi bekleniyor (tutan {barrel.HolderCount})");
            yield return WaitFor(() => barrel == null || !barrel.IsSpawned || barrel.IsLifted, 30f);
            if (barrel == null || !barrel.IsSpawned || !barrel.IsLifted) { Fail("varil iki kişiyle kalkmadı"); if (Me.Carry.IsCarrying) Me.Carry.RequestDrop(); yield break; }
            Ok("VARİL iki kişiyle kalktı");
            yield return new WaitForSeconds(0.8f);
            yield return Shot("two_person_carry");
            Vector3 goal = BarrelGoal + right * (1.1f * side);
            float lifted = 0f, total = 0f, start = barrel.transform.position.z;
            float tt = 0f;
            while (tt < 14f && Me != null)
            {
                Vector3 d = goal - Me.transform.position; d.y = 0f;
                if (d.magnitude < 0.5f) break;
                Me.Look.SetYaw(Mathf.Atan2(toGoal.x, toGoal.z) * Mathf.Rad2Deg); Me.Look.SetPitch(15f);
                // hedefe doğru yan adımlarla düzelt
                float lateral = Vector3.Dot(d, right);
                if (Mathf.Abs(lateral) > 0.4f) SetKeys(Key.W, lateral > 0 ? Key.D : Key.A); else SetKeys(Key.W);
                total += Time.deltaTime; if (barrel != null && barrel.IsLifted) lifted += Time.deltaTime;
                tt += Time.deltaTime;
                yield return null;
            }
            Release();
            float moved = barrel != null ? Mathf.Abs(barrel.transform.position.z - start) : 0f;
            Log($"varil taşındı: {moved:F1} m, {total:F1} sn'nin {lifted:F1} sn'si havada, şu an tutan {(barrel != null ? barrel.HolderCount : 0)}");
            if (moved < 2f) Fail($"varil taşınamadı ({moved:F1} m)"); else Ok($"İKİ KİŞİLİK TAŞIMA {moved:F1} m");
            yield return new WaitForSeconds(0.5f);
            if (Me.Carry.IsCarrying) Me.Carry.RequestDrop();
            yield return new WaitForSeconds(1f);
        }

        // ================================================================== İSTEMCİ
        IEnumerator FullClient()
        {
            var nm = NightManager.Instance;
            yield return new WaitForSeconds(1.5f);
            yield return SkyCheck("hub"); // [LEFTOVERS] gökyüzü yazısı (istemci katılış perdesi)
            CheckCabinLocked("istemci", "çandan önce");
            Step("1 istemci: hazır (Vardiya Çanı / pano)");
            yield return RingShiftBell();
            yield return new WaitForSeconds(0.5f);
            Log($"hazır mıyım: {nm.IsReady(Me.OwnerClientId)}");
            yield return WalkTo(IslandAnchors.CabinInterior + new Vector3(-2.5f, 0f, 1.5f), 0.6f, 6f, false, "çandan uzaklaş");
            yield return WaitFor(() => nm.IsNight, 60f);
            if (!nm.IsNight) { Fail("istemci: gece başlamadı"); yield break; }
            Ok("istemci: gece başladı");
            yield return CheckCabinOpenedAtNight("istemci");
            yield return OpenDoorE(HingedDoor.CabinDoor, "kulübe");
            StartCoroutine(CheckMailArc("istemci")); // [M1] paralel (varil adımını geciktirmesin)

            Step("2 istemci: iki kişilik varil");
            yield return WalkPath(new[] { IslandAnchors.CabinDoor + Vector3.forward * 1.2f, IslandAnchors.CabinDoor, IslandAnchors.CabinDoor + new Vector3(1.2f, 0f, -1.6f) }, 0.6f, false, "kapı (gök)");
            yield return SkyCheck("night");
            yield return WalkPath(new[] { IslandAnchors.CabinDoor + Vector3.forward * 1.2f, IslandAnchors.CabinDoor, IslandAnchors.CabinDoor + new Vector3(1.2f, 0f, -1.6f) }, 0.6f, false, "kapı");
            Grabbable barrel = null;
            float t = 0f; while (barrel == null && t < 30f) { barrel = FindBarrel(BarrelSpawn, 6f); t += Time.deltaTime; yield return null; }
            if (barrel == null) Fail("istemci: varil görülmedi");
            else
            {
                // host önce tutsun
                yield return WaitFor(() => barrel.HolderCount >= 1, 25f);
                yield return TwoPersonCarry(barrel, +1);
            }

            Step("3 istemci: yakıt bidonu al, fenere taşı, dök");
            FuelContainer can = NearestFuel(Me.transform.position, 150f);
            if (can == null) Fail("istemci: bidon yok (150 m)");
            else
            {
                Log($"bidon hedefi: {can.name} @ {can.transform.position} ({can.Fuel:F0} yakıt)");
                yield return Go(can.transform.position, 1.4f, 60f, true, "bidona");
                yield return GrabTarget(can.GetComponent<Grabbable>());
                yield return Go(IslandAnchors.FuelIntakePos + new Vector3(2.5f, 0f, 0f), 2.0f, 100f, true, "fenere");
                if (!Me.Carry.IsCarrying) Fail("istemci: bidon yolda elden düştü (koşu)");
                yield return Shot("at_lighthouse");
                yield return PourFuel();
            }

            Step("4 istemci: boru arızası bekleniyor");
            Breakdown leak = null;
            t = 0f; while (t < 300f) { leak = Breakdown.Find(BreakdownType.PipeLeak); if (leak != null && leak.IsActive) break; t += Time.deltaTime; yield return null; }
            if (leak == null || !leak.IsActive) Fail("istemci: boru arızası görülmedi");
            else
            {
                Ok("istemci: arıza görüldü: " + leak.ObjectiveText);
                Vector3 lp = leak.transform.position;
                Vector3 outward = lp - IslandAnchors.LighthouseBase; outward.y = 0f; outward.Normalize();
                yield return Go(lp + outward * 1.5f, 0.4f, 25f, false, "boruya");
                Log($"boru ipucu: '{Me.Interactor.CurrentPrompt}'");
                yield return Shot("repairing");
                yield return HoldE(lp + Vector3.up * 0.6f, () => !leak.IsActive, 40f);
                if (leak.IsActive) Fail($"istemci: tamir bitmedi (ilerleme {leak.Progress01:P0})"); else Ok("istemci: BORU TAMİR edildi");
            }

            // [TELGRAF+OMUZ]
            Step("4b istemci: telgraf — Kuyu Kovası (iki kişi çıkrık)");
            yield return WinchTelegramTest(false);
            yield return BashTestClient();
            yield return CartTestClient();

            Step("5 istemci: bayıltılma bekleniyor (host lamba odasında)");
            yield return WaitFor(() => Me.IsGhost, 240f);
            if (!Me.IsGhost) { Fail("istemci: hayalet olmadı"); }
            else
            {
                Ok("istemci: HAYALET oldu");
                yield return new WaitForSeconds(1.5f);
                yield return Shot("ghost_view");
                Step("6 istemci: hayalet lamba odasına uçuyor");
                yield return GhostFlyToLampRoom();
                yield return WaitFor(() => !Me.IsGhost, 40f);
                if (Me.IsGhost) Fail("istemci: dirilmedi");
                else
                {
                    Ok("istemci: DİRİLDİ"); yield return new WaitForSeconds(1f); yield return Shot("revived_view");
                    // [LEFTOVERS] diriltme noktası merdiven ağzının yanında: host'un inişini kapatmamak için kenara çekil
                    // lamba odasının halka geçidi ~1 m: iki kişi karşılıklı geçemiyor → dirilen önce merdivenden iner (host arkadan gelir)
                    yield return DescendTower();
                }
            }

            Step("7 istemci: şafak / sonuç bekleniyor");
            yield return WaitFor(() => nm.Phase == GamePhase.Results || nm.Phase == GamePhase.GameOver, m_FastNight ? 600f : 900f); // [POSTA] host posta gemilerini de bekler ([QA 0.15.1] final: 3 gemi + düdük/fırtına adımları)
            if (nm.Phase == GamePhase.Results)
            {
                yield return new WaitForSeconds(2.5f);
                Ok("istemci: sonuç ekranı");
                if (NightManager.HasLastResult) { var rd = NightManager.LastResult; if (rd.mailState == (byte)MailState.Passed) Ok("istemci: raporda 'Posta gemisi: geçti'"); else Fail("istemci: raporda posta gemisi geçmedi (" + (MailState)rd.mailState + ")"); }
                yield return Shot("results");
                yield return WaitFor(() => nm.Phase == GamePhase.Hub, 40f);
                if (nm.Phase == GamePhase.Hub)
                {
                    Ok("istemci: kulübeye dönüldü");
                    yield return WaitFor(() => HingedDoor.CabinDoor == null || !HingedDoor.CabinDoor.IsOpen, 2f);
                    CheckCabinLocked("istemci", "şafaktan sonra");
                    yield return new WaitForSeconds(3f); yield return Shot("hub_after_night");
                    Step("7b istemci: host'un oturuşunu gözle, sonra bank + fotoğraf");
                    yield return WatchOtherSit(90f);
                    yield return SeatAndPhotoTest();
                }
                else Fail("istemci: kulübeye dönülmedi");
            }
            else Fail("istemci: sonuç evresi görülmedi: " + nm.Phase);

            Step("8 istemci: host'un çıkması bekleniyor");
            string notice = null;
            t = 0f;
            while (t < 150f && NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
            { t += Time.deltaTime; yield return null; }
            t = 0f;
            while (t < 12f) { if (!string.IsNullOrEmpty(ConnectionManager.PendingMenuMessage)) notice = ConnectionManager.PendingMenuMessage; if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu" && t > 5f) break; t += Time.unscaledDeltaTime; yield return null; }
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Log($"istemci: bağlantı {(ConnectionManager.Instance != null ? ConnectionManager.Instance.State.ToString() : "-")}, sahne {scene}, bildiri '{notice ?? ConnectionManager.PendingMenuMessage}', durum '{ConnectionManager.Instance?.LastStatus}'");
            if (scene != "MainMenu") Fail("istemci: host çıkınca menüye dönülmedi");
            yield return Shot("after_host_left");
        }

        IEnumerator GhostFlyTo(Vector3 target, float stop, float timeout)
        {
            float t = 0f;
            while (t < timeout && Me != null && Me.IsGhost)
            {
                Vector3 d = target - Me.transform.position;
                if (d.magnitude < stop) break;
                Vector3 flat = d; flat.y = 0f;
                Me.Look.SetYaw(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                Me.Look.SetPitch(flat.magnitude > 0.5f ? -Mathf.Atan2(d.y, flat.magnitude) * Mathf.Rad2Deg : 0f);
                if (flat.magnitude <= 0.5f) SetKeys(d.y > 0 ? Key.Space : Key.LeftCtrl);
                else if (d.y > 1.5f && flat.magnitude < 2f) SetKeys(Key.W, Key.Space);
                else SetKeys(Key.W);
                t += Time.deltaTime;
                yield return null;
            }
            Release();
        }

        IEnumerator GhostFlyToLampRoom()
        {
            Vector3 b = IslandAnchors.LighthouseBase;
            float deck = b.y + LighthouseSpec.DeckTop;
            var bell = ReviveBell.Instance;
            // kapı -Z yönünde: korkuluğun dışından yüksel, balkona in, kapıdan gir
            yield return GhostFlyTo(new Vector3(b.x, deck + 2.0f, b.z - 7f), 1.0f, 40f);
            yield return GhostFlyTo(new Vector3(b.x, deck + 0.4f, b.z - 3.8f), 0.6f, 15f);
            yield return GhostFlyTo(new Vector3(b.x, deck + 0.3f, b.z - 1.8f), 0.5f, 10f);
            bool inRoom = bell != null && bell.InRoom(Me.transform.position + Vector3.up * 0.3f);
            Log($"hayalet uçuşu bitti: {Me.transform.position} lamba odasında={inRoom}");
            if (!inRoom && Me.IsGhost)
            {
                Log("UYARI: hayalet kapıdan giremedi → test kancası: lamba odasına ışınlandı");
                Me.TeleportLocal(new Vector3(b.x, deck + 0.3f, b.z - 1.8f), 0f);
            }
            else if (inRoom) Ok("istemci: hayalet uçarak lamba odasına girdi");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ghost_in_lamp_room");
        }

        // ================================================================== bağlantı kopması senaryosu
        IEnumerator DisconnectHost()
        {
            var nm = NightManager.Instance;
            yield return WaitFor(() => nm.AllReady, 30f);
            yield return RingShiftBell();
            yield return new WaitForSeconds(1f);
            if (!nm.IsNight) yield return Tap(Key.E);
            yield return WaitFor(() => nm.IsNight, 10f);
            if (!nm.IsNight) { Fail("gece başlamadı"); yield break; }
            Ok("gece başladı; istemcinin ayrılması bekleniyor");
            yield return WaitFor(() => PlayerController.All.Count < m_ExpectedPlayers, 90f); // [4P QA] ek oyuncular kalır
            if (PlayerController.All.Count >= m_ExpectedPlayers) { Fail("istemci ayrılmadı"); yield break; }
            Ok($"istemci ayrıldı; oyuncu {PlayerController.All.Count}, evre {nm.Phase}");
            int errs = ErrorCount;
            yield return WalkPath(new[] { IslandAnchors.CabinDoor + Vector3.forward * 1.2f, IslandAnchors.CabinDoor, IslandAnchors.CabinDoor + new Vector3(0f, 0f, -2.5f) }, 0.6f, false, "kapı");
            yield return new WaitForSeconds(15f);
            Log($"host ayrılmadan 20 sn sonra: evre {nm.Phase}, gece {nm.IsNight}, yakıt {nm.Fuel:F1}, yeni hata {ErrorCount - errs}");
            if (!nm.IsNight) Fail("host: istemci ayrılınca gece bozuldu");
            else Ok("host istemci kopmasından etkilenmedi");
            yield return Shot("after_client_left");
        }

        // ================================================================== gece ortası katılma senaryosu
        IEnumerator LateJoinHost()
        {
            var nm = NightManager.Instance;
            if (SpawnDirector.Instance != null) SpawnDirector.Instance.AutoSpawnEnemies = false;
            yield return RingShiftBell();
            yield return new WaitForSeconds(1f);
            if (!nm.IsNight) yield return Tap(Key.E);
            yield return WaitFor(() => nm.IsNight, 10f);
            if (!nm.IsNight) { Fail("gece başlamadı"); yield break; }
            Ok("host: gece tek başına başladı; geç katılan bekleniyor");
            yield return WaitFor(() => PlayerController.All.Count >= m_ExpectedPlayers, 90f); // [4P QA] ek oyuncular da gece ortası katılır
            if (PlayerController.All.Count < m_ExpectedPlayers) { Fail("geç katılan gelmedi"); yield break; }
            var other = OtherPlayer();
            yield return WaitFor(() => other != null && other.Inventory != null && other.Inventory.FindTool<Lantern>() != null, 15f);
            bool has = other != null && other.Inventory != null && other.Inventory.FindTool<Lantern>() != null;
            if (has) Ok("GEÇ KATILAN: fener verildi (sunucu)"); else Fail("geç katılana fener verilmedi");
            yield return WaitFor(() => PlayerController.All.Count < m_ExpectedPlayers, 40f);
        }

        /// <summary>[M1] Posta gemisi gece başında ufukta mı, geçiş saati doğru mu (host ve istemci; geç katılan da).</summary>
        IEnumerator CheckMailArc(string who)
        {
            var nm = NightManager.Instance;
            Ship mail = null;
            yield return WaitFor(() => { foreach (var s in Ship.All) if (s != null && s.IsSpawned && s.IsMail && s.PassElapsed > 0f) { mail = s; return true; } return false; }, 15f);
            if (mail == null) { Fail(who + ": posta gemisi gece başında ufukta görünmedi"); yield break; }
            int count = 0; foreach (var s in Ship.All) if (s != null && s.IsMail) count++;
            float expect = GameBalance.Current.GetMailPassFractions(nm.NightIndex).x * nm.NightDuration;
            float distIsland = new Vector2(mail.transform.position.x, mail.transform.position.z).magnitude;
            string clock = NightManager.ClockTextForHour(nm.HourForElapsed(mail.PassElapsed));
            if (Mathf.Abs(mail.PassElapsed - expect) < 2f) Ok($"{who}: POSTA GEMİSİ ufukta ({count} gemi, adaya {distIsland:F0} m), geçiş {clock} = gecenin {mail.PassElapsed:F0}. sn / {nm.NightDuration:F0}, hedef notu '{nm.MailClockText}'");
            else Fail($"{who}: posta gemisi geçiş anı {mail.PassElapsed:F0} sn, beklenen {expect:F0}");
        }

        IEnumerator LateJoinClient()
        {
            var nm = NightManager.Instance;
            Log($"istemci geç katıldı: evre {nm.Phase}");
            if (!nm.IsNight) Fail("istemci katıldığında gece değildi");
            yield return CheckMailArc("istemci (geç katılım)");
            yield return WaitFor(() => Me.Inventory != null && Me.Inventory.FindTool<Lantern>() != null, 15f);
            bool has = Me.Inventory != null && Me.Inventory.FindTool<Lantern>() != null;
            if (has) Ok("istemci: elimde fener var"); else Fail("istemci: fener yok");
            yield return new WaitForSeconds(1f);
            yield return Tap(Key.F);
            yield return new WaitForSeconds(1f);
            yield return Shot("latejoin_lantern");
            yield return new WaitForSeconds(2f);
            ConnectionManager.Instance.LeaveToMenu();
            yield return new WaitForSeconds(4f);
        }

        IEnumerator DisconnectClient()
        {
            var nm = NightManager.Instance;
            yield return new WaitForSeconds(1.5f);
            yield return RingShiftBell();
            yield return WalkTo(IslandAnchors.CabinInterior + new Vector3(-2.5f, 0f, 1.5f), 0.6f, 6f, false, "çandan uzaklaş");
            yield return WaitFor(() => nm.IsNight, 60f);
            if (!nm.IsNight) { Fail("istemci: gece başlamadı"); yield break; }
            yield return new WaitForSeconds(8f);
            Step("istemci gece ortasında ayrılıyor (LeaveToMenu)");
            ConnectionManager.Instance.LeaveToMenu();
            yield return new WaitForSeconds(8f);
            Log($"istemci: sahne {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}, durum {ConnectionManager.Instance?.State}");
            yield return Shot("left_to_menu");
        }
    }
}
