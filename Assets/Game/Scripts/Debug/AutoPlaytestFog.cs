// [M3] Otomatik test adımı (host, "11c2"): sis (doğal sisli gecede olduğu gibi, değilse zorla) → (düdüksüz geçiş tehlikesi yalnız LOG)
// → el sis düdüğünün yanına ışınlan, kola bakıp [E] basılı tut → düdük ötmeli → SIRADAKİ posta gemisi geçene dek çevir → gemi GEÇMELİ.
// [QA 0.15.1] Gece türüne göre: sisli gecede (Gece 2) posta gemisi bu adımda, düdük başında karşılanır (8c hızlı sarma atlanır);
// çok gemili gecede (Gece 3 / final) yalnız sıradaki gemi için çevrilir (eskiden 220 sn boyunca açıkta durup fırtınada donuyor /
// sis dalgası hortlağına yakalanıyordu). Kalan gemiler "11d"de (RemainingMailShipsTest) tek tek, saat geçişe sarılarak beklenir.
// Doğal sis/fırtına test sonunda KAPATILMAZ (gecenin kalanı gerçek gece türüyle sürer).
using System.Collections;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest
    {
        IEnumerator FogHornTest()
        {
            Step("11c2 host: sisli gece — el sis düdüğü [E] çevir, sıradaki posta gemisi geçmeli");
            var fm = FogManager.Instance; var nm = NightManager.Instance;
            var horn = fm != null ? fm.Horn : null;
            if (fm == null || horn == null || nm == null) { Fail($"sis sistemi yok (FogManager {fm != null}, düdük {horn != null})"); yield break; }
            yield return EnsureAliveForTest("sis düdüğü adımı öncesi", Me.transform.position + Vector3.up * 0.5f);
            if (Me.Carry.IsCarrying) { Me.Carry.RequestDrop(); yield return new WaitForSeconds(0.3f); }
            Vector3 back = Me.transform.position;

            bool natFog = FogManager.IsFoggy;
            if (!natFog) fm.DebugForceFogServer(true);
            yield return null;
            if (FogManager.IsFoggy) Ok($"SİS {(natFog ? "bu gece doğal (sisli gece)" : "zorla açıldı")} (seviye {FogManager.FogLevel:F2})"); else Fail("sis açılmadı");
            if (!FogManager.HornOkForPass) Log("tehlike kontrolü: sis var + düdük çalmadı → geçiş penceresinde gemi batardı (beklenen işaret)");
            else Log("UYARI: tehlike işaretlenmedi (düdük zaten çalıyor sayılıyor?)");

            Ship ms = nm.Mail == MailState.Crashed ? null : NextMailShip();
            if (ms != null) RushToShip(ms, 25f);
            yield return CrankHornFor(ms, true);
            if (ms != null)
            {
                if (ms.State == ShipState.Passed) Ok($"SİSTE POSTA GEMİSİ düdükle geçti ({(ms.IsFlagship ? "amiral" : "posta")})");
                else Fail($"sisli geçiş: posta gemisi geçmedi: {ms.State} (gece {nm.Mail})");
            }
            else Log("bekleyen posta gemisi yok (bu adımdan önce geçmişti) → yalnız düdük denendi");
            if (!natFog) fm.DebugForceFogServer(false);
            Me.TeleportServer(back);
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>[QA 0.15.1] El düdüğünün başına ışınlan, [E] tut; ms verilmişse gemi Sailing'den çıkana dek çevir (yoksa 6 sn).
        /// Çevirirken bot bayılırsa (hortlak / soğuk) UYARI yazılır, düdük başında test kancasıyla diriltilip devam edilir.</summary>
        IEnumerator CrankHornFor(Ship ms, bool reportSound)
        {
            var fm = FogManager.Instance; var horn = fm != null ? fm.Horn : null;
            if (horn == null) yield break;
            var spot = horn.transform.Find("Visual/PlayerSpot");
            Vector3 stand = spot != null ? spot.position + Vector3.up * 0.1f : horn.transform.position + horn.transform.right * 1.2f;
            Quaternion rot = Quaternion.LookRotation(Fener.Core.FenerUtil.Flat(horn.GripPosition - stand));
            Me.TeleportServer(stand, rot);
            yield return new WaitForSeconds(1.0f);
            Vector3 grip = horn.GripPosition;
            for (int i = 0; i < 10; i++) { Look(grip); yield return null; }
            string prompt = Me.Interactor.CurrentPrompt;
            SetKeys(Key.E);
            float t = 0f, fallback = 0f; bool sounded = false, usedFallback = false;
            float limit = ms != null ? ms.WindowSeconds + ms.EtaSeconds + 30f : 6f;
            while (t < limit)
            {
                if (Me.IsGhost)
                {
                    Release();
                    Log($"UYARI: düdük çevirirken bayıldı (sis dalgası hortlağı / soğuk) t={t:F0} sn → test kancasıyla düdük başında diriltiliyor");
                    yield return EnsureAliveForTest("düdük başında", stand);
                    Me.TeleportServer(stand, rot);
                    for (int i = 0; i < 5; i++) { Look(grip); yield return null; }
                    SetKeys(Key.E);
                }
                Look(grip);
                t += Time.deltaTime;
                if (!sounded && FogManager.HornSoundedRecently && horn.IsCranking) { sounded = true; if (reportSound) Ok($"SİS DÜDÜĞÜ [E] ile çalındı ({t:F1} sn, ipucu '{prompt}')"); }
                if (t > 4f && !sounded)
                {
                    if (!usedFallback) { usedFallback = true; Fail($"düdük [E] ile çalmadı (ipucu '{Me.Interactor.CurrentPrompt}', tutan {horn.Holders}) → test kancası SoundHornServer"); }
                    fallback -= Time.deltaTime;
                    if (fallback <= 0f) { fallback = 3f; fm.SoundHornServer(); }
                }
                if (ms != null && ms.State != ShipState.Sailing) break;
                yield return null;
            }
            Release();
            if (sounded && reportSound) yield return Shot("foghorn_crank");
        }

        /// <summary>[QA 0.15.1] "11d": gecenin kalan posta gemilerini sırayla karşıla. Saat her geminin geçişine 25 sn kalaya sarılır;
        /// o an sis varsa (sisli gece / final sis perdesi) bot düdük başında çevirir, yoksa yalnız bekler (fener yanık olmalı).</summary>
        IEnumerator RemainingMailShipsTest()
        {
            Step("11d host: kalan posta gemileri (sırayla; sisliyse düdük başında)");
            var nm = NightManager.Instance;
            int n = 0;
            for (int guard = 0; guard < 5 && nm.Mail != MailState.Crashed; guard++)
            {
                var ms = NextMailShip();
                if (ms == null) break;
                n++;
                yield return EnsureAliveForTest("posta gemisi öncesi", Me.transform.position + Vector3.up * 0.5f);
                RushToShip(ms, 25f);
                yield return null;
                bool fog = FogManager.IsFoggy;
                string kind = ms.IsFlagship ? "amiral gemisi" : "posta gemisi";
                Log($"{kind}: ETA {ms.EtaSeconds:F0} sn, pencere {ms.WindowSeconds:F0} sn, sis {fog}, fırtına {StormManager.IsStormy}");
                if (fog) { Vector3 back = Me.transform.position; yield return CrankHornFor(ms, false); Me.TeleportServer(back); }
                else yield return WaitFor(() => ms == null || ms.State != ShipState.Sailing, ms.WindowSeconds + ms.EtaSeconds + 30f);
                if (ms != null && ms.State == ShipState.Passed) Ok($"{kind.ToUpperInvariant()} geçti ({(fog ? "sis düdüğüyle" : "fener yanık")}, kazanç {nm.NightEarnings})");
                else Fail($"{kind} geçmedi: {(ms != null ? ms.State.ToString() : "yok")} (gece {nm.Mail})");
            }
            if (nm.Mail == MailState.Passed) Ok($"POSTA GEMİSİ: gecenin tüm posta gemileri geçti (bu adımda {n}, kazanç {nm.NightEarnings})");
            else Fail("posta gemisi geçmedi: " + nm.Mail);
        }

        /// <summary>Sıradaki (en erken geçecek) yoldaki posta gemisi.</summary>
        static Ship NextMailShip()
        {
            Ship best = null;
            foreach (var s in Ship.All)
                if (s != null && s.IsSpawned && s.IsMail && s.State == ShipState.Sailing && s.PassElapsed > 0f && (best == null || s.PassElapsed < best.PassElapsed)) best = s;
            return best;
        }

        /// <summary>Gece saatini geminin geçişine lead sn kalaya sar (yalnız ileri; gemi konumu saate bağlı).</summary>
        void RushToShip(Ship s, float lead)
        {
            var nm = NightManager.Instance;
            if (nm == null || s == null) return;
            float target = s.PassElapsed - lead;
            if (nm.NightElapsed < target) { nm.DebugSetElapsedServer(target); Log($"test: gece {(s.IsFlagship ? "amiral" : "posta")} gemisinin geçişine {lead:F0} sn kalaya sarıldı ({nm.ClockText})"); }
        }

        /// <summary>[QA 0.15.1] Bot hayaletse (hortlak / soğuk; gerçek oyun olayı) sonraki adımlar etkileşemez → test kancasıyla dirilt.</summary>
        IEnumerator EnsureAliveForTest(string why, Vector3 at)
        {
            if (Me == null || !Me.IsGhost) yield break;
            Log($"UYARI: host hayalet ({why}) → test kancasıyla diriltiliyor");
            Me.Life.ReviveServer(at);
            PlayerCold.DebugSetLocal(0f);
            yield return WaitFor(() => !Me.IsGhost, 3f);
            yield return new WaitForSeconds(0.5f);
        }
    }
}
