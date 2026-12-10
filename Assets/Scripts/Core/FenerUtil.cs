// Split from Layers.cs (one type per file).
using UnityEngine;

namespace Fener.Core
{
    /// <summary>Küçük matematik/yardımcılar.</summary>
    public static class FenerUtil
    {
        public static float Damp(float current, float target, float sharpness, float dt) => Mathf.Lerp(current, target, 1f - Mathf.Exp(-sharpness * dt));
        public static Vector3 Damp(Vector3 current, Vector3 target, float sharpness, float dt) => Vector3.Lerp(current, target, 1f - Mathf.Exp(-sharpness * dt));
        public static Quaternion Damp(Quaternion current, Quaternion target, float sharpness, float dt) => Quaternion.Slerp(current, target, 1f - Mathf.Exp(-sharpness * dt));
        public static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>Komut satırı argümanı (ör. "-nickname Ali"). Yoksa null.</summary>
        public static string GetArg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], name, System.StringComparison.OrdinalIgnoreCase))
                    return i + 1 < args.Length ? args[i + 1] : "";
            return null;
        }
        public static bool HasArg(string name) => GetArg(name) != null;
    }
}
