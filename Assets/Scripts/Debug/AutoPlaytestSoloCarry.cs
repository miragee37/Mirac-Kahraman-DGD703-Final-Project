// [SOLO] Otomatik test adımı: iki kişilik eşyayı (varil, uzun boru, mancınık/vinç/zipline parçası, hazine sandığı) tek kişi taşıyabiliyor mu?
// "-autotest -autotest-scenario solocarry": tek başına oturumda kaldırıp yavaş taşıma (koşu/zıplama yok), çok oyunculuda yardımcısız sürükleme.
// Sadece -autotest ile çalışır; normal oyunda hiçbir şey yapmaz.
using System.Collections;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Visual;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest
    {
        IEnumerator SoloCarryScenario()
        {
            Step("SOLO: iki kişilik eşyayı tek kişi taşıma");
            yield return new WaitForSeconds(1f);
            var g = FindBarrel(Me.transform.position, 250f);
            if (g == null) { Fail("solo taşıma: sahnede iki kişilik eşya yok"); yield break; }
            Log($"solo taşıma hedefi: {g.DisplayName} @ {g.transform.position} (kütle {g.Mass:F0}, yardımcı yok={Grabbable.NoHelperAvailable})");
            yield return Go(g.transform.position, 1.6f, 60f, false, "iki kişilik eşyaya");
            for (int i = 0; i < 10; i++) { Look(g.Body.worldCenterOfMass); yield return null; }
            Log($"ipucu: '{Me.Interactor.CurrentPrompt}'");
            yield return GrabTarget(g);
            if (!Me.Carry.IsCarrying) yield break;

            yield return new WaitForSeconds(0.6f);
            bool solo = Grabbable.NoHelperAvailable;
            Log($"tutuldu: kaldırma={g.IsSoloHeavyLift} sürükleme={g.IsDragged} havada={g.IsLifted} hız çarpanı={Me.Carry.CarrySpeedMultiplier:F2} ipucu '{Me.Carry.CarryHint}'");
            if (solo && !g.IsSoloHeavyLift) Fail("solo taşıma: tek başına oturumda eşya kaldırılmadı");
            if (!solo && !g.IsDragged) Fail("solo taşıma: çok oyunculuda yardımcısız sürükleme durumu yok");

            // fenere doğru koşmayı dene (koşu engelli olmalı), 10 sn yürü
            Vector3 start = g.transform.position;
            Vector3 goal = IslandAnchors.FuelIntakePos;
            float t = 0f; bool sprinted = false; float y0 = Me.transform.position.y, maxY = y0;
            while (t < 10f && Me.Carry.IsCarrying)
            {
                Vector3 d = goal - Me.transform.position; d.y = 0f;
                if (d.magnitude < 2.5f) break;
                Me.Look.SetYaw(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); Me.Look.SetPitch(10f);
                SetKeys(Key.W, Key.LeftShift, t > 3f && t < 3.3f ? Key.Space : Key.W);
                if (Me.IsSprinting) sprinted = true;
                if (t < 3f) maxY = y0 = Me.transform.position.y; // zıplama denemesi (3.0–3.3 sn) öncesi taban
                else if (t < 3.9f) maxY = Mathf.Max(maxY, Me.transform.position.y);
                t += Time.deltaTime;
                yield return null;
            }
            Release();
            yield return Shot(solo ? "solo_heavy_carry" : "solo_drag");
            float moved = FenerUtil.Flat(g.transform.position - start).magnitude;
            Log($"solo taşıma: {moved:F1} m / {t:F1} sn, hâlâ elde={Me.Carry.IsCarrying}, koştu mu={sprinted}, stamina={Me.Stamina01:F2}");
            if (sprinted) Fail("solo taşıma: iki kişilik eşyayla koşulabildi");
            if (solo && maxY - y0 > 0.45f) Fail("solo taşıma: ağır yükle zıplanabildi");
            if (moved < 3f) Fail($"solo taşıma: eşya taşınamadı ({moved:F1} m)"); else Ok($"SOLO TAŞIMA {moved:F1} m ({(solo ? "kaldırarak" : "sürükleyerek")})");

            // yakıt kabıysa gece ağza dökmeyi dene
            var nm = NightManager.Instance;
            if (g != null && g.GetComponent<FuelContainer>() != null && nm != null && nm.IsNight && Me.Carry.IsCarrying) yield return PourFuel();
            if (Me.Carry.IsCarrying) Me.Carry.RequestDrop();
            yield return new WaitForSeconds(0.5f);
        }
    }
}
