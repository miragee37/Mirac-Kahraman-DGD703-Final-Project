// [UI/UX course] Real pause (solo) note lines + end-screen Restart / Main Menu buttons (PauseScreen, ResultsScreen, LetterScreen).
// New keys only; does not override older ones.
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillFinalScreens()
        {
            A("ui.PauseNoteSolo", "Oyun duraklatıldı — fener seni bekliyor.", "Game paused — the lamp waits for you.");
            A("ui.PauseNoteOnline", "Çevrimiçi: oyun devam ediyor.", "Online: the game keeps running.");
            A("ui.Restart", "Yeniden Başla", "Restart");
            A("ui.MainMenu", "Ana Menü", "Main Menu");
            A("ui.WaitHostRestart", "Kaptan yeniden başlatacak...", "Waiting for the captain to restart...");
        }
    }
}
