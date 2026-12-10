// Split from FlareRamp.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>[M4] Uçan fişek + patlama ışığı (her eşte yerel; host'taki kopya sunucu AI'si için de ışık kaynağı).</summary>
    public class FlareShellFlight : MonoBehaviour
    {
        GameObject m_Shell; Vector3 m_From, m_To; float m_Flight, m_Delay, m_T, m_Range, m_Life; bool m_Mis, m_Burst;
        LightSource m_Ls; Light m_Light; float m_BaseI;

        public void Setup(GameObject prefab, Vector3 from, Vector3 to, float flight, float delay, bool misfire, float range)
        {
            m_From = from; m_To = to; m_Flight = Mathf.Max(0.2f, flight); m_Delay = delay; m_Mis = misfire; m_Range = range;
            transform.position = from;
            if (prefab != null)
            {
                m_Shell = Instantiate(prefab, transform, false);
                foreach (var c in m_Shell.GetComponentsInChildren<Collider>(true)) Destroy(c);
                var spark = m_Shell.transform.Find("Spark");
                try { ParticlePresets.CreateFlareSparks(spark != null ? spark : m_Shell.transform); } catch { }
                m_Shell.SetActive(false);
            }
        }

        Vector3 At(float u)
        {
            // yay: düz hat + yukarı kambur (ters gidende alçak)
            float arc = m_Mis ? 1.5f : 6f;
            return Vector3.Lerp(m_From, m_To, u) + Vector3.up * (4f * arc * u * (1f - u));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (m_Delay > 0f)
            {
                m_Delay -= dt;
                if (m_Delay <= 0f)
                {
                    if (m_Shell != null) m_Shell.SetActive(true);
                    Sfx.Play(Sfx.FlareIgnite, m_From, 0.7f, 1.2f);
                    // [Ses M4–M6] uçan fişek ıslığı (ters giden: yalpalayan cızırtı), fişeği izler
                    m_Whistle = Fener.Audio.AudioManager.PlayAttached(m_Mis ? "flare_dud" : "flare_whistle", m_Shell != null ? m_Shell.transform : transform, false, 1f, m_Mis ? 1f : 2.3f / m_Flight);
                }
                return;
            }
            if (!m_Burst)
            {
                m_T += dt / m_Flight;
                float u = Mathf.Clamp01(m_T);
                Vector3 p = At(u), q = At(Mathf.Min(1f, u + 0.02f));
                if (m_Shell != null) { m_Shell.transform.position = p; if ((q - p).sqrMagnitude > 1e-6f) m_Shell.transform.rotation = Quaternion.LookRotation(q - p); }
                if (u >= 1f) Burst();
                return;
            }
            m_Life -= dt;
            float sink = m_Mis ? 0.2f : 1.1f;
            transform.position += Vector3.down * sink * dt;
            float fade = Mathf.Clamp01(m_Life / 3f);
            if (m_Light != null) m_Light.intensity = m_BaseI * fade * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 9f, m_From.x));
            if (m_Ls != null) m_Ls.intensityFactor = Mathf.Max(0.05f, fade);
            if (m_Life <= 0f) Destroy(gameObject);
        }

        void Burst()
        {
            m_Burst = true;
            if (m_Shell != null) Destroy(m_Shell);
            transform.position = m_To;
            m_Life = m_Mis ? 3f : StationAnchors.FlareBurnSeconds;
            var lgo = new GameObject("BurstLight"); lgo.transform.SetParent(transform, false);
            m_Light = lgo.AddComponent<Light>();
            m_Light.type = LightType.Point; m_Light.color = m_Mis ? new Color(1f, 0.45f, 0.25f) : new Color(1f, 0.82f, 0.62f);
            m_Light.range = m_Mis ? 9f : m_Range + 6f; m_Light.intensity = m_Mis ? 4f : 9f; m_Light.shadows = LightShadows.None;
            m_BaseI = m_Light.intensity;
            m_Ls = lgo.AddComponent<LightSource>();
            m_Ls.shape = LightSourceShape.Sphere; m_Ls.range = m_Mis ? 7f : m_Range; m_Ls.freezesWraiths = true; m_Ls.requireLineOfSight = false;
            m_Ls.controlledLight = null; m_Ls.IsOn = true;
            try { ParticlePresets.SpawnBreakBurst(m_To, m_Mis ? new Color(1f, 0.5f, 0.2f) : new Color(1f, 0.9f, 0.6f), m_Mis ? 14 : 28); } catch { }
            Fener.Audio.AudioManager.StopHandle(m_Whistle, 0.05f);
            Sfx.Play("flare_pop", m_To, m_Mis ? 0.75f : 1f, m_Mis ? 1.25f : 1f); // [Ses M4–M6] "pof" + çıtırtı (ters giden: küçük, tiz)
        }
        Fener.Audio.SoundHandle m_Whistle;
    }
}
