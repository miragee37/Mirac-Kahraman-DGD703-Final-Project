// [M4] Otomatik test adımı (host, "11c4"): fırtınayı zorla aç → oyuncu denize → soğuk artmalı → yanan kamp ateşinin yanına → soğuk
// düşmeli → yağmur ateşi bastırır (seviye düşer) → uyarılı yıldırım (ağaç) → fırtına kapanır. KOŞULMADI (milestone sonu 2P testte).
using System.Collections;
using Fener.Gameplay;
using Fener.Visual;
using UnityEngine;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest
    {
        IEnumerator StormColdTest()
        {
            Step("11c4 host: fırtına — denizde soğuk artar, kamp ateşinde azalır, yağmur ateşi söndürür, yıldırım uyarılı düşer");
            var sm = StormManager.Instance; var nm = NightManager.Instance; var fire = Campfire.Instance;
            if (sm == null || nm == null) { Fail($"fırtına sistemi yok (StormManager {sm != null})"); yield break; }
            // [QA 0.15.1] hayalet botun soğuğu hep 0 (PlayerCold: hayalette sayaç sıfır) → önce dirilt (UYARI ile)
            yield return EnsureAliveForTest("fırtına adımı öncesi", Me.transform.position + Vector3.up * 0.5f);
            if (Me.Carry.IsCarrying) { Me.Carry.RequestDrop(); yield return new WaitForSeconds(0.3f); }
            Vector3 back = Me.transform.position;
            bool natStorm = StormManager.IsStormy; // fırtınalı gece (Gece 3 / final perdesi): test sonunda fırtına kapatılmaz

            sm.DebugForceStormServer(true, 0.9f);
            yield return new WaitForSeconds(2.5f);
            if (StormManager.IsStormy && StormManager.Intensity > 0.5f) Ok($"FIRTINA zorla açıldı (şiddet {StormManager.Intensity:F2}, evre {StormManager.Phase})");
            else Fail($"fırtına açılmadı (IsStormy {StormManager.IsStormy}, şiddet {StormManager.Intensity:F2})");
            yield return Shot("storm");

            // denize: enkaz kumsalından dışarı 18 m, deniz seviyesinde
            PlayerCold.DebugSetLocal(0f);
            Vector3 flat = IslandAnchors.WreckBeach; flat.y = 0f;
            Vector3 sea = IslandAnchors.WreckBeach + flat.normalized * 18f; sea.y = IslandAnchors.SeaLevel - 0.3f;
            Me.TeleportServer(sea);
            yield return new WaitForSeconds(5f);
            float c1 = PlayerCold.Local01;
            if (PlayerCold.LocalInSea && c1 > 0.1f) Ok($"DENİZDE SOĞUK arttı: {c1:F2} (yavaşlama ×{Me.ColdSpeedMultiplier:F2})");
            else Fail($"denizde soğuk artmadı: {c1:F2} (suda {PlayerCold.LocalInSea})");

            // kamp ateşi yanına
            if (fire != null)
            {
                fire.DebugSetLevelServer(1f);
                PlayerCold.DebugSetLocal(0.7f);
                Vector3 c = fire.Center; Vector3 stand = c + new Vector3(1.8f, 0.2f, 0f);
                Me.TeleportServer(stand, Quaternion.LookRotation(Fener.Core.FenerUtil.Flat(c - stand)));
                yield return new WaitForSeconds(4f);
                float c2 = PlayerCold.Local01;
                if (PlayerCold.LocalWarm && c2 < 0.55f) Ok($"KAMP ATEŞİNDE ısınıldı: 0.70 → {c2:F2}");
                else Fail($"ateş başında soğuk düşmedi: {c2:F2} (sıcak {PlayerCold.LocalWarm}, ateş {fire.Level:F2})");
                float l0 = fire.Level;
                yield return new WaitForSeconds(4f);
                if (fire.Level < l0 - 0.02f) Ok($"YAĞMUR ateşi bastırıyor: {l0:F2} → {fire.Level:F2}");
                else Log($"yağmur ateşi söndürmedi ({l0:F2} → {fire.Level:F2}; ateş çatı altında mı?)");
                yield return Shot("storm_campfire");
            }
            else Fail("kamp ateşi yok");

            // yıldırım (ağaç; yoksa fener)
            // [QA 0.15.1] fırtına zirvesinde doğal yıldırımlar da sürer: düşen ilk yıldırımın ardından yenisi uyarılabilir,
            // "uyarı bekliyor mu" yerine düşen yıldırım sayacı kontrol edilir
            int s0 = sm.StrikeCountServer;
            sm.DebugStrikeServer(false);
            if (sm.StrikePending) Ok("YILDIRIM uyarısı verildi"); else Fail("yıldırım uyarısı yok");
            yield return WaitFor(() => sm.StrikeCountServer > s0, 6f);
            if (sm.StrikeCountServer > s0) Ok($"yıldırım düştü (sayaç {s0} → {sm.StrikeCountServer})"); else Fail("yıldırım düşmedi");

            if (natStorm) { sm.DebugForceStormServer(true, -1f); Log("fırtınalı gece: fırtına açık bırakıldı (çizelgeye döndü)"); }
            else sm.DebugForceStormServer(false);
            PlayerCold.DebugSetLocal(0f);
            if (fire != null) fire.DebugSetLevelServer(1f);
            Me.TeleportServer(back);
            yield return new WaitForSeconds(1.5f);
        }
    }
}
