// [M4] Fırtına görünüşü + sesi (her istemcide yerel, ağdan gelen şiddet/esinti ile): kameraya bağlı yağmur parçacığı, karanlık gök
// (ay ışığı/ortam ışığı kısılır, bulut örtüsü, sis biraz koyulaşır), şimşek çakması (yönlü ışık + ortam + gök parlaması),
// mesafeye göre gecikmeli gök gürültüsü, ot/ağaç rüzgâr salınımı çarpanı (Fener/VertexColorLit _Wind), büyük dalgalar
// (WaterSurface.AmplitudeScale), sağanak + uluyan rüzgâr ambiyans katmanları, esinti "vuuş"u, yıldırım uyarısı (vızıltı + mavi ışık).
// Dokunulan her değer "son yazılan" ile karşılaştırılır: başka sistem (DayNightLighting/FogManager) yeni değer yazdıysa taban o olur,
// yoksa önceki taban kullanılır (birikme yok). Fırtına bitince tabanlar geri yazılır.
using System.Collections;
using System.Collections.Generic;
using Fener.Audio;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public partial class StormManager
    {
        sealed class FTrack
        {
            public float written = float.NaN, baseV;
            public bool has;
            public float Base(float cur) { if (!has || Mathf.Abs(cur - written) > 1e-5f) { baseV = cur; has = true; } return baseV; }
        }
        sealed class CTrack
        {
            public Color written, baseV; public bool has;
            public Color Base(Color cur) { if (!has || cur != written) { baseV = cur; has = true; } return baseV; }
        }

        DayNightLighting m_Lighting; float m_LightSearch;
        float m_ShownI, m_ShownGust, m_FlashT = 99f, m_FlashAmp;
        bool m_Touched;
        readonly FTrack m_LightI = new FTrack(), m_FogD = new FTrack(), m_SkyCloud = new FTrack(), m_SkyStars = new FTrack(), m_SkyExp = new FTrack();
        readonly CTrack m_LightC = new CTrack(), m_AmbSky = new CTrack(), m_AmbEq = new CTrack(), m_AmbGr = new CTrack(), m_FogC = new CTrack();
        Light m_TrackedLight; Material m_TrackedSky;
        ParticleSystem m_Rain; GameObject m_RainRoot; float m_RainCoverT; bool m_CamCovered;
        readonly Dictionary<Material, float> m_WindMats = new Dictionary<Material, float>();
        bool m_WindScanned; float m_WindApplied = 1f;
        float m_WaveApplied = 1f; bool m_WaveTouched;
        float m_AudWind = -1f, m_AudRain = -1f; bool m_RainSet;

        static readonly int s_WindId = Shader.PropertyToID("_Wind");
        static readonly int s_CloudId = Shader.PropertyToID("_CloudCover");
        static readonly int s_StarId = Shader.PropertyToID("_StarBrightness");
        static readonly int s_ExpId = Shader.PropertyToID("_Exposure");

        // ---------------------------------------------------------------- RPC'ler (herkeste)
        [Rpc(SendTo.ClientsAndHost)]
        void GustRpc(float peak)
        {
            if (PlayerController.Local != null && !IsCovered(PlayerController.Local.transform.position))
                AudioManager.Play2D("gust_whoosh", Mathf.Lerp(0.35f, 1f, peak));
        }

        void HandleGustChanged(float a, float b) { }

        [Rpc(SendTo.ClientsAndHost)]
        void FlashRpc(Vector3 skyPoint)
        {
            StartFlash(0.55f);
            ThunderAfter(skyPoint, 1f);
            RaiseLightning(skyPoint, false);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void DistantThunderRpc(Vector3 skyPoint, float vol) { ThunderAfter(skyPoint, vol); }

        [Rpc(SendTo.ClientsAndHost)]
        void WarnStrikeRpc(Vector3 top, Vector3 ground, float seconds)
        {
            AudioManager.Play("lightning_charge", ground + Vector3.up * 1f, 1f);
            StartCoroutine(WarnFx(ground + Vector3.up * 1.2f, seconds));
            if (!top.Equals(ground)) StartCoroutine(WarnFx(top, seconds));
            var me = PlayerController.Local;
            if (me != null && !me.IsGhost)
            {
                Vector3 d = me.transform.position - ground; float dy = Mathf.Abs(d.y); d.y = 0f;
                bool near = (d.magnitude < 9f && dy < 5f) || Vector3.Distance(me.transform.position, top) < 8f;
                if (near && !IsIndoors(me.transform.position))
                {
                    GameplayEvents.RaiseToast(Fener.Core.Loc.T("storm.toast.strikeNear"), ToastKind.Danger);
                    if (me.Look != null) me.Look.AddShake(0.2f);
                }
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void StrikeRpc(Vector3 top, Vector3 ground, bool lighthouse)
        {
            StartFlash(1f);
            AudioManager.Play("lightning_crack", top, 1f);
            AudioManager.Play2D("thunder", 0.9f);
            SpawnBolt(top + new Vector3(Random.Range(-15f, 15f), 70f, Random.Range(-15f, 15f)), top);
            if (!lighthouse) SpawnBolt(top, ground + Vector3.up * 0.3f, 0.18f);
            try { ParticlePresets.SpawnBreakBurst(lighthouse ? top : ground + Vector3.up * 1.5f, new Color(0.75f, 0.85f, 1f), 18); } catch { }
            var me = PlayerController.Local;
            if (me != null && me.Look != null)
            {
                float d = Vector3.Distance(me.transform.position, ground);
                if (d < 30f) me.Look.AddShake(Mathf.Lerp(0.9f, 0.15f, d / 30f));
            }
            RaiseLightning(top, true);
        }

        // ---------------------------------------------------------------- yerel efektler
        void StartFlash(float amp) { m_FlashAmp = m_FlashT < 0.6f ? Mathf.Max(amp, m_FlashAmp) : amp; m_FlashT = 0f; }

        float FlashValue()
        {
            float t = m_FlashT;
            if (t > 1.2f) return 0f;
            float v;
            if (t < 0.06f) v = 1f;
            else if (t < 0.12f) v = 0.25f;
            else if (t < 0.2f) v = 0.85f;
            else v = 0.85f * Mathf.Exp(-(t - 0.2f) * 6f);
            return v * m_FlashAmp;
        }

        void ThunderAfter(Vector3 at, float vol)
        {
            var cam = CurrentCamera();
            float dist = cam != null ? Vector3.Distance(cam.transform.position, at) : 600f;
            float delay = Mathf.Min(5f, dist / 343f);
            float v = vol * Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(150f, 1200f, dist));
            if (isActiveAndEnabled) StartCoroutine(PlayLater(delay, v));
        }

        static IEnumerator PlayLater(float s, float vol) { yield return new WaitForSeconds(s); AudioManager.Play2D("thunder", vol); }

        IEnumerator WarnFx(Vector3 at, float seconds)
        {
            var go = new GameObject("FX_StrikeWarn");
            go.transform.position = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.55f, 0.8f, 1f); l.range = 7f; l.intensity = 0f; l.shadows = LightShadows.None;
            ParticleSystem sp = null;
            try { sp = ParticlePresets.CreateSparkle(go.transform, 0.6f); } catch { }
            float t = 0f;
            while (t < seconds && go != null)
            {
                t += Time.deltaTime;
                float k = t / Mathf.Max(0.1f, seconds);
                l.intensity = (Random.value < 0.35f ? 0.2f : 1f) * Mathf.Lerp(0.8f, 4f, k);
                yield return null;
            }
            if (go != null) Destroy(go);
            _ = sp;
        }

        void SpawnBolt(Vector3 from, Vector3 to, float width = 0.45f)
        {
            var go = new GameObject("FX_Lightning");
            var lr = go.AddComponent<LineRenderer>();
            var mat = ParticlePresets.ResolveMaterial(ParticlePresets.MatSpark);
            if (mat != null) lr.sharedMaterial = mat;
            lr.useWorldSpace = true; lr.numCapVertices = 2;
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, width * 0.5f), new Keyframe(1f, width));
            lr.startColor = lr.endColor = new Color(0.85f, 0.92f, 1f, 1f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            int n = 14;
            lr.positionCount = n;
            Vector3 dir = to - from; float len = dir.magnitude;
            Vector3 side = Vector3.Cross(dir.normalized, Vector3.up); if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            Vector3 side2 = Vector3.Cross(dir.normalized, side.normalized);
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                float j = (i == 0 || i == n - 1) ? 0f : len * 0.05f * Mathf.Sin(u * Mathf.PI);
                lr.SetPosition(i, from + dir * u + side.normalized * Random.Range(-j, j) + side2 * Random.Range(-j, j));
            }
            var lgo = new GameObject("FX_LightningLight");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.position = to + Vector3.up * 2f;
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.8f, 0.88f, 1f); l.range = 35f; l.intensity = 8f; l.shadows = LightShadows.None;
            Destroy(go, 0.28f);
        }

        Camera CurrentCamera()
        {
            var p = PlayerController.Local;
            if (p != null && p.Look != null && p.Look.Camera != null && p.Look.Camera.isActiveAndEnabled) return p.Look.Camera;
            return Camera.main;
        }

        bool FindLighting()
        {
            if (m_Lighting != null) return true;
            m_LightSearch -= Time.deltaTime;
            if (m_LightSearch > 0f) return false;
            m_LightSearch = 2f;
            m_Lighting = FindFirstObjectByType<DayNightLighting>();
            return m_Lighting != null;
        }

        // ---------------------------------------------------------------- her kare
        void LateUpdate()
        {
            if (!IsSpawned) return;
            float dt = Time.deltaTime;
            var nm = NightManager.Instance;
            bool active = IsStormy && nm != null && nm.IsNight;
            float k = 1f - Mathf.Exp(-1.2f * dt);
            m_ShownI = Mathf.Lerp(m_ShownI, active ? m_Intensity.Value : 0f, k);
            m_ShownGust = Mathf.Lerp(m_ShownGust, active ? m_Gust.Value : 0f, 1f - Mathf.Exp(-4f * dt));
            m_FlashT += dt;
            float flash = active ? FlashValue() : 0f;
            if (!active && m_ShownI < 0.004f) { if (m_Touched) RestoreVisuals(); return; }
            m_Touched = true;
            ApplyLighting(m_ShownI, flash);
            ApplyRain(m_ShownI, m_ShownGust, dt);
            ApplyWindSway(m_ShownI, m_ShownGust);
            ApplyWaves(m_ShownI);
            ApplyAudio(m_ShownI, m_ShownGust);
        }

        void ApplyLighting(float i, float flash)
        {
            if (!FindLighting()) return;
            var light = m_Lighting.MainLight;
            Color flashC = new Color(0.82f, 0.88f, 1f);
            if (light != null)
            {
                m_TrackedLight = light;
                float bi = m_LightI.Base(light.intensity);
                Color bc = m_LightC.Base(light.color);
                float li = bi * Mathf.Lerp(1f, 0.4f, i) + flash * 2.4f;
                Color lc = Color.Lerp(bc, flashC, Mathf.Clamp01(flash));
                light.intensity = li; light.color = lc;
                m_LightI.written = li; m_LightC.written = lc;
            }
            float dark = Mathf.Lerp(1f, 0.6f, i);
            Color add = flashC * (flash * 0.35f);
            Color s = m_AmbSky.Base(RenderSettings.ambientSkyColor) * dark + add;
            Color e = m_AmbEq.Base(RenderSettings.ambientEquatorColor) * dark + add;
            Color g = m_AmbGr.Base(RenderSettings.ambientGroundColor) * dark + add * 0.5f;
            RenderSettings.ambientSkyColor = s; RenderSettings.ambientEquatorColor = e; RenderSettings.ambientGroundColor = g;
            m_AmbSky.written = s; m_AmbEq.written = e; m_AmbGr.written = g;

            float fd = m_FogD.Base(RenderSettings.fogDensity) * (1f + 0.9f * i);
            Color fc = Color.Lerp(m_FogC.Base(RenderSettings.fogColor), new Color(0.07f, 0.08f, 0.1f), 0.5f * i) + flashC * (flash * 0.12f);
            RenderSettings.fogDensity = fd; RenderSettings.fogColor = fc;
            m_FogD.written = fd; m_FogC.written = fc;

            var sky = RenderSettings.skybox;
            if (sky != null)
            {
                m_TrackedSky = sky;
                if (sky.HasProperty(s_CloudId)) { float v = Mathf.Lerp(m_SkyCloud.Base(sky.GetFloat(s_CloudId)), 1f, i); sky.SetFloat(s_CloudId, v); m_SkyCloud.written = v; }
                if (sky.HasProperty(s_StarId)) { float v = m_SkyStars.Base(sky.GetFloat(s_StarId)) * (1f - 0.9f * i); sky.SetFloat(s_StarId, v); m_SkyStars.written = v; }
                if (sky.HasProperty(s_ExpId)) { float b = m_SkyExp.Base(sky.GetFloat(s_ExpId)); float v = b * Mathf.Lerp(1f, 0.7f, i) + b * flash * 1.6f; sky.SetFloat(s_ExpId, v); m_SkyExp.written = v; }
            }
        }

        void ApplyRain(float i, float gust, float dt)
        {
            var cam = CurrentCamera();
            if (cam == null) return;
            if (m_Rain == null)
            {
                m_RainRoot = new GameObject("StormRain");
                try { m_Rain = ParticlePresets.CreateRain(m_RainRoot.transform, 36f, 1800f); } catch (System.Exception ex) { Debug.LogException(ex); }
                if (m_Rain == null) return;
            }
            Vector3 cp = cam.transform.position;
            Vector3 fwd = cam.transform.forward; fwd.y = 0f;
            m_RainRoot.transform.position = cp + (fwd.sqrMagnitude > 0.01f ? fwd.normalized * 6f : Vector3.zero) - WindDir * 4f * i;
            m_RainCoverT -= dt;
            if (m_RainCoverT <= 0f) { m_RainCoverT = 0.25f; m_CamCovered = IsIndoors(cp - Vector3.up * 0.5f); }
            var em = m_Rain.emission;
            em.rateOverTime = m_CamCovered || i < 0.12f ? 0f : Mathf.Lerp(250f, 2900f, Mathf.InverseLerp(0.12f, 1f, i));
            var vel = m_Rain.velocityOverLifetime;
            Vector3 w = WindDir * (1.5f + 7f * i + 6f * gust);
            vel.x = new ParticleSystem.MinMaxCurve(w.x * 0.85f, w.x * 1.15f);
            vel.z = new ParticleSystem.MinMaxCurve(w.z * 0.85f, w.z * 1.15f);
            if (!m_Rain.isPlaying) m_Rain.Play();
        }

        void DestroyRain()
        {
            if (m_RainRoot != null) Destroy(m_RainRoot);
            m_RainRoot = null; m_Rain = null;
        }

        void ApplyWindSway(float i, float gust)
        {
            if (!m_WindScanned)
            {
                m_WindScanned = true;
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (r == null) continue;
                    foreach (var m in r.sharedMaterials)
                        if (m != null && !m_WindMats.ContainsKey(m) && m.HasProperty(s_WindId) && m.GetFloat(s_WindId) > 0.0001f) m_WindMats[m] = m.GetFloat(s_WindId);
                }
            }
            float mult = 1f + 1.6f * i + 1.4f * gust;
            if (Mathf.Abs(mult - m_WindApplied) < 0.02f) return;
            m_WindApplied = mult;
            foreach (var kv in m_WindMats) if (kv.Key != null) kv.Key.SetFloat(s_WindId, kv.Value * mult);
        }

        void ApplyWaves(float i)
        {
            var ws = WaterSurface.Instance;
            if (ws == null) return;
            float a = 1f + 0.85f * i;
            if (Mathf.Abs(a - m_WaveApplied) < 0.03f && m_WaveTouched) return;
            ws.AmplitudeScale = a; m_WaveApplied = a; m_WaveTouched = true;
        }

        void ApplyAudio(float i, float gust)
        {
            float w = Mathf.Round(Mathf.Clamp01(0.1f + 0.75f * i + 0.25f * gust) * 20f) / 20f;
            float r = Mathf.Round(Mathf.Clamp01((i - 0.35f) / 0.65f) * 20f) / 20f;
            if (!Mathf.Approximately(w, m_AudWind)) { m_AudWind = w; AmbienceController.SetExtraLayer("storm_wind_howl", w); }
            if (!Mathf.Approximately(r, m_AudRain)) { m_AudRain = r; AmbienceController.SetExtraLayer("storm_rain_heavy", r); }
            bool wantRain = i > 0.12f;
            if (wantRain != AmbienceController.Raining && (wantRain || m_RainSet)) { AmbienceController.SetRain(wantRain || GameplayModifiers.AppliedModifier == ModifierType.Storm); m_RainSet = wantRain; }
        }

        void RestoreVisuals()
        {
            m_Touched = false;
            if (m_TrackedLight != null && m_LightI.has)
            {
                if (Mathf.Abs(m_TrackedLight.intensity - m_LightI.written) < 1e-5f) m_TrackedLight.intensity = m_LightI.baseV;
                if (m_TrackedLight.color == m_LightC.written) m_TrackedLight.color = m_LightC.baseV;
            }
            if (m_AmbSky.has && RenderSettings.ambientSkyColor == m_AmbSky.written) RenderSettings.ambientSkyColor = m_AmbSky.baseV;
            if (m_AmbEq.has && RenderSettings.ambientEquatorColor == m_AmbEq.written) RenderSettings.ambientEquatorColor = m_AmbEq.baseV;
            if (m_AmbGr.has && RenderSettings.ambientGroundColor == m_AmbGr.written) RenderSettings.ambientGroundColor = m_AmbGr.baseV;
            if (m_FogD.has && Mathf.Abs(RenderSettings.fogDensity - m_FogD.written) < 1e-6f) RenderSettings.fogDensity = m_FogD.baseV;
            if (m_FogC.has && RenderSettings.fogColor == m_FogC.written) RenderSettings.fogColor = m_FogC.baseV;
            if (m_TrackedSky != null)
            {
                if (m_SkyCloud.has && m_TrackedSky.HasProperty(s_CloudId)) m_TrackedSky.SetFloat(s_CloudId, m_SkyCloud.baseV);
                if (m_SkyStars.has && m_TrackedSky.HasProperty(s_StarId)) m_TrackedSky.SetFloat(s_StarId, m_SkyStars.baseV);
                if (m_SkyExp.has && m_TrackedSky.HasProperty(s_ExpId)) m_TrackedSky.SetFloat(s_ExpId, m_SkyExp.baseV);
            }
            m_LightI.has = m_LightC.has = m_AmbSky.has = m_AmbEq.has = m_AmbGr.has = m_FogD.has = m_FogC.has = false;
            m_SkyCloud.has = m_SkyStars.has = m_SkyExp.has = false;
            foreach (var kv in m_WindMats) if (kv.Key != null) kv.Key.SetFloat(s_WindId, kv.Value);
            m_WindApplied = 1f;
            if (m_WaveTouched && WaterSurface.Instance != null) WaterSurface.Instance.AmplitudeScale = 1f;
            m_WaveTouched = false; m_WaveApplied = 1f;
            if (m_AudWind > 0f) AmbienceController.SetExtraLayer("storm_wind_howl", 0f);
            if (m_AudRain > 0f) AmbienceController.SetExtraLayer("storm_rain_heavy", 0f);
            m_AudWind = m_AudRain = -1f;
            if (m_RainSet) { AmbienceController.SetRain(GameplayModifiers.AppliedModifier == ModifierType.Storm); m_RainSet = false; }
            if (m_Rain != null) { var em = m_Rain.emission; em.rateOverTime = 0f; }
            m_ShownI = 0f; m_ShownGust = 0f;
        }
    }
}
