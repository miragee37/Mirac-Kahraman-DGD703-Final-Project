// [M3 UI] Dükkân sekmeleri/kurulum sayfası, HUD istasyon etiketi (kısa/tamam), kurulum göstergeleri (vinç, sapan, yay, yağ).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM3UI()
        {
            // ---- dükkân
            A("st.desc.autohorn", "Gemi gelince kendi öter. Yayını kurmayı unutmayın.", "Blows by itself when a ship comes. Remember to wind it.");
            A("st.desc.gullhorn", "Martıya balık verin, o da kornaya basar. Çoğu zaman.", "Feed the gull a fish and it honks the horn. Mostly.");
            A("st.shop.tabUpgrades", "Yükseltmeler", "Upgrades");
            A("st.shop.tabInstalls", "Kurulumlar", "Stations");
            A("st.shop.tabInstallsN", "Kurulumlar {0}", "Stations {0}");
            A("st.shop.tag.sane", "aklı başında", "the sensible one");
            A("st.shop.tag.mad", "deli işi", "the mad one");
            // ---- HUD istasyon etiketi
            A("st.hudShort", "İstasyon {0}/{1}", "Stations {0}/{1}");
            A("st.hudDone", "İstasyon tamam!", "Station complete!");
            // ---- kurulum göstergeleri
            A("g.crane", "Sepet", "Basket");
            A("g.crane.up", "sarılıyor", "winding up");
            A("g.crane.down", "salınıyor", "paying out");
            A("g.crane.hold", "mandalda", "on the latch");
            A("g.crane.slip", "geri kayıyor", "slipping back");
            A("g.crane.frayed", "Halat yıpranmış!", "Rope is fraying!");
            A("g.crane.snapped", "Halat koptu.", "The rope snapped.");
            A("g.crane.lo", "Kumsal", "Beach");
            A("g.crane.hi", "Tepe", "Top");
            A("g.crane.hint", "Tamburun sağ yarısı sarar, sol yarısı salar. En üstte yandaki çarkla bomu karaya çevir.", "Right half of the drum winds up, left half pays out. Once it's up, swing the boom inland with the wheel.");
            // [0.15.2] bom döndürme göstergesi
            A("g.crane.boom", "Bom", "Boom");
            A("g.crane.turning", "dönüyor", "swinging");
            A("g.crane.sea", "Kumsal", "Beach");
            A("g.crane.land", "Kara", "Land");
            A("g.crane.slewHint", "Çarkın sağ yarısı karaya, sol yarısı kumsala çevirir. Sepet en üstte olmalı.", "Right half of the wheel swings inland, left half out to the beach. The basket must be all the way up.");
            A("g.sling", "Lastik", "Band");
            A("g.sling.lo", "Yamaç", "Slope");
            A("g.sling.hi", "Saman", "Hay");
            A("g.sling.hint", "En az %30 çekin. Sonuna kadar çekilen samana iner.", "Pull at least 30%. A full pull lands in the hay.");
            A("g.spring", "Yay", "Spring");
            A("g.spring.winding", "kuruluyor", "winding");
            A("g.spring.lo", "Boş", "Empty");
            A("g.spring.hi", "Dolu", "Full");
            A("g.spring.hint", "Yay yalnız sisli gecede boşalır.", "The spring only runs down on foggy nights.");
            A("g.oil", "Yağ", "Oil");
            A("g.oil.lo", "Kuru", "Dry");
            A("g.oil.hi", "Dolu", "Full");
            A("g.oil.hint", "Elde bidon ya da varille basılı tutun.", "Hold E with a fuel can or barrel in hand.");
        }
    }
}
