// [İDDİA] Mancınık iddia defteri metinleri (Gameplay/BarrelCatapultBets.cs, UI/CatapultBetCard.cs).
// ART_BIBLE: kuru espri, müdürlük evrakı. Ton: "iddia defteri", kumar değil — zar/çip/kumarhane sözcüğü yok; gerçek para yok.
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillBets()
        {
            // ---- fiş
            A("cat.bet.title", "İDDİA DEFTERİ", "WAGER LEDGER");
            A("cat.bet.secs", "{0} sn", "{0} s");
            A("cat.bet.closed", "KAPANDI", "CLOSED");
            A("cat.bet.cardBody", "{0} sepette. Nereye düşer?\n[1] Ağa ×2    [2] Karaya ×1,5    [3] Denize ×2,5",
                "{0} is in the basket. Where do they land?\n[1] Net ×2    [2] Dry land ×1.5    [3] Sea ×2.5");
            A("cat.bet.hint", "Aynı tuşa tekrar bas: 25, 50, 100 akçe. Takım kasasından.", "Same key again: 25, 50, 100 coins. From the team till.");
            A("cat.bet.hintFree", "Aynı tuşa tekrar bas: 25, 50, 100 akçe. Burada kasa dert değil.", "Same key again: 25, 50, 100 coins. The till doesn't care here.");
            A("cat.bet.broke", "Kasa bu iddiayı karşılamıyor. Defter not aldı.", "The till can't cover that. The ledger has made a note.");
            A("cat.bet.logged", "Yazıldı: {0} akçesine {1} {2}.", "Logged: {0} coins says {1} {2}.");
            A("cat.bet.stampLogged", "YAZILDI", "LOGGED");
            A("cat.bet.stampWon", "BİLDİ", "CALLED IT");
            A("cat.bet.stampLost", "YANILDI", "WRONG");
            A("cat.bet.cardWon", "Defter haklı çıktı. Kasaya +{0} akçe.", "The ledger was right. +{0} coins to the till.");
            A("cat.bet.cardLost", "Defter yanıldı. Kasadan -{0} akçe. Kimse bir şey görmedi.", "The ledger was wrong. -{0} coins from the till. Nobody saw a thing.");
            A("cat.bet.cardCapped", "Bildin, ama bu gecenin iddia tavanı doldu. İdare kâr sevmez.", "Called it, but tonight's ceiling is reached. The Authority frowns on profit.");
            A("cat.bet.cardFoot", "Gerçek para yok. Sadece akçe ve gurur.", "No real money. Just coins and pride.");
            // ---- seçenekler (cümle içinde: "Ahmet ağa düşer")
            A("cat.bet.net", "ağa düşer", "lands in the net");
            A("cat.bet.ground", "karaya iner", "hits dry land");
            A("cat.bet.sea", "denize düşer", "ends up in the sea");
            // ---- bildirimler
            A("cat.bet.placed", "{0}: {1} akçesine {2} {3}!", "{0}: {1} coins says {2} {3}!");
            A("cat.bet.won", "{0} iddiayı bildi: kasaya +{1} akçe.", "{0} called it: +{1} coins to the till.");
            A("cat.bet.wonCapped", "{0} iddiayı bildi, ama gecenin iddia tavanı doldu.", "{0} called it, but tonight's ceiling is already reached.");
            A("cat.bet.lost", "{0} iddiayı kaybetti: kasadan -{1} akçe.", "{0} lost the wager: -{1} coins from the till.");
            A("cat.bet.bonk", "Defterde \"birine çarpar\" diye bir sütun yoktu. Olmalıymış.", "The ledger had no column for \"hits someone\". It should have.");
            A("cat.bet.void", "İddia defteri iptal. El değiştiren tek şey umutlar.", "Ledger cancelled. Only hopes changed hands.");
            // ---- vardiya raporu
            A("aw.bet", "Gecenin İddiacısı", "Night's Best Guesser");
            A("aw.betV", "+{0} akçe. Defter onu sever.", "+{0} coins. The ledger likes them.");
        }
    }
}
