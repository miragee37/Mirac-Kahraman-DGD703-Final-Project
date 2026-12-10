// [M3] Otomatik test adımı (host, "11c3", el sis düdüğü adımından sonra): otomatik düdük + martı düdüğü kurulumlarını test kancasıyla
// tamamla → sisi zorla aç → gemi geçiyormuş gibi → otomatik düdük kendi başına ötmeli → yayı boşalt, [E] tutup kur → gerilim artmalı
// → martıyı bir kez besle (kaçmasın) → martı puarı gagalamalı (HONK) → bir kez de kaçsın → martı "Away". Sonra kurulumlar geri sökülür.
using System.Collections;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest
    {
        IEnumerator HornInstallsTest()
        {
            Step("11c3 host: otomatik düdük + martı düdüğü");
            var sm = StationManager.Instance; var fm = FogManager.Instance; var ah = AutoFogHorn.Instance; var gh = GullHorn.Instance;
            if (sm == null || fm == null || ah == null || gh == null) { Fail($"düdük kurulumları yok (sm {sm != null}, fog {fm != null}, oto {ah != null}, martı {gh != null})"); yield break; }
            // [QA 0.15.1] hayalet bot [E] ile etkileşemez (ipucu '') → önce dirilt (UYARI ile)
            yield return EnsureAliveForTest("düdük kurulumları öncesi", Me.transform.position + Vector3.up * 0.5f);
            if (Me.Carry.IsCarrying) { Me.Carry.RequestDrop(); yield return new WaitForSeconds(0.3f); }
            Vector3 back = Me.transform.position;
            bool natFog = FogManager.IsFoggy; // sisli gece: test sonunda sis kapatılmaz
            sm.DebugCompleteServer(StationCatalog.AutoHorn);
            sm.DebugCompleteServer(StationCatalog.GullHorn);
            yield return new WaitForSeconds(0.5f);
            if (StationManager.IsComplete(StationCatalog.AutoHorn) && StationManager.IsComplete(StationCatalog.GullHorn)) Ok($"iki düdük kurulumu tamam (istasyon {sm.HudText})");
            else Fail("düdük kurulumları tamamlanmadı");

            // ---- otomatik düdük
            if (!natFog) fm.DebugForceFogServer(true);
            ah.DebugSetTensionServer(1f);
            ah.DebugForcePassServer(true);
            int c0 = ah.BlastCountServer;
            Vector3 wind = ah.WindPosition;
            Vector3 stand = wind - ah.transform.right * 1.4f; stand.y = ah.transform.position.y + 0.1f;
            Me.TeleportServer(stand, Quaternion.LookRotation(Fener.Core.FenerUtil.Flat(wind - stand)));
            float t = 0f;
            while (t < 7f && !(ah.BlastCountServer > c0 && FogManager.HornSoundedRecently)) { t += Time.deltaTime; Look(wind); yield return null; }
            if (ah.BlastCountServer > c0 && FogManager.HornSoundedRecently) Ok($"OTOMATİK DÜDÜK kendi öttü ({ah.BlastCountServer - c0} kez, {t:F1} sn; saat işliyor {ah.IsRunning})");
            else Fail($"otomatik düdük ötmedi (çalışıyor {ah.IsRunning}, yay {ah.Tension:F2}, sis {FogManager.IsFoggy})");
            yield return Shot("autohorn");
            ah.DebugForcePassServer(false);

            // kurma: yay %10 → [E] tut 2.5 sn
            ah.DebugSetTensionServer(0.1f);
            yield return new WaitForSeconds(0.3f);
            for (int i = 0; i < 10; i++) { Look(wind); yield return null; }
            string prompt = Me.Interactor.CurrentPrompt;
            SetKeys(Key.E);
            t = 0f; while (t < 2.5f) { t += Time.deltaTime; Look(wind); yield return null; }
            Release();
            if (ah.Tension > 0.4f) Ok($"düdük saati [E] ile kuruldu (yay {ah.Tension:F2}, ipucu '{prompt}')");
            else Fail($"düdük saati kurulmadı (yay {ah.Tension:F2}, ipucu '{prompt}')");

            // ---- martı düdüğü
            Vector3 feed = gh.FeedPosition;
            Vector3 gstand = feed - gh.transform.right * 1.3f; gstand.y = gh.transform.position.y + 0.1f;
            Me.TeleportServer(gstand, Quaternion.LookRotation(Fener.Core.FenerUtil.Flat(feed - gstand)));
            yield return new WaitForSeconds(0.6f);
            gh.DebugStealNextServer(false);
            int h0 = gh.HonkCountServer;
            gh.FeedServer(Me.OwnerClientId);
            t = 0f;
            while (t < 9f && gh.HonkCountServer <= h0) { t += Time.deltaTime; Look(feed); yield return null; }
            if (gh.HonkCountServer > h0) Ok($"MARTI DÜDÜĞÜ: martı puarı gagaladı, korna öttü ({t:F1} sn, durum {gh.State})");
            else Fail($"martı kornayı çalmadı (durum {gh.State})");
            yield return Shot("gullhorn");
            gh.DebugStealNextServer(true);
            gh.FeedServer(Me.OwnerClientId);
            yield return new WaitForSeconds(0.3f);
            if (gh.State == GullHorn.GullState.Away) Ok("martı yemi kaptı (kaçma yolu çalışıyor)"); else Fail("martı kaçmadı: " + gh.State);
            gh.DebugStealNextServer(null);

            // ---- temizlik: sis kapanır, düdük kurulumları sökülür (sonraki adımlar etkilenmesin)
            if (!natFog) fm.DebugForceFogServer(false);
            var a = sm.Get(StationCatalog.AutoHorn); if (a != null) a.SetAllServer(false);
            var g = sm.Get(StationCatalog.GullHorn); if (g != null) g.SetAllServer(false);
            Me.TeleportServer(back);
            yield return new WaitForSeconds(0.8f);
        }
    }
}
