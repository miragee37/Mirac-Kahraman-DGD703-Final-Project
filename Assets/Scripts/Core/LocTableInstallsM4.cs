// [M4] Jeneratör + lamba hattı, fişek rampası, araba rayı, yokuş kızağı, boru hattı arızası (ART_BIBLE: kuru espri, düz emir kipi, tire yok).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM4Installs()
        {
            // ---- kurulum adları / dükkân
            A("st.name.generator", "Jeneratör ve lamba hattı", "Generator & lamp line");
            A("st.name.flareramp", "Fener fişeği rampası", "Flare ramp");
            A("st.name.rail", "Araba rayı", "Cart rail");
            A("st.name.sled", "Yokuş kızağı", "Hill sled");
            A("st.short.generator", "Jeneratör", "Generator");
            A("st.short.flareramp", "Fişek rampası", "Flare ramp");
            A("st.short.rail", "Ray", "Rail");
            A("st.short.sled", "Kızak", "Sled");
            A("st.desc.generator", "Yollar geceleri yanar. Jeneratör yakıt ister, arada öksürür.", "The paths light up at night. The generator wants fuel and coughs now and then.");
            A("st.desc.flareramp", "Gökyüzünü bir dakikalığına gündüz yapar. Bazen yere.", "Turns the sky into daytime for a minute. Sometimes the ground.");
            A("st.desc.rail", "Ambardan fenere yük arabası. Tamponu unutmayın.", "A cart from the barn to the lamp. Don't forget the buffer.");
            A("st.desc.sled", "Tepeden kumsala on saniyede. Frenini biz de arıyoruz.", "Hilltop to beach in ten seconds. We're still looking for the brake.");
            A("st.toast.done.generator", "Lamba hattı tamam. Geceleri jeneratörün ipini çekin.", "Lamp line done. Pull the generator cord at night.");
            A("st.toast.done.flareramp", "Fişek rampası kuruldu. Önünde durmayın.", "Flare ramp built. Don't stand in front of it.");
            A("st.toast.done.rail", "Araba rayı kuruldu. Ambardan fenere yük yuvarlanır.", "Cart rail built. Cargo now rolls from the barn to the lamp.");
            A("st.toast.done.sled", "Yokuş kızağı hazır. Kask yok.", "Hill sled ready. No helmets.");
            A("st.part.18", "Jeneratör", "Generator");
            A("st.part.19", "Kablo Makarası", "Cable Reel");
            A("st.part.20", "Lamba Başlıkları", "Lamp Heads");
            A("st.part.21", "Fişek Rafı", "Flare Rack");
            A("st.part.22", "Fişek Tüpleri", "Flare Tubes");
            A("st.part.23", "Fişek Sandığı", "Flare Crate");
            A("st.part.24", "Ray Parçası", "Rail Section");
            A("st.part.25", "Ray Tamponu", "Buffer Stop");
            A("st.part.26", "Kızak", "Sled");
            A("st.part.27", "Gres Kovası", "Grease Bucket");

            // ---- jeneratör
            A("gen.pull", "İpi çek", "Pull the cord");
            A("gen.running", "Jeneratör çalışıyor. Yakıt {0}", "Generator running. Fuel {0}");
            A("gen.info", "Jeneratör yakıtı {0}. Bidonla doldurun.", "Generator fuel {0}. Top it up with a can.");
            A("gen.refill", "Jeneratöre yakıt koy ({0})", "Fuel the generator ({0})");
            A("gen.dayOff", "Jeneratör. Gündüz lambaya gerek yok.", "Generator. No need for lamps in daylight.");
            A("gen.noFuel", "Jeneratörde yakıt yok. Huniye bidon dökün.", "The generator is out of fuel. Pour a can into the funnel.");
            A("gen.started", "{0} jeneratörü çalıştırdı. Yollar aydınlık.", "{0} got the generator going. The paths are lit.");
            A("gen.lowFuel", "Jeneratörün yakıtı azaldı.", "The generator is running low on fuel.");
            A("gen.outOfFuel", "Jeneratörün yakıtı bitti. Lambalar söndü.", "The generator ran dry. The lamps are out.");
            A("gen.clogWarn", "Jeneratör tekliyor. İngiliz anahtarıyla karbüratörü temizleyin.", "The generator is sputtering. Clean the carburettor with a wrench.");
            A("gen.clogged", "Jeneratör tıkandı ve durdu. Anahtarla temizleyin, ipi yeniden çekin.", "The generator clogged and stopped. Clean it with a wrench, then pull the cord.");
            A("gen.cleaned", "Karbüratör temizlendi.", "Carburettor cleaned.");
            A("gen.repair", "Karbüratörü temizle", "Clean the carburettor");
            A("gen.needWrench", "Jeneratör tıkalı. İngiliz anahtarı lazım.", "The generator is clogged. You need a wrench.");

            // ---- fişek rampası
            A("flare.load", "[E] Tüpe fişek koy (sandıkta {0}, dolu tüp {1}/4)", "[E] Load a flare ({0} in crate, {1}/4 tubes loaded)");
            A("flare.crateFull", "Tüpler dolu. Sandıkta {0} fişek.", "All tubes loaded. {0} flares in the crate.");
            A("flare.crateEmpty", "Fişek sandığı boş. Yarın gece dolar.", "The flare crate is empty. Refilled tomorrow night.");
            A("flare.fire", "[E] Fünyeye bas ({0} fişek)", "[E] Push the plunger ({0} flares)");
            A("flare.noneLoaded", "Fünye. Önce tüplere fişek koyun.", "Plunger. Load the tubes first.");
            A("flare.fired", "{0} fişekleri ateşledi.", "{0} set off the flares.");
            A("flare.misfireHit", "{0} ters giden fişeğin altında kaldı.", "{0} was in the way of a stray flare.");

            // ---- boru hattı arızası
            A("pipe.loose", "Boru hattının bir eklemi gevşiyor. Kopmadan sıkın.", "A pipeline joint is working loose. Tighten it before it goes.");
            A("pipe.burst", "Boru hattı eklemden koptu! Yakıt fışkırıyor, fenere akış durdu.", "The pipeline burst at a joint! Fuel is spraying and nothing reaches the lamp.");
            A("pipe.fixed", "Boru eklemi sıkıldı. Yakıt yine akıyor.", "Pipe joint tightened. Fuel is flowing again.");
            A("pipe.repairLoose", "Eklemi sık", "Tighten the joint");
            A("pipe.repairBurst", "Kopan eklemi bağla", "Reconnect the burst joint");
            A("pipe.noWrench", "(anahtarla hızlı)", "(faster with a wrench)");

            // ---- araba rayı
            A("rail.pushOut", "Fenere doğru it ({0}/2)", "Push toward the lamp ({0}/2)");
            A("rail.pushBack", "Ambara doğru it ({0}/2)", "Push toward the barn ({0}/2)");
            A("p.pressE", "[E]", "[E]"); // [0.15.1] vagon: tek basış
            A("rail.release", "Vagonu bırak", "Let go of the cart");
            A("rail.drive", "[W/S] Sür · [E] Bırak", "[W/S] Drive · [E] Let go"); // [v0.15.1] sapa bağlıyken
            A("rail.noBuffer", "Uçta tampon yok.", "No buffer at the end.");
            A("rail.bonk", "{0} tampona çarpınca arabadan düştü.", "{0} fell out of the cart at the buffer.");
            A("rail.flew", "Ray arabası raydan uçtu. Tampon bunun için vardı.", "The rail cart flew off the end. That's what the buffer was for.");
            A("rail.flewRider", "{0} ray arabasıyla birlikte uçtu.", "{0} went flying with the rail cart.");
            A("rail.reset", "Ray arabası ambarın önüne geri kondu.", "The rail cart is back at the barn.");
            A("rail.tooFast", "Araba çok hızlı. Yük kasadan uçuyor.", "The cart is too fast. Cargo is leaving.");

            // ---- yokuş kızağı
            A("sled.sit", "[E] Kızağa otur", "[E] Sit in the sled");
            A("sled.seated", "Kızaktasın. [Boşluk] in.", "You're in the sled. [Space] to get out.");
            A("sled.full", "Kızak dolu.", "The sled is full.");
            A("sled.lever", "[E] Kızağı bırak ({0} kişi)", "[E] Release the sled ({0} aboard)");
            A("sled.go", "{0} kızağı bıraktı!", "{0} let the sled go!");
            A("sled.goEmpty", "{0} kızağı boş gönderdi.", "{0} sent the sled down empty.");
            A("sled.tipped", "{0} virajda kızaktan savruldu.", "{0} was thrown off the sled on a bend.");
            A("sled.flew", "{0} kızaktan samana uçtu.", "{0} flew off the sled into the hay.");
        }
    }
}
