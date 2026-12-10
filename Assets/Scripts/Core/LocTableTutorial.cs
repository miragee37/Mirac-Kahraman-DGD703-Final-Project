// [EĞİTİM] Kulübe içi oynanabilir eğitim metinleri (CabinTutorial / CabinTutorialHud / Ayarlar). ART_BIBLE: düz emir kipi, kısa, kuru espri.
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillCabinTutorial()
        {
            A("ctut.title", "EĞİTİM · KULÜBE", "TRAINING · CABIN");
            A("ctut.skipHost", "[F2] Eğitimi atla", "[F2] Skip training");
            A("ctut.skipClientHint", "Atlamak kaptanın işi", "Skipping is the captain's call");
            A("ctut.skipClient", "Kaptana söyle. F2 onda.", "Tell the captain. F2 is theirs.");
            // adımlar
            A("ctut.move", "WASD yürü, Shift koş, Space zıpla. Dışarı çık, tebeşir dairesine git.",
                           "WASD to walk, Shift to run, Space to jump. Go outside to the chalk circle.");
            A("ctut.throw", "Yerdeki dala bak, E ile al. Küçük şeyler çantaya girer.", "Look at the branch on the ground. E picks it up. Small things go in the bag.");
            A("ctut.pocketed", "Dal çantada. Yuvasının rakamına bas (1-5), eline gelsin.", "The branch is in your bag. Press its slot number (1-5) to hold it."); // [CEP]
            A("ctut.throwHeld", "LMB basılı tut, bırak: fırlat. RMB: yere koy.", "Hold LMB, release: throw. RMB: put it down.");
            A("ctut.heavySolo", "Varil iki kişilik. Tek başınasın, yine de kaldır: E.", "The barrel is a two-person job. You're alone. Lift it anyway: E.");
            A("ctut.heavyPair", "Varil iki kişilik. İkiniz de E ile tutun.", "The barrel takes two. Both of you grab it with E.");
            A("ctut.heavySoloHeld", "Yavaş taşınır, koşu ve zıplama yok. Birkaç adım götür.", "Slow going: no running, no jumping. Carry it a few steps.");
            A("ctut.heavyPairHeld", "İki kişi havada taşır. Birkaç adım götürün.", "Two pairs of hands, off the ground. Carry it a few steps.");
            A("ctut.heavyDrag", "Tek elle sadece sürüklenir. Arkadaşını çağır.", "One keeper only drags it. Call a colleague.");
            A("ctut.hearth", "Şömine sönüyor. Bir dal kap, içeri getir. Çantadaysa rakamıyla eline al.", "The hearth is dying. Grab a branch, bring it in. If it's in your bag, press its number.");
            A("ctut.hearthHeld", "Sobaya bak, E'ye bas. Ya da önüne at.", "Look at the stove and press E. Or just toss it in front.");
            A("ctut.repair", "Vana sızdırıyor. Vanaya bak, E basılı tut. Gece arızaları da böyle.",
                             "The valve is leaking. Look at it, hold E. Night breakdowns work the same way.");
            A("ctut.valve.verb", "Vanayı sık: eğitim vanası", "Tighten: training valve");
            A("ctut.install", "Kısa boru bedava, müdürlükten. Al, kazığa götür.", "One short pipe, on the house. Take it to the stake.");
            A("ctut.installHeld", "Kazığa bak, E basılı tut. Kurulumlar parça parça böyle kurulur.",
                                  "Look at the stake, hold E. Stations get built like this, one part at a time.");
            A("ctut.stake.point", "Eğitim kazığı. Buraya {0} takılır.", "Training stake. A {0} goes here.");
            A("ctut.catapult", "Mancınık: parçaları dükkânda. Kurulunca varili sepete koy, ipi çek. Ağ yakalar. Bazen.",
                               "Catapult: parts are in the shop. Once built, barrel in the basket, pull the rope. The net catches it. Sometimes.");
            A("ctut.bellHost", "Eğitim bitti. Vardiya çanını çal, gece başlasın.", "Training done. Ring the shift bell to start the night.");
            A("ctut.bellClient", "Eğitim bitti. Çanı çal: hazırım demek.", "Training done. Ring the bell to say you're ready.");
            A("ctut.bellBlocked", "Önce eğitim. Kaptan F2 ile atlayabilir.", "Training first. The captain can skip with F2.");
            A("ctut.bellBlockedHost", "Önce eğitim. F2 ile atlayabilirsin.", "Training first. F2 skips it.");
            A("ctut.hubHint", "Eğitim sürüyor. Fişteki talimatı izle.", "Training in progress. Follow the slip.");
            A("ctut.toast.skipped", "Eğitim atlandı. Müdürlük not aldı.", "Training skipped. Head office has made a note.");
            // ayarlar
            A("ctut.set.auto", "Eğitimi göster", "Show training");
            A("ctut.set.replay", "Eğitimi tekrar oyna", "Replay training");
            A("ctut.set.skip", "Eğitimi atla", "Skip training");
            A("ctut.set.replayQueued", "Eğitim kulübede açılıyor.", "Training is opening in the cabin.");
            A("ctut.set.hostOnly", "Eğitimi yalnız kaptan açar.", "Only the captain can start training.");
            A("ctut.set.hubOnly", "Eğitim yalnız kulübede açılır.", "Training only runs in the cabin.");
        }
    }
}
