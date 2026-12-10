// [M4] Soğuk barı (GDD Gece 3: "soğuk barı SADECE denizde ve fırtınada"). Yerel oyuncunun soğuğu SAHİPTE hesaplanır (0..1),
// sunucu bayılma isteğini doğrular (StormManager.FaintRpc) ve saniyede bir rapor edilen değeri tutar (StormManager.ServerCold).
// Artar: denizde (OceanBounds.LocalInWater; bodrum hariç) ve fırtınalı gecede açıkta (iç mekân / sıcak kaynak yanı değil; çatı altı yarı hız).
// Azalır: kamp ateşi / soba / kayıtlı sıcak kaynak yanında hızlı, içeride orta, fırtına dışında yavaş. Kızarmış şiş: −0.3 + 45 sn yarı hızda üşüme.
// Etkiler: ≥0.5 titreme (küçük kamera sarsıntısı + diş takırtısı), ≥0.6 yavaşlama (en çok ×0.72), stamina dolumu düşer (en çok ×0.45);
// ≥0.75 uyarı, ≥0.9 tehlike uyarısı, 1.0'da (yalnız fırtınalı gece) bayılma → mevcut hayalet yolu (PlayerLife.KnockOutServer).
// Fırtına dışında denizde tavan 0.85 (GDD: denize düşen ölmez).
using System;
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Player;
using Fener.Visual;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Isı kaynakları kaydı: kamp ateşi (Campfire.IsWarming) + kulübe sobası yerleşik; şömine vb. kendi kaydını ekler.</summary>
    public static class WarmthSources
    {
        public delegate bool Query(Vector3 pos);
        static readonly List<Query> s_Queries = new List<Query>();

        /// <summary>Kulübe sobası yerleşik kaynak (IslandAnchors.CabinStove, 3.2 m). Şömine kodu kendi kaydını yapınca kapatabilir.</summary>
        public static bool IncludeCabinStove = true;
        public static float CabinStoveRadius = 3.2f;

        /// <summary>Özel sorgu kaydı (ör. şömine: yanıyorsa ve yakınsa true).</summary>
        public static void Register(Query q) { if (q != null && !s_Queries.Contains(q)) s_Queries.Add(q); }
        public static void Unregister(Query q) { if (q != null) s_Queries.Remove(q); }

        /// <summary>Nokta kaynak kaydı: t çevresinde radius (yatay) ve ±2.5 m dikey; isActive null ise hep sıcak. Dönen sorguyla Unregister edin.</summary>
        public static Query RegisterPoint(Transform t, float radius, Func<bool> isActive = null)
        {
            Query q = p =>
            {
                if (t == null || (isActive != null && !isActive())) return false;
                Vector3 d = p - t.position; float dy = d.y; d.y = 0f;
                return d.sqrMagnitude <= radius * radius && Mathf.Abs(dy) < 2.5f;
            };
            Register(q);
            return q;
        }

        /// <summary>Nokta bir ısı kaynağının yanında mı?</summary>
        public static bool IsWarm(Vector3 pos)
        {
            if (Campfire.IsWarming(pos)) return true;
            if (IncludeCabinStove)
            {
                Vector3 d = pos - IslandAnchors.CabinStove; float dy = d.y; d.y = 0f;
                if (d.sqrMagnitude <= CabinStoveRadius * CabinStoveRadius && Mathf.Abs(dy) < 2.5f) return true;
            }
            for (int i = s_Queries.Count - 1; i >= 0; i--)
            {
                var q = s_Queries[i];
                if (q == null) { s_Queries.RemoveAt(i); continue; }
                try { if (q(pos)) return true; } catch (Exception e) { Debug.LogException(e); s_Queries.RemoveAt(i); }
            }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Queries.Clear(); IncludeCabinStove = true; CabinStoveRadius = 3.2f; }
    }

    /// <summary>Yerel oyuncunun soğuk barı (sahipte). StormManager.Update her istemcide Tick'ler.</summary>
    public static class PlayerCold
    {
        public const float ShiverAt = 0.5f, SlowAt = 0.6f, WarnAt = 0.75f, DangerAt = 0.9f;

        /// <summary>Yerel oyuncunun soğuğu 0..1.</summary>
        public static float Local01 { get; private set; }
        /// <summary>Son karede: denizde / açıkta fırtınada / ısı kaynağı yanında / iç mekânda (HUD, test).</summary>
        public static bool LocalInSea { get; private set; }
        public static bool LocalExposed { get; private set; }
        public static bool LocalWarm { get; private set; }
        public static bool LocalIndoors { get; private set; }
        /// <summary>Soğuk şu an artıyor mu (HUD oku).</summary>
        public static bool Rising { get; private set; }
        public static bool Shivering => Local01 >= ShiverAt;
        /// <summary>Test: sayaç dondurulur (DebugSetLocal değeri sabit kalır).</summary>
        public static bool DebugFreeze;

        static float s_GlowUntil, s_ShakeT, s_ChatterT, s_ReportT, s_Reported = -1f, s_CoverT, s_FaintRetry;
        static bool s_Covered, s_Warned, s_Dangered, s_FaintSent;
        static OceanBounds s_Ocean; static float s_OceanSearch;

        /// <summary>Sahip: anında ısınma (kızarmış şiş) + glowSeconds boyunca yarı hızda üşüme.</summary>
        public static void AddWarmthLocal(float amount, float glowSeconds)
        {
            Local01 = Mathf.Clamp01(Local01 - Mathf.Max(0f, amount));
            s_GlowUntil = Mathf.Max(s_GlowUntil, Time.time + glowSeconds);
            if (amount > 0f && NightManager.Instance != null && NightManager.Instance.IsNight && (StormManager.IsStormy || Local01 > 0.05f))
                GameplayEvents.RaiseToast(Loc.T("cold.toast.skewer"), ToastKind.Good);
        }

        /// <summary>Test: yerel soğuğu doğrudan ayarla.</summary>
        public static void DebugSetLocal(float v) { Local01 = Mathf.Clamp01(v); }

        static void ApplyMultipliers(PlayerController p, float c)
        {
            if (p == null) return;
            p.ColdSpeedMultiplier = c < SlowAt ? 1f : Mathf.Lerp(1f, 0.72f, (c - SlowAt) / (1f - SlowAt));
            p.ColdStaminaRegenMultiplier = c < ShiverAt ? 1f : Mathf.Lerp(1f, 0.45f, (c - ShiverAt) / (1f - ShiverAt));
        }

        static bool LocalInWater()
        {
            if (s_Ocean == null)
            {
                s_OceanSearch -= Time.deltaTime;
                if (s_OceanSearch > 0f) return false;
                s_OceanSearch = 2f;
                s_Ocean = UnityEngine.Object.FindFirstObjectByType<OceanBounds>();
                if (s_Ocean == null) return false;
            }
            return s_Ocean.LocalInWater;
        }

        internal static void Tick(float dt)
        {
            var p = PlayerController.Local;
            if (p == null || !p.IsSpawned) { Local01 = 0f; Rising = false; return; }
            if (p.IsGhost)
            {
                Local01 = 0f; Rising = false; s_FaintSent = false; s_Warned = s_Dangered = false;
                ApplyMultipliers(p, 0f);
                Report(dt, true);
                return;
            }
            var nm = NightManager.Instance;
            bool night = nm != null && nm.IsNight;
            bool storm = night && StormManager.IsStormy;
            Vector3 pos = p.transform.position;

            bool inSea = LocalInWater();
            bool warm = WarmthSources.IsWarm(pos);
            bool indoors = StormManager.IsIndoors(pos);
            s_CoverT -= dt;
            if (s_CoverT <= 0f) { s_CoverT = 0.3f; s_Covered = StormManager.IsCovered(pos); }
            bool covered = indoors || s_Covered;
            float inten = StormManager.Intensity;

            float rate;
            if (inSea) rate = storm ? 1f / 22f : 1f / 32f;
            else if (warm) rate = -1f / 10f;
            else if (storm && !indoors)
            {
                float k = Mathf.Max(0f, inten - 0.15f) / 0.85f;
                rate = k * (covered ? 0.45f : 1f) / 130f;
                if (rate <= 0.0001f) rate = -1f / 90f;
            }
            else if (indoors) rate = -1f / 35f;
            else rate = -1f / 70f;
            if (rate > 0f && Time.time < s_GlowUntil) rate *= 0.5f;

            LocalInSea = inSea; LocalWarm = warm; LocalIndoors = indoors;
            LocalExposed = storm && !covered && !inSea;
            Rising = rate > 0f;

            if (!DebugFreeze)
            {
                float cap = storm ? 1f : 0.85f;
                float c = Local01 + rate * dt;
                if (rate > 0f) c = Local01 >= cap ? Local01 : Mathf.Min(c, cap);
                Local01 = Mathf.Clamp01(c);
            }
            float cold = Local01;
            ApplyMultipliers(p, cold);

            // titreme: küçük kamera sarsıntısı + diş takırtısı
            if (cold >= ShiverAt)
            {
                float s = Mathf.InverseLerp(ShiverAt, 1f, cold);
                s_ShakeT -= dt;
                if (s_ShakeT <= 0f && p.Look != null) { s_ShakeT = 0.2f; p.Look.AddShake(Mathf.Lerp(0.07f, 0.17f, s)); }
                s_ChatterT -= dt;
                if (s_ChatterT <= 0f)
                {
                    s_ChatterT = UnityEngine.Random.Range(Mathf.Lerp(4.5f, 2.2f, s), Mathf.Lerp(6f, 3.2f, s));
                    Sfx.Play("teeth_chatter", pos + Vector3.up * 1.6f, Mathf.Lerp(0.6f, 1f, s));
                }
            }
            else { s_ShakeT = 0f; s_ChatterT = 1.2f; }

            // uyarılar (ilke C: bayılmadan önce iki kez)
            if (cold >= WarnAt && !s_Warned) { s_Warned = true; GameplayEvents.RaiseToast(Loc.T("cold.toast.freezing"), ToastKind.Warning); }
            if (cold >= DangerAt && !s_Dangered && storm) { s_Dangered = true; GameplayEvents.RaiseToast(Loc.T("cold.toast.danger"), ToastKind.Danger); }
            if (cold < 0.6f) { s_Warned = false; s_Dangered = false; }

            // bayılma (yalnız fırtınalı gece; sunucu doğrular)
            if (s_FaintSent) { s_FaintRetry -= dt; if (s_FaintRetry <= 0f) s_FaintSent = false; }
            if (storm && cold >= 0.999f && !s_FaintSent && StormManager.Instance != null)
            {
                s_FaintSent = true; s_FaintRetry = 3f;
                StormManager.Instance.RequestFaintLocal();
            }
            Report(dt, false);
        }

        static void Report(float dt, bool force)
        {
            s_ReportT -= dt;
            if (s_ReportT > 0f && !force) return;
            if (Mathf.Abs(s_Reported - Local01) < 0.02f) { if (s_ReportT <= 0f) s_ReportT = 1f; return; }
            s_ReportT = 1f; s_Reported = Local01;
            if (StormManager.Instance != null) StormManager.Instance.ReportColdLocal(Local01);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Local01 = 0f; s_GlowUntil = 0f; s_Reported = -1f; s_Warned = s_Dangered = s_FaintSent = false; DebugFreeze = false; s_Ocean = null;
        }
    }
}
