// [M3] Otomatik test adımı (host, "7a5"): yağlayıcı + kule vinci + zipline test kancasıyla kurulur → yağlayıcı dişli çarpanı →
// vinç tamburu SAĞ yarısına bakıp gerçek [E] basılı tutma ile sepet kalkar → zipline tepesinde [E] ile makaraya tutun, kay, alt istasyonda in.
using System.Collections;
using Fener.Gameplay;
using Fener.Visual;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest
    {
        IEnumerator InstallsM3Test()
        {
            Step("7a5 host: M3 kurulumlar — yağlayıcı/vinç/zipline kur, vinç sepetini [E] ile kaldır, zipline'a [E] ile bin ve in");
            var sm = StationManager.Instance; var crane = TowerCrane.Instance; var zip = Zipline.Instance; var oil = Oiler.Instance;
            if (sm == null || crane == null || zip == null || oil == null) { Fail($"M3 kurulum sistemi eksik (sm {sm != null}, vinç {crane != null}, zipline {zip != null}, yağlayıcı {oil != null})"); yield break; }
            if (Me.Carry.IsCarrying) { Me.Carry.RequestDrop(); yield return new WaitForSeconds(0.3f); }
            Vector3 back = Me.transform.position;
            sm.DebugCompleteServer(StationCatalog.Oiler);
            sm.DebugCompleteServer(StationCatalog.Crane);
            sm.DebugCompleteServer(StationCatalog.Zipline);
            yield return WaitFor(() => oil.IsComplete && crane.IsComplete && zip.IsComplete, 2f);
            if (oil.IsComplete && crane.IsComplete && zip.IsComplete) Ok($"M3 KURULUMLAR tamam ({sm.HudText})");
            else { Fail($"kurulum tamamlanmadı: yağlayıcı {oil.IsComplete}, vinç {crane.IsComplete}, zipline {zip.IsComplete}"); yield break; }

            // ---- yağlayıcı
            float w = Oiler.GearJamWeightMultiplier;
            oil.SetOilServer(0.2f); yield return null; float wLow = Oiler.GearJamWeightMultiplier;
            oil.SetOilServer(0f); yield return null; float wDry = Oiler.GearJamWeightMultiplier;
            oil.SetOilServer(1f);
            if (w <= 0.3f && wLow > w && wDry >= 0.99f) Ok($"YAĞLAYICI: dişli arıza ağırlığı ×{w:F2} (yağ azken ×{wLow:F2}, kuruyken ×{wDry:F2}), tamir ×{Oiler.GearRepairTimeMultiplier:F2}");
            else Fail($"yağlayıcı çarpanları beklenmedik: {w:F2} / {wLow:F2} / {wDry:F2}");

            // ---- vinç: sağ yarı [E basılı tut] → sepet kalkar
            crane.DebugSetRopeServer(TowerCrane.RopeMax);
            Vector3 drum = crane.DrumPos;
            Vector3 right = crane.transform.right, fwd = crane.transform.forward;
            Vector3 stand = drum + right * 0.45f - fwd * 1.3f; stand = IslandAnchors.Ground(stand.x, stand.z) + Vector3.up * 0.1f;
            Me.TeleportServer(stand, Quaternion.LookRotation(FenerUtil_Flat(drum - stand)));
            yield return new WaitForSeconds(1.2f);
            float r0 = crane.RopeLength;
            Vector3 aim = drum + right * 0.45f;
            for (int i = 0; i < 10; i++) { Look(aim); yield return null; }
            string pc = Me.Interactor.CurrentPrompt;
            yield return HoldE(aim, () => crane.RopeLength < r0 - 2.5f, 7f);
            if (crane.RopeLength < r0 - 1f) Ok($"VİNÇ: [E] basılı tutarak sepet kalktı: halat {r0:F1} → {crane.RopeLength:F1} m (ipucu '{pc}')");
            else Fail($"vinç sepeti kalkmadı: halat {r0:F1} → {crane.RopeLength:F1} (ipucu '{pc}', tutan {crane.Raisers})");
            yield return Shot("crane_basket");
            crane.DebugSetRopeServer(TowerCrane.RopeMax);

            // ---- zipline: tepede [E] → kay → alt istasyonda in
            Vector3 dock = StationAnchors.ZipCablePoint(Zipline.TDock);
            Vector3 zf = FenerUtil_Flat(Zipline.TangentAt(0.05f)).normalized;
            Vector3 zs = zip.TopBoardPos - zf * 0.6f;
            Me.TeleportServer(zs + Vector3.up * 0.1f, Quaternion.LookRotation(zf));
            yield return new WaitForSeconds(1.2f);
            Vector3 grab = dock + Vector3.down * 1.0f;
            for (int i = 0; i < 10; i++) { Look(grab); yield return null; }
            string pz = Me.Interactor.CurrentPrompt;
            for (int k = 0; k < 2 && !zip.HasZipRider; k++) { Look(grab); yield return Tap(Key.E); yield return WaitFor(() => zip.HasZipRider, 1.2f); }
            if (zip.HasZipRider) Ok($"ZİPLİNE: [E] ile makaraya tutunuldu (ipucu '{pz}')");
            else { Fail($"[E] ile zipline'a binilemedi (ipucu '{pz}') → test kancası"); zip.BoardZipServer(Me.OwnerClientId); }
            yield return WaitFor(() => ZipRider.Local != null && ZipRider.Local.IsZipping, 1.5f);
            yield return new WaitForSeconds(1.4f);
            yield return Shot("zipline_ride");
            float t0 = Time.time;
            yield return WaitFor(() => ZipRider.Local == null || !ZipRider.Local.IsZipping, 20f);
            Vector3 end = Me.transform.position;
            float dEnd = Vector3.Distance(end, zip.DismountPos);
            if (ZipRider.Local != null && !ZipRider.Local.IsZipping && dEnd < 3f) Ok($"ZİPLİNE: {Time.time - t0 + 1.4f:F1} sn kaydı, alt istasyonda indi ({dEnd:F1} m)");
            else Fail($"zipline inişi: kayıyor={(ZipRider.Local != null && ZipRider.Local.IsZipping)}, inişe uzaklık {dEnd:F1} m @ {end}");
            yield return Shot("zipline_bottom");
            yield return WaitFor(() => zip.TrolleyDocked, 1f);
            Log($"makara t={zip.TrolleyT:F3} (tepeye dönüyor)");
            Me.TeleportServer(back);
            yield return new WaitForSeconds(0.8f);
        }
    }
}
