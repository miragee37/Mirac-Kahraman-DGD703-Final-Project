// [4P QA] 3./4. oyuncu otomatik testi ("-autotest-role extra", "-autotest-extra 1|2"; yalnız -autotest ile; normal oyunda çalışmaz).
// Ana host/istemci tam senaryosuna (AutoPlaytestFull.cs) KARIŞMAZ: varil, kova/çıkrık, tamir noktaları, yük arabası, kule merdiveni,
// Ruh Çanı'na dokunmaz. Yaptıkları: kulübede hazır olur (Vardiya Çanı) → gece boyunca hayatta kalır, adada bulduğu değerli eşyaları
// Teslim Sandığı'na götürmeyi dener (host'un hedefleyeceği "sandığa en yakın" eşyalar ayrılır; iki ek oyuncu NetworkObjectId tek/çift
// ile paylaşır) → boşta fenerin yakınında, test adımlarından uzak bir yerde dolaşır (fırtına / soğuk / yakında hortlak → kulübe) →
// evre geçişlerini (Hub → Night → Results → Hub) OK satırıyla yazar → sonuç ekranı → host çıkınca menüye döner → SONUÇ satırı.
// Ayrıca host için EKONOMİ satırı (gece sonu): oyuncu, kota, kazanç, teslim edilen değerli, bidon, gemiler.
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Fener.AI;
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
        // ================================================================== EK OYUNCU
        int m_XAttempts, m_XDelivered, m_XAkce, m_XFaints;
        readonly HashSet<ulong> m_XTried = new HashSet<ulong>();
        readonly List<Vector3> m_XSpots = new List<Vector3>();
        int m_XSpotIdx;
        bool m_XGhostWarned;

        static bool NetConnected => NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient;
        int ExtraCount => Mathf.Max(1, m_ExpectedPlayers - 2);

        /// <summary>Ek oyuncunun kulübedeki bekleme köşesi (batı duvarı; çan, kapı, mahzen kapağı ve masadan uzak).</summary>
        Vector3 ExtraCabinSpot => IslandAnchors.CabinInterior + (m_ExtraIndex == 1 ? new Vector3(-3.3f, 0f, -2.3f) : new Vector3(-3.3f, 0f, 2.5f));

        IEnumerator FullExtra()
        {
            var nm = NightManager.Instance;
            StartCoroutine(ExtraPhaseWatch());
            yield return new WaitForSeconds(1.0f + m_ExtraIndex * 0.8f);

            // ---- 1. hazır (kulübe evresi)
            if (nm != null && nm.Phase == GamePhase.Hub)
            {
                Step($"1 {m_Role}: hazır (Vardiya Çanı)");
                yield return ExtraReady();
                yield return Go(ExtraCabinSpot, 0.6f, 12f, false, "kulübe köşesi (bekleme)");
                Release();
                yield return WaitFor(() => nm == null || !NetConnected || nm.Phase != GamePhase.Hub, 240f);
                if (nm != null && nm.Phase == GamePhase.Hub) Fail($"{m_Role}: gece başlamadı (240 sn)");
            }
            else Log($"katılındığında evre {(nm != null ? nm.Phase.ToString() : "-")} (geç katılım) → hazır adımı atlandı");

            // ---- 2. gece
            if (nm != null && NetConnected && nm.IsNight)
            {
                Step($"2 {m_Role}: gece — hayatta kal, değerli eşya topla/teslim et, boşta fener yakınında dolaş");
                yield return ExtraNight(nm);
                Log($"{m_Role} gece özeti: teslim {m_XDelivered} adet ~{m_XAkce} akçe, deneme {m_XAttempts}, bayılma {m_XFaints}");
                if (m_XAttempts >= 2 && m_XDelivered == 0) Fail($"{m_Role}: {m_XAttempts} denemede hiç değerli teslim edilemedi");
                else if (m_XAttempts == 0) Log($"UYARI: {m_Role}: uygun değerli eşya bulunamadı (hepsi ayrılmış/uzak/tehlikeli)");
            }

            // ---- 3. sonuç → kulübe
            if (nm != null && NetConnected)
            {
                Step($"3 {m_Role}: şafak / sonuç bekleniyor");
                yield return WaitFor(() => nm == null || !NetConnected || nm.Phase == GamePhase.Results || nm.Phase == GamePhase.GameOver, m_FastNight ? 600f : 1500f);
            }
            if (nm != null && NetConnected && nm.Phase == GamePhase.Results)
            {
                yield return new WaitForSeconds(2.5f);
                string rd = NightManager.HasLastResult ? $"{NightManager.LastResult.Header} / {NightManager.LastResult.StampText}, kazanç {NightManager.LastResult.earnings}/{NightManager.LastResult.quota}" : "-";
                Ok($"{m_Role}: sonuç ekranı ({rd})");
                yield return Shot("results");
                yield return WaitFor(() => nm == null || !NetConnected || nm.Phase == GamePhase.Hub, 40f);
                if (nm != null && NetConnected && nm.Phase == GamePhase.Hub)
                {
                    Ok($"{m_Role}: kulübeye dönüldü");
                    yield return new WaitForSeconds(2f);
                    // bank/fotoğraf testi kulübe dışında: köşede bekle, kapıyı tıkama
                    if (Me != null) { yield return Go(ExtraCabinSpot, 0.6f, 12f, false, "kulübe köşesi (sabah)"); Release(); }
                    yield return Shot("hub_after_night");
                }
                else if (nm != null && NetConnected) Fail($"{m_Role}: kulübeye dönülmedi: {nm.Phase}");
            }
            else if (nm != null && NetConnected && nm.Phase == GamePhase.GameOver) Fail($"{m_Role}: gece sonu GameOver (kovuldunuz)");
            else if (m_Full && m_Scenario == "") Fail($"{m_Role}: sonuç evresi görülmedi (bağlantı {NetConnected}, evre {(nm != null ? nm.Phase.ToString() : "-")})");

            // ---- 4. host çıkınca menü
            Step($"4 {m_Role}: host'un çıkması bekleniyor");
            float t = 0f;
            while (t < 400f && NetConnected) { t += Time.deltaTime; yield return null; }
            string notice = null;
            t = 0f;
            while (t < 12f) { if (!string.IsNullOrEmpty(ConnectionManager.PendingMenuMessage)) notice = ConnectionManager.PendingMenuMessage; if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu" && t > 5f) break; t += Time.unscaledDeltaTime; yield return null; }
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Log($"{m_Role}: bağlantı {(ConnectionManager.Instance != null ? ConnectionManager.Instance.State.ToString() : "-")}, sahne {scene}, bildiri '{notice ?? ConnectionManager.PendingMenuMessage}'");
            if (scene != "MainMenu") Fail($"{m_Role}: host çıkınca menüye dönülmedi");
            else Ok($"{m_Role}: host çıkınca ana menüye dönüldü");
            yield return Shot("after_host_left");
        }

        /// <summary>Evre geçişlerini OK satırıyla yazar (Hub → Night → Results → Hub).</summary>
        IEnumerator ExtraPhaseWatch()
        {
            var nm = NightManager.Instance;
            GamePhase last = nm != null ? nm.Phase : GamePhase.Hub;
            Log($"evre başlangıç: {last}");
            while (!IsFinished && nm != null && NetConnected)
            {
                var ph = nm.Phase;
                if (ph != last)
                {
                    string extra = ph == GamePhase.Night ? $" (gece {nm.NightNumber}, kota {nm.Quota}, oyuncu {nm.PlayerCount})"
                                 : ph == GamePhase.Results || ph == GamePhase.GameOver ? $" (kazanç {nm.NightEarnings}/{nm.Quota}, ihtar {nm.Strikes})"
                                 : ph == GamePhase.Hub ? $" (gece {nm.NightNumber}, kasa {nm.TeamMoney})" : "";
                    Ok($"{m_Role}: EVRE {last} → {ph}{extra}");
                    last = ph;
                }
                yield return new WaitForSecondsRealtime(0.25f);
            }
        }

        IEnumerator ExtraReady()
        {
            var nm = NightManager.Instance; var bell = ShiftBell.Instance;
            if (bell == null) { Fail($"{m_Role}: ShiftBell yok"); yield break; }
            Vector3 bp = bell.transform.position;
            Vector3 toRoom = IslandAnchors.CabinInterior - bp; toRoom.y = 0f; toRoom.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toRoom);
            for (int attempt = 0; attempt < 4 && Me != null && nm.Phase == GamePhase.Hub && !nm.IsReady(Me.OwnerClientId); attempt++)
            {
                // host (-0.9) / istemci (+0.9) yanlarından farklı: biraz daha geride, ortada
                Vector3 stand = bp + toRoom * (1.9f + 0.3f * attempt) + side * (m_ExtraIndex == 1 ? 0.35f : -0.35f); stand.y = Me.transform.position.y;
                yield return WalkTo(stand, 0.5f, 12f, false, "çana");
                for (int i = 0; i < 12; i++) { Look(bp + Vector3.up * 1.4f); yield return null; }
                Log($"çan ipucu: '{(Me.Interactor != null ? Me.Interactor.CurrentPrompt : "")}'");
                yield return Tap(Key.E);
                yield return WaitFor(() => nm.IsReady(Me.OwnerClientId) || nm.Phase != GamePhase.Hub, 2f);
            }
            if (nm.Phase != GamePhase.Hub) Log("gece hazır olmadan başladı (host zorladı)");
            else if (Me != null && nm.IsReady(Me.OwnerClientId)) Ok($"{m_Role}: HAZIR ({nm.ReadyCount}/{nm.PlayerCount})");
            else Fail($"{m_Role}: Vardiya Çanı ile hazır olunamadı ({nm.ReadyCount}/{nm.PlayerCount})");
        }

        // ---------------------------------------------------------------- gece döngüsü
        IEnumerator ExtraNight(NightManager nm)
        {
            Ok($"{m_Role}: gece başladı (gece {nm.NightNumber}, kota {nm.Quota})");
            // kapı önü kalabalığı (iki kişilik varil, kamp ateşi) dağılsın: varil hedefe bırakılana kadar ya da en çok 60 sn kulübede bekle
            yield return WaitFor(() => !NetConnected || nm == null || !nm.IsNight || BarrelCarryDone(), 60f);
            yield return new WaitForSeconds(3f + 4f * m_ExtraIndex);
            int maxAttempts = 4;
            while (NetConnected && nm != null && nm.IsNight && Me != null)
            {
                if (Me.IsGhost) { yield return ExtraGhostWait(nm); continue; }
                if (ExtraDanger(out string why)) { yield return ExtraShelter(nm, why); continue; }
                if (m_XAttempts < maxAttempts)
                {
                    var v = PickExtraValuable();
                    if (v != null) { m_XAttempts++; yield return ExtraDeliver(v, nm); continue; }
                }
                yield return ExtraWander(nm);
            }
            Release();
            if (Me != null && Me.Carry != null && Me.Carry.IsCarrying) Me.Carry.RequestDrop();
        }

        static bool BarrelCarryDone()
        {
            var b = FindBarrel(BarrelGoal, 3.2f);
            return b != null && b.IsSpawned && !b.IsHeld;
        }

        bool ExtraDanger(out string why)
        {
            why = null;
            if (StormManager.IsStormy) why = "fırtına";
            else if (PlayerCold.Local01 > 0.45f) why = $"üşüme {PlayerCold.Local01:P0}";
            else if (Me != null)
                foreach (var w in FogWraith.All)
                    if (w != null && w.IsSpawned && Vector3.Distance(w.transform.position, Me.transform.position) < 35f) { why = "yakında hortlak"; break; }
            return why != null;
        }

        /// <summary>Tehlikede kulübe köşesine sığın (içerisi sıcak + hortlaklardan güvenli), tehlike geçene kadar bekle.</summary>
        IEnumerator ExtraShelter(NightManager nm, string why)
        {
            Log($"{m_Role}: sığınak (kulübe) — sebep: {why}");
            if (Me.Carry != null && Me.Carry.IsCarrying) Me.Carry.RequestDrop();
            yield return Go(ExtraCabinSpot, 0.8f, 60f, true, "kulübeye sığın");
            Release();
            float t = 0f;
            while (t < 45f && NetConnected && nm != null && nm.IsNight && Me != null && !Me.IsGhost && ExtraDanger(out _)) { t += 1f; yield return new WaitForSeconds(1f); }
            if (t < 2f) yield return new WaitForSeconds(4f);
        }

        /// <summary>Bayıldıysa (gerçek oyun olayı: soğuk, hortlak, düşme) UYARI yazar; host'un Ruh Çanı testine karışmamak için lamba odasına UÇMAZ,
        /// kulübe yakınında süzülür. Gece sonunda kulübede diriltilir (oyun kuralı). Ekip tamamen baygın sayılmaz (host + ana istemci).</summary>
        IEnumerator ExtraGhostWait(NightManager nm)
        {
            Release();
            m_XFaints++;
            Log($"UYARI: {m_Role} bayıldı/hayalet oldu (gece {nm.NightNumber}, {nm.ClockText}, konum {Me.transform.position}, soğuk {PlayerCold.Local01:P0}) — hayalet {PlayerLife.GhostCount}/{PlayerController.All.Count}");
            if (!m_XGhostWarned) { m_XGhostWarned = true; yield return Shot("extra_ghost"); }
            yield return GhostFlyTo(IslandAnchors.CabinDoor + new Vector3(m_ExtraIndex == 1 ? -6f : 6f, 3f, -6f), 1.5f, 40f);
            Release();
            yield return WaitFor(() => !NetConnected || nm == null || !nm.IsNight || Me == null || !Me.IsGhost, 600f);
            if (Me != null && !Me.IsGhost && nm != null && nm.IsNight) Ok($"{m_Role}: dirildi (gece içinde)");
        }

        // ---------------------------------------------------------------- değerli eşya
        /// <summary>Host'un "4 host: değerli eşyayı Teslim Sandığı'na taşı" adımında NearestValuable ile seçeceği adaylar (sandığa en yakın 3).</summary>
        static HashSet<ValuableItem> HostReservedValuables()
        {
            var set = new HashSet<ValuableItem>();
            var chest = DeliveryChest.Instance;
            Vector3 from = chest != null ? chest.transform.position : IslandAnchors.DockStart;
            var list = new List<KeyValuePair<float, ValuableItem>>();
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.RequiresTwo) continue;
                var v = g.GetComponent<ValuableItem>(); if (v == null) continue;
                float raw = Vector3.Distance(from, g.transform.position); if (raw > 160f) continue;
                list.Add(new KeyValuePair<float, ValuableItem>(raw + v.Fragility * 60f, v));
            }
            list.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i < list.Count && i < 3; i++) set.Add(list[i].Value);
            return set;
        }

        /// <summary>Ana senaryonun test noktaları (kuyu, ağ, mancınık, düdük kolları, varil, test arabası, kule kapısı/yakıt ağzı/boru, depo, zipline, vinç).</summary>
        static IEnumerable<KeyValuePair<Vector3, float>> BusyZones()
        {
            yield return new KeyValuePair<Vector3, float>(IslandAnchors.Well, 11f);
            yield return new KeyValuePair<Vector3, float>(TestCartPos, 9f);
            yield return new KeyValuePair<Vector3, float>(BarrelSpawn, 6f);
            yield return new KeyValuePair<Vector3, float>(BarrelGoal, 6f);
            yield return new KeyValuePair<Vector3, float>(IslandAnchors.LighthouseDoor, 7f);
            yield return new KeyValuePair<Vector3, float>(IslandAnchors.FuelIntakePos, 7f);
            yield return new KeyValuePair<Vector3, float>(IslandAnchors.PipeLeakPos, 7f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.CatchNetPos, 9f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.CatapultPos, 9f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.FogHornCrankPos, 6f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.GullHornPos, 6f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.DepotPos, 7f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.CranePos, 7f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.CraneBottomPos, 7f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.ZipTopPos, 7f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.ZipBottomPos, 7f);
            yield return new KeyValuePair<Vector3, float>(StationAnchors.SlingshotPos, 6f);
            yield return new KeyValuePair<Vector3, float>(IslandAnchors.FogHornPos, 4f);
        }

        static bool InBusyZone(Vector3 p)
        {
            foreach (var z in BusyZones()) if (Vector3.Distance(FenerUtil.Flat(p), FenerUtil.Flat(z.Key)) < z.Value) return true;
            return false;
        }

        ValuableItem PickExtraValuable()
        {
            var chest = DeliveryChest.Instance;
            if (chest == null || Me == null) return null;
            var reserved = HostReservedValuables();
            ValuableItem best = null; float bs = float.MaxValue;
            Vector3 me = Me.transform.position, cp = chest.transform.position;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.RequiresTwo) continue;
                var v = g.GetComponent<ValuableItem>();
                if (v == null || v.Value <= 0 || reserved.Contains(v) || m_XTried.Contains(g.NetworkObjectId)) continue;
                // iki ek oyuncu: NetworkObjectId tek/çift paylaşımı (çakışma yok)
                if (ExtraCount > 1 && (int)(g.NetworkObjectId % 2) != m_ExtraIndex % 2) continue;
                if (v.Fragility > 2.0f) continue; // kırılganı taşıma (kırılma ölçümü değil, teslim ölçümü)
                Vector3 p = g.transform.position;
                if (p.y < IslandAnchors.SeaLevel + 0.2f || InBusyZone(p)) continue;
                bool someoneNear = false;
                foreach (var pl in PlayerController.All) if (pl != null && pl != Me && Vector3.Distance(pl.transform.position, p) < 5f) someoneNear = true;
                if (someoneNear) continue;
                float dMe = Vector3.Distance(me, p); if (dMe > 140f) continue;
                if (!UnityEngine.AI.NavMesh.SamplePosition(p, out _, 3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                float score = dMe + 0.5f * Vector3.Distance(p, cp) - v.Value * 0.15f;
                if (score < bs) { bs = score; best = v; }
            }
            return best;
        }

        IEnumerator ExtraGrab(Grabbable g)
        {
            for (int attempt = 0; attempt < 4 && g != null && g.IsSpawned && !g.IsHeld && Me != null && !Me.Carry.IsCarrying; attempt++)
            {
                for (int i = 0; i < 10; i++) { Look(g.Body != null ? g.Body.worldCenterOfMass : g.transform.position); yield return null; }
                yield return Tap(Key.E);
                yield return new WaitForSeconds(0.6f);
                if (!Me.Carry.IsCarrying && Me.Inventory != null && g != null)
                {
                    int ps = Me.Inventory.PocketSlotOf(g);
                    if (ps >= 0)
                    {
                        if (Me.Inventory.SelectedSlot == ps) Me.Inventory.RequestDraw(ps); else Me.Inventory.Select(ps);
                        yield return new WaitForSeconds(0.6f);
                        if (Me.Carry.IsCarrying) break;
                    }
                }
                if (!Me.Carry.IsCarrying && g != null) yield return WalkTo(g.transform.position, 1.0f, 4f);
            }
        }

        IEnumerator ExtraDeliver(ValuableItem v, NightManager nm)
        {
            var g = v.Grabbable; ulong id = g.NetworkObjectId; m_XTried.Add(id);
            int value = v.Value; string name = g.DisplayName;
            Log($"{m_Role}: değerli hedefi #{m_XAttempts}: {name} ({value} akçe, id {id}) @ {v.transform.position}");
            yield return Go(v.transform.position, 1.4f, 70f, true, "değerliye");
            if (v == null || !v.IsSpawned || g.IsHeld || !nm.IsNight) { Log($"{m_Role}: hedef kayboldu/başkası aldı/gece bitti → atlandı"); yield break; }
            yield return ExtraGrab(g);
            if (Me == null || !Me.Carry.IsCarrying || Me.Carry.HeldItem != g) { Log($"{m_Role}: tutamadı ({name}, ipucu '{(Me != null ? Me.Interactor.CurrentPrompt : "")}')"); yield break; }
            value = v.Value;
            Log($"{m_Role}: TAŞIYOR {name} ({value} akçe)");
            var chest = DeliveryChest.Instance;
            Vector3 cp = chest.transform.position;
            Vector3 fromLand = IslandAnchors.DockStart - cp; fromLand.y = 0f; fromLand.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, fromLand);
            Vector3 stand = cp + fromLand * 1.7f + side * (m_ExtraIndex == 1 ? 0.9f : -0.9f); // host tam önde (fromLand * 1.6) durur
            yield return Go(stand + fromLand * 4f, 1.0f, 80f, true, "sandık yaklaşımı");
            // sandık başında başka oyuncu (host'un teslim adımı / diğer ek oyuncu) varsa sırasını bekle (en çok 15 sn)
            System.Func<bool> clear = () => { foreach (var pl in PlayerController.All) if (pl != null && pl != Me && Vector3.Distance(FenerUtil.Flat(pl.transform.position), FenerUtil.Flat(cp)) < 3.2f) return false; return true; };
            if (!clear()) { Log($"{m_Role}: sandık başı dolu → sıra bekleniyor"); Release(); yield return WaitFor(clear, 15f); }
            yield return WalkTo(stand, 0.5f, 10f, false, "sandığa");
            if (v == null || !v.IsSpawned) { Log($"{m_Role}: eşya yolda kayboldu"); yield break; }
            if (!Me.Carry.IsCarrying) { Log($"UYARI: {m_Role}: eşya yolda elden düştü ({name}) @ {v.transform.position}"); yield break; }
            if (!nm.IsNight) { Me.Carry.RequestDrop(); yield break; }
            // [E] Teslim et (elde değerli varken sandık etkileşimi); olmazsa sandığın üstünde bırak
            for (int i = 0; i < 12; i++) { Look(cp + Vector3.up * 0.5f); yield return null; }
            Log($"{m_Role}: sandık ipucu '{Me.Interactor.CurrentPrompt}'");
            yield return Tap(Key.E);
            yield return WaitFor(() => v == null || !v.IsSpawned, 2.5f);
            if (v != null && v.IsSpawned && Me.Carry.IsCarrying)
            {
                float tt = 0f; while (tt < 1.5f) { Look(cp + Vector3.up * 1.0f); tt += Time.deltaTime; yield return null; }
                Me.Carry.RequestDrop();
                yield return WaitFor(() => v == null || !v.IsSpawned, 6f);
            }
            if (v == null || !v.IsSpawned)
            {
                m_XDelivered++; m_XAkce += value;
                Ok($"{m_Role}: TESLİM {name} ~{value} akçe (toplam {m_XDelivered} adet {m_XAkce} akçe, gece kazancı {nm.NightEarnings}/{nm.Quota})");
                if (m_XDelivered == 1) yield return Shot("extra_delivered");
            }
            else Log($"UYARI: {m_Role}: teslim edilemedi ({name} @ {v.transform.position}, sandıkta={chest.Contains(v.transform.position)})");
            yield return WalkTo(stand + fromLand * 3f, 0.8f, 5f); // sandığın önünü boşalt
        }

        // ---------------------------------------------------------------- boşta dolaşma
        /// <summary>Fener çevresinde (10–14 m), test noktalarından ve oyunculardan uzak, NavMesh üstü noktalar.</summary>
        void BuildExtraSpots()
        {
            m_XSpots.Clear();
            Vector3 b = IslandAnchors.LighthouseBase;
            float[] radii = { 11f, 14f };
            foreach (float r in radii)
                for (int a = 0; a < 360; a += 20)
                {
                    float rad = a * Mathf.Deg2Rad;
                    Vector3 p = new Vector3(b.x + Mathf.Cos(rad) * r, b.y, b.z + Mathf.Sin(rad) * r);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    if (Mathf.Abs(hit.position.y - b.y) > 2.5f || InBusyZone(hit.position)) continue;
                    // hayaletin lamba odasına uçuş yolu (kule -Z yönü) ve kapı yaklaşımı
                    if (Mathf.Abs(hit.position.x - b.x) < 4f && hit.position.z < b.z) continue;
                    m_XSpots.Add(hit.position);
                }
            // iki ek oyuncu ayrı yarılarda dolaşsın
            if (ExtraCount > 1) m_XSpots.RemoveAll(p => (p.x < b.x) != (m_ExtraIndex == 1));
            Log($"{m_Role}: fener çevresinde {m_XSpots.Count} dolaşma noktası");
        }

        IEnumerator ExtraWander(NightManager nm)
        {
            if (m_XSpots.Count == 0) BuildExtraSpots();
            Vector3 target = ExtraCabinSpot;
            for (int k = 0; k < m_XSpots.Count; k++)
            {
                Vector3 c = m_XSpots[(m_XSpotIdx + k) % m_XSpots.Count];
                bool crowded = false;
                foreach (var pl in PlayerController.All) if (pl != null && pl != Me && Vector3.Distance(pl.transform.position, c) < 6f) crowded = true;
                if (!crowded) { target = c; m_XSpotIdx = (m_XSpotIdx + k + 1) % m_XSpots.Count; break; }
            }
            yield return Go(target, 1.0f, 60f, false, null);
            Release();
            // birkaç sn etrafa bak (yakına gelen olursa kenara çekil)
            float t = 0f, yaw0 = Me != null ? Me.transform.eulerAngles.y : 0f;
            while (t < 8f && NetConnected && nm != null && nm.IsNight && Me != null && !Me.IsGhost)
            {
                Me.Look.SetYaw(yaw0 + Mathf.Sin(t * 0.8f) * 60f); Me.Look.SetPitch(-5f);
                bool close = false;
                foreach (var pl in PlayerController.All) if (pl != null && pl != Me && Vector3.Distance(pl.transform.position, Me.transform.position) < 3f) close = true;
                if (close) break;
                t += Time.deltaTime; yield return null;
            }
        }

        // ================================================================== EKONOMİ (host)
        int m_EcoPlayers, m_EcoDelivered, m_EcoDeliveredAkce;
        readonly Dictionary<ulong, int> m_EcoSeenVal = new Dictionary<ulong, int>();
        readonly HashSet<ulong> m_EcoCans = new HashSet<ulong>(), m_EcoBarrels = new HashSet<ulong>();
        float m_EcoFuelSeen;
        readonly Dictionary<ulong, Vector2Int> m_EcoByPlayer = new Dictionary<ulong, Vector2Int>();
        System.Action<ValuableItem, ulong, int> m_EcoHandler;

        /// <summary>Host: gece başında sayaçları sıfırla, teslimleri dinle, adada görülen değerli/bidonları gece boyunca say.</summary>
        void EconomyNightStart()
        {
            var nm = NightManager.Instance;
            m_EcoPlayers = nm != null ? nm.PlayerCount : PlayerController.All.Count;
            m_EcoDelivered = m_EcoDeliveredAkce = 0; m_EcoSeenVal.Clear(); m_EcoCans.Clear(); m_EcoBarrels.Clear(); m_EcoFuelSeen = 0f; m_EcoByPlayer.Clear();
            if (m_EcoHandler != null) DeliveryChest.OnDepositedServer -= m_EcoHandler;
            m_EcoHandler = (v, who, amount) =>
            {
                m_EcoDelivered++; m_EcoDeliveredAkce += amount;
                m_EcoByPlayer.TryGetValue(who, out var c); m_EcoByPlayer[who] = new Vector2Int(c.x + 1, c.y + amount);
            };
            DeliveryChest.OnDepositedServer += m_EcoHandler;
            StartCoroutine(EconomyScan());
        }

        IEnumerator EconomyScan()
        {
            var nm = NightManager.Instance;
            while (nm != null && nm.IsNight)
            {
                foreach (var g in Grabbable.All)
                {
                    if (g == null || !g.IsSpawned) continue;
                    ulong id = g.NetworkObjectId;
                    var v = g.GetComponent<ValuableItem>();
                    if (v != null) { if (!m_EcoSeenVal.ContainsKey(id)) m_EcoSeenVal[id] = v.Value; continue; }
                    var f = g.GetComponent<FuelContainer>();
                    if (f != null && !m_EcoCans.Contains(id) && !m_EcoBarrels.Contains(id))
                    {
                        if (g.RequiresTwo) m_EcoBarrels.Add(id); else m_EcoCans.Add(id);
                        m_EcoFuelSeen += f.Fuel;
                    }
                }
                yield return new WaitForSeconds(2f);
            }
        }

        /// <summary>Host: gece sonu (şafak/sonuç) ekonomi özeti.</summary>
        void EconomyLine()
        {
            var nm = NightManager.Instance;
            if (m_EcoHandler != null) { DeliveryChest.OnDepositedServer -= m_EcoHandler; m_EcoHandler = null; }
            if (nm == null) return;
            bool hr = NightManager.HasLastResult; var r = NightManager.LastResult;
            int seenVal = 0; foreach (var kv in m_EcoSeenVal) seenVal += kv.Value;
            var per = new StringBuilder();
            foreach (var kv in m_EcoByPlayer)
            {
                var p = PlayerController.Get(kv.Key);
                per.Append(per.Length > 0 ? ", " : "").Append(p != null ? p.Nickname : (kv.Key == ulong.MaxValue ? "?" : "id" + kv.Key)).Append(' ').Append(kv.Value.x).Append('/').Append(kv.Value.y);
            }
            var b = GameBalance.Current;
            int pc = m_EcoPlayers > 0 ? m_EcoPlayers : nm.PlayerCount;
            Log($"EKONOMİ: oyuncu {pc}, kota {(hr ? r.quota : nm.Quota)}, kazanç {(hr ? r.earnings : nm.NightEarnings)}" +
                $", değerli toplanan/teslim edilen {m_EcoDelivered} adet {m_EcoDeliveredAkce} akçe (rapor {(hr ? r.itemsDelivered : -1)} adet, kırılan {(hr ? r.itemsBroken : -1)}; kişi: {(per.Length > 0 ? per.ToString() : "-")})" +
                $", adada görülen değerli {m_EcoSeenVal.Count} adet ~{seenVal} akçe" +
                $", benzin bidonu {m_EcoCans.Count} (+varil {m_EcoBarrels.Count}, görülen yakıt ~{m_EcoFuelSeen:F0}, dökülen {(hr ? r.fuelPoured : 0f):F0}, tüketim {b.GetFuelDrain(pc):F2}/sn × {nm.NightDuration:F0} sn = {b.GetFuelDrain(pc) * nm.NightDuration:F0})" +
                $", gemiler selam {(hr ? r.shipsSaluted : -1)}/batma {(hr ? r.shipsCrashed : -1)}, posta {(hr ? ((MailState)r.mailState).ToString() : "-")}, telgraf {(hr ? r.telegramsDone : 0)}/{(hr ? r.telegramsTotal : 0)}" +
                $", gece {(hr ? r.NightNumber : nm.NightNumber)} {(hr ? (r.success ? "BAŞARILI" : "İHTAR") : nm.Phase.ToString())} (test kancaları dahil: hızlı sarma, yakıt %60, test doğumları)");
        }
    }
}
