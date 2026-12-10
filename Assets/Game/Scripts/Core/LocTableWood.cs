// [M4] Ağaç kesme + şömine metinleri (ART_BIBLE: kuru espri, talimatlar düz emir kipi).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM4Wood()
        {
            // ---- ağaç kesme
            A("tree.prompt", "Ağaç. Baltayla kes ({0}/{1})", "Tree. Chop it with an axe ({0}/{1})");
            A("tree.logPrompt", "Devrik ağaç. Baltayla odunla ({0}/{1})", "Fallen tree. Chop it into firewood ({0}/{1})");
            A("tree.felled", "{0} bir ağaç devirdi. Odunu şömineye taşıyın.", "{0} felled a tree. Carry the wood to the hearth.");
            A("tree.stormFell", "Fırtına bir ağacı yola devirdi! Balta kulübe bodrumunda.", "The storm dropped a tree across the path! The axe is in the cabin cellar.");
            A("tree.cleared", "Yol açıldı. Odunu da cabası.", "Path cleared. Free firewood, too.");
            // ---- şömine
            A("hearth.name", "Şömine %{0}. Odun at.", "Hearth {0}%. Add wood.");
            A("hearth.out", "Şömine sönmüş. Odunla gel.", "The hearth is out. Bring wood.");
            A("hearth.feed", "[E] Şömineye at: {0}", "[E] Put in the hearth: {0}");
            A("hearth.relight", "Şömineyi yak", "Light the hearth");
            A("hearth.low", "Şömine sönüyor. Odun lazım: balta bodrumda, ağaçlar dışarıda.", "The hearth is dying down. Need wood: axe in the cellar, trees outside.");
            A("hearth.out.toast", "Şömine söndü. Isınmak için odun lazım.", "The hearth went out. Wood, please, if you want to thaw.");
        }
    }
}
