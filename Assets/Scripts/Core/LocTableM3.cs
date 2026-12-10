// [M3] Bodrum + kazma/balta + kaya düşmesi metinleri (ART_BIBLE: kuru espri, talimatlar düz emir kipi).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM3Cellar()
        {
            // ---- aletler
            A("item.pickaxe", "Kazma", "Pickaxe");
            A("item.axe", "Balta", "Axe");
            A("it.pickUse", "[LMB] Kazmayı vur", "[LMB] Swing pickaxe");
            A("it.axeUse", "[LMB] Baltayı vur", "[LMB] Swing axe");
            // ---- bodrum
            A("cellar.open", "[E] Bodrum kapağını aç", "[E] Open cellar hatch");
            A("cellar.close", "[E] Bodrum kapağını kapat", "[E] Close cellar hatch");
            A("cellar.down", "[E] Bodruma in", "[E] Climb down to the cellar");
            A("cellar.up", "[E] Yukarı çık", "[E] Climb up");
            A("cellar.blocked", "Kapağın üstünde biri duruyor", "Someone is standing on the hatch");
            // ---- kaya düşmesi
            A("rock.warn", "Tepeden taş sesi geliyor. Ambar yolundan uzak durun.", "Rocks rumbling up the hill. Keep off the barn path.");
            A("rock.fell", "Ambar yolunda kaya düştü! Kazma kulübe bodrumunda.", "Rockfall on the barn path! The pickaxe is in the cabin cellar.");
            A("rock.prompt", "Kaya. Kazmayla kır ({0}/{1})", "Boulder. Break it with a pickaxe ({0}/{1})");
            A("rock.broken", "Kaya kırıldı. Ambar yolu biraz açıldı.", "Boulder broken. The barn path is a little clearer.");
            A("rock.cleared", "Ambar yolu açık.", "The barn path is clear.");
            A("rock.valuable", "Kayanın içinden bir şey çıktı.", "Something fell out of the boulder.");
        }
    }
}
