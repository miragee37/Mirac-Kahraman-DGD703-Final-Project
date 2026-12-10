// [v0.15.1] Otomatik test: "-autotest -playground -autotest-scenario playground" (ya da Playground exe'si + "-autotest -autotest-scenario playground").
// Playground'da bütün kurulumlar baştan TAM ÇALIŞIR mı: kurulu + işletme durumu + kontrol tetikleri açık + kulübe kapısı kilitsiz + gece;
// sonra gerçek [E] girdisiyle: elde cepten çekilmiş dal varken mancınık sepetine bin + fırlat, vinç sepetini kaldır, ray arabasına bağlan + W ile sür,
// zipline'a bin (2P'de zipline istemcide). Her kontrol log'a "OK ..." ya da "FAIL: ..." yazar (tools/run-2p-test.ps1 -Scenario playground).
using System.Collections;
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest
    {
        IEnumerator PlaygroundScenario()
        {
            Step($"PG1 [{m_Role}] Playground modu + kurulum durumu");
            yield return WaitFor(() => PlaygroundDirector.Active, 15f);
            if (!PlaygroundDirector.Active) { Fail($"Playground modu açık değil (Playground.IsActive={Playground.IsActive}; exe'ye -playground verildi mi?)"); yield break; }
            Ok("Playground modu AÇIK");
            var sm = StationManager.Instance;
            if (sm == null) { Fail("StationManager yok"); yield break; }
            yield return WaitFor(() => sm.CompletedCount == sm.InstallationCount && sm.InstallationCount > 0, 15f);
            foreach (var inst in sm.Installations)
                if (inst != null) { if (inst.IsComplete) Ok($"kurulu: {inst.Id} ({inst.InstalledCount}/{inst.Total})"); else Fail($"kurulu DEĞİL: {inst.Id} ({inst.InstalledCount}/{inst.Total})"); }
            var nm = NightManager.Instance;
            yield return WaitFor(() => nm != null && nm.IsNight, 15f);
            if (nm != null && nm.IsNight) Ok("gece açık (gece-yalnız kurulumlar çalışır)"); else Fail($"gece başlamadı (evre {(nm != null ? nm.Phase.ToString() : "-")})");
            var door = HingedDoor.CabinDoor;
            if (door == null || !door.Locked) Ok("kulübe kapısı kilitsiz"); else Fail("kulübe kapısı kilitli");
            yield return new WaitForSeconds(1f);
            PlaygroundReadinessChecks();

            bool solo = m_Role == "solo";
            if (m_Role == "client")
            {
                yield return new WaitForSeconds(4f); // host mancınıkla meşgulken
                yield return PgZipline();
                yield return new WaitForSeconds(20f); // host bitirsin
                yield break;
            }
            yield return PgCatapultWithPocketItem();
            yield return PgCatapultPlaceFuel();
            yield return PgChestPlaceValuable(); // [v0.15.5]
            yield return PgCrane();
            yield return PgRailCart();
            yield return PgHandCartDrive(); // [v0.15.4]
            yield return PgSledRide();      // [v0.15.4]
            if (solo) yield return PgZipline();
            else yield return new WaitForSeconds(15f); // istemcinin zipline adımı bitsin
            yield return Finishline();
        }

        void PlaygroundReadinessChecks()
        {
            Step($"PG2 [{m_Role}] işletme durumu + tetikler");
            void Chk(string what, bool ok, string detail) { if (ok) Ok($"hazır: {what} ({detail})"); else Fail($"hazır DEĞİL: {what} ({detail})"); }
            var bc = BarrelCatapult.Instance;
            Chk("mancınık", bc != null && bc.IsComplete && !bc.IsLoaded && !bc.HasRider && !bc.IsFiring, bc != null ? $"kurulu {bc.IsComplete}, dolu {bc.IsLoaded}, binici {bc.HasRider}" : "yok");
            var z = Zipline.Instance;
            Chk("zipline/sapan", z != null && z.IsComplete && z.TrolleyDocked && !z.HasSlingRider, z != null ? $"kurulu {z.IsComplete}, makara tepede {z.TrolleyDocked}" : "yok");
            var cr = TowerCrane.Instance;
            Chk("vinç", cr != null && cr.IsComplete && cr.RopeState == TowerCrane.Fray.Ok, cr != null ? $"kurulu {cr.IsComplete}, halat {cr.RopeState}" : "yok");
            var oi = Oiler.Instance;
            Chk("yağlayıcı", oi != null && oi.IsWorking, oi != null ? $"yağ %{Mathf.RoundToInt(oi.Oil01 * 100f)}" : "yok");
            var ah = AutoFogHorn.Instance;
            Chk("oto düdük", ah != null && ah.IsComplete && ah.Tension > 0.5f, ah != null ? $"kurulu {ah.IsComplete}, yay {ah.Tension:F2}" : "yok");
            var gh = GullHorn.Instance;
            Chk("martı düdüğü", gh != null && gh.IsComplete, gh != null ? $"durum {gh.State}" : "yok");
            var gen = Generator.Instance;
            Chk("jeneratör", gen != null && gen.GenInstalled && gen.Fuel01 > 0.5f, gen != null ? $"kurulu {gen.GenInstalled}, yakıt %{Mathf.RoundToInt(gen.Fuel01 * 100f)}, {gen.State}" : "yok");
            var fr = FlareRamp.Instance;
            Chk("fişek rampası", fr != null && fr.IsComplete && fr.Shells > 0, fr != null ? $"fişek {fr.Shells}" : "yok");
            var rc = RailCart.Instance;
            Chk("ray arabası", rc != null && rc.Ready && rc.CurMode == RailCart.Mode.OnRail, rc != null ? $"hazır {rc.Ready}, {rc.CurMode}" : "yok");
            var sl = Sled.Instance;
            Chk("kızak", sl != null && sl.IsComplete && sl.CurMode == Sled.Mode.Docked, sl != null ? $"{sl.CurMode}" : "yok");
            var fd = FuelDepot.Instance;
            Chk("boru hattı", fd != null && fd.PipelineComplete && !PipelineBreak.IsBurst, fd != null ? $"tamam {fd.PipelineComplete}" : "yok");
            CountControls<CatapultControl>("mancınık");
            CountControls<ZiplineControl>("zipline");
            CountControls<CraneControl>("vinç");
            CountControls<OilerControl>("yağlayıcı");
            CountControls<StationControl>("M4 (jeneratör/fişek/ray/kızak/boru)");
        }

        void CountControls<T>(string label) where T : Component
        {
            int total = 0, on = 0;
            foreach (var c in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var col = c.GetComponent<Collider>();
                if (col == null) continue;
                total++;
                if (col.enabled && c.gameObject.activeInHierarchy) on++;
            }
            if (total > 0 && on > 0) Ok($"tetikler açık: {label} {on}/{total}");
            else Fail($"tetik kapalı: {label} {on}/{total}");
        }

        void TeleportMe(Vector3 pos, Vector3 lookAt)
        {
            Vector3 f = FenerUtil.Flat(lookAt - pos); if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer) Me.TeleportServer(pos, Quaternion.LookRotation(f));
            else Me.TeleportLocal(pos, Quaternion.LookRotation(f).eulerAngles.y);
        }

        IEnumerator PgCatapultWithPocketItem()
        {
            Step($"PG3 [{m_Role}] mancınık: elde cepten dal varken [E] sepete otur → fırlat → in");
            var cat = BarrelCatapult.Instance;
            if (cat == null || !cat.IsComplete) { Fail("mancınık kurulu değil"); yield break; }
            // kulübe doğu avlusundaki playground malzemesinden küçük eşya al (cepten ele gelir)
            Grabbable item = null; float bd = 25f;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || !g.IsPocketable || g.GetComponent<FuelContainer>() != null) continue;
                float d = Vector3.Distance(g.transform.position, new Vector3(8f, g.transform.position.y, -70f));
                if (d < bd) { bd = d; item = g; }
            }
            if (item != null)
            {
                TeleportMe(item.transform.position + new Vector3(1.4f, 0.3f, 0f), item.transform.position);
                yield return new WaitForSeconds(1f);
                yield return GrabTarget(item);
            }
            else Log("UYARI: avluda küçük eşya bulunamadı, eli boş deneniyor");
            bool heldBefore = Me.Carry != null && Me.Carry.IsCarrying;
            Vector3 stand = cat.UnboardPosition;
            TeleportMe(stand, cat.SeatPosition);
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < 12; i++) { Look(cat.SeatPosition); yield return null; }
            string prompt = Me.Interactor.CurrentPrompt;
            for (int k = 0; k < 3 && !cat.HasRider; k++) { Look(cat.SeatPosition); yield return Tap(Key.E); yield return WaitFor(() => cat.HasRider, 1.5f); }
            if (cat.HasRider) Ok($"MANCINIK: [E] ile sepete binildi (elde eşya vardı: {heldBefore}, ipucu '{prompt}', şimdi elde {(Me.Carry.IsCarrying ? "eşya VAR" : "boş")})");
            else { Fail($"MANCINIK: [E] ile sepete binilemedi (elde eşya {heldBefore}, ipucu '{prompt}')"); yield break; }
            if (heldBefore && Me.Inventory != null && item != null && Me.Inventory.PocketSlotOf(item) >= 0) Ok("eldeki küçük eşya çantaya döndü");
            else if (heldBefore) Log("UYARI: eldeki eşya çantada görünmüyor (yere düşmüş olabilir)");
            yield return WaitFor(() => CatapultRider.Local != null && CatapultRider.Local.IsSeated, 3f);
            if (Unity.Netcode.NetworkManager.Singleton.IsServer)
            {
                // [0.15.3] tek başına: sepetteyken [E] = ipi kendin çöz (ikinci kişi gerekmez)
                yield return new WaitForSeconds(0.6f);
                yield return Tap(Key.E);
                yield return WaitFor(() => cat.IsFiring || (CatapultRider.Local != null && CatapultRider.Local.InFlight), 2f);
                if (cat.IsFiring || (CatapultRider.Local != null && CatapultRider.Local.InFlight)) Ok("MANCINIK: sepetteyken [E] ile kendini fırlattı (tek başına)");
                else { Fail("MANCINIK: sepetteyken [E] fırlatmadı"); if (!cat.FireServer(Me.OwnerClientId)) { Fail("MANCINIK: ateşlenemedi"); yield break; } }
            }
            else
            {
                Vector3 rel = cat.transform.position; // istemci: ipe bakıp [E] (test kancası yok)
                for (int i = 0; i < 6; i++) { Look(rel); yield return null; }
                yield return Tap(Key.E);
            }
            yield return WaitFor(() => CatapultRider.Local != null && CatapultRider.Local.InFlight, 4f);
            if (CatapultRider.Local != null && CatapultRider.Local.InFlight) Ok("MANCINIK: oyuncu fırlatıldı"); else { Fail("MANCINIK: fırlatılmadı"); yield break; }
            yield return Shot("pg_catapult_flight");
            yield return WaitFor(() => CatapultRider.Local == null || !CatapultRider.Local.InFlight, 15f);
            yield return new WaitForSeconds(3f);
            if (!cat.HasRider && (CatapultRider.Local == null || !CatapultRider.Local.InFlight)) Ok($"MANCINIK: indi @ {Me.transform.position}");
            else Fail("MANCINIK: uçuş bitmedi");
        }

        // [0.15.3] publisher bug: "[E] Yerleştir" yazıyor ama E yerleştirmiyor, sol tık yerleştiriyor (mancınık sepetine benzin bidonu)
        IEnumerator PgCatapultPlaceFuel()
        {
            Step($"PG3b [{m_Role}] mancınık: elde benzin bidonu → sepete bak → [E] Yerleştir → sepete kondu mu");
            var cat = BarrelCatapult.Instance;
            if (cat == null || !cat.IsComplete) { Fail("mancınık kurulu değil"); yield break; }
            yield return WaitFor(() => !cat.HasRider && !cat.IsFiring && !cat.IsLoaded, 8f);
            Grabbable can = null; float bd = float.MaxValue;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.IsPocketed || g.IsExternallyControlled || !g.IsPocketable) continue;
                var fc = g.GetComponent<FuelContainer>(); if (fc == null || fc.IsEmpty) continue;
                float d = Vector3.Distance(g.transform.position, cat.SeatPosition);
                if (d < bd) { bd = d; can = g; }
            }
            if (can == null) { Log("UYARI: dolu benzin bidonu bulunamadı, PG3b atlandı"); yield break; }
            if (!Unity.Netcode.NetworkManager.Singleton.IsServer) yield break;
            // eşyayı taşırken ışınlanma taşımayı koparır → bidonu mancınığın yanına koy, oyuncu orada alsın (gerçek oyundaki gibi: [E] cebe → ele çekilir)
            Vector3 stand = cat.UnboardPosition;
            Vector3 toSeat = FenerUtil.Flat(cat.SeatPosition - stand); if (toSeat.sqrMagnitude < 0.01f) toSeat = Vector3.forward; toSeat.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toSeat);
            Vector3 canPos = IslandAnchors.Ground(stand.x - toSeat.x * 1.3f + side.x * 0.3f, stand.z - toSeat.z * 1.3f + side.z * 0.3f) + Vector3.up * 0.4f;
            can.TeleportServer(canPos, Quaternion.identity);
            TeleportMe(stand, canPos);
            yield return new WaitForSeconds(1.2f);
            yield return GrabTarget(can);
            yield return WaitFor(() => Me.Carry != null && Me.Carry.IsCarrying, 2f);
            if (Me.Carry == null || !Me.Carry.IsCarrying) { Fail($"PG3b: bidon ele alınamadı ({can.DisplayName}, cepte {can.IsPocketed})"); yield break; }
            var held = Me.Carry.HeldItem;
            TeleportMe(stand, cat.SeatPosition); yield return new WaitForSeconds(0.3f); // aynı yerde sepete dön (mesafe ~1 m: taşıma kopmaz)
            Log($"PG3b: ele alındı '{held.DisplayName}', çekilmiş cep eşyası {(Me.Inventory != null && Me.Inventory.DrawnItem == held)}");
            yield return new WaitForSeconds(0.6f);
            for (int i = 0; i < 12; i++) { Look(cat.SeatPosition); yield return null; }
            var spot = Me.Interactor.CurrentPlaceSpot;
            string prompt = Me.Interactor.CurrentPrompt;
            Log($"PG3b: elde '{(held != null ? held.DisplayName : "-")}' (cepte {(held != null && held.IsPocketed)}, el-eşyası {(held != null && HeldItemView.IsHandHeld(held))}), ipucu '{prompt}', yuva {spot.kind} geçerli {spot.Valid}");
            for (int k = 0; k < 3 && !cat.IsLoaded; k++) { Look(cat.SeatPosition); yield return Tap(Key.E); yield return WaitFor(() => cat.IsLoaded, 1.5f); }
            if (cat.IsLoaded) Ok($"MANCINIK: [E] Yerleştir ile bidon sepete kondu (ipucu '{prompt}')");
            else Fail($"MANCINIK: [E] Yerleştir bidonu sepete KOYMADI (ipucu '{prompt}', yuva {spot.kind}/{spot.Valid}, elde {(Me.Carry.IsCarrying ? "hâlâ var" : "yok")})");
            if (cat.HasRider) { Log("PG3b: E sepete BİNDİRDİ (yerleştirme yerine) → iniliyor"); cat.ClearRiderServer("test"); yield return new WaitForSeconds(1f); }
            if (cat.IsLoaded) { cat.UnloadServer(); yield return new WaitForSeconds(0.5f); }
            if (Me.Carry != null && Me.Carry.IsCarrying) Me.Carry.ReleaseServer(Vector3.zero);
        }

        // [v0.15.5] publisher bug: değerli vazoyu teslim sandığına [E] ile verince vazo sandığın üst köşesinde eğik HAVADA kaldı
        IEnumerator PgChestPlaceValuable()
        {
            Step($"PG3c [{m_Role}] teslim sandığı: elde değerli → sandığa bak → [E] Yerleştir → 2 sn sonra eşya despawn/düştü mü + kopya yok mu");
            if (!Unity.Netcode.NetworkManager.Singleton.IsServer) yield break;
            var chest = DeliveryChest.Instance;
            var nm = NightManager.Instance;
            if (chest == null || nm == null || !nm.IsNight) { Log($"UYARI: teslim sandığı/gece yok (sandık {(chest != null)}, gece {(nm != null && nm.IsNight)}), PG3c atlandı"); yield break; }
            Grabbable val = null; float bd = float.MaxValue;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.IsPocketed || g.IsExternallyControlled || g.GetComponent<ValuableItem>() == null) continue;
                if (!HeldItemView.IsHandHeld(g)) continue; // elde kopyası çizilen tür (vazo gibi) — hata bu yoldaydı
                float d = Vector3.Distance(g.transform.position, chest.transform.position);
                if (d < bd) { bd = d; val = g; }
            }
            if (val == null) { Log("UYARI: elde taşınan değerli eşya bulunamadı, PG3c atlandı"); yield break; }
            Vector3 cp = chest.transform.position;
            Vector3 fromLand = FenerUtil.Flat(IslandAnchors.DockStart - cp); if (fromLand.sqrMagnitude < 0.01f) fromLand = Vector3.back; fromLand.Normalize();
            Vector3 stand = cp + fromLand * 1.8f;
            Vector3 side = Vector3.Cross(Vector3.up, fromLand);
            // eşyayı sandıktan uzağa (yakın bölgede kendiliğinden teslim olmasın) oyuncunun yanına koy
            Vector3 itemPos = stand + fromLand * 1.4f + side * 0.6f + Vector3.up * 0.5f;
            val.TeleportServer(itemPos, Quaternion.identity);
            TeleportMe(stand + fromLand * 0.4f, itemPos);
            yield return new WaitForSeconds(1.0f);
            int before = nm.NightEarnings;
            yield return GrabTarget(val);
            yield return WaitFor(() => Me.Carry != null && Me.Carry.IsCarrying, 2f);
            if (Me.Carry == null || !Me.Carry.IsCarrying) { Fail($"PG3c: değerli ele alınamadı ({val.DisplayName}, cepte {val.IsPocketed})"); yield break; }
            var held = Me.Carry.HeldItem;
            TeleportMe(stand, cp); yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < 12; i++) { Look(cp + Vector3.up * 0.6f); yield return null; }
            var spot = Me.Interactor.CurrentPlaceSpot;
            string prompt = Me.Interactor.CurrentPrompt;
            Log($"PG3c: elde '{(held != null ? held.DisplayName : "-")}', elde kopya {HeldItemView.HasCopyOf(held)}, ipucu '{prompt}', yuva {spot.kind} geçerli {spot.Valid}");
            for (int k = 0; k < 3 && held != null && held.IsSpawned && Me.Carry.IsCarrying; k++) { Look(cp + Vector3.up * 0.6f); yield return Tap(Key.E); yield return WaitFor(() => held == null || !held.IsSpawned, 1.5f); }
            if (nm.NightEarnings > before) Ok($"TESLİM SANDIĞI: [E] ile teslim, kazanç {before} → {nm.NightEarnings} (ipucu '{prompt}')");
            else Fail($"TESLİM SANDIĞI: [E] teslim ETMEDİ (kazanç {nm.NightEarnings}, ipucu '{prompt}', yuva {spot.kind}/{spot.Valid}, elde {(Me.Carry.IsCarrying ? "hâlâ var" : "yok")})");
            yield return CheckNotStuckAfterRelease(held, "PG3c teslim");
            yield return Shot("pg_chest_deposit");
            if (Me.Carry != null && Me.Carry.IsCarrying) Me.Carry.ReleaseServer(Vector3.zero);
        }

        /// <summary>[v0.15.5] Bırakma/yerleştirme/teslim sonrası: eşya ya despawn oldu ya da fizikte (kinematik değil, durgun ise yere yakın);
        /// ve hiçbir yerel görsel kopya (HeldItemView eldeki/bırakma kopyası, ItemJuice squash) asılı kalmadı.</summary>
        IEnumerator CheckNotStuckAfterRelease(Grabbable g, string label)
        {
            if (ReferenceEquals(g, null)) yield break;
            yield return new WaitForSeconds(2f);
            bool copy = HeldItemView.HasCopyOf(g) || ItemJuice.HasCopyOf(g);
            if (g == null || !g.IsSpawned)
            {
                if (!copy) Ok($"{label}: eşya despawn oldu, görsel kopya kalmadı (el kopyası {HeldItemView.LiveCopyCount}, juice {ItemJuice.ActiveCopyCount})");
                else Fail($"{label}: eşya despawn oldu ama görsel kopyası ASILI KALDI (el {HeldItemView.HasCopyOf(g)}, juice {ItemJuice.HasCopyOf(g)})");
                yield break;
            }
            if (g.IsHeld || g.IsPocketed) { Log($"{label}: eşya yeniden elde/cepte (tutuluyor {g.IsHeld}, cepte {g.IsPocketed}) — kontrol atlandı"); yield break; }
            bool server = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;
            var rb = g.Body;
            Vector3 p0 = g.transform.position;
            yield return new WaitForSeconds(0.5f);
            if (g == null || !g.IsSpawned) { if (!copy) Ok($"{label}: eşya despawn oldu (geç)"); else Fail($"{label}: despawn sonrası kopya kaldı"); yield break; }
            Vector3 p1 = g.transform.position;
            float speed = (p1 - p0).magnitude / 0.5f;
            bool kinStuck = server && rb != null && rb.isKinematic && !g.IsPocketed;
            // durgunsa altında zemin/eşya olmalı (havada asılı değil)
            bool grounded = false;
            var hits = Physics.RaycastAll(p1 + Vector3.up * 0.2f, Vector3.down, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits) if (h.collider != null && h.collider.GetComponentInParent<Grabbable>() != g) { grounded = true; break; }
            bool floating = speed < 0.05f && !grounded;
            if (!kinStuck && !floating && !copy && !g.IsBeingPlaced)
                Ok($"{label}: eşya fizikte (hız {speed:F2} m/sn, zemine yakın {grounded}, kinematik {(rb != null && rb.isKinematic)}), kopya yok");
            else Fail($"{label}: eşya TAKILI/HAVADA (kinematik-takılı {kinStuck}, havada {floating}, yerleşiyor {g.IsBeingPlaced}, kopya {copy}, konum {p1})");
        }

        IEnumerator PgCrane()
        {
            Step($"PG4 [{m_Role}] vinç: tambur sağ yarısında [E basılı tut] → sepet kalkar");
            var crane = TowerCrane.Instance;
            if (crane == null || !crane.IsComplete) { Fail("vinç kurulu değil"); yield break; }
            if (Unity.Netcode.NetworkManager.Singleton.IsServer) crane.DebugSetRopeServer(TowerCrane.RopeMax);
            Vector3 drum = crane.DrumPos, right = crane.transform.right, fwd = crane.transform.forward;
            Vector3 stand = drum + right * 0.45f - fwd * 1.3f; stand = IslandAnchors.Ground(stand.x, stand.z) + Vector3.up * 0.1f;
            TeleportMe(stand, drum);
            yield return new WaitForSeconds(1.2f);
            float r0 = crane.RopeLength;
            Vector3 aim = drum + right * 0.45f;
            for (int i = 0; i < 10; i++) { Look(aim); yield return null; }
            string pc = Me.Interactor.CurrentPrompt;
            yield return HoldE(aim, () => crane.RopeLength < r0 - 2.5f, 7f);
            if (crane.RopeLength < r0 - 1f) Ok($"VİNÇ: sepet kalktı {r0:F1} → {crane.RopeLength:F1} m (ipucu '{pc}')");
            else Fail($"VİNÇ: sepet kalkmadı {r0:F1} → {crane.RopeLength:F1} (ipucu '{pc}')");

            // [0.15.2] döndürme: sepet en üstte → çarkın sağ yarısı [E basılı tut] → bom karaya döner (yalnız sunucu; halatı kısayoldan üste alır)
            if (!Unity.Netcode.NetworkManager.Singleton.IsServer) yield break;
            crane.DebugSetRopeServer(TowerCrane.RopeMin);
            yield return WaitFor(() => crane.CanSlew, 2f);
            Vector3 wheel = crane.SlewWheelPos;
            Vector3 wStand = wheel + right * 0.36f - fwd * 1.2f; wStand = IslandAnchors.Ground(wStand.x, wStand.z) + Vector3.up * 0.1f;
            TeleportMe(wStand, wheel);
            yield return new WaitForSeconds(1.0f);
            float a0 = crane.SlewAngle;
            Vector3 wAim = wheel + right * 0.36f;
            for (int i = 0; i < 10; i++) { Look(wAim); yield return null; }
            string sp = Me.Interactor.CurrentPrompt;
            yield return HoldE(wAim, () => Mathf.Abs(crane.SlewAngle - a0) > 20f, 6f);
            if (Mathf.Abs(crane.SlewAngle - a0) > 5f) Ok($"VİNÇ: bom döndü {a0:F0}° → {crane.SlewAngle:F0}° (ipucu '{sp}')");
            else Fail($"VİNÇ: bom dönmedi {a0:F0}° → {crane.SlewAngle:F0}° (ipucu '{sp}', CanSlew {crane.CanSlew})");
            crane.DebugSetSlewServer(0f); crane.DebugSetRopeServer(TowerCrane.RopeMax); // geri al: kumsal
        }

        IEnumerator PgRailCart()
        {
            Step($"PG5 [{m_Role}] ray arabası: arka sapa [E] bağlan → W ile sür → [Boşluk] bırak");
            var rc = RailCart.Instance;
            if (rc == null || !rc.Ready || rc.CartTransform == null) { Fail("ray arabası hazır değil"); yield break; }
            yield return WaitFor(() => rc.CurMode == RailCart.Mode.OnRail && Mathf.Abs(rc.Speed) < 0.2f, 8f);
            Transform cart = rc.CartTransform;
            Vector3 handle = cart.TransformPoint(new Vector3(0f, 0.9f, -1.6f));
            Vector3 stand = cart.TransformPoint(new Vector3(0f, 0f, -2.5f));
            stand = IslandAnchors.Ground(stand.x, stand.z) + Vector3.up * 0.1f;
            TeleportMe(stand, handle);
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < 12; i++) { Look(handle); yield return null; }
            string p = Me.Interactor.CurrentPrompt;
            yield return Tap(Key.E);
            yield return WaitFor(() => !string.IsNullOrEmpty(RailCart.LocalHint), 2f);
            if (string.IsNullOrEmpty(RailCart.LocalHint)) { Fail($"RAY: sapa bağlanılamadı (ipucu '{p}')"); yield break; }
            Ok($"RAY: sapa bağlandı (ipucu '{p}')");
            float t0 = rc.T;
            SetKeys(Key.W);
            float t = 0f, vMax = 0f; while (t < 3f) { t += Time.deltaTime; vMax = Mathf.Max(vMax, Mathf.Abs(rc.Speed)); yield return null; }
            Release();
            if (Mathf.Abs(rc.T - t0) > 0.005f) Ok($"RAY: W ile sürüldü t {t0:F3} → {rc.T:F3} (en yüksek hız {vMax:F1} m/sn, hedef {RailCart.SoloSpeed:F1})"); else Fail($"RAY: araba gitmedi (t {t0:F3} → {rc.T:F3})");
            yield return Tap(Key.Space);
            yield return WaitFor(() => string.IsNullOrEmpty(RailCart.LocalHint), 2f);
            if (string.IsNullOrEmpty(RailCart.LocalHint)) Ok("RAY: [Boşluk] ile bırakıldı"); else Fail("RAY: bırakılamadı");
            yield return new WaitForSeconds(0.8f);
            if (Unity.Netcode.NetworkManager.Singleton.IsServer) rc.DebugSetServer(0f, 0f);
        }

        // [v0.15.4] el arabası: sapa [E] bağlan → W 2 sn (mesafe) → A ile dön (açı) → [Boşluk] bırak. Test arabası sunucuda doğar, sonda silinir.
        IEnumerator PgHandCartDrive()
        {
            Step($"PG5b [{m_Role}] el arabası: sapa [E] bağlan → W ile sür → A ile dön → [Boşluk] bırak");
            if (!Unity.Netcode.NetworkManager.Singleton.IsServer) yield break;
            var gp = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            Vector3 pos = TestCartPos;
            var no = gp != null && gp.handCart != null ? SpawnDirector.SpawnNetworkPrefab(gp.handCart, pos, Quaternion.Euler(0f, 90f, 0f)) : null;
            var cart = no != null ? no.GetComponent<HandCart>() : null;
            if (cart == null) { Fail("EL ARABASI: test arabası doğurulamadı"); yield break; }
            yield return new WaitForSeconds(1.2f); // otursun
            Vector3 handle = cart.transform.TransformPoint(new Vector3(-0.4f, 0.95f, -1.6f));
            TeleportMe(cart.transform.TransformPoint(new Vector3(-0.4f, 0f, -2.6f)) + Vector3.up * 0.1f, handle);
            yield return new WaitForSeconds(1.0f);
            for (int i = 0; i < 12; i++) { Look(cart.transform.TransformPoint(new Vector3(-0.4f, 0.95f, -1.6f))); yield return null; }
            string p = Me.Interactor.CurrentPrompt;
            for (int k = 0; k < 3 && string.IsNullOrEmpty(HandCart.LocalHint); k++)
            {
                Look(cart.transform.TransformPoint(new Vector3(-0.4f, 0.95f, -1.6f)));
                yield return Tap(Key.E);
                yield return WaitFor(() => !string.IsNullOrEmpty(HandCart.LocalHint), 1.5f);
            }
            if (string.IsNullOrEmpty(HandCart.LocalHint)) { Fail($"EL ARABASI: sapa bağlanılamadı (ipucu '{p}')"); no.Despawn(true); yield break; }
            Ok($"EL ARABASI: sapa bağlandı (ipucu '{p}', HUD '{HandCart.LocalHint}')");
            Vector3 s0 = cart.transform.position; float vMax = 0f;
            SetKeys(Key.W);
            for (float t = 0f; t < 2f; t += Time.deltaTime) { vMax = Mathf.Max(vMax, FenerUtil.Flat(cart.Body.linearVelocity).magnitude); yield return null; }
            Release();
            float d = FenerUtil.Flat(cart.transform.position - s0).magnitude;
            float off = Vector3.Distance(Me.transform.position, cart.transform.TransformPoint(new Vector3(-0.4f, 0f, -2.07f)));
            if (d > 2f) Ok($"EL ARABASI: W ile sürüldü {d:F1} m / 2 sn (en yüksek {vMax:F1} m/sn, hedef {HandCart.SoloSpeed:F1}; sürücü sapta {off:F2} m)");
            else Fail($"EL ARABASI: W ile gitmedi ({d:F1} m, en yüksek {vMax:F1} m/sn)");
            yield return new WaitForSeconds(0.6f);
            float y0 = cart.transform.eulerAngles.y;
            SetKeys(Key.A);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) yield return null;
            Release();
            float dy = Mathf.DeltaAngle(y0, cart.transform.eulerAngles.y);
            if (dy < -15f) Ok($"EL ARABASI: A ile sola döndü {dy:F0}°"); else Fail($"EL ARABASI: A ile dönmedi ({dy:F0}°)");
            yield return Shot("pg_handcart");
            yield return Tap(Key.Space);
            yield return WaitFor(() => string.IsNullOrEmpty(HandCart.LocalHint), 2f);
            if (string.IsNullOrEmpty(HandCart.LocalHint) && cart.PusherCount == 0) Ok("EL ARABASI: [Boşluk] ile bırakıldı"); else Fail("EL ARABASI: bırakılamadı");
            yield return new WaitForSeconds(0.5f);
            if (no != null && no.IsSpawned) no.Despawn(true);
        }

        // [v0.15.4] kızak (publisher bug: binince hareket ettirilemiyor): [E] otur → W ile ayakla it → kaydı mı → [Boşluk] atla
        IEnumerator PgSledRide()
        {
            Step($"PG5c [{m_Role}] kızak: [E] otur → W ile it → kayar → [Boşluk] in");
            var sl = Sled.Instance;
            if (sl == null || !sl.IsComplete || sl.SledTransform == null) { Fail("kızak kurulu değil"); yield break; }
            yield return WaitFor(() => sl.CurMode == Sled.Mode.Docked, 15f);
            if (sl.CurMode != Sled.Mode.Docked) { Fail($"KIZAK: rafta değil ({sl.CurMode})"); yield break; }
            Transform body = sl.SledTransform;
            Vector3 seatAim = body.TransformPoint(new Vector3(0f, 0.7f, 0f));
            TeleportMe(sl.DismountPos, seatAim);
            yield return new WaitForSeconds(1.0f);
            string p = Me.Interactor.CurrentPrompt;
            for (int k = 0; k < 3 && string.IsNullOrEmpty(Sled.LocalHint); k++)
            {
                for (int i = 0; i < 8; i++) { Look(seatAim); yield return null; }
                yield return Tap(Key.E);
                yield return WaitFor(() => !string.IsNullOrEmpty(Sled.LocalHint), 1.5f);
            }
            if (string.IsNullOrEmpty(Sled.LocalHint)) { Fail($"KIZAK: oturulamadı (ipucu '{p}')"); yield break; }
            Ok($"KIZAK: [E] ile oturuldu (HUD '{Sled.LocalHint}')");
            yield return new WaitForSeconds(0.8f);
            Vector3 s0 = body.position;
            SetKeys(Key.W);
            for (float t = 0f; t < 3f; t += Time.deltaTime) yield return null;
            Release();
            float d = Vector3.Distance(body.position, s0);
            if (d > 2f && sl.CurMode != Sled.Mode.Docked) Ok($"KIZAK: W ile itildi, kaydı {d:F1} m ({sl.CurMode}, {sl.Speed:F1} m/sn)");
            else Fail($"KIZAK: hareket etmedi ({d:F1} m, evre {sl.CurMode})");
            yield return Shot("pg_sled");
            if (!string.IsNullOrEmpty(Sled.LocalHint))
            {
                yield return Tap(Key.Space);
                yield return WaitFor(() => string.IsNullOrEmpty(Sled.LocalHint), 2f);
                if (string.IsNullOrEmpty(Sled.LocalHint)) Ok("KIZAK: [Boşluk] ile inildi/atlandı"); else Fail("KIZAK: inilemedi");
            }
            else Log("KIZAK: binici zaten düştü/uçtu (devrilme ya da yol sonu)");
            yield return WaitFor(() => Me.Ragdoll == null || !Me.Ragdoll.IsDown, 6f);
        }

        IEnumerator PgZipline()
        {
            Step($"PG6 [{m_Role}] zipline: tepede [E] → kay → in");
            var zip = Zipline.Instance;
            if (zip == null || !zip.IsComplete) { Fail("zipline kurulu değil"); yield break; }
            yield return WaitFor(() => zip.TrolleyDocked, 20f);
            Vector3 dock = StationAnchors.ZipCablePoint(Zipline.TDock);
            Vector3 zf = FenerUtil.Flat(Zipline.TangentAt(0.05f)).normalized;
            Vector3 zs = zip.TopBoardPos - zf * 0.6f;
            TeleportMe(zs + Vector3.up * 0.1f, zs + zf);
            yield return new WaitForSeconds(1.2f);
            Vector3 grab = dock + Vector3.down * 1.0f;
            for (int i = 0; i < 10; i++) { Look(grab); yield return null; }
            string pz = Me.Interactor.CurrentPrompt;
            for (int k = 0; k < 3 && !zip.HasZipRider; k++) { Look(grab); yield return Tap(Key.E); yield return WaitFor(() => zip.HasZipRider, 1.5f); }
            if (zip.HasZipRider) Ok($"ZİPLİNE: [E] ile makaraya tutunuldu (ipucu '{pz}')");
            else { Fail($"ZİPLİNE: [E] ile binilemedi (ipucu '{pz}', makara tepede {zip.TrolleyDocked})"); yield break; }
            yield return new WaitForSeconds(1.5f);
            yield return Shot("pg_zipline");
            yield return WaitFor(() => ZipRider.Local == null || !ZipRider.Local.IsZipping, 20f);
            float dEnd = Vector3.Distance(Me.transform.position, zip.DismountPos);
            if (dEnd < 3.5f) Ok($"ZİPLİNE: alt istasyonda indi ({dEnd:F1} m)"); else Fail($"ZİPLİNE: inişe uzaklık {dEnd:F1} m");
        }
    }
}
