// [POLISH] Yerelleştirme tabloları: A(anahtar, Türkçe, English). Oyuncuya görünen TÜM metinler burada.
// Ton: fener idaresi evrakı, bekçi defteri, telgraf ("STOP"). "akçe" iki dilde de dünyaya ait para birimi olarak kalır.
// Biçim yer tutucuları {0}, {1} iki dilde aynı sırada olmalı. Çok satırlı metinlerde '\n' satır ayırır.
// İngilizce çoğul: "{1|vote|votes}" → argüman 1 ise tekil, değilse çoğul (Loc.Format).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void Fill()
        {
            FillUI();
            FillNet();
            FillGameplay();
            FillPrompts();
            FillCatalogues();
            FillTutorial();
            FillTelegrams();
            FillCampfire();
            FillStations();
            FillV1(); // [DEMO] LocTableV1.cs
            FillM3Cellar(); // [M3] LocTableM3.cs (bodrum, kazma/balta, kaya düşmesi)
            FillM3Fog(); // [M3] LocTableFog.cs (sis, sis düdüğü, sis dalgası)
            FillM3Horns(); // [M3] LocTableHorns.cs (otomatik düdük, martı düdüğü)
            FillM3Installs(); // [M3] LocTableInstallsM3.cs (yağlayıcı, kule vinci, zipline/sapan)
            FillM3UI(); // [M3 UI] LocTableM3UI.cs (dükkân sekmeleri, istasyon etiketi, kurulum göstergeleri)
            FillM4Storm(); // [M4] LocTableStorm.cs (fırtına, şimşek, soğuk barı)
            FillM4Wood(); // [M4] LocTableWood.cs (ağaç kesme, şömine)
            FillM4Installs(); // [M4] LocTableInstallsM4.cs (jeneratör/lambalar, fişek rampası, ray, kızak, boru arızası)
            FillCabinTutorial(); // [EĞİTİM] LocTableTutorial.cs (kulübe içi eğitim)
            FillM5Eclipse(); // [M5 kod] LocTableEclipse.cs (Kör Gece, telsiz SOS; sezon 4 gece metinleri) — SONDA kalsın (eski anahtarları ezer)
            FillBets(); // [İDDİA] LocTableBets.cs (mancınık iddia defteri; yeni anahtarlar, ezmez)
            FillM6Finale(); // [M6 kod] LocTableFinale.cs (Büyük Final; sezon 5 gece metinleri) — EN SONDA (dört gece metinlerini ezer)
            FillFaint(); // [v0.15.1] LocTableFaint.cs (solo ölüm → kulübede otomatik diriliş; yeni anahtarlar, ezmez)
            FillSeasonSave(); // [v0.15.1] LocTableSeason.cs (sezon kaydı / checkpoint; yeni anahtarlar, ezmez)
            FillJuiceWorld(); // [v0.15.2 JUICE] LocTableJuiceWorld.cs (kamera sarsıntısı ayarı; yeni anahtarlar, ezmez)
            FillCart0154(); // [v0.15.4] LocTableCart0154.cs (el arabası sürüşü + kızak binicisi; yeni anahtarlar, ezmez)
            FillFinalScreens(); // [UI/UX course] LocTableFinalScreens.cs (solo pause note, Restart / Main Menu end-screen buttons)
        }

        // ================================================================== [M2] istasyon kurulumları + boru hattı + büyük depo
        static void FillStations()
        {
            A("st.name.pipeline", "Boru hattı", "Fuel pipeline");
            A("st.name.catapult", "Varil mancınığı", "Barrel catapult");
            // [M2 UI] dükkân kit satırları, rapor, mancınık göstergesi
            A("st.short.pipeline", "Boru hattı", "Pipeline");
            A("st.short.catapult", "Mancınık", "Catapult");
            A("st.desc.pipeline", "Ambardaki depodan fenere yakıt akar.", "Fuel runs from the barn depot to the lamp.");
            A("st.desc.catapult", "Varilleri kayalığa fırlatır. Arkadaşlarını da.", "Throws barrels up to the rock. Colleagues too.");
            A("st.shop.kits", "Kurulum parçaları", "Station parts");
            A("st.shop.kitsNote", "Her parça ayrı sandıkta ambarın önüne gelir. Takmak size kalmış.", "Each part comes in its own crate to the barn door. Fitting is your problem.");
            A("st.shop.order", "Ismarla", "Order");
            A("st.shop.builtStamp", "KURULDU", "BUILT");
            A("st.shop.fitted", "{0}/{1} takılı", "{0}/{1} fitted");
            A("st.shop.enough", "Bu parçadan yeterince var (takılı + bekleyen).", "You have enough of these (fitted + waiting).");
            A("st.shop.r.enough", "Eksiği yok", "None missing");
            A("st.shop.r.money", "Kasa yetmez", "Can't afford");
            A("st.shop.r.hub", "Yalnız kulübede", "Cabin only");
            A("res.built", "Bu gece kurulanlar: {0}", "Built tonight: {0}");
            A("cat.gaugeAim", "Nişan", "Aim");
            A("cat.gaugeTension", "Gerginlik", "Tension");
            A("cat.left", "sola", "left");
            A("cat.right", "sağa", "right");
            A("cat.center", "tam ağa", "dead on");
            A("st.part.1", "Kısa Boru", "Short Pipe");
            A("st.part.2", "Uzun Boru", "Long Pipe");
            A("st.part.3", "Mancınık Çerçevesi", "Catapult Frame");
            A("st.part.4", "Mancınık Kolu", "Catapult Arm");
            A("st.part.5", "Yakalama Ağı", "Catch Net");
            A("st.partHint", "(Kurulum parçası)", "(Station part)");
            A("st.point", "{0}. Buraya {1} takılır.", "{0}. A {1} goes here.");
            A("st.wrongPart", "Bu parça olmaz. Buraya {0} lazım.", "Wrong part. This spot needs a {0}.");
            A("st.install", "Tak: {0}", "Fit: {0}");
            A("st.hud", "İstasyon: {0}/{1} kurulum", "Station: {0}/{1} built");
            A("st.crate.open", "[E] Sandığı aç: {0}", "[E] Open the crate: {0}");
            A("st.crate.empty", "Boş parça sandığı ({0})", "Empty parts crate ({0})");
            A("st.shop.built", "Zaten kurulu.", "Already built.");
            A("st.shop.boughtSelf", "{0} ambarın önüne bırakıldı.", "{0} left outside the barn.");
            A("st.toast.bought", "{0} parça ısmarladı: {1}. Sandık ambarın önünde.", "{0} ordered a part: {1}. The crate is outside the barn.");
            A("st.toast.done.pipeline", "Boru hattı tamam. Depoya dökülen yakıt fenere kendi akar.", "Pipeline fitted. Whatever goes into the depot now finds its own way to the lamp.");
            A("st.toast.done.catapult", "Varil mancınığı kuruldu.", "Barrel catapult built.");
            A("st.needFirst", "Önce {0} takılmalı.", "Fit the {0} first.");
            // [M2] varil mancınığı
            A("cat.seatEmpty", "Mancınık sepeti. Varil ya da bidon koy.", "Catapult basket. Put a barrel or can in.");
            A("cat.seatFull", "Sepet dolu.", "The basket is full.");
            A("cat.unload", "[E] Sepetten çıkar", "[E] Take it out of the basket");
            A("cat.load", "[E] Sepete koy: {0} (yakıt {1})", "[E] Put in the basket: {0} (fuel {1})");
            A("cat.aimRight", "Nişan: sağa çevir ({0}°)", "Aim: turn right ({0}°)");
            A("cat.aimLeft", "Nişan: sola çevir ({0}°)", "Aim: turn left ({0}°)");
            A("cat.power", "[E] Gerginlik: {0} ({1}/{2})", "[E] Tension: {0} ({1}/{2})");
            A("cat.fire", "[E] İpi çöz: FIRLAT! (nişan {0}°, gerginlik {1})", "[E] Cut the rope: LAUNCH! (aim {0}°, tension {1})");
            A("cat.fireEmpty", "Atış ipi. Sepet boş.", "Release rope. The basket is empty.");
            A("cat.toast.hit", "İSABET. {0} fenere {1} yakıt yolladı. Havadan.", "DIRECT HIT. {0} sent {1} fuel to the lamp. By air.");
            A("cat.toast.hitDepot", "İSABET. {0} depoya {1} yakıt yolladı.", "DIRECT HIT. {0} sent {1} fuel to the depot.");
            A("cat.toast.hitFull", "İsabet, ama fener de depo da dolu. Varil ağda bekliyor.", "A hit, but lamp and depot are full. The barrel waits in the net.");
            A("cat.toast.bonk", "BONK. {0} kafasıyla bir varil karşıladı.", "BONK. {0} caught a barrel with their head.");
            A("cat.toast.sea", "Varil denize gitti. Balıklara yakıt.", "The barrel went into the sea. Fuel for the fish.");
            A("cat.toast.burst", "Varil yere çakıldı ve patladı. Orası artık kaygan.", "The barrel hit the ground and burst. Mind the slick.");
            A("cat.toast.dent", "Varil yere çakıldı. Yarısı toprağa gitti.", "The barrel hit the ground. Half of it soaked away.");
            A("cat.toast.bounced", "Varil ağdan sekti.", "The barrel bounced off the net.");
            A("cat.toast.gust", "Sert esinti!", "Sudden gust!");
            A("res.catapult", "Mancınık atışları: {0} isabet / {1} ıska", "Catapult shots: {0} hits / {1} misses");
            // [M2] mancınıkla oyuncu fırlatma
            A("cat.board", "[E] Sepete otur", "[E] Get in the basket");
            A("cat.handsFull", "Sepete eller boş oturulur. [Sağ tık] elindekini bırak.", "Empty your hands to get in. [Right click] to put it down.");
            A("cat.riderSelf", "[E] İpi çöz: FIRLA!  ·  [A]/[D] Nişan  ·  [Boşluk] İn", "[E] Cut the rope: LAUNCH!  ·  [A]/[D] Aim  ·  [Space] Climb out"); // [0.15.3] tek başına fırlatma
            A("cat.riderOther", "Sepette {0} oturuyor. Gönüllü.", "{0} is sitting in the basket. Voluntarily.");
            A("cat.fireRider", "[E] İpi çöz: {0} UÇSUN! (nişan {1}°, gerginlik {2})", "[E] Cut the rope: SEND {0} FLYING! (aim {1}°, tension {2})");
            A("cat.toast.boarded", "{0} mancınığa bindi. Kimse durdurmadı.", "{0} climbed into the catapult. Nobody stopped them.");
            A("cat.toast.launched", "{0} uçtu!", "{0} went flying!");
            A("cat.toast.riderNet", "{0} ağa düştü. Boing. Fener yolu kısaldı.", "{0} landed in the net. Boing. Shortcut to the lighthouse.");
            A("cat.toast.riderGround", "{0} yere indi. Tam olarak inmek denmez.", "{0} came down. Landing is a strong word.");
            A("cat.toast.riderSea", "{0} denize uçtu. Deniz soğuk.", "{0} flew into the sea. The sea is cold.");
            A("aw.launch", "Gecenin Uçan Bekçisi", "Night's Human Cannonball");
            A("aw.launchV", "{0} uçuş. Bilet almadan.", "{0} {0|flight|flights}. No ticket.");
            A("st.tg.pipeFound", "AMBARDA BİR BORU PARÇASI BULUNDU STOP SANDIK AMBAR KAPISINDA STOP KAZIĞA TAKIN STOP KALANI ŞAFAKTA KATALOGDA STOP", "ONE PIPE SECTION FOUND IN THE BARN STOP CRATE AT THE BARN DOOR STOP FIT IT TO A STAKE STOP THE REST IS IN THE CATALOGUE AT DAWN STOP");
            A("depot.name", "Büyük depo {0}/{1}.", "Big depot {0}/{1}.");
            A("depot.full", "Büyük depo dolu ({0}/{1}).", "Big depot full ({0}/{1}).");
            A("depot.pour", "Depoya dök ({0}). Depo {1}/{2}.", "Pour into the depot ({0}). Depot {1}/{2}.");
            A("depot.linked", "Boru hattıyla fenere akıyor.", "Feeds the lighthouse through the pipeline.");
            A("depot.unlinked", "Boru hattı kurulunca fenere akar.", "Feeds the lighthouse once the pipeline is built.");
        }

        // ================================================================== [M2] kamp ateşi + dal/odun
        static void FillCampfire()
        {
            A("wood.branch", "Dal", "Branch");
            A("wood.log", "Odun", "Log");
            A("fire.name", "Kamp ateşi %{0}. Dal ya da odun at.", "Campfire {0}%. Throw on a branch or a log.");
            A("fire.out", "Kamp ateşi sönmüş. Odunla gel.", "The campfire is out. Bring wood.");
            A("fire.feed", "[E] Ateşe at: {0}", "[E] Feed the fire: {0}");
            A("fire.relight", "Ateşi yak", "Light the fire");
            A("obj.campfireLow", "Kamp ateşi sönüyor. Dal at.", "Campfire's dying. Feed it a branch.");
            A("toast.campfireLow", "Kamp ateşi sönüyor. Dal toplayın, ateşe atın.", "The campfire is dying. Gather branches, throw them on.");
            // [ŞİŞ] easter egg
            A("sk.fish", "Balık şiş", "Fish skewer");
            A("sk.sucuk", "Sucuk şiş", "Sucuk skewer");
            A("sk.basket", "[E] Şiş al", "[E] Take a skewer");
            A("sk.basketFull", "Şiş sepeti. Önce elini boşalt.", "Skewer basket. Free a hand first.");
            A("sk.basketWait", "Şiş sepeti. Bir dakika, sırayla.", "Skewer basket. One at a time.");
            A("sk.useRaw", "[LMB] Ye (çiğ). Ateşe tut, pişsin.", "[LMB] Eat (raw). Hold it over the fire.");
            A("sk.useCooked", "[LMB] Ye. Tam kıvamında.", "[LMB] Eat. Done just right.");
            A("sk.useBurnt", "[LMB] Ye (kömür oldu).", "[LMB] Eat (it's charcoal now).");
            A("sk.ateCooked", "Mis gibi. Bir süre nefesin daha geniş.", "Lovely. You've got more puff for a while.");
            A("sk.ateRaw", "Iyy. Çiğ bu. Bir şey olmadı, neyse.", "Ugh. That's raw. Nothing happened, at least.");
            A("sk.ateBurnt", "{0} kömür yedi. Yüzü is içinde.", "{0} ate charcoal. Face's covered in soot.");
            A("aw.cook", "Gecenin Aşçısı", "Cook of the Night");
            A("aw.cookV", "{0} şiş", "{0} {0|skewer|skewers}");
            A("aw.coal", "Kömür Ustası", "Master of Charcoal");
            A("aw.coalV", "{0} kömür", "{0} {0|cinder|cinders}");
        }

        // ================================================================== [TELGRAF+OMUZ] müdürlük telgrafları + omuz atma
        static void FillTelegrams()
        {
            // kısa adlar (bildirim / rapor)
            A("tg.name.0", "Eski Çan", "The Old Bell");
            A("tg.name.1", "Kırılgan Sevkiyat", "Fragile Consignment");
            A("tg.name.2", "Kuyu Kovası", "The Well Bucket");
            A("tg.name.3", "Enkaz Sandığı", "The Wreck Chest");
            A("tg.name.4", "Hortlak Nöbeti", "Wraith Watch");
            A("tg.name.5", "Martı Ganimeti", "Gull Loot");
            // şerit (TELGRAF: ... STOP eklenir)
            A("tg.strip.0", "Mezarlıktaki eski çanı Teslim Sandığı'na getirin. {0} akçe", "Bring the old bell from the graveyard to the delivery chest. {0} gold");
            A("tg.strip.1", "{1} kırılgan eşyayı kırmadan sandığa teslim edin. {0} akçe", "Deliver {1} fragile {1|item|items} to the chest without breaking {1|it|them}. {0} gold");
            A("tg.strip.2", "Kuyunun çıkrığını birlikte çevirip kovayı çıkarın. {0} akçe", "Turn the well winch together and pull up the bucket. {0} gold");
            A("tg.strip.3", "Anahtarı lamba odasından alın, enkazdaki sandığı açın. {0} akçe", "Take the key from the lamp room and open the chest at the wreck. {0} gold");
            A("tg.strip.4", "Bir hortlağı toplam {1} saniye ışıkta tutun. {0} akçe", "Keep a wraith in your light for {1} seconds in total. {0} gold");
            A("tg.strip.5", "Martının kaçırdığı eşyayı geri alın. {0} akçe", "Get back the item the gull stole. {0} gold");
            A("tg.hat", "Ek: şapka", "Plus: one hat");
            // görev notu (geri sayım {0}, ilerleme {1}/{2})
            A("tg.obj.0", "Telgraf: Eski çanı sandığa getirin · {0}", "Telegram: Bring the old bell to the chest · {0}");
            A("tg.obj.1", "Telgraf: Kırılgan eşyaları teslim edin ({1}/{2}) · {0}", "Telegram: Deliver fragile items ({1}/{2}) · {0}");
            A("tg.obj.2", "Telgraf: Kuyunun çıkrığını çevirin · {0}", "Telegram: Turn the well winch · {0}");
            A("tg.obj.3", "Telgraf: Anahtarı enkazdaki sandığa götürün · {0}", "Telegram: Take the key to the wreck chest · {0}");
            A("tg.obj.4", "Telgraf: Hortlağı ışıkta tutun ({1}/{2} sn) · {0}", "Telegram: Keep a wraith in the light ({1}/{2} s) · {0}");
            A("tg.obj.5", "Telgraf: Martının kaçırdığı eşyayı alın · {0}", "Telegram: Get back the gull's loot · {0}");
            // bildirimler
            A("tg.done", "Telgraf yerine getirildi: {0}. +{1} akçe.", "Telegram carried out: {0}. +{1} gold.");
            A("tg.fail", "Telgraf süresi doldu: {0}. Ceza yok.", "Telegram lapsed: {0}. No penalty.");
            A("tg.hatGot", "İdare bir {0} yolladı. Dolapta.", "The Authority sent a {0}. In your locker.");
            // nesneler
            A("tg.winch", "[E basılı tut] Çıkrığı çevir ({0}/{1} el) %{2}", "[Hold E] Wind the winch ({0}/{1} hands) {2}%");
            A("tg.chestLocked", "Sandık kilitli. Anahtarı lamba odasından getirin.", "The chest is locked. Bring the key from the lamp room.");
            A("tg.chestKey", "Anahtarı sandığa yaklaştırın.", "Hold the key next to the chest.");
            A("tg.chestOpen", "Sandık açık.", "The chest is open.");
            A("tg.keyName", "Sandık Anahtarı", "Chest Key");
            A("fx.plus", "+{0} akçe", "+{0} gold");
            A("fx.minus", "-{0} akçe", "-{0} gold");
            A("fx.amount", "{0} akçe", "{0} gold");
            A("tg.name.6", "Varil Seferi", "Barrel Run");
            A("cart.grab", "[E] Sapı tut", "[E] Take the handle");
            A("cart.grabSolo", "[E] Sapı tut (tek kişi yavaş iter)", "[E] Take the handle (alone you push slowly)");
            A("cart.release", "[E] Sapı bırak", "[E] Let go of the handle");
            A("cart.taken", "Bu sapı başkası tutuyor.", "Someone is holding this handle.");
            A("cart.right", "[E] Arabayı doğrult", "[E] Set the cart upright");
            A("cart.name", "Yük Arabası", "Hand Cart");
            A("tg.strip.6", "Ambardaki 3 varili el arabasıyla fenere taşıyın. {0} akçe", "Take the 3 barrels in the barn to the lighthouse with the hand cart. {0} gold");
            A("tg.obj.6", "Telgraf: Varilleri fenere taşıyın ({1}/{2}) · {0}", "Telegram: Take the barrels to the lighthouse ({1}/{2}) · {0}");
            // [POSTA] posta gemisi
            A("obj.mail", "Posta gemisi yaklaşıyor. Geçiş {0}.", "Mail ship approaching. Passes at {0}.");
            // [M1] gemi yayı duyuruları (telgraf şeridi; şerit sonuna DUR/STOP kendisi ekler)
            A("mail.horizon", "Posta gemisi ufukta. Geçiş {0}, kayalık önü", "Mail ship on the horizon. Passes the rocks at {0}");
            A("mail.horizon2", "İki posta gemisi ufukta, iki yönden. Geçiş {0} ve {1}", "Two mail ships on the horizon, one from each side. They pass at {0} and {1}");
            A("mail.half", "Posta gemisi yarı yolda. Geçiş {0}. Fener hazır olsun", "Mail ship halfway in. Passes at {0}. Have the lamp ready");
            A("mail.half2", "Posta gemileri yarı yolda. Geçiş {0} ve {1}", "Mail ships halfway in. They pass at {0} and {1}");
            A("toast.tideLoot", "Gelgit kıyıya yeni eşya attı.", "The tide has left fresh salvage on the shore.");
            A("obj.mailNear", "Posta gemisi {0} sn içinde geçiyor. Feneri yanık ve dönüyor tutun.", "The mail ship passes in {0} s. Keep the lamp lit and turning.");
            A("obj.mailDone", "Posta gemisi geçti.", "The mail ship got through.");
            A("mail.warn", "Posta gemisi bir dakika içinde geçiyor. Fener yansın, ışık dönsün", "Mail ship due in one minute. Keep the lamp lit and the beam turning");
            A("mail.passed", "Posta gemisi selam verdi. Mektuplar yolda. +{0} akçe.", "The mail ship saluted. The letters are safe. +{0} gold.");
            A("mail.crashed", "Posta gemisi kayalara bindi. İdare bunu not etti.", "The mail ship hit the rocks. The Authority has made a note.");
            A("fail.mail", "Posta gemisi kayalara bindi.", "The mail ship hit the rocks.");
            A("res.mailOk", "Posta gemisi: geçti", "Mail ship: got through");
            A("res.mailLost", "Posta gemisi: kayalara bindi", "Mail ship: wrecked");
            A("hud.mailShipEta", "Posta gemisi {0}", "Mail ship {0}"); // [v0.10.1] gemi yön işareti
            A("fx.lossNamed", "{0} -{1} akçe", "{0} -{1} gold"); // [LEFTOVERS] değer kaybı: hangi eşya
            A("it.throwTool", "[G basılı tut] Fırlat", "[Hold G] Throw"); // [LEFTOVERS]
            // rapor + ödül
            A("res.telegrams", "Telgraflar: {0}/{1}", "Telegrams: {0}/{1}");
            A("aw.bash", "Gecenin Tokatçısı", "Night's Heavy Hitter");
            A("aw.bashV", "{0} meslektaşını yere serdi.", "floored {0} {0|colleague|colleagues}.");
        }

        // ================================================================== arayüz (UIStrings)
        static void FillUI()
        {
            // ana menü
            A("ui.GameSubtitle", "Fener Bekçileri", "Lighthouse Authority");
            A("ui.MenuSubtitle", "Kuzey Ege Fener İdaresi\nBekçi Defteri · Cilt IV", "North Aegean Lighthouse Authority\nKeeper's Logbook · Vol. IV");
            A("ui.MenuHost", "Vardiyayı Aç", "Open a Shift");
            A("ui.MenuJoin", "Bir Fenere Katıl", "Join a Lighthouse");
            A("ui.MenuWardrobe", "Bekçi Dolabı", "Keeper's Locker");
            A("ui.MenuSettings", "Ayarlar", "Settings");
            A("ui.MenuQuit", "Evine Dön", "Go Home");
            A("ui.MenuKeeperLine", "Nöbetçi bekçi: {0}", "Keeper on duty: {0}");
            A("ui.MenuVersion", "Defter No. 0.12 · Ada Fener İdaresi mülküdür", "Logbook No. 0.12 · Property of the Island Lighthouse Authority");

            A("ui.MenuPlayers", "Mürettebat: 1–4 kişi", "Crew: 1–4 players");
            A("ui.PlayersRange", "1–4 kişi", "1–4 players");
            A("ui.HostTitle","VARDİYA EMRİ", "SHIFT ORDER");
            A("ui.HostLead", "Feneri nasıl açacaksın?", "How will you open the lighthouse?");
            A("ui.HostRelay", "Davet Kodu ile", "Invite Code");
            A("ui.HostRelayDesc", "İnternet üzerinden. Arkadaşlarına 6 haneli bir kod verirsin.", "Over the internet. You give your friends a 6-character code.");
            A("ui.HostIP", "IP ile", "By IP");
            A("ui.HostIPDesc", "Aynı ağ ya da açık port. Senin adresin: {0} : {1}", "Same network or an open port. Your address: {0} : {1}");
            A("ui.HostSolo", "Tek Başına", "Solo");
            A("ui.HostSoloDesc", "Kimse katılamaz. Bekçi Kuşu sana eşlik eder.", "No one can join. The Keeper Bird keeps you company.");

            A("ui.JoinTitle", "KATILIM DİLEKÇESİ", "PETITION TO JOIN");
            A("ui.JoinCodeLabel", "Davet kodu", "Invite code");
            A("ui.JoinCodeHint", "Kaptanın verdiği 6 haneli kod", "The 6-character code from your captain");
            A("ui.JoinByCode", "Koda Katıl", "Join by Code");
            A("ui.JoinOr", "ya da", "or");
            A("ui.JoinIPLabel", "IP adresi", "IP address");
            A("ui.JoinByIP", "IP ile Bağlan", "Connect by IP");
            A("ui.NoNetManager", "Ağ yöneticisi bulunamadı", "Network manager not found");
            A("ui.CodeMustBe6", "Kod 6 haneli olmalı", "The code must be 6 characters");

            A("ui.Back", "Geri", "Back");
            A("ui.Close", "Kapat", "Close");
            A("ui.Cancel", "Vazgeç", "Cancel");
            A("ui.Confirm", "Evet", "Yes");
            A("ui.Copy", "Kopyala", "Copy");
            A("ui.Copied", "Kopyalandı", "Copied");
            A("ui.Continue", "Devam", "Continue");
            A("ui.Ok", "Tamam", "OK");
            A("ui.TelegramPrefix", "TELGRAF", "TELEGRAM");
            A("ui.MenuNoteTitle", "BİLDİRİ", "NOTICE");

            // dolap
            A("ui.WardrobeTitle", "BEKÇİ DOLABI", "KEEPER'S LOCKER");
            A("ui.WardrobeCard", "BEKÇİ KİMLİK KARTI", "KEEPER ID CARD");
            A("ui.WardrobeName", "Adı", "Name");
            A("ui.WardrobeColor", "Tulum rengi", "Overall colour");
            A("ui.WardrobeHat", "Şapka", "Hat");
            A("ui.WardrobeNoHat", "Şapkasız", "No hat");
            A("ui.WardrobeLocked", "MÜHÜRLÜ", "SEALED");
            A("ui.WardrobeIssued", "Fener İdaresi tarafından verilmiştir.", "Issued by the Lighthouse Authority.");
            A("ui.WardrobeRotate", "Çevirmek için sürükle", "Drag to turn");
            A("ui.HatHint2", "İlk vardiyanı başarıyla bitir", "Finish your first shift");
            A("ui.HatHint3", "Bir geminin kayalara bindiğini gör", "See a ship run onto the rocks");
            A("ui.HatHint4", "Bir arkadaşını Ruh Çanı ile dirilt", "Revive a friend with the Spirit Bell");
            A("ui.HatHint5", "Fener idaresinden kovul", "Get fired by the Authority");
            A("ui.HatHint6", "3 gecelik sezonu tamamla", "Complete the 3-night season");
            A("ui.HatHint7", "Bir gecede {0} akçe teslim et", "Deliver {0} gold in a single night");

            // ayarlar
            A("ui.SettingsTitle", "AYARLAR", "SETTINGS");
            A("ui.TabDisplay", "Görüntü", "Display");
            A("ui.TabControls", "Kontrol", "Controls");
            A("ui.TabAudio", "Ses", "Audio");
            A("ui.TabMic", "Mikrofon", "Microphone");
            A("ui.SetFullscreen", "Tam ekran", "Fullscreen");
            A("ui.SetResolution", "Çözünürlük", "Resolution");
            A("ui.SetFov", "Görüş alanı", "Field of view");
            A("ui.SetUIScale", "Arayüz boyutu", "Interface size");
            A("ui.SetHideHud", "Arayüzü gizle (F1)", "Hide interface (F1)");
            A("ui.SetLanguage", "Dil · Language", "Language · Dil");
            A("ui.SetSensitivity", "Fare hassasiyeti", "Mouse sensitivity");
            A("ui.SetInvertY", "Fareyi ters çevir (dikey)", "Invert mouse (vertical)");
            A("ui.SetHeadBob", "Kafa sallanması", "Head bob");
            A("ui.SetHints", "İpuçları (ilk gece rehberi)", "Hints (first-night guide)");
            A("ui.SetDestMarkers", "Hedef işaretleri", "Destination markers");
            // [İFADE ÇARKI]
            A("ui.EmoWave", "El salla", "Wave");
            A("ui.EmoPoint", "Göster", "Point");
            A("ui.EmoDance", "Dans", "Dance");
            A("ui.EmoClap", "Alkışla", "Clap");
            A("ui.EmoShrug", "Bilmem", "Shrug");
            A("ui.EmoSalute", "Selam dur", "Salute");
            A("ui.EmoHint", "Fareyle seç, tuşu bırak", "Aim with the mouse, let go");
            A("ui.SetEmoteKeys", "İfade çarkı: orta tuşu basılı tut · kısayollar Z / X / C", "Emote wheel: hold the middle mouse button · shortcuts Z / X / C");
            A("ui.SetMaster", "Ana ses", "Master volume");
            A("ui.SetSfx", "Efektler", "Effects");
            A("ui.SetMusic", "Müzik", "Music");
            A("ui.SetVoice", "Sesli sohbet", "Voice chat");
            A("ui.SetUI", "Arayüz", "Interface");
            A("ui.SetMicDevice", "Mikrofon", "Microphone");
            A("ui.SetMicMode", "Konuşma biçimi", "Voice mode");
            A("ui.SetMicPtt", "Bas-konuş (V)", "Push-to-talk (V)");
            A("ui.SetMicOpen", "Açık mikrofon", "Open mic");
            A("ui.SetMicThreshold", "Açık mikrofon eşiği", "Open mic threshold");
            A("ui.SetMicLevel", "Seviye", "Level");
            A("ui.SetMicTest", "Sesimi Dinle", "Hear Myself");
            A("ui.SetMicTesting", "Kaydediliyor... konuş", "Recording... speak");
            A("ui.SetMicPlaying", "Dinletiliyor...", "Playing back...");
            A("ui.SetMicDefault", "Varsayılan cihaz", "Default device");
            A("ui.SetMicNone", "Mikrofon bulunamadı", "No microphone found");
            A("ui.SetDefaults", "Varsayılana dön", "Restore defaults");
            A("ui.SetNativeRes", "Ekranın kendisi", "Native");
            A("ui.On", "Açık", "On");
            A("ui.Off", "Kapalı", "Off");

            // HUD
            A("ui.Fuel", "YAKIT", "FUEL");
            A("ui.LampOutShort", "SÖNÜK", "DARK");
            A("ui.QuotaLine", "Bu gece: {0} / {1} akçe", "Tonight: {0} / {1} gold");
            A("ui.QuotaDone", "Kota tamam", "Quota met");
            A("ui.StrikesLabel", "İhtar", "Strikes");
            A("ui.MoneyLine", "Kasa: {0} akçe", "Till: {0} gold");
            A("ui.NightLabel", "{0}. GECE", "NIGHT {0}");
            A("ui.EndlessNight", "{0}. GECE · SONSUZ", "NIGHT {0} · ENDLESS");
            A("ui.HoldTag", "basılı tut", "hold");
            A("ui.GhostHeader", "BAYILDIN", "YOU'RE OUT COLD");
            A("ui.GhostHint", "Ruh Çanı'na git — lamba odası, fenerin tepesi", "Go to the Spirit Bell — lamp room, top of the tower");
            A("ui.GhostPush", "İt", "Push");
            A("ui.GhostPing", "İşaret", "Ping");
            A("ui.GhostBoo", "Korkut!", "Scare!");
            A("ui.Ready", "hazır", "ready");
            A("ui.HubTitle", "KULÜBE · {0}. GECEYE HAZIRLIK", "CABIN · PREPARING FOR NIGHT {0}");
            A("ui.HubReady", "Hazır bekçiler: {0} / {1}", "Keepers ready: {0} / {1}");
            A("ui.HubHintHost", "Vardiya Çanı'nı çal, gece başlasın", "Ring the Shift Bell to start the night");
            A("ui.HubHintClient", "Hazır olunca Hazırlık Panosu'na dokun", "Tap the Ready Board when you're set");
            A("ui.HubLeading", "Yarının koşulu: {0} ({1} oy)", "Tomorrow's condition: {0} ({1} {1|vote|votes})");
            A("ui.JoinCodeSlip", "Davet kodu", "Invite code");
            A("ui.ColdWater", "Deniz çok soğuk! Kıyıya dön.", "The sea is freezing! Get back to shore.");
            A("ui.WaveIncoming", "DEV DALGA! Kıyıdan uzaklaş — {0} sn", "ROGUE WAVE! Get off the shore — {0} s");
            A("ui.LampOutBanner", "FENER SÖNDÜ! {0} sn içinde yakıt dökün", "LAMP OUT! Pour fuel within {0} s");
            A("ui.MicMuted", "Susturuldu", "Muted");
            A("ui.MicPtt", "Konuşmak için", "Push to talk");
            A("ui.MicNone", "Mikrofon yok", "No mic");
            A("ui.Meters", "{0} m", "{0} m");
            A("ui.Talking", "konuşuyor", "talking");
            A("ui.ToastInfo", "TELGRAF", "WIRE");
            A("ui.ToastGood", "MÜJDE", "GOOD");
            A("ui.ToastWarning", "DİKKAT", "ALERT");
            A("ui.ToastDanger", "ACİL", "URGENT");

            // dükkân
            A("ui.ShopTitle", "TEDARİK KATALOĞU", "SUPPLY CATALOGUE");
            A("ui.ShopSubtitle", "Fener İdaresi Ambarı · Sipariş Formu No. 17", "Lighthouse Authority Stores · Order Form No. 17");
            A("ui.ShopMoney", "Takım kasası", "Team till");
            A("ui.ShopOwned", "ALINDI", "ISSUED");
            A("ui.ShopBuy", "Sipariş Ver", "Place Order");
            A("ui.ShopClosedNight", "Ambar sadece vardiya öncesi açık.", "The stores open only before the shift.");
            A("ui.ShopFooter", "Alınan malzeme bütün bekçilerindir. İade kabul edilmez.", "Supplies belong to every keeper. No returns accepted.");

            // oylama
            A("ui.VoteTitle", "YARIN GECENİN KOŞULU", "TOMORROW NIGHT'S CONDITION");
            A("ui.VoteLead", "İlana tıkla, oyunu ver. Çan çalınınca en çok oy alan geçerli olur.", "Click a notice to cast your vote. When the bell rings, the most votes wins.");
            A("ui.VoteVotes", "{0} oy", "{0} {0|vote|votes}");
            A("ui.VoteYours", "senin oyun", "your vote");
            A("ui.VoteHostPick", "Kaptan seçsin", "Captain decides");
            A("ui.VoteHostPicked", "KAPTAN SEÇTİ", "CAPTAIN'S PICK");
            A("ui.VoteNotice", "İLAN", "NOTICE");

            // sonuç
            A("ui.ResultsContinueHost", "Kulübeye Dön", "Back to the Cabin");
            A("ui.ResultsWaitHost", "Kaptan bekleniyor...", "Waiting for the captain...");
            A("ui.ResultsAuto", "Kendiliğinden dönüş: {0} sn", "Returning automatically: {0} s");
            A("ui.ResultsAwards", "Gecenin Övgüleri", "Commendations of the Night");
            A("ui.ResultsSigned", "Vardiya amiri", "Shift supervisor");
            A("ui.ResultsOffice", "Ada Fener İdaresi", "Island Lighthouse Authority");

            // mektuplar
            A("ui.FiredTitle", "Kovuldunuz!", "You're Fired!");
            A("ui.FiredLetterHead", "ADA FENER İDARESİ · MÜDÜRLÜK", "ISLAND LIGHTHOUSE AUTHORITY · DIRECTORATE");
            A("ui.FiredSubject", "Konu: Görevden uzaklaştırma", "Re: Dismissal from duty");
            A("ui.FiredBody",
                "Sayın bekçiler,\n" +
                "Üç ihtara rağmen fenerimizi karanlıkta bıraktığınız tespit edilmiştir.\n" +
                "İdaremiz kulübenin derhal boşaltılmasını, anahtarların iskeledeki kutuya bırakılmasını rica eder.\n" +
                "Kişisel eşyalarınız (şapkalar dahil) sizde kalabilir. Yeni bekçiler yarın feribotla gelecektir.",
                "Dear keepers,\n" +
                "It has come to our attention that, despite three strikes, you left our lighthouse in the dark.\n" +
                "The Authority requests that the cabin be vacated at once and the keys left in the box on the pier.\n" +
                "You may keep your personal belongings (hats included). New keepers arrive on tomorrow's ferry.");
            A("ui.FiredSign", "Müdür H. Kalafat", "Director H. Kalafat");
            A("ui.FiredStamp", "KOVULDUNUZ", "DISMISSED");
            A("ui.FiredRestart", "Koşu sıfırlanıyor: {0} sn", "Run resets in: {0} s");
            A("ui.SeasonTitle", "Sezon Tamamlandı", "Season Complete");
            A("ui.SeasonSubject", "Konu: Takdirname", "Re: Letter of Commendation");
            A("ui.SeasonBody",
                "Sayın bekçiler,\n" +
                "Üç gece boyunca fenerimizi yanık tuttunuz; gemiler selamınızı aldı.\n" +
                "İdaremiz başarınızı kayda geçirmiş, size takdirname vermeyi uygun görmüştür.\n" +
                "Vardiyalar sürüyor. Sis her gece biraz daha koyu, kota biraz daha yüksek olacak.",
                "Dear keepers,\n" +
                "For three nights you kept our lighthouse lit; the ships returned your salute.\n" +
                "The Authority has entered your success into the record and sees fit to award you a commendation.\n" +
                "The shifts go on. Each night the fog will be a little thicker, the quota a little higher.");
            A("ui.SeasonStamp", "TAKDİR", "COMMENDED");

            // mola
            A("ui.PauseTitle", "MOLA", "BREAK");
            A("ui.PauseNote", "Oyun durmaz — fener yanmaya devam ediyor.", "The game doesn't stop — the lamp keeps burning.");
            A("ui.PauseResume", "Devam", "Resume");
            A("ui.PauseSettings", "Ayarlar", "Settings");
            A("ui.PausePlayers", "Oyuncular", "Players");
            A("ui.PauseLeave", "Ana Menüye Dön", "Back to Main Menu");
            A("ui.LeaveConfirmClient", "Vardiyayı bırakıp ana menüye dönülsün mü?", "Leave the shift and return to the main menu?");
            A("ui.LeaveConfirmHost", "Kaptan sensin. Ayrılırsan herkesin oyunu kapanır. Emin misin?", "You're the captain. If you leave, the game ends for everyone. Are you sure?");
            A("ui.PlayersTitle", "BEKÇİ LİSTESİ", "KEEPER ROSTER");
            A("ui.PlayersHost", "kaptan", "captain");
            A("ui.PlayersYou", "sen", "you");
            A("ui.PlayersGhost", "hayalet", "ghost");
            A("ui.PlayersMute", "Sustur", "Mute");
            A("ui.PlayersUnmute", "Sesi aç", "Unmute");
            A("ui.PlayersKick", "At", "Kick");
            A("ui.PlayersKickConfirm", "{0} oyundan atılsın mı?", "Kick {0} from the game?");
            A("ui.PlayersHint", "[Tab] listeyi aç/kapa", "[Tab] show/hide roster");

            // geçiş perdesi
            A("ui.LoadToIsland", "Feribot adaya yanaşıyor", "The ferry is docking at the island");
            A("ui.LoadJoin", "Telsiz frekansı aranıyor", "Searching the radio frequency");
            A("ui.LoadToMenu", "Kayıkla karaya dönülüyor", "Rowing back to the mainland");
            A("ui.LoadFooter", "Ada Fener İdaresi · Sefer defteri", "Island Lighthouse Authority · Voyage log");

            // küçük etiketler
            A("ui.ObjTitle", "Yapılacaklar", "To Do");
            A("ui.HostFormNo", "Form No. 3-B", "Form No. 3-B");
            A("ui.JoinFormNo", "Form No. 7-K", "Form No. 7-K");
            A("ui.GaugeEmpty", "BOŞ", "EMPTY");
            A("ui.GaugeFull", "DOLU", "FULL");
            A("ui.CurtainStamp", "SEFER", "VOYAGE");
            A("ui.PlayersColName", "Bekçi", "Keeper");
            A("ui.PlayersColState", "Durum", "Status");
            A("ui.PlayersColPing", "Gecikme", "Ping");
            A("ui.ShopCardFooter", "Fiyat", "Price");
            A("ui.SettingsFormNo", "Ek-2 · Bekçi tercihleri", "Annex 2 · Keeper preferences");
            A("ui.PauseFolder", "DOSYA: VARDİYA", "FILE: SHIFT");
            A("ui.LetterDate", "Kuzey Ege, 1957", "North Aegean, 1957");
            A("ui.LetterSignTitle", "Ada Fener İdaresi Müdürü", "Director, Island Lighthouse Authority");

            // ilk gece rehberi (HUD fişi)
            A("ui.TutTitle", "BEKÇİ TALİMATI · İLK GECE", "KEEPER'S ORDERS · FIRST NIGHT");
            A("ui.TutSkip", "[F2] Talimatı atla", "[F2] Skip orders");
            // önizleme (UIPreview) örnek metinleri
            A("demo.hostQuit", "Host oyunu kapattı. Bağlantı kesildi.", "The host closed the game. Connection ended.");
            A("demo.soloMate", "Ayşe hortlağa yakalandı!", "Ayşe was caught by a wraith!");
        }

        // ================================================================== bağlantı (ConnectionManager)
        static void FillNet()
        {
            A("net.connectingServices", "Telsiz açılıyor...", "Warming up the wireless...");
            A("net.creatingRoom", "Oda kuruluyor...", "Setting up the room...");
            A("net.roomReady", "Oda hazır. Kod: {0}", "Room ready. Code: {0}");
            A("net.hostFailed", "Sunucu başlatılamadı.", "Couldn't start the server.");
            A("net.codeInvalid", "Kod geçersiz", "Invalid code");
            A("net.connecting", "Bağlanıyor...", "Connecting...");
            A("net.connected", "Bağlandı. Feribot kalkıyor...", "Connected. Ferry's leaving...");
            A("net.startingServer", "Sunucu başlatılıyor (port {0})...", "Starting server (port {0})...");
            A("net.portBusy", "Sunucu başlatılamadı (port {0} kullanımda olabilir)", "Couldn't start the server (port {0} may be in use)");
            A("net.hostIP", "Host olundu. Arkadaşların şu IP ile bağlanabilir: {0}:{1}", "Hosting. Friends can connect to {0}:{1}");
            A("net.badIP", "IP adresi geçersiz", "Invalid IP address");
            A("net.connectingTo", "Bağlanıyor... ({0}:{1})", "Connecting... ({0}:{1})");
            A("net.connectFailed", "Bağlanılamadı", "Couldn't connect");
            A("net.startingSolo", "Tek başına vardiya başlatılıyor...", "Starting a solo shift...");
            A("net.soloFailed", "Oyun başlatılamadı", "Couldn't start the game");
            A("net.kicked", "Host seni oyundan attı.", "The host kicked you from the game.");
            A("net.noNetManager", "NetworkManager bulunamadı", "Network manager not found");
            A("net.busy", "Lütfen bekle, işlem sürüyor...", "Please wait, still working...");
            A("net.alreadyInGame", "Zaten bir oyundasın", "You're already in a game");
            A("net.soloOnly", "Bu oyun tek kişilik.", "This is a solo game.");
            A("net.full", "Oda dolu ({0}/{1}).", "Room full ({0}/{1}).");
            A("net.version", "Sürümler farklı. Herkes güncellesin.", "Versions differ. Everyone update.");
            A("net.inviteCode", "Davet kodu: {0}", "Invite code: {0}");
            A("net.islandReady", "Ada hazır", "Island ready");
            A("net.serverClosed", "Sunucu kapandı", "The server closed");
            A("net.transportFail", "Ağ hatası: bağlantı koptu", "Network error: connection lost");
            A("net.noResponse", "Bağlanılamadı: {0}:{1} yanıt vermiyor", "Couldn't connect: {0}:{1} isn't answering");
            A("net.sceneMissing", "'{0}' sahnesi Build Settings'te yok!", "Scene '{0}' is missing from Build Settings!");
            A("net.loadingCode", "Ada yükleniyor... Davet kodu: {0}", "Loading the island... Invite code: {0}");
            A("net.loading", "Ada yükleniyor...", "Loading the island...");
            // [POLISH] Relay hataları artık IP önermiyor.
            A("net.offline", "Bağlantı kurulamadı. İnternetini kontrol edip tekrar dene.", "Couldn't connect. Check your internet and try again.");
            A("net.servicesDisabled", "Çevrim içi oda kapalı: Unity Cloud panelinde Relay ve Lobby servislerini aç.", "Online rooms are switched off: enable Relay and Lobby in the Unity Cloud dashboard.");
            A("net.authDenied", "Çevrim içi giriş reddedildi: panelde Anonymous girişi aç.", "Online sign-in was refused: enable Anonymous sign-in in the dashboard.");
            A("net.forbidden", "Çevrim içi servis erişimi reddetti. Biraz sonra tekrar dene.", "The online service refused access. Try again in a moment.");
            A("net.cantJoinRoom", "Bu odaya katılamazsın (dolu veya kilitli)", "You can't join this room (full or locked)");
            A("net.rateLimit", "Çok fazla deneme — birkaç saniye bekle", "Too many attempts — wait a few seconds");
            A("net.hostUnreachable", "Bağlanılamadı: kaptana ulaşılamıyor. Tekrar dene.", "Couldn't reach the captain. Try again.");
            A("net.roomFailed", "Oda kurulamadı. İnternetini kontrol edip tekrar dene.", "Couldn't set up the room. Check your internet and try again.");
            A("net.joinFailed", "Katılınamadı. Kodu ve internetini kontrol edip tekrar dene.", "Couldn't join. Check the code and your internet, then try again.");
            A("net.hostQuit", "Kaptan vardiyayı kapattı.", "The captain closed the shift.");
            A("net.timeout", "Bağlantı zaman aşımına uğradı", "The connection timed out");
            A("net.timeoutJoin", "Bağlanılamadı: zaman aşımı", "Couldn't connect: timed out");
            A("net.lost", "Bağlantı koptu.", "Line's gone dead.");
            A("net.noServer", "Kimse açmadı. Sunucu yok.", "No answer. No server.");
            A("net.playerN", "Oyuncu {0}", "Player {0}");
            A("voice.off", "Mikrofon kapalı", "Microphone off");
            A("voice.openFailed", "Mikrofon açılamadı", "Couldn't open the microphone");
            A("voice.device", "Mikrofon: {0}", "Microphone: {0}");
            A("voice.default", "(varsayılan)", "(default)");
        }

        // ================================================================== oynanış bildirimleri / hedefler / rapor
        static void FillGameplay()
        {
            A("toast.crabPinch", "Yengeç bacağına yapıştı.", "A crab has your ankle.");
            A("toast.gullSnatch", "Martı eşyayı kaptı. Peşine düş.", "Gull took it. Give chase.");
            A("toast.achHat", "Kayda geçti: {0}. Şapka: {1}.", "Entered in the record: {0}. Hat issued: {1}.");
            A("toast.ach", "Kayda geçti: {0}.", "Entered in the record: {0}.");
            A("toast.repaired", "{0} giderildi.", "{0}: sorted.");
            A("toast.fuelLow", "Yakıt azalıyor. Bidon getirin.", "Fuel low. Bring cans.");
            A("toast.lampOut", "Fener söndü. Yakıt, hemen.", "Lamp out. Fuel, now.");
            A("toast.allGhosts", "Herkes baygın. Müdürlük izliyor.", "Everyone's out cold. The office is watching.");
            A("toast.nightStart", "{0}. gece. Kota {1} akçe.", "Night {0}. Quota {1} gold.");
            A("toast.nightStartMod", "{0}. gece, {2}. Kota {1} akçe.", "Night {0}, {2}. Quota {1} gold.");
            A("toast.newKeepers", "Yeni bekçiler geldi. Siz.", "New keepers arrived. You.");
            A("toast.notReady", "Hazır olan: {0}/{1}.", "Ready: {0}/{1}.");
            A("toast.quotaDone", "Kota doldu. Şafağa kadar yanık tutun.", "Quota met. Keep it lit till dawn.");
            A("toast.lampRelit", "Fener yeniden yanıyor.", "Lamp's back on.");
            A("toast.caughtWraith", "{0} hortlağa yakalandı.", "Wraith got {0}.");
            A("toast.knockedOut", "{0} bayıldı.", "{0} is down.");
            A("toast.wavesBack", "Deniz seni geri tükürdü.", "The sea spat you back.");
            A("toast.revivedBy", "{0}, {1} bekçiyi geri çağırdı. −{2} yakıt.", "{0} rang {1} back. −{2} fuel.");
            A("toast.revived", "{0} geri döndü. −{1} yakıt.", "{0} is back. −{1} fuel.");
            A("toast.wave", "Dev dalga. Kıyıdan çekilin.", "Rogue wave. Off the shore.");
            A("toast.bellNotReady", "Hazır: {0}/{1}. Zorla başlatmak için bir daha çal.", "Ready: {0}/{1}. Ring again to force it.");
            A("toast.playerReady", "{0} hazır ({1}/{2}).", "{0} is ready ({1}/{2}).");
            A("toast.shipLost", "Gemi sisi kaybetti. Ya da sis gemiyi.", "Ship lost in the fog. Paperwork follows.");
            A("toast.shipSalute", "Gemi selam verdi. +{0} akçe.", "Ship saluted. +{0} gold.");
            A("toast.shipCrash", "Gemi kayalarda. Enkaz batı kumsalında.", "Ship on the rocks. Wreckage, west beach.");
            A("toast.bought", "{0} imzaladı: {1}.", "{0} signed for: {1}.");
            A("toast.someone", "Biri", "Someone");
            A("toast.midnight", "Gece yarısı. Sis koyulaşıyor.", "Midnight. Fog thickening.");
            A("toast.lateLantern", "Raf boştu. Sana fener zimmetlendi.", "Rack was empty. A lantern's been issued.");

            A("shop.closed", "Dükkân kapalı", "The store is closed");
            A("shop.owned", "Zaten alındı", "Already issued");
            A("shop.hubOnly", "Dükkân sadece vardiya öncesi açık", "The store opens only before the shift");
            A("shop.noMoney", "Kasa yetmiyor ({0}/{1}).", "The till says no ({0}/{1}).");
            A("shop.boughtSelf", "{0} zimmetlendi.", "{0} issued.");

            A("obj.lampOut", "Fener sönük. {0} sn kaldı.", "Lamp out. {0} s left.");
            A("obj.fuelLow", "Yakıt azaldı. Fenere bidon taşıyın.", "Fuel is low. Carry fuel cans to the lighthouse.");
            A("obj.ship", "Gemi {0} sn sonra geçecek. Fenerin yanıp döndüğünden emin olun.", "A ship passes in {0} s. Keep the lamp lit and turning.");
            A("obj.shipNear", "Bir gemi yaklaşıyor.", "A ship is approaching.");
            A("obj.ghostSelf", "Bayıldın. Lamba odasına uç.", "You are knocked out. Fly to the lamp room.");
            A("obj.reviveWaiting", "Ruh Çanı'nı çalın. {0} hayalet bekliyor.", "Ring the Spirit Bell. {0} {0|ghost is|ghosts are} waiting.");
            A("obj.reviveInfo", "{0} bekçi baygın. Ruh Çanı lamba odasında.", "{0} {0|keeper is|keepers are} knocked out. The Spirit Bell is in the lamp room.");
            A("obj.quotaDone", "Kota tamam ({0}/{1}). Şafağa kadar fener yansın.", "Quota met ({0}/{1}). Keep the lamp lit until dawn.");
            A("obj.quota", "Kota {0}/{1}. Değerli eşyaları iskeledeki sandığa götürün.", "Quota {0}/{1}. Take valuables to the chest on the pier.");
            A("obj.bellWait", "Herkes hazır olunca Vardiya Çanı'nı çal. Hazır: {0}/{1}.", "Ring the Shift Bell when everyone is ready. Ready: {0}/{1}.");
            A("obj.bell", "Vardiya Çanı'nı çalarak {0}. geceyi başlat.", "Ring the Shift Bell to start night {0}.");
            A("obj.ready", "Hazırsın. Kaptanın çanı çalmasını bekle.", "You are ready. Wait for the captain to ring the bell.");
            A("obj.readyBoard", "Hazırlık Panosu'na imza at.", "Sign the Ready Board.");
            A("obj.vote", "Panolardan bu gecenin koşulunu seç.", "Choose tonight's condition at the boards.");
            A("obj.shop", "Kasada {0} akçe var. Ambardan malzeme alabilirsin.", "There is {0} gold in the till. You can buy supplies at the store.");
            A("obj.lantern", "Raftan bir fener al.", "Take a lantern from the rack.");

            A("res.stampOk", "BAŞARILI", "PASSED");
            A("res.stampFired", "KOVULDUNUZ", "DISMISSED");
            A("res.stampStrike", "İHTAR", "STRIKE");
            A("res.header", "VARDİYA RAPORU — {0}. GECE", "SHIFT REPORT — NIGHT {0}");
            A("res.mod", "Gece koşulu: {0}", "Night condition: {0}");
            A("res.delivered", "Teslim edilen: {0} akçe  /  Kota: {1} akçe", "Delivered: {0} gold  /  Quota: {1} gold");
            A("res.ships", "Gemiler: {0} selamladı, {1} kayalara bindi", "Ships: {0} saluted, {1} ran aground");
            A("res.items", "Teslim edilen eşya: {0}   Kırılan eşya: {1}", "Items delivered: {0}   Items broken: {1}");
            A("res.fuel", "Fenere dökülen yakıt: {0}   Tamir: {1}   Diriltme: {2}", "Fuel poured: {0}   Repairs: {1}   Revives: {2}");
            A("res.kept", "Kasaya giren: {0} akçe", "Into the till: {0} gold");
            A("res.reason", "Sebep: {0}", "Cause: {0}");
            A("res.half", "Kazancın yarısı korundu: {0} akçe", "Half the earnings kept: {0} gold");
            A("res.team", "Takım kasası: {0} akçe", "Team till: {0} gold");
            A("res.strikes", "İhtar: {0} / {1}", "Strikes: {0} / {1}");
            A("res.season", "Sezon tamam. Müdürlük memnun, belli etmiyor.", "Season done. The office is pleased. It won't say so.");
            A("res.retry", "Gece sayılmadı. {0}. gece yeniden tutulacak, kota aynı.", "Night void. Night {0} again, same quota.");
            A("res.retryLast", "Son ihtar. Bir daha olursa anahtarlar teslim.", "Final strike. One more and the keys go back.");
            A("res.firedLine","İdare sizi kovdu. Anahtarlar iskele kutusuna.", "You're dismissed. Keys in the pier box.");
            A("aw.clumsy", "En Sakar", "Butterfingers");
            A("aw.clumsyV", "{0} eşya kırdı. Tutanağa işlendi.", "broke {0} {0|item|items}. Noted.");
            A("aw.haunt", "Hortlak Müdavimi", "Wraith Regular");
            A("aw.hauntV", "{0} kez bayıldı. Tebrik edilmez.", "out cold {0} {0|time|times}. Not commended.");
            A("aw.porter", "Yakıt Hamalı", "Fuel Porter");
            A("aw.porterV", "{0} birim yakıt taşıdı.", "hauled {0} {0|unit|units} of fuel.");
            A("aw.gold", "Altın Eller", "Golden Hands");
            A("aw.goldV", "{0} akçe teslim etti.", "handed in {0} gold.");
            A("aw.flyer", "Uçan Bekçi", "Flying Keeper");
            A("aw.flyerV", "{0} m'den düştü. Kendi isteğiyle.", "fell {0} m. Of their own accord.");
            A("aw.mech", "Usta Tamirci", "Master Mechanic");
            A("aw.mechV", "{0} arıza giderdi.", "fixed {0} {0|fault|faults}.");
            A("aw.reviver", "Ruh Çağıran", "Soul Caller");
            A("aw.reviverV", "{0} kişiyi geri çağırdı.", "rang {0} {0|keeper|keepers} back.");
            A("fail.lampOut", "Fener {0} sn karanlıkta kaldı.", "Lamp dark for {0} s.");
            A("fail.ghosts", "Bütün bekçiler baygındı.", "Every keeper was out cold.");
            A("fail.quota", "Kota tutmadı.", "Quota missed.");
            A("name.keeper", "Bekçi", "Keeper");
        }

        // ================================================================== etkileşim ipuçları ([Tuş] metin)
        static void FillPrompts()
        {
            A("p.holdE", "[E basılı tut]", "[E hold]");
            A("p.holdLMB", "[LMB basılı tut]", "[LMB hold]");
            A("bd.ghostView", "{0} — canlılar tamir edebilir", "{0} — only the living can fix it");
            A("bd.help", " — iki el daha hızlı", " — two hands are faster");
            A("bd.verb", "Tamir et", "Repair");
            A("bd.verbHorn", "Düdüğü onar", "Fix the horn");
            A("bd.verbGear", "Kolu çevir", "Turn the crank");
            A("bd.verbPipe", "Vanayı sık", "Tighten the valve");
            A("bd.verbLens", "Camı sil", "Wipe the glass");
            A("bd.objHorn", "Sis düdüğü bozuk. {0}.", "Fog horn broken. {0}.");
            A("bd.objGear", "Dişli sıkıştı. {0}.", "Gear jammed. {0}.");
            A("bd.objPipe", "Boru sızdırıyor. {0}.", "Pipe leaking. {0}.");
            A("bd.objLens", "Fener camı isli. {0}.", "Lamp glass sooty. {0}.");
            A("bd.pipeHasWrench", " (anahtarı eline al)", " (wrench in hand)");
            A("bd.pipeNoWrench", " (anahtarla çok daha hızlı)", " (much faster with a wrench)");
            A("loc.towerBase", "kule dibi", "tower base");
            A("loc.lampRoom", "lamba odası", "lamp room");
            A("loc.pier", "iskele", "pier");
            A("zone.tower", "Fener Kulesi", "Lighthouse Tower");
            A("zone.cabin", "Kulübe", "Cabin");

            A("chest.name", "Teslim Sandığı", "Delivery Chest");
            A("chest.day", "Teslim Sandığı. Gece açılır.", "Delivery Chest. Opens at night.");
            A("chest.hold", "Teslim Sandığı. Eşyayı içine bırak.", "Delivery Chest. Drop the item inside.");
            A("chest.deposit", "[E] Teslim et: {0} ({1} akçe)", "[E] Deliver: {0} ({1} gold)"); // [CEP]
            A("chest.tonight", "Teslim Sandığı. Bu gece {0}/{1}.", "Delivery Chest. Tonight {0}/{1}.");
            A("intake.name", "Yakıt Ağzı", "Fuel Intake");
            A("intake.day", "Yakıt Ağzı. Gece dökülür.", "Fuel Intake. Pour at night.");
            A("intake.full", "Yakıt Ağzı. Depo dolu.", "Fuel Intake. Tank full.");
            A("intake.bring", "Yakıt Ağzı. Bir bidon getir ({0}/{1}).", "Fuel Intake. Bring a fuel can ({0}/{1}).");
            A("intake.empty", "Bidon boş. Başka bir bidon bul.", "This can is empty. Find another one.");
            A("intake.pour", "Yakıt dök ({0})", "Pour fuel ({0})");
            A("mb.mine", "{0} — oyun burada ({1} oy). {2}", "{0} — your vote is here ({1} {1|vote|votes}). {2}");
            A("mb.vote", "[E] Oy ver: {0} ({1} oy) — {2}", "[E] Vote: {0} ({1} {1|vote|votes}) — {2}");
            A("rb.count", "({0}/{1} hazır)", "({0}/{1} ready)");
            A("rb.host", "Hazırlık Panosu {0} — çanı sen çalacaksın", "Ready Board {0} — you'll ring the bell");
            A("rb.notReady", "[E] Hazır değilim {0}", "[E] Not ready {0}");
            A("rb.ready", "[E] Hazırım {0}", "[E] I'm ready {0}");
            A("rev.ghost", "Ruh Çanı. Biri çalınca dönersin.", "Spirit Bell. Someone rings, you return.");
            A("rev.name", "Ruh Çanı", "Spirit Bell");
            A("rev.needGhost", "Ruh Çanı. Hayalet önce buraya gelsin.", "Spirit Bell. The ghost must come up first.");
            A("rev.ring", "Ruh Çanı'nı çal — {0} hayalet bekliyor (−{1} yakıt)", "Ring the Spirit Bell — {0} {0|ghost|ghosts} waiting (−{1} fuel)");
            A("bell.during", "Vardiya Çanı. Vardiya sürüyor.", "Shift Bell. Shift in progress.");
            A("bell.name", "Vardiya Çanı", "Shift Bell");
            // [Kapılar]
            A("door.open", "[E] Kapıyı aç", "[E] Open door");
            A("door.close", "[E] Kapıyı kapat", "[E] Close door");
            A("door.locked", "Kilitli — önce Vardiya Çanı'nı çal", "Locked — ring the Shift Bell first");
            A("bell.start", "[E] Vardiya Çanı'nı çal — {0}. gece başlasın", "[E] Ring the Shift Bell — start night {0}");
            A("bell.force", "[E] Çanı çal ({0}/{1} hazır) — iki kez çal: zorla başlat", "[E] Ring the bell ({0}/{1} ready) — ring twice to force it");
            A("bell.waitHost", "[E] Çanı çal (hazırsın, kaptanı bekle)", "[E] Ring the bell (you're ready, wait for the captain)");
            A("bell.imReady", "[E] Çanı çal — hazırım de", "[E] Ring the bell — say you're ready");
            A("shop.prompt", "[E] Dükkân Panosu (kasa: {0} akçe)", "[E] Supply Board (till: {0} gold)");

            A("it.flareUse", "[LMB] Ateşle ve fırlat", "[LMB] Light and throw");
            A("it.fuel", "(Yakıt: {0})", "(Fuel: {0})");
            A("it.carryHeavy", "[E] Taşı: {0}{1} (iki kişilik — tek başına: sürükle)", "[E] Carry: {0}{1} (two-person — alone: drag)");
            A("it.carryHeavySolo", "[E] Kaldır: {0}{1} (ağır — tek başına yavaş taşınır)", "[E] Lift: {0}{1} (heavy — slow when alone)");
            A("it.soloHeavy", "[RMB] Bırak — ağır yük: yavaş, koşu/zıplama yok", "[RMB] Drop — heavy load: slow, no sprint or jump");
            A("it.help", "[E] Yardım et: {0}{1}", "[E] Help carry: {0}{1}");
            A("it.carry", "[E] Taşı: {0}{1}", "[E] Carry: {0}{1}");
            A("it.lanternOff", "[F] Feneri kapat", "[F] Lantern off");
            A("it.batteryDead", "Pil bitti", "Battery dead");
            A("it.lanternOn", "[F] Feneri aç", "[F] Lantern on");
            A("it.invFull", "Envanter dolu ({0})", "Inventory full ({0})");
            A("it.take", "[E] Al: {0}", "[E] Take: {0}");
            A("it.pocket", "[E] Çantaya al: {0}{1}", "[E] Pocket: {0}{1}"); // [CEP] küçük eşya envantere
            A("it.place", "[E] Yerleştir: {0} ({1})", "[E] Place: {0} ({1})"); // [v0.15.1] yuvaya otomatik yerleştirme
            A("place.cart", "Yük arabası", "Hand cart");
            A("place.rail", "Ray arabası", "Rail cart");
            A("place.sled", "Kızak", "Sled");
            A("place.catapult", "Mancınık sepeti", "Catapult basket");
            A("place.chest", "Teslim sandığı", "Delivery chest");
            A("it.throwDropPocket", "[LMB basılı tut] Fırlat   [RMB] Bırak   [{0}] Çantaya", "[LMB hold] Throw   [RMB] Drop   [{0}] Back in bag");
            A("it.pocketHint","[1-5] Çantadan seç · elde: [E] kullan, [RMB] bırak", "[1-5] Pick from bag · in hand: [E] use, [RMB] drop");
            A("it.value", "({0} akçe)", "({0} gold)");
            A("it.wrenchUse", "[LMB] Vur", "[LMB] Swing");
            A("it.dropNeedTwo", "[RMB] Bırak — sürüklüyorsun, ikinci bekçi tutarsa kalkar", "[RMB] Drop — dragging; a second keeper can lift it");
            A("it.throwDrop", "[LMB basılı tut] Fırlat   [RMB] Bırak", "[LMB hold] Throw   [RMB] Drop");
            A("it.drop", "[RMB] Bırak", "[RMB] Drop");

            // eşya adları (prefab'larda Türkçe serileştirilmiş; Loc.Name ile çevrilir)
            A("item.bottle", "Şişede Mektup", "Message in a Bottle");
            A("item.vase", "Porselen Vazo", "Porcelain Vase");
            A("item.compass", "Pirinç Pusula", "Brass Compass");
            A("item.clock", "Eski Saat", "Old Clock");
            A("item.rum", "Rom Fıçısı", "Rum Keg");
            A("item.crystal", "Kristal Küre", "Crystal Ball");
            A("item.goldbell", "Altın Çan", "Golden Bell");
            A("item.treasure", "Hazine Sandığı", "Treasure Chest");
            A("item.fuelCan", "Yakıt Bidonu", "Fuel Can");
            A("item.barrel", "Yakıt Varili", "Fuel Barrel");
            A("item.body", "Beden", "Body");
            A("item.lantern", "El Feneri", "Lantern");
            A("item.flare", "İşaret Fişeği", "Flare");
            A("item.wrench", "İngiliz Anahtarı", "Wrench");
            A("item.wheelbarrow", "El Arabası", "Wheelbarrow");
            A("item.generic", "Eşya", "Item");
            A("item.tool", "Alet", "Tool");
        }

        // ================================================================== kataloglar
        static void FillCatalogues()
        {
            A("mod.None", "Olağan Gece", "Ordinary Night");
            A("mod.Moonlight", "Ay Işığı", "Moonlight");
            A("mod.LowGravity", "Düşük Yerçekimi", "Low Gravity");
            A("mod.SlipperyRocks", "Kaygan Kayalar", "Slippery Rocks");
            A("mod.GullInvasion", "Martı İstilası", "Gull Invasion");
            A("mod.GlassLike", "Cam Gibi", "Handle With Care");
            A("mod.ThickFog", "Kalın Sis", "Thick Fog");
            A("mod.Storm", "Fırtına", "Storm");
            A("mod.PlentyFuel", "Bol Yakıt", "Plenty of Fuel");
            A("modd.None", "Olağan gece. Olağan dertler.", "An ordinary night. Ordinary trouble.");
            A("modd.Moonlight", "Dolunay. Gece aydınlık, kota %15 düşük.", "Full moon. Brighter night, quota 15% lower.");
            A("modd.LowGravity", "Ada hafifledi. Zıplayan uçar, eşyalar da.", "The island's gone light. So has everything on it.");
            A("modd.SlipperyRocks", "Kayalar yosunlu. Dikkatli yürüyün.", "Moss on the rocks. Mind your step.");
            A("modd.GullInvasion", "Üç kat martı. Kota %20 düşük.", "Triple gulls. Quota 20% lower.");
            A("modd.GlassLike", "Her şey iki kat kırılgan, %60 değerli.", "Twice as fragile, 60% more valuable.");
            A("modd.ThickFog", "Koyu sis, iki hortlak daha. Kazanç ×1,5.", "Thick fog, two more wraiths. Pay ×1.5.");
            A("modd.Storm", "Yağmur ve sık dev dalga. Kıyıya inmeyin.", "Rain, frequent rogue waves. Stay off the shore.");
            A("modd.PlentyFuel", "Bol yakıt. Kota %20 yüksek.", "Fuel aplenty. Quota 20% higher.");

            A("up.BigTank", "Büyük Fener Deposu", "Big Lamp Tank");
            A("up.LongBattery", "Uzun Ömürlü Fener Pili", "Long-Life Lantern Battery");
            A("up.FlarePack", "İşaret Fişeği Paketi", "Flare Pack");
            A("up.SturdyBoots", "Sağlam Botlar", "Sturdy Boots");
            A("up.OiledGears", "Yağlı Dişliler", "Oiled Gears");
            A("up.KeeperBird", "Bekçi Kuşu", "Keeper Bird");
            A("upd.BigTank", "Daha büyük depo: azami yakıt +{0}.", "Bigger tank: max fuel +{0}.");
            A("upd.LongBattery", "Fener pili {0} kat dayanır.", "Lantern battery lasts {0}× longer.");
            A("upd.FlarePack", "Her gece rafta +{0} fişek.", "+{0} {0|flare|flares} on the rack each night.");
            A("upd.SturdyBoots", "%{0} hızlı koşu. Kaymak yok.", "Run {0}% faster. No slipping.");
            A("upd.OiledGears", "Dişliler %{0} daha az sıkışır.", "Gears jam {0}% less.");
            A("upd.KeeperBird", "Işıklı bir kuş yakıtı gösterir. Maaşı yok.", "A glowing bird points at fuel. Unpaid.");

            A("bdn.GearJam", "Dişli Sıkıştı", "Gear Jammed");
            A("bdn.SootyLens", "Cam İsli", "Sooty Glass");
            A("bdn.PipeLeak", "Boru Sızıntısı", "Pipe Leak");
            A("bdn.FogHornBroken", "Sis Düdüğü Bozuk", "Fog Horn Broken");
            A("bdn.None", "Arıza", "Breakdown");

            A("ach.ilk_vardiya", "İlk Vardiya — bir gece atlatıldı", "First Shift — one night survived");
            A("ach.sezon_tamam", "Sezonluk Bekçi — üç gece", "Seasoned Keeper — three nights");
            A("ach.ruh_cagiran", "Ruh Çağıran — bir arkadaş geri döndü", "Soul Caller — a friend rung back");
            A("ach.enkaz_avcisi", "Enkaz Avcısı — gemi kayalarda", "Wreck Hunter — ship on the rocks");
            A("ach.kovuldu", "Kapı Önü — idareden kovuldun", "Shown the Door — dismissed");
            A("ach.altin_eller", "Altın Eller — bir gecede {0} akçe", "Golden Hands — {0} gold in one night");

            A("hat.0", "Kasket", "Flat Cap");
            A("hat.1", "Bere", "Beanie");
            A("hat.2", "Kovboy Şapkası", "Cowboy Hat");
            A("hat.3", "Korsan Şapkası", "Pirate Hat");
            A("hat.4", "Tavşan Kulağı", "Bunny Ears");
            A("hat.5", "Trafik Konisi", "Traffic Cone");
            A("hat.6", "Kaptan Şapkası", "Captain's Hat");
            A("hat.7", "Silindir", "Top Hat");
            A("hats.2", "Kovboy", "Cowboy");
            A("hats.3", "Korsan", "Pirate");
            A("hats.6", "Kaptan", "Captain");
            A("color.0", "Mavi", "Blue");
            A("color.1", "Kırmızı", "Red");
            A("color.2", "Yeşil", "Green");
            A("color.3", "Sarı", "Yellow");
            A("color.4", "Mor", "Purple");
            A("color.5", "Turuncu", "Orange");
            A("color.6", "Pembe", "Pink");
            A("color.7", "Turkuaz", "Turquoise");
        }

        // ================================================================== ilk gece rehberi
        static void FillTutorial()
        {
            A("tut.step", "Adım {0} / {1}", "Step {0} / {1}");
            A("seat.sit", "[E] Otur", "[E] Sit");
            A("seat.stand", "[E] Kalk", "[E] Stand up");
            A("seat.full", "Dolu.", "Taken.");
            A("photo.saved", "Fotoğraf kaydedildi", "Photo saved");
            A("photo.selfieHint", "ÖZÇEKİM · LMB / P: çek · Fare: açı · Z X C: poz · Esc: çık", "SELFIE · LMB / P: snap · Mouse: angle · Z X C: pose · Esc: exit"); // [LEFTOVERS]
            A("photo.failed", "Fotoğraf kaydedilemedi", "Couldn't save the photo");
            A("ui.SetPhotoKey", "Fotoğraf: P", "Photo: P");
            A("tut.s1", "Bir yakıt bidonu bul ve E ile kaldır.", "Find a fuel can and pick it up with E.");
            A("tut.s2", "Bidonu kulenin dibindeki yakıt ağzına götür ve E'yi basılı tut.", "Take the can to the fuel intake at the base of the tower and hold E.");
            A("tut.s3", "Değerli bir eşya bul ve iskeledeki sandığa bırak.", "Find a valuable item and drop it in the chest on the pier.");
            A("tut.s4", "Feneri F ile aç ve ışığı bir hortlağa tut.", "Turn on your lantern with F and shine it on a wraith.");
            A("tut.s4b", "Kulübedeki raftan bir fener al.", "Take a lantern from the cabin rack.");
            // [DEMO CİLA] yeni döngü adımları (FirstNightGuide)
            A("tut.lanternTake", "Kulübedeki raftan bir fener al. Hortlaklar ışıkta donar.", "Take a lantern from the cabin rack. Wraiths freeze in its light.");
            A("tut.lanternOn", "Feneri F ile yak. Hortlak görürsen ışığı üstünde tut.", "Light your lantern with F. If you see a wraith, keep the light on it.");
            A("tut.fire", "Kamp ateşi kendi kendine söner. Yerden bir dal kap.", "The campfire burns down on its own. Pick up a branch.");
            A("tut.fireThrow", "Dalı ateşe götür. Ateşe bakıp E'ye bas.", "Take the branch to the fire. Look at the fire and press E.");
            A("tut.crate", "Boru sandığı ambar kapısında. Git, E ile aç.", "The pipe crate is at the barn door. Go and open it with E.");
            A("tut.pipe", "Boruyu kap, hat boyundaki kazıklardan birine götür.", "Grab the pipe and carry it to one of the stakes along the line.");
            A("tut.pipeHold", "Kazığa bak, E'yi basılı tut.", "Look at the stake and hold E.");
            A("tut.depot", "Büyük depoya bir bidon dök. Hattın kalanı şafakta katalogda.", "Pour a can into the big depot. The rest of the line is in the catalogue at dawn.");
            A("tut.mail", "Posta gemisi {0} sularında geçer. O saatte fener yanıyor olsun.", "The mail ship passes around {0}. Have the lamp lit by then.");
            A("tut.done", "Talimat bitti. Koşarken eller boşsa LMB ile omuz atabilirsin.", "Orders complete. While sprinting with empty hands, press LMB to barge.");
            A("tut.doneStamp", "ONAYLANDI", "APPROVED");
        }
    }
}
