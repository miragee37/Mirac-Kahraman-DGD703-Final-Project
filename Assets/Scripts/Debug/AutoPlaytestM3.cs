// [M3] Otomatik test adımı (host, "7a4"): bodrum kapağı [E] → deliğe bak [E] bodruma in (su/soğuk yok, lamba yanık) → raftan kazmayı [E] al →
// merdiven dibinde [E] yukarı çık → kaya düşmesi (test tetiği) → kazmayla (gerçek LMB) 1. kayayı kır → Rubble olmalı.
using System.Collections;
using Fener.Gameplay;
using Fener.Items;
using Fener.Visual;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest
    {
        IEnumerator CellarRockfallTest()
        {
            Step("7a4 host: bodrum + kazma + kaya düşmesi — kapak [E], in, kazmayı al, çık, kaya düşür, kazmayla kır");
            var cel = Cellar.Instance; var rf = Rockfall.Instance;
            if (cel == null || rf == null) { Fail($"bodrum ({cel != null}) / kaya düşmesi ({rf != null}) sistemi yok"); yield break; }
            if (Me.Carry.IsCarrying) { Me.Carry.RequestDrop(); yield return new WaitForSeconds(0.3f); }
            Vector3 back = Me.transform.position;

            // ---- kapak
            cel.SetOpenServer(false);
            Vector3 hc = cel.HatchCenter;
            Me.TeleportServer(hc + new Vector3(0f, 0.1f, -1.35f), Quaternion.identity);
            yield return new WaitForSeconds(0.8f);
            for (int i = 0; i < 12; i++) { Look(hc); yield return null; }
            string p0 = Me.Interactor.CurrentPrompt;
            for (int k = 0; k < 3 && !cel.IsOpen; k++) { Look(hc); yield return Tap(Key.E); yield return WaitFor(() => cel.IsOpen, 1.2f); }
            if (cel.IsOpen) Ok($"BODRUM KAPAĞI [E] ile açıldı (ipucu '{p0}')");
            else { Fail($"bodrum kapağı açılmadı (ipucu '{p0}')"); cel.SetOpenServer(true); }
            yield return new WaitForSeconds(0.8f);

            // ---- aşağı in
            Vector3 hole = hc + Vector3.down * 0.4f;
            for (int i = 0; i < 10; i++) { Look(hole); yield return null; }
            string p1 = Me.Interactor.CurrentPrompt;
            for (int k = 0; k < 2 && !StationAnchors.InsideCellar(Me.transform.position); k++)
            { Look(hole); yield return Tap(Key.E); yield return WaitFor(() => StationAnchors.InsideCellar(Me.transform.position), 1.5f); }
            if (StationAnchors.InsideCellar(Me.transform.position)) Ok($"BODRUMA İNİLDİ [E] (ipucu '{p1}')");
            else { Fail($"[E] ile bodruma inilemedi (ipucu '{p1}') → test kancası"); cel.ClimbServer(Me, true); }
            yield return new WaitForSeconds(1.2f);
            var ob = Object.FindFirstObjectByType<OceanBounds>();
            bool wet = ob != null && ob.LocalInWater;
            Vector3 mp = Me.transform.position;
            if (StationAnchors.InsideCellar(mp) && !wet && mp.y > StationAnchors.CellarFloorWorld.y - 0.4f && cel.LampOn)
                Ok($"bodrumda: y {mp.y:F2} (deniz altında), suda değil, lamba yanık");
            else Fail($"bodrum durumu: içeride={StationAnchors.InsideCellar(mp)}, suda={wet}, y={mp.y:F2}, lamba={cel.LampOn}");
            yield return Shot("cellar_room");

            // ---- raftan kazma
            Pickaxe pick = null;
            foreach (var t in ToolItem.All) if (t is Pickaxe pk && pk.IsSpawned && !pk.IsHeld && StationAnchors.InsideCellar(pk.transform.position)) { pick = pk; break; }
            if (pick == null) { Fail("bodrum rafında kazma yok"); foreach (var t in ToolItem.All) if (t is Pickaxe pk && !pk.IsHeld) { pick = pk; break; } }
            if (pick == null) { cel.ClimbServer(Me, false); yield break; }
            if (!Me.Inventory.HasFreeSlot)
            {
                for (int s = PlayerInventory_SlotCount - 1; s >= 0; s--)
                {
                    var tt = Me.Inventory.GetTool(s);
                    if (tt != null && !(tt is Lantern)) { tt.DropServer(Me.transform.position + Vector3.up * 0.5f, Quaternion.identity, Vector3.zero); break; }
                }
                yield return new WaitForSeconds(0.3f);
            }
            Vector3 pp = pick.transform.position;
            for (int i = 0; i < 10; i++) { Look(pp); yield return null; }
            string p2 = Me.Interactor.CurrentPrompt;
            for (int k = 0; k < 2 && Me.Inventory.FindTool<Pickaxe>() == null; k++) { Look(pp); yield return Tap(Key.E); yield return WaitFor(() => Me.Inventory.FindTool<Pickaxe>() != null, 1.5f); }
            if (Me.Inventory.FindTool<Pickaxe>() != null) Ok($"KAZMA raftan [E] ile alındı (ipucu '{p2}')");
            else { Log($"UYARI: kazma [E] ile alınamadı (ipucu '{p2}') → TryAddServer"); Me.Inventory.TryAddServer(pick); yield return WaitFor(() => Me.Inventory.FindTool<Pickaxe>() != null, 1.5f); }
            pick = Me.Inventory.FindTool<Pickaxe>();
            if (pick == null) { Fail("kazma envantere girmedi"); cel.ClimbServer(Me, false); yield break; }
            Me.Inventory.Select(Me.Inventory.IndexOf(pick));

            // ---- yukarı çık
            Vector3 lad = cel.LadderBottomPos + new Vector3(0f, 1.0f, 0.1f);
            for (int i = 0; i < 10; i++) { Look(lad); yield return null; }
            string p3 = Me.Interactor.CurrentPrompt;
            yield return Tap(Key.E);
            yield return WaitFor(() => !StationAnchors.InsideCellar(Me.transform.position), 1.5f);
            if (!StationAnchors.InsideCellar(Me.transform.position)) Ok($"merdivenden [E] ile çıkıldı (ipucu '{p3}')");
            else { Fail($"merdivenden çıkılamadı (ipucu '{p3}')"); cel.ClimbServer(Me, false); }
            cel.SetOpenServer(false);

            // ---- kaya düşmesi + kazma
            rf.TriggerServer(true);
            yield return WaitFor(() => rf.IsIntact(0), 2f);
            if (!rf.IsIntact(0)) { Fail("kaya düşmesi tetiklenmedi"); yield break; }
            Ok($"KAYA DÜŞMESİ: 3 kaya düştü ({rf.HitsLeft(0)} vuruş)");
            Vector3 c = rf.Center(0);
            float r = StationAnchors.RockfallDefs[0].radius;
            Vector3 stand = IslandAnchors.Ground(c.x - r - 0.9f, c.z) + Vector3.up * 0.1f;
            Me.TeleportServer(stand, Quaternion.LookRotation(FenerUtil_Flat(c - stand)));
            yield return new WaitForSeconds(1.4f);
            for (int i = 0; i < 10; i++) { Look(c); yield return null; }
            Log($"kaya ipucu: '{Me.Interactor.CurrentPrompt}', eldeki: {(Me.Inventory.EquippedTool != null ? Me.Inventory.EquippedTool.name : "yok")}");
            yield return Shot("rockfall");
            float t0 = Time.time; int swings = 0;
            while (rf.IsIntact(0) && Time.time - t0 < 16f)
            {
                Look(c);
                yield return ClickLeft(); swings++;
                float w = 0f; while (w < 0.75f) { Look(c); w += Time.deltaTime; yield return null; }
            }
            if (rf.IsRubble(0)) Ok($"KAYA KAZMAYLA KIRILDI: {swings} sallama, {Time.time - t0:F1} sn → Rubble");
            else Fail($"kaya kırılmadı: {swings} sallama, kalan {rf.HitsLeft(0)}, son vuruş {pick.LastLocalImpact}, ipucu '{Me.Interactor.CurrentPrompt}'");
            yield return new WaitForSeconds(0.6f);
            yield return Shot("rockfall_rubble");
            rf.ClearServer();
            Me.TeleportServer(back);
            yield return new WaitForSeconds(0.8f);
        }

        const int PlayerInventory_SlotCount = Fener.Player.PlayerInventory.SlotCount;
        static Vector3 FenerUtil_Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 0.0001f ? Vector3.forward : v; }
    }
}
