// [M5 kod] Gece 4 "Kör Gece" metinleri: ay tutulması, hortlak istilası, telsiz SOS → enkaz avı, giriş fişi, rapor satırı.
// ART_BIBLE: müdürlük evrakı, kuru espri; talimatlar düz emir kipi. Sezon 4 geceye çıktı: eski "üç gece" metinleri burada ezilir
// (FillM5Eclipse, Fill()'in sonunda çağrılır; aynı anahtar → son yazılan geçerli).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM5Eclipse()
        {
            // ---- tutulma
            A("ecl.tg.start", "AY TUTULMASI BEKLENİYOR STOP SAAT 23 SULARINDA AY SÖNECEK STOP IŞIKTAN AYRILMAYIN STOP TELSİZ KULÜBESİNİ DİNLEYİN STOP",
                "LUNAR ECLIPSE EXPECTED STOP THE MOON GOES OUT AROUND 23:00 STOP STAY IN THE LIGHT STOP KEEP AN EAR ON THE RADIO HUT STOP");
            A("ecl.tg.dark", "AY SÖNDÜ STOP HORTLAKLAR KARANLIĞI SEVER STOP FENER KAMP ATEŞİ LAMBA HATTI GÜVENLİ STOP",
                "THE MOON IS OUT STOP WRAITHS LIKE THE DARK STOP LIGHTHOUSE CAMPFIRE LAMP LINE ARE SAFE STOP");
            A("ecl.toast.start", "Bu gece ay tutulacak. İdare ayı geri istemedi, kendisi dönecekmiş.", "There's an eclipse tonight. The Authority didn't ask for the moon back; apparently it returns on its own.");
            A("ecl.toast.dark", "Ay söndü. Karanlıkta hortlak çoğalır: ışıklı yerlerde kalın.", "The moon is out. Wraiths multiply in the dark: stay where it's lit.");
            A("ecl.toast.return", "Ay geri geliyor. Misafirler toparlanıyor.", "The moon is coming back. The guests are packing up.");
            // ---- telsiz / SOS
            A("ecl.tg.radio", "TELSİZ KULÜBESİNDE SİNYAL VAR STOP BİRİ DİNLESİN STOP", "SIGNAL ON THE RADIO HUT SET STOP SOMEONE LISTEN STOP");
            A("ecl.toast.radio", "Telsiz cızırdıyor. Biri gidip dinlesin.", "The radio is crackling. Someone go and listen.");
            A("ecl.toast.sosLost", "Sinyal kesildi. Telsiz yine yalnız kendine konuşuyor.", "Signal lost. The radio is back to talking to itself.");
            A("ecl.toast.sosOver", "Enkaz avı bitti. Kalan eşyalar yine para eder, ikramiye etmez.", "The wreck hunt is over. What's left still sells, just without the bonus.");
            A("ecl.tg.sos", "SOS STOP KAYIP GEMİNİN ENKAZI KIYIYA VURDU STOP KIRMIZI FİŞEĞİ İZLEYİN STOP KURTARILANA İKRAMİYE STOP",
                "SOS STOP WRECKAGE FROM THE LOST SHIP HAS WASHED ASHORE STOP FOLLOW THE RED FLARE STOP BONUS FOR SALVAGE STOP");
            A("ecl.tg.sos2", "SOS STOP ENKAZ İKİ YERE DAĞILDI STOP İKİ KIRMIZI FİŞEK STOP KURTARILANA İKRAMİYE STOP",
                "SOS STOP THE WRECKAGE IS IN TWO PLACES STOP TWO RED FLARES STOP BONUS FOR SALVAGE STOP");
            A("ecl.toast.sos", "{0} SOS'u aldı. Enkazda {1} değerli eşya var, bazısı iki kişilik.", "{0} caught the SOS. {1} valuables in the wreckage, some of them two-person.");
            A("ecl.toast.sosItem", "Enkaz eşyası teslim: +{0} akçe ikramiye ({1}/{2}).", "Salvage delivered: +{0} coin bonus ({1}/{2}).");
            A("ecl.toast.sosAll", "Enkazın hepsi kurtarıldı! +{0} akçe ikramiye. İdare ikna oldu.", "All the wreckage salvaged! +{0} coin bonus. The Authority is convinced.");
            A("ecl.radio.listen", "[E basılı tut] Telsizi dinle", "[Hold E] Listen to the radio");
            A("ecl.radio.idle", "Telsiz. Şimdilik yalnız cızırtı.", "Radio. Just static for now.");
            A("ecl.radio.hunt", "Telsiz: SOS alındı. Enkaza.", "Radio: SOS received. To the wreck.");
            A("ecl.radio.day", "Telsiz. Gündüz kimse aramaz.", "Radio. Nobody calls in the daytime.");
            // ---- SOS enkaz eşyaları (Grabbable displayName → ters çeviri)
            A("item.sosIngot", "Külçe Sandığı", "Ingot Crate");
            A("item.sosShipBell", "Gemi Çanı", "Ship's Bell");
            A("item.sosCompass", "Gümüş Pusula", "Silver Compass");
            A("item.sosSpyglass", "Pirinç Dürbün", "Brass Spyglass");
            // ---- giriş fişi
            A("ecl.guide.title", "TELGRAF · KÖR GECE", "TELEGRAM · BLIND NIGHT");
            A("ecl.guide.lantern", "Ay tutulması bekleniyor. El fenerini al ve yak.", "A lunar eclipse is expected. Take a lantern and switch it on.");
            A("ecl.guide.light", "Karanlıkta hortlak çoğalır. Işıklı yerlerde kal: fener, kamp ateşi, lamba hattı.", "Wraiths multiply in the dark. Stay in the light: lighthouse, campfire, lamp line.");
            A("ecl.guide.radio", "Telsiz kulübesine kulak ver. SOS gelirse enkazda değerli eşya var.", "Keep an ear on the radio hut. An SOS means valuables in the wreckage.");
            A("ecl.guide.done", "Talimat bitti. Ayın dönüşü idarenin elinde değil.", "Orders complete. The moon's return is beyond the Authority's control.");
            A("ecl.guide.skip", "F2: atla", "F2: skip");
            // ---- rapor
            A("res.eclipse", "Kör Gece: ay {0} dk zifiri karanlıktı.", "Blind Night: {0} min of pitch dark.");
            A("res.eclipseMissed", "Kör Gece: ay {0} dk zifiri. Telsiz çaldı, açan olmadı.", "Blind Night: {0} min of pitch dark. The radio rang; nobody picked up.");
            A("res.eclipseSos", "Kör Gece: ay {0} dk zifiri. SOS enkazı {1}/{2}, ikramiye {3} akçe.", "Blind Night: {0} min of pitch dark. SOS salvage {1}/{2}, bonus {3} coins.");

            // ---- sezon 4 gece (eski "üç gece" metinlerini ezer)
            A("ui.HatHint6", "4 gecelik sezonu tamamla", "Complete the 4-night season");
            A("ach.sezon_tamam", "Sezonluk Bekçi — dört gece", "Seasoned Keeper — four nights");
            A("ui.SeasonBody",
                "Sayın bekçiler,\n" +
                "Dört gece boyunca fenerimizi yanık tuttunuz; ay sönse bile gemiler selamınızı aldı.\n" +
                "İdaremiz başarınızı kayda geçirmiş, size takdirname vermeyi uygun görmüştür.\n" +
                "Vardiyalar sürüyor. Sis her gece biraz daha koyu, kota biraz daha yüksek olacak.",
                "Dear keepers,\n" +
                "For four nights you kept our lighthouse lit; even with the moon gone, the ships returned your salute.\n" +
                "The Authority has entered your success into the record and sees fit to award you a commendation.\n" +
                "The shifts go on. Each night the fog will be a little thicker, the quota a little higher.");
            A("demo.body",
                "Sayın bekçiler,\n" +
                "Bir gece, fener yanık, posta gemisi kayalığı geçti. İdaremiz şaşırdı. Memnun da oldu.\n" +
                "İsterseniz bu geceyi bir kez daha tutun. Kasa sizde kalır; kulübedeki katalogda bir varil mancınığı kiti sizi bekliyor.\n" +
                "<b>Vinç, zipline, martı düdüğü ve daha fazlası tam sürümde. Dört gece, bir fırtına ve bir ay tutulması da cabası. İstek listene ekle!</b>",
                "Dear keepers,\n" +
                "One night, lighthouse lit, mail ship past the rocks. The Authority is surprised. Also pleased.\n" +
                "Feel free to keep this night again. The till stays yours, and the cabin catalogue has a barrel catapult kit waiting.\n" +
                "<b>The crane, the zipline, the gull horn and more are in the full game. Four nights, a storm and an eclipse, too. Add it to your wishlist!</b>");
        }
    }
}
