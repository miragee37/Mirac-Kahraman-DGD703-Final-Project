// [M3] Yağlayıcı + kule vinci + zipline/insan sapanı metinleri (ART_BIBLE: kuru espri, talimatlar düz emir kipi).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM3Installs()
        {
            // ---- kurulum adları / dükkân
            A("st.name.oiler", "Dişli yağlayıcı", "Gear oiler");
            A("st.name.crane", "Kule vinci", "Cliff crane");
            A("st.name.zipline", "Zipline ve insan sapanı", "Zipline & human slingshot");
            A("st.short.oiler", "Yağlayıcı", "Oiler");
            A("st.short.crane", "Vinç", "Crane");
            A("st.short.zipline", "Zipline", "Zipline");
            A("st.desc.oiler", "Dişli seyrek sıkışır. Yağı arada biter.", "The gear jams far less. Needs a top-up now and then.");
            A("st.desc.crane", "Kumsaldan kayalığa sepetle yük çeker.", "Winches loads up from the beach in a basket.");
            A("st.desc.zipline", "Aşağı kabloyla, yukarı sapanla.", "Down by cable. Up by slingshot.");
            A("st.toast.done.oiler", "Yağlayıcı takıldı. Dişli artık daha az sıkışır.", "Oiler fitted. The gear should jam a lot less now.");
            A("st.toast.done.crane", "Kule vinci kuruldu. Kumsaldan zil çalan olursa çevirin.", "Cliff crane built. If someone rings from the beach, start winding.");
            A("st.toast.done.zipline", "Zipline kuruldu. Sapan da. Sigorta yok.", "Zipline built. The slingshot too. No insurance.");
            A("st.part.10", "Yağ Haznesi", "Oil Tank");
            A("st.part.11", "Damlatma Borusu", "Drip Pipe");
            A("st.part.12", "Vinç Direği", "Crane Mast");
            A("st.part.13", "Vinç Bomu", "Crane Boom");
            A("st.part.14", "Vinç Tamburu", "Crane Winch");
            A("st.part.15", "Zipline Direkleri", "Zipline Posts");
            A("st.part.16", "Kablo ve Makara", "Cable & Trolley");
            A("st.part.17", "Sapan Lastiği", "Slingshot Band");
            A("st.shop.page", "Sayfa {0}/{1} ›", "Page {0}/{1} ›");

            // ---- yağlayıcı
            A("oil.refill", "Yağlayıcıyı doldur ({0})", "Top up the oiler ({0})");
            A("oil.info", "Yağlayıcı: yağ {0}. Bidonla doldurulur.", "Oiler: {0} oil. Top it up with a fuel can.");
            A("oil.full", "Yağlayıcı dolu.", "The oiler is full.");
            A("oil.low", "Yağlayıcının yağı azaldı. Lamba odasına bir bidon götürün.", "The oiler is running dry. Take a fuel can up to the lamp room.");
            A("oil.empty", "Yağlayıcı kurudu. Dişli yine sıkışmaya başlar.", "The oiler is dry. The gear will start jamming again.");
            A("oil.refilled", "{0} yağlayıcıyı doldurdu.", "{0} topped up the oiler.");

            // ---- kule vinci
            A("crane.raise", "Vinci çevir: sepeti çek ({0}/{1} el)", "Turn the winch: haul up ({0}/{1} hands)");
            A("crane.lower", "Freni bırak: sepeti indir", "Ease the brake: lower the basket");
            A("crane.atTop", "Sepet yukarıda, mandalda. Çarkla bomu çevir.", "Basket is up and latched. Swing the boom with the wheel.");
            // [0.15.2] döndürme çarkı
            A("crane.slewLand", "Bomu karaya çevir", "Swing the boom inland");
            A("crane.slewSea", "Bomu kumsala çevir", "Swing the boom out over the beach");
            A("crane.slewAtLand", "Bom karada. Tamburdan sepeti iskeleye indir.", "Boom is over land. Lower the basket onto the deck at the winch.");
            A("crane.slewAtSea", "Bom kumsalın üstünde.", "Boom is out over the beach.");
            A("crane.slewNeedTop", "Önce sepeti en üste çek (tambur), sonra çevir.", "Haul the basket all the way up first (winch), then swing.");
            A("crane.lowerNeedEnd", "Bom dönerken sepet inmez. Önce bir uca çevir.", "Can't lower mid-swing. Swing the boom to one end first.");
            A("crane.atLand", "Sepet aşağıda, kara iskelesinde.", "Basket is down on the landing deck.");
            A("crane.atBottom", "Sepet aşağıda, kumsalda.", "Basket is down on the beach.");
            A("crane.bell", "[E] Zili çal: yukarıya haber ver", "[E] Ring the bell: tell them up top");
            A("crane.bellToast", "{0} vinç zilini çaldı. Yukarıdakiler, çevirin.", "{0} rang the crane bell. Whoever's up top, start winding.");
            A("crane.frayed", "Vinç halatı yıprandı! İngiliz anahtarıyla tamburda onarın, yoksa kopar.", "The crane rope is fraying! Fix it at the winch with a wrench before it snaps.");
            A("crane.frayedHint", "(halat yıpranmış)", "(rope fraying)");
            A("crane.snapped", "Vinç halatı koptu. Sepet aşağıda. İngiliz anahtarı lazım.", "The crane rope snapped. The basket's on the beach. Bring a wrench.");
            A("crane.needWrenchSnap", "Halat kopmuş. İngiliz anahtarıyla onarılır.", "The rope has snapped. A wrench will fix it.");
            A("crane.repair", "Halatı onar", "Fix the rope");
            A("crane.repaired", "Vinç halatı onarıldı.", "The crane rope is fixed.");

            // ---- zipline
            A("zip.board", "[E] Makaraya tutun: aşağı kay", "[E] Grab the trolley: ride down");
            A("zip.away", "Makara aşağıda. Kendi kendine yukarı dönüyor.", "The trolley is at the bottom. It's crawling back up.");
            A("zip.busy", "Kabloda {0} var.", "{0} is on the line.");
            A("zip.toast.ride", "{0} kabloyla aşağı kaydı.", "{0} took the zipline.");
            A("zip.toast.bump", "{0} tampona çarptı. Can simidi işini yaptı.", "{0} hit the bumper. The life ring did its job.");
            A("zip.toast.drop", "{0} elindekini tamponda düşürdü.", "{0} dropped what they were carrying at the bumper.");
            A("zip.toast.letgo", "{0} kabloyu yolda bıraktı. Cesur ya da şaşkın.", "{0} let go halfway. Brave, or confused.");

            // ---- insan sapanı
            A("sling.seat", "[E] Sapana otur", "[E] Sit in the slingshot");
            A("sling.seatBusy", "Sapanda {0} oturuyor.", "{0} is sitting in the slingshot.");
            A("sling.handsFull", "Sapana eller boş oturulur.", "Empty your hands to sit in the slingshot.");
            A("sling.pull", "Lastiği geri çek ({0}). Bırakınca {1} uçar.", "Pull back the band ({0}). Let go and {1} flies.");
            A("sling.pullEmpty", "Lastiği geri çek ({0}). Torba boş.", "Pull back the band ({0}). The pouch is empty.");
            A("sling.selfHint", "Sapandasın. [E] basılı tut: çek. Bırak: uç. [Boşluk]: in.", "You're in the slingshot. Hold [E] to pull, let go to fly. [Space] to climb out.");
            A("sling.toast.board", "{0} sapana oturdu. Kimse vazgeçirmedi.", "{0} sat in the slingshot. Nobody talked them out of it.");
            A("sling.toast.launched", "{0} sapanla uçtu!", "{0} got slung!");
            A("sling.toast.hay", "{0} saman yığınına gömüldü. Merdivenden hızlı.", "{0} landed in the hay. Quicker than the stairs.");
            A("sling.toast.ground", "{0} samanı ıskaladı. Yuvarlanarak vardı.", "{0} missed the hay. Arrived by rolling.");
            A("sling.toast.sea", "{0} denize uçtu. Lastik biraz fazla gerilmişti.", "{0} flew into the sea. Slightly overdrawn.");
        }
    }
}
