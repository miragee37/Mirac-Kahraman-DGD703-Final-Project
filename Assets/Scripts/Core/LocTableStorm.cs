// [M4] Fırtına + soğuk metinleri (ART_BIBLE: kuru espri, talimatlar düz emir kipi; telgraflar STOP'lu).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM4Storm()
        {
            // ---- telgraflar
            A("storm.tg.start", "FIRTINA GELİYOR STOP RÜZGÂR VE YAĞMUR ARTACAK STOP KAMP ATEŞİNİ BESLEYİN STOP DENİZE GİRMEYİN STOP", "STORM COMING STOP WIND AND RAIN WILL GET WORSE STOP KEEP THE CAMPFIRE FED STOP STAY OUT OF THE SEA STOP");
            A("storm.tg.final", "FIRTINA POSTA GEMİSİNİN ÜSTÜNDE STOP FENERİ YANIK TUTUN STOP", "THE STORM IS ON THE MAIL SHIP STOP KEEP THE LIGHT BURNING STOP");
            // ---- bildirimler
            A("storm.toast.start", "Fırtına geliyor. Ateşi besleyin, açıkta fazla kalmayın.", "Storm's coming. Feed the fire and don't linger outside.");
            A("storm.toast.peakSoon", "Fırtına bastırıyor! Kapalı yere ya da ateşin yanına geçin.", "The storm is picking up! Get indoors or next to the fire.");
            A("storm.toast.lull", "Fırtına biraz dindi. Isınmak için iyi an.", "The storm has eased off. Good time to warm up.");
            A("storm.toast.final", "Posta gemisi fırtınanın içinden geliyor!", "The mail ship is sailing straight through the storm!");
            A("storm.toast.fireRain", "Yağmur kamp ateşini bastırıyor. Odun atın.", "The rain is drowning the campfire. Throw on some wood.");
            A("storm.toast.fireOut", "Yağmur kamp ateşini söndürdü. Odunla [E basılı tut] yakın.", "The rain put the campfire out. Hold [E] with wood to relight it.");
            A("storm.toast.strikeNear", "Saçların dikildi. Buraya yıldırım düşecek, uzaklaş!", "Your hair is standing up. Lightning is about to hit here. Move!");
            A("storm.toast.lighthouseHit", "Yıldırım fenere düştü!", "Lightning hit the lighthouse!");
            A("storm.toast.lighthouseBroke", "Yıldırım fenere düştü! Bir şey bozuldu.", "Lightning hit the lighthouse! Something broke.");
            A("storm.toast.treeHit", "Yıldırım ağaca düştü. Odun çıktı, en azından.", "Lightning hit a tree. Free firewood, at least.");
            A("storm.toast.zapped", "{0} yıldırımla tanıştı.", "{0} has met the lightning.");
            A("storm.toast.fainted", "{0} soğuktan bayıldı.", "{0} passed out from the cold.");
            // ---- soğuk
            A("cold.hud", "Soğuk", "Cold");
            A("cold.toast.freezing", "Donuyorsun. Ateşe ya da içeri geç.", "You're freezing. Get to the fire or indoors.");
            A("cold.toast.danger", "Bayılmak üzeresin! Hemen ısın!", "You're about to pass out! Warm up now!");
            A("cold.toast.skewer", "Sıcak şiş içini ısıttı.", "The hot skewer warms you up.");
        }
    }
}
