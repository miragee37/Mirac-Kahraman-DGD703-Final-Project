// [M6 kod] Gece 5 "BÜYÜK FİNAL" metinleri: perde telgrafları, amiral gemisi, rapor satırı, sezon sonu mektubu (5 gece).
// ART_BIBLE: müdürlük evrakı, kuru espri; telgraflar BÜYÜK HARF + STOP. Sezon 5 geceye çıktı: "dört gece" metinleri burada ezilir
// (FillM6Finale, Fill()'in EN SONUNDA çağrılır; aynı anahtar → son yazılan geçerli).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM6Finale()
        {
            // ---- telgraflar
            A("fin.tg.intro", "SEZONUN SON GECESİ STOP AMİRAL GEMİSİ SAAT {0} SULARINDA KAYALIKTAN GEÇECEK STOP ÖNCE İKİ POSTA GEMİSİ STOP İDARE İZLİYOR STOP",
                "LAST NIGHT OF THE SEASON STOP THE FLAGSHIP PASSES THE ROCKS AROUND {0} STOP TWO MAIL SHIPS FIRST STOP THE AUTHORITY IS WATCHING STOP");
            A("fin.tg.act1", "DEV DALGALAR GELİYOR STOP BİRDEN FAZLA STOP KIYIDAN ÇEKİLİN STOP", "ROGUE WAVES INBOUND STOP MORE THAN ONE STOP GET OFF THE SHORE STOP");
            A("fin.tg.act2", "SİS SETİ ADAYA YÜRÜYOR STOP DÜDÜĞÜ HAZIR TUTUN STOP HORTLAKLAR SİSLE GELİR STOP", "A FOG BANK IS MARCHING ON THE ISLAND STOP KEEP THE HORN READY STOP WRAITHS COME WITH THE FOG STOP");
            A("fin.tg.act3", "FIRTINA GELİYOR STOP AMİRAL GEMİSİNE KADAR DİNMEYECEK STOP KAMP ATEŞİNİ VE ŞÖMİNEYİ BESLEYİN STOP", "STORM COMING STOP IT WILL NOT EASE BEFORE THE FLAGSHIP STOP FEED THE CAMPFIRE AND THE HEARTH STOP");
            A("fin.tg.flag", "AMİRAL GEMİSİ UFUKTA STOP SAAT {0} KAYALIK STOP FENER YANIK DÖNÜYOR TEMİZ OLSUN STOP BÜYÜK GEMİ ÇOK IŞIK İSTER STOP",
                "FLAGSHIP ON THE HORIZON STOP ROCKS AT {0} STOP LAMP LIT TURNING AND CLEAN STOP A BIG SHIP NEEDS A LOT OF LIGHT STOP");
            // ---- bildirimler
            A("fin.toast.intro", "Büyük Final. Üç gemi, üç dert. İdare bu gece uyumuyor.", "The Grand Finale. Three ships, three troubles. The Authority isn't sleeping tonight.");
            A("fin.toast.act1", "Dev dalgalar art arda geliyor. Kıyıda durmanın sırası değil.", "Rogue waves, one after another. Not the moment to stand on the beach.");
            A("fin.toast.act3", "Fırtına geldi ve kalmaya niyetli.", "The storm has arrived and intends to stay.");
            A("fin.toast.flag", "Amiral gemisi geliyor. Büyük gemi, uzun geçiş: ışık bir an bile sönmesin.", "The flagship is coming. Big ship, long pass: the light must not blink.");
            A("fin.flagPassed", "Amiral gemisi üç kez selam verdi. İdare ayağa kalktı. +{0} akçe.", "The flagship saluted three times. The Authority stood up. +{0} coins.");
            A("fin.flagCrashed", "Amiral gemisi kayalara bindi. Bunu idareye kimin anlatacağı belli değil.", "The flagship hit the rocks. Nobody has volunteered to tell the Authority.");
            // ---- hedef listesi
            A("obj.flag", "Amiral gemisi yaklaşıyor. Geçiş {0}.", "Flagship approaching. Passes at {0}.");
            A("obj.flagNear", "Amiral gemisi {0} sn içinde geçiyor. Uzun geçiş: ışık hiç sönmesin.", "The flagship passes in {0} s. Long pass: keep the light on the whole way.");
            // ---- rapor
            A("res.finale", "Büyük Final: posta I {0} · posta II {1} · amiral gemisi {2}.", "Grand Finale: mail I {0} · mail II {1} · flagship {2}.");
            A("fin.ship.ok", "geçti", "through");
            A("fin.ship.lost", "battı", "wrecked");
            A("fin.ship.none", "gelmedi", "never came");
            // ---- sezon sonu mektubu
            A("fin.letterStats", "Sezon defteri: {0} gece tutuldu, {1} ihtar, kasada {2} akçe, bu gece {3} gemi selamladı.",
                "Season ledger: {0} nights kept, {1} strikes, {2} coins in the till, {3} ships saluted tonight.");
            A("fin.letterFlag", "Amiral gemisinin kaptanı bir teşekkür notu bıraktı. İdare notu çerçeveletmeyi düşünüyor.",
                "The flagship's captain left a thank-you note. The Authority is considering a frame.");

            // ---- sezon 5 gece (eski "dört gece" metinlerini ezer)
            A("ui.HatHint6", "5 gecelik sezonu tamamla", "Complete the 5-night season");
            A("ach.sezon_tamam", "Sezonluk Bekçi — beş gece", "Seasoned Keeper — five nights");
            A("ui.SeasonBody",
                "Sayın bekçiler,\n" +
                "Beş gece boyunca fenerimizi yanık tuttunuz; ay söndü, sis yürüdü, fırtına esti ve amiral gemisi yine de selamınızı aldı.\n" +
                "İdaremiz başarınızı kayda geçirmiş, size takdirname vermeyi uygun görmüştür.\n" +
                "Vardiyalar sürüyor. Sis her gece biraz daha koyu, kota biraz daha yüksek olacak.",
                "Dear keepers,\n" +
                "For five nights you kept our lighthouse lit; the moon went out, the fog marched in, the storm blew, and the flagship still returned your salute.\n" +
                "The Authority has entered your success into the record and sees fit to award you a commendation.\n" +
                "The shifts go on. Each night the fog will be a little thicker, the quota a little higher.");
            A("demo.body",
                "Sayın bekçiler,\n" +
                "Bir gece, fener yanık, posta gemisi kayalığı geçti. İdaremiz şaşırdı. Memnun da oldu.\n" +
                "İsterseniz bu geceyi bir kez daha tutun. Kasa sizde kalır; kulübedeki katalogda bir varil mancınığı kiti sizi bekliyor.\n" +
                "<b>Vinç, zipline, martı düdüğü ve daha fazlası tam sürümde. Beş gece, bir fırtına, bir ay tutulması ve bir amiral gemisi de cabası. İstek listene ekle!</b>",
                "Dear keepers,\n" +
                "One night, lighthouse lit, mail ship past the rocks. The Authority is surprised. Also pleased.\n" +
                "Feel free to keep this night again. The till stays yours, and the cabin catalogue has a barrel catapult kit waiting.\n" +
                "<b>The crane, the zipline, the gull horn and more are in the full game. Five nights, a storm, an eclipse and a flagship, too. Add it to your wishlist!</b>");
        }
    }
}
