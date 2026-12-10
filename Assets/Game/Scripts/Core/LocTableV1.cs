// [DEMO] Demo + v1.0 metinleri (ART_BIBLE yazı kuralları: müdürlük evrakı, kuru espri; talimatlar düz emir kipi).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillV1()
        {
            // ---- demo sonu mektubu
            A("demo.title", "Deneme Süresi Bitti", "Probation Complete");
            A("demo.subject", "Konu: Deneme vardiyası", "Re: Probationary shift");
            A("demo.body",
                "Sayın bekçiler,\n" +
                "Bir gece, fener yanık, posta gemisi kayalığı geçti. İdaremiz şaşırdı. Memnun da oldu.\n" +
                "İsterseniz bu geceyi bir kez daha tutun. Kasa sizde kalır; kulübedeki katalogda bir varil mancınığı kiti sizi bekliyor.\n" +
                "<b>Vinç, zipline, martı düdüğü ve daha fazlası tam sürümde. Üç gece ve bir fırtına da cabası. İstek listene ekle!</b>", // [DEMO VİTRİNİ]
                "Dear keepers,\n" +
                "One night, lighthouse lit, mail ship past the rocks. The Authority is surprised. Also pleased.\n" +
                "Feel free to keep this night again. The till stays yours, and the cabin catalogue has a barrel catapult kit waiting.\n" +
                "<b>The crane, the zipline, the gull horn and more are in the full game. Three nights and a storm, too. Add it to your wishlist!</b>");
            // ---- [DEMO VİTRİNİ] demoda kilitli kurulumlar (dükkân damgası, sunucu reddi, dünya tabelası)
            A("st.shop.fullOnly", "TAM SÜRÜMDE", "FULL VERSION");
            A("st.shop.fullOnlyLong", "Bu kurulum tam sürümde. Demoda boru hattı ve mancınık var.", "This build is in the full game. The demo has the pipeline and the catapult.");
            A("st.signFullOnly", "Tam sürümde", "Full version");
            A("st.pointFullOnly", "{0}: tam sürümde", "{0}: full version");
            A("demo.again", "Bir gece daha", "One more night");
            A("demo.stamp", "DEMO SONU", "END OF DEMO");
            A("demo.wishlist", "Steam'de istek listene ekle", "Wishlist on Steam");
            A("demo.toMenu", "Ana menü", "Main menu");
            A("demo.badge", "DEMO", "DEMO");
            A("demo.menuVersion", "Defter No. Demo 0.12 · Ada Fener İdaresi mülküdür", "Logbook No. Demo 0.12 · Lighthouse Authority property");
            A("demo.replayAdvance", "İdare mancınık parçası için kasaya {0} akçe avans koydu.", "The Authority put a {0} coin advance in the till for a catapult part.");
            A("demo.footer", "Deneme sürümü · Martı Adası, ilk gece", "Demo · Gull Island, the first night");
            // ---- özçekim ipucu (madde 4)
            A("photo.selfieHint2", "Özçekim · LMB / P: çek · Tekerlek: yakınlaş · Esc: çık", "Selfie · LMB / P: snap · Wheel: zoom · Esc: exit");
        }
    }
}
