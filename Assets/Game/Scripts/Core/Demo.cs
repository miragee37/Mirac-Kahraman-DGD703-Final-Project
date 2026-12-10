// [DEMO] Demo sürümü: Martı Adası, [M1] TEK UZUN GECE (Gece 1, 20 dk). Başarınca Demo Sonu mektubu; sonra aynı gece
// tekrar oynanabilir (gece numarası ilerlemez). FENER_DEMO tanımıyla derlenir (GameBuilder.BuildDemoBatch → Build_Demo\BeaconKeepers_Demo.exe).
// Test için normal build'de "-demo" komut satırı argümanı da demo modunu açar.
using UnityEngine;

namespace Fener.Core
{
    public static class Demo
    {
        /// <summary>Demoda oynanabilen son gece (1 tabanlı).</summary>
        public const int LastNight = 1;

        /// <summary>[DEMO CİLA] Demo Sonu mektubundaki "İstek listene ekle" düğmesi. YER TUTUCU: Steam sayfası açılınca
        /// gerçek uygulama bağlantısıyla değiştir (https://store.steampowered.com/app/APPID/Beacon_Keepers/).</summary>
        public const string StoreUrl = "https://store.steampowered.com/";

        /// <summary>[DEMO CİLA] Demo "Bir gece daha" tekrarında kasa mancınığın sıradaki parçasına (çerçeve 120) yetmiyorsa kasaya eklenen avans tavanı.</summary>
        public const int ReplayCatapultAdvanceMax = 150;

        static int s_Cached = -1;

        public static bool IsDemo
        {
            get
            {
#if FENER_DEMO
                return true;
#else
                if (s_Cached < 0)
                {
                    s_Cached = 0;
                    try { foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-demo") { s_Cached = 1; break; } }
                    catch { }
                }
                return s_Cached == 1;
#endif
            }
        }

        /// <summary>Bu gece sonucundan sonra demo bitiyor mu (nightNumber 1 tabanlı).</summary>
        public static bool EndsAfter(int nightNumber) => IsDemo && nightNumber >= LastNight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Cached = -1;
    }
}
