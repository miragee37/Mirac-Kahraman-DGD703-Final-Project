// [v0.15.1] Sezon kaydı / checkpoint metinleri (UI/MainMenuController vardiya emri formu, Gameplay/NightManager yükleme telgrafı).
// ART_BIBLE: kuru espri, müdürlük evrakı. Yeni anahtarlar, eskileri ezmez.
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillSeasonSave()
        {
            A("season.where", "Defterde kaldığınız yer: {0}. gece", "Where the logbook left off: night {0}");
            A("season.whereEndless", "Defterde kaldığınız yer: {0}. gece (sezon bitti, nöbet bitmedi)", "Where the logbook left off: night {0} (season over, shift isn't)");
            A("season.detail", "Kasa {0} akçe · İhtar {1}/{2} · Kurulum {3}", "Till {0} coins · Strikes {1}/{2} · Installations {3}");
            A("season.continue", "Sezona devam et — {0}. gece", "Continue the season — night {0}");
            A("season.newSeason", "Yeni sezon", "New season");
            A("season.fresh", "Defter temiz. Sezon 1. geceden başlar.", "Clean logbook. The season starts at night 1.");
            A("season.confirm", "Sayfa yırtılsın mı?\n{0}. gecedeki kayıt silinir: kasa, kurulumlar, ihtarlar. Müdürlük ikinci nüsha tutmaz.",
                "Tear out the page?\nThe night {0} record goes: till, installations, strikes. The office keeps no copies.");
            A("season.confirmYes", "Yırt", "Tear it out");
            A("season.confirmAgain", "Emin misin? Bir daha bas.", "Sure? Press again.");
            A("season.deleted", "Sayfa yırtıldı. Yeni sezon 1. geceden başlar. STOP", "Page torn out. New season starts at night 1. STOP");
            A("season.toastLoaded", "Defterde kaldığınız yer: {0}. gece. Kimse unutmamış.", "Logbook picks up at night {0}. Nobody forgot.");
            A("season.toastLoadedEndless", "Defterde kaldığınız yer: {0}. gece. Sezon bitti, nöbet bitmedi.", "Logbook picks up at night {0}. The season's over, the shift isn't.");
        }
    }
}
