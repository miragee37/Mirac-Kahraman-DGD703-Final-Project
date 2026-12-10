// [v0.15.1] Solo ölüm / herkes baygın → kulübede otomatik diriliş metinleri (Gameplay/NightManager.FaintTick, UI/HudController, ObjectiveTracker, ResultData).
// ART_BIBLE: kuru espri, müdürlük evrakı. Yeni anahtarlar, eskileri ezmez.
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillFaint()
        {
            A("faint.banner", "Ayakta kimse kalmadı. Kulübede uyanmana {0} sn.", "Nobody left standing. You wake up in the cabin in {0} s.");
            A("faint.bannerNight", "Ayakta kimse kalmadı. Vardiya {0} sn içinde biter: İHTAR.", "Nobody left standing. The shift ends in {0} s: STRIKE.");
            A("obj.faintSelf", "Kimse ayakta değil. Müdürlük seni kulübeye taşıyor.", "Nobody's standing. The office is carrying you to the cabin.");
            A("toast.faintWake", "Kulübede uyandın. Kimse nasıl geldiğini sormadı.", "You woke up in the cabin. Nobody asked how.");
            A("toast.faintCut", "Kulübede uyandın. Taşıma ücreti: -{0} akçe.", "You woke up in the cabin. Carrying fee: -{0} coins.");
            A("res.faints", "Bayılma: {0}   Taşıma ücreti: -{1} akçe", "Faints: {0}   Carrying fee: -{1} coins");
        }
    }
}
