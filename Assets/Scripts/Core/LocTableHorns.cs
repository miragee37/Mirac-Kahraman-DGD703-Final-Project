// [M3] Otomatik sis düdüğü + martı düdüğü kurulum metinleri (ART_BIBLE: kuru espri, talimatlar düz emir kipi).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM3Horns()
        {
            // ---- kurulum adları / parçalar
            A("st.name.autohorn", "Otomatik sis düdüğü", "Automatic fog horn");
            A("st.short.autohorn", "Oto. düdük", "Auto horn");
            A("st.name.gullhorn", "Martı düdüğü", "Gull horn");
            A("st.short.gullhorn", "Martı düdüğü", "Gull horn");
            A("st.part.6", "Düdük Saati", "Horn Clockwork");
            A("st.part.7", "Düdük Körüğü", "Horn Bellows");
            A("st.part.8", "Martı Kulübesi", "Gull Hut");
            A("st.part.9", "Puarlı Korna", "Bulb Horn");
            // ---- otomatik düdük (yay kurma)
            A("ah.wind", "[E basılı tut] Düdük saatini kur (yay %{0})", "[Hold E] Wind the horn clock (spring {0}%)");
            A("ah.windLow", "[E basılı tut] Düdük saatini kur! (yay %{0})", "[Hold E] Wind the horn clock! (spring {0}%)");
            A("ah.windPartial", "[E basılı tut] Saati kur (yay %{0}). Körük eksik.", "[Hold E] Wind the clock (spring {0}%). Bellows missing.");
            A("ah.winding", "[E basılı tut] Kuruluyor… %{0}", "[Hold E] Winding… {0}%");
            A("ah.toast.low", "Düdük saati yavaşlıyor. Kurun!", "The horn clock is winding down. Wind it!");
            A("ah.toast.stopped", "Düdük saati durdu. Gemi gelirse elle çalın.", "The horn clock stopped. Crank the horn by hand if a ship comes.");
            // ---- martı düdüğü
            A("gh.feed", "[E] Martıya yem ver", "[E] Feed the gull");
            A("gh.feedMore", "[E] Martıya bir yem daha ver", "[E] Give the gull another snack");
            A("gh.needFood", "Martı aç. Eline şiş al.", "The gull is hungry. Bring a skewer.");
            A("gh.needFoodHonking", "Martı çalışıyor. Yem bitince durur.", "The gull is on shift. It stops when the snack wears off.");
            A("gh.eating", "Martı yiyor.", "The gull is eating.");
            A("gh.away", "Martı yok. Yemle birlikte gitti.", "No gull. It left with the snack.");
            A("gh.toast.stole", "Martı yemi kaptı!", "The gull grabbed the snack and flew off!");
            A("gh.toast.stoleItem", "Martı yemi kaptı! Giderken {0} da götürdü.", "The gull grabbed the snack! And the {0} on its way out.");
            A("gh.toast.burnt", "Martı yanık şişi de yedi. Şikâyet etmedi.", "The gull ate the burnt skewer too. No complaints.");
        }
    }
}
