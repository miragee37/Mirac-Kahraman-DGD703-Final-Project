// [PLAYGROUND] Publisher deneme sürümü: Island sahnesi "hepsi kurulu" modda (gece/kota/ihtar yok, sınırsız akçe, F4 menüsü).
// FENER_PLAYGROUND tanımıyla derlenir (GameBuilder.BuildPlaygroundBatch → BeaconKeepers_Playground_0.15\BeaconKeepers_Playground.exe).
// Test için normal build'de "-playground" komut satırı argümanı da açar. Sunucu tarafı mantık: Gameplay/PlaygroundDirector.cs.
using UnityEngine;

namespace Fener.Core
{
    public static class Playground
    {
        public const string Version = "0.15.5";
        static int s_Cached = -1;

        /// <summary>Bu süreç playground modunda mı (FENER_PLAYGROUND ya da "-playground").</summary>
        public static bool IsActive
        {
            get
            {
#if FENER_PLAYGROUND
                return true;
#else
                if (s_Cached < 0)
                {
                    s_Cached = 0;
                    try { foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-playground") { s_Cached = 1; break; } }
                    catch { }
                }
                return s_Cached == 1;
#endif
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Cached = -1;
    }
}
