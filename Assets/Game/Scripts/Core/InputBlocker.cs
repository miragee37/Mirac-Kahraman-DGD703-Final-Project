// Arayüz (menü, ayarlar, Tab listesi) açıkken oyun girdisini kesen ve imleci serbest bırakan merkezi sayaç.
// UI: InputBlocker.Add(this) / Remove(this). Anahtar tabanlı olduğu için aynı panel iki kez eklense de sayaç bozulmaz.
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Core
{
    public static class InputBlocker
    {
        static readonly HashSet<object> s_Blockers = new HashSet<object>();
        static int s_AnonymousCount;

        /// <summary>true: oyun girdisi (hareket, bakış, etkileşim) kapalı, imleç serbest.</summary>
        public static bool IsBlocked => s_Blockers.Count > 0 || s_AnonymousCount > 0;
        /// <summary>İmleç serbest mi? (IsBlocked ile aynı; ayrıca uygulama odakta değilse.)</summary>
        public static bool CursorUnlocked => IsBlocked || !Application.isFocused;
        public static int Count => s_Blockers.Count + s_AnonymousCount;
        public static event System.Action<bool> OnBlockChanged;

        public static void Add(object key)
        {
            if (key == null) { RequestUnlock(); return; }
            bool was = IsBlocked;
            s_Blockers.Add(key);
            if (was != IsBlocked) OnBlockChanged?.Invoke(IsBlocked);
        }

        public static void Remove(object key)
        {
            if (key == null) { ReleaseUnlock(); return; }
            bool was = IsBlocked;
            s_Blockers.Remove(key);
            if (was != IsBlocked) OnBlockChanged?.Invoke(IsBlocked);
        }

        public static bool Contains(object key) => key != null && s_Blockers.Contains(key);

        /// <summary>Hata ayıklama: açık engelleyicilerin adları.</summary>
        public static string Describe()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var b in s_Blockers) sb.Append(b is Object o && o != null ? o.name : b?.GetType().Name).Append(' ');
            if (s_AnonymousCount > 0) sb.Append("anon×").Append(s_AnonymousCount);
            return sb.ToString().Trim();
        }

        /// <summary>Anahtarsız sayaç arttırma (her RequestUnlock için bir ReleaseUnlock gerekir).</summary>
        public static void RequestUnlock()
        {
            bool was = IsBlocked; s_AnonymousCount++;
            if (was != IsBlocked) OnBlockChanged?.Invoke(IsBlocked);
        }
        public static void ReleaseUnlock()
        {
            bool was = IsBlocked; s_AnonymousCount = Mathf.Max(0, s_AnonymousCount - 1);
            if (was != IsBlocked) OnBlockChanged?.Invoke(IsBlocked);
        }

        /// <summary>Sahne değişiminde vb. her şeyi temizler.</summary>
        public static void Clear()
        {
            bool was = IsBlocked;
            s_Blockers.Clear(); s_AnonymousCount = 0;
            if (was != IsBlocked) OnBlockChanged?.Invoke(IsBlocked);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Blockers.Clear(); s_AnonymousCount = 0; OnBlockChanged = null; }
    }
}
