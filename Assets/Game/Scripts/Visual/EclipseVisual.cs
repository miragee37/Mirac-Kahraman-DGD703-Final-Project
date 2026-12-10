// [M5 sanat] AY TUTULMASI ("Kör Gece") görseli. Çalışma zamanı API'si: EclipseVisual.SetAmount(0..1) (yerel, ağsız — her istemci kendi çağırır).
// 0 = normal gece, 1 = tam tutulma: ay ışığı neredeyse söner ve kızıla döner, ortam ışığı kısılır, sis koyulaşır, gökyüzündeki ay diski
// "kan ayı"na döner (Fener/Sky _Eclipse), ay halesi kaybolur, yıldızlar belirginleşir. Gün batımında (nightBlend 0) etkisizdir.
// Uygulama DayNightLighting.Apply() sonunda Modulate ile yapılır → TransitionTo / SetPhase ile çakışmaz. Sahne yüklenince 0'a döner.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fener.Visual
{
    public static class EclipseVisual
    {
        // ---- profil (tam tutulmada); ayarlanabilir
        public static float LightIntensityMul = 0.1f;
        public static Color LightColor = new Color(0.78f, 0.34f, 0.26f);
        public static float AmbientMul = 0.42f;
        public static Color AmbientTint = new Color(1.0f, 0.78f, 0.82f);
        public static Color FogColor = new Color(0.032f, 0.022f, 0.036f);
        public static float FogDensityMul = 1.3f;
        public static float ShadowStrengthMul = 0.35f;
        public static Color WaterReflect = new Color(0.07f, 0.035f, 0.045f);

        static readonly int EclipseId = Shader.PropertyToID("_Eclipse");
        static readonly int ReflectId = Shader.PropertyToID("_ReflectColor");
        static float s_Amount;

        /// <summary>Şu anki tutulma miktarı (0..1).</summary>
        public static float Amount => s_Amount;

        /// <summary>Tutulma miktarını ayarla (0 = yok, 1 = tam). Anında uygular; yumuşak geçiş için her kare çağır ya da AnimateTo kullan.</summary>
        public static void SetAmount(float amount)
        {
            amount = Mathf.Clamp01(amount);
            s_Target = -1f;
            if (Mathf.Approximately(amount, s_Amount)) return;
            s_Amount = amount;
            Reapply();
        }

        /// <summary>Hedef miktara 'seconds' saniyede yumuşak geçiş (sahnedeki DayNightLighting'in Update'i sürer).</summary>
        public static void AnimateTo(float amount, float seconds)
        {
            amount = Mathf.Clamp01(amount);
            if (seconds <= 0.01f) { SetAmount(amount); return; }
            s_Target = amount; s_Speed = Mathf.Abs(amount - s_Amount) / seconds;
        }

        public static void Reset() => SetAmount(0f);

        static float s_Target = -1f, s_Speed;
        static int s_LastTick = -1;

        /// <summary>DayNightLighting.Update çağırır (geçiş varsa ilerletir).</summary>
        internal static void Tick(float dt)
        {
            if (s_Target < 0f || s_LastTick == Time.frameCount) return;
            s_LastTick = Time.frameCount;
            s_Amount = Mathf.MoveTowards(s_Amount, s_Target, s_Speed * dt);
            if (Mathf.Approximately(s_Amount, s_Target)) s_Target = -1f;
            Reapply();
        }

        static void Reapply()
        {
            var all = Object.FindObjectsByType<DayNightLighting>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (all.Length == 0) ApplySkyOnly(RenderSettings.skybox, s_Amount);
            foreach (var d in all) d.Apply();
        }

        static void ApplySkyOnly(Material sky, float e)
        {
            if (sky != null && sky.HasProperty(EclipseId)) sky.SetFloat(EclipseId, e);
        }

        /// <summary>DayNightLighting.Apply() sonunda çağrılır: preset'lerden hesaplanmış değerleri tutulmaya göre bastırır.</summary>
        internal static void Modulate(Light mainLight, Material sky, Material water, float nightT)
        {
            float e = s_Amount * Mathf.Clamp01(nightT);
            ApplySkyOnly(sky, e);
            if (e <= 0.0001f) return;
            float s = Mathf.SmoothStep(0f, 1f, e);
            if (mainLight != null)
            {
                mainLight.intensity *= Mathf.Lerp(1f, LightIntensityMul, s);
                mainLight.color = Color.Lerp(mainLight.color, LightColor, s);
                mainLight.shadowStrength *= Mathf.Lerp(1f, ShadowStrengthMul, s);
            }
            Color tint = Color.Lerp(Color.white, AmbientTint, s) * Mathf.Lerp(1f, AmbientMul, s);
            RenderSettings.ambientSkyColor = Mul(RenderSettings.ambientSkyColor, tint);
            RenderSettings.ambientEquatorColor = Mul(RenderSettings.ambientEquatorColor, tint);
            RenderSettings.ambientGroundColor = Mul(RenderSettings.ambientGroundColor, tint);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, FogColor, s);
            RenderSettings.fogDensity *= Mathf.Lerp(1f, FogDensityMul, s);
            if (water != null && water.HasProperty(ReflectId))
                water.SetColor(ReflectId, Color.Lerp(water.GetColor(ReflectId), WaterReflect, s));
        }

        static Color Mul(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            s_Amount = 0f; s_Target = -1f;
            SceneManager.sceneLoaded -= OnSceneLoaded; SceneManager.sceneLoaded += OnSceneLoaded;
            Application.quitting -= OnQuit; Application.quitting += OnQuit;
        }
        static void OnSceneLoaded(Scene s, LoadSceneMode m) { if (m == LoadSceneMode.Single) { s_Target = -1f; s_Amount = 0f; ApplySkyOnly(RenderSettings.skybox, 0f); } }
        static void OnQuit() { s_Amount = 0f; s_Target = -1f; ApplySkyOnly(RenderSettings.skybox, 0f); }
    }
}
