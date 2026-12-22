// Arayüz kurucusu: ana menü ve ada arayüzünü GERÇEK GameObject hiyerarşisi olarak kurar (Hierarchy'de düzenlenebilir), bileşenleri bağlar,
// prefab olarak kaydeder. Builder agent'ı: BuildMainMenuUI(parent) / BuildIslandUI(parent) veya prefabları (Prefabs/UI) kullanır.
// Batch: -executeMethod Fener.EditorTools.UIBuild.UIBuilder.BuildPrefabsBatch
using System;
using Fener.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Fener.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Fener.EditorTools.UIBuild.K;

namespace Fener.EditorTools.UIBuild
{
    public static class UIBuilder
    {
        public const string PrefabFolder = "Assets/Prefabs/UI";
        public const string MainMenuPrefab = PrefabFolder + "/MainMenuUI.prefab";
        public const string IslandPrefab = PrefabFolder + "/IslandUI.prefab";
        public const string SkinPath = PrefabFolder + "/UISkin.asset";
        const string Visual = "Assets/Prefabs/Environment/Visual/";

        static readonly Color Ink = UIColors.Ink, InkSoft = UIColors.InkSoft, Faded = UIColors.InkFaded, Red = UIColors.StampRed, PaperC = UIColors.Paper;

        // ================================================================== giriş noktaları (sözleşme)
        /// <summary>Ana menü Canvas hiyerarşisini parent altına kurar; sahnede EventSystem yoksa ekler.</summary>
        public static GameObject BuildMainMenuUI(Transform parent)
        {
            var go = BuildMainMenuRoot();
            Attach(go, parent);
            return go;
        }

        /// <summary>HUD + tüm oyun içi ekranları parent altına kurar; sahnede EventSystem yoksa ekler.</summary>
        public static GameObject BuildIslandUI(Transform parent)
        {
            var go = BuildIslandRoot();
            Attach(go, parent);
            return go;
        }

        [MenuItem("Fener/UI/Build UI Prefabs")]
        public static void BuildPrefabs()
        {
            EnsureFolder(PrefabFolder);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var mm = BuildMainMenuRoot(); SceneManager.MoveGameObjectToScene(mm, scene);
                PrefabUtility.SaveAsPrefabAsset(mm, MainMenuPrefab);
                var isl = BuildIslandRoot(); SceneManager.MoveGameObjectToScene(isl, scene);
                PrefabUtility.SaveAsPrefabAsset(isl, IslandPrefab);
                Debug.Log("[FENER] UI prefabları kaydedildi: " + MainMenuPrefab + ", " + IslandPrefab);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            AssetDatabase.SaveAssets();
        }

        public static void BuildPrefabsBatch()
        {
            int code = 0;
            try { BuildPrefabs(); } catch (Exception e) { Debug.LogError("[FENER] UIBuilder failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        /// <summary>Dokular eksikse üretir (model ikonları -Graphics ister).</summary>
        public static void EnsureTextures()
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>(UIGen.Folder + "/UI_Panel_PaperSheet.png") == null || AssetDatabase.LoadAssetAtPath<Sprite>(UIGen.Folder + "/UI_Effect_Glow.png") == null)
                UIGen.BuildAll(!Application.isBatchMode || SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null);
            UIGen.KitIcons(); // [M2 UI] el çizimi kit ikonları (ucuz; her kurulumda tazelenir)
        }

        static void Attach(GameObject go, Transform parent)
        {
            if (parent != null) go.transform.SetParent(parent, false);
            var scene = parent != null ? parent.gameObject.scene : SceneManager.GetActiveScene();
            bool has = false;
            foreach (var es in UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (es.gameObject.scene == scene) { has = true; break; }
            if (!has)
            {
                var e = new GameObject("EventSystem");
                if (parent != null) e.transform.SetParent(parent, false); else SceneManager.MoveGameObjectToScene(e, scene);
                e.AddComponent<EventSystem>();
                var m = e.AddComponent<InputSystemUIInputModule>();
                m.AssignDefaultActions();
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        public static UISkin EnsureSkin()
        {
            EnsureFolder(PrefabFolder);
            var skin = AssetDatabase.LoadAssetAtPath<UISkin>(SkinPath);
            if (skin == null) { skin = ScriptableObject.CreateInstance<UISkin>(); AssetDatabase.CreateAsset(skin, SkinPath); }
            skin.lantern = S("UI_Icon_Lantern"); skin.flare = S("UI_Icon_Flare"); skin.wrench = S("UI_Icon_Wrench");
            skin.keeper = S("UI_Icon_Keeper");
            skin.pickaxe = S("UI_Icon_Pickaxe"); skin.axe = S("UI_Icon_Axe"); // [M3]
            // [v0.13] şiş ikonları (UIGen.RenderSkewerIcons)
            skin.skewerFish = new[] { S("UI_Icon_SkewerFish_Raw"), S("UI_Icon_SkewerFish_Cooked"), S("UI_Icon_SkewerFish_Burnt") };
            skin.skewerSucuk = new[] { S("UI_Icon_SkewerSucuk_Raw"), S("UI_Icon_SkewerSucuk_Cooked"), S("UI_Icon_SkewerSucuk_Burnt") };
            // [CEP] envanter küçük eşya ikonları (UIGen.RenderPocketIconsBatch)
            skin.canister = S("UI_Icon_Canister"); skin.branch = S("UI_Icon_Branch"); skin.log = S("UI_Icon_Log"); skin.chestKey = S("UI_Icon_ChestKey");
            {
                var keys = new System.Collections.Generic.List<string>(); var icons = new System.Collections.Generic.List<Sprite>();
                foreach (var d in UIGen.PocketIconDefs) { if (!d.sprite.StartsWith("UI_Icon_Val_")) continue; keys.Add(d.key); icons.Add(S(d.sprite)); }
                skin.itemIconKeys = keys.ToArray(); skin.itemIcons = icons.ToArray();
            }
            skin.hats = new Sprite[8]; for (int i = 0; i < 8; i++) skin.hats[i] = S("UI_Icon_Hat" + i);
            skin.upgrades = new[] { S("UI_Icon_Barrel"), S("UI_Icon_Lantern"), S("UI_Icon_Flare"), S("UI_Icon_Boots"), S("UI_Icon_Gear"), S("UI_Icon_Bird") };
            skin.kitPipeline = S("UI_Icon_KitPipe"); skin.kitCatapult = S("UI_Icon_KitCatapult"); // [M2 UI]
            skin.kitCrane = S("UI_Icon_KitCrane"); skin.kitZipline = S("UI_Icon_KitZipline"); skin.kitOiler = S("UI_Icon_KitOiler"); // [M3 UI]
            skin.kitAutoHorn = S("UI_Icon_KitAutoHorn"); skin.kitGullHorn = S("UI_Icon_KitGullHorn");
            skin.kitGenerator = S("UI_Icon_KitGenerator"); skin.kitFlareRamp = S("UI_Icon_KitFlareRamp"); skin.kitRail = S("UI_Icon_KitRail"); skin.kitSled = S("UI_Icon_KitSled"); // [M4 UI]
            skin.keycap = S("UI_Frame_Keycap"); skin.mouseLeft = S("UI_Icon_MouseLeft"); skin.mouseRight = S("UI_Icon_MouseRight");
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
            return skin;
        }

        static RectTransform CanvasRoot(string name, int order, out Canvas canvas)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = UILayer;
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            canvas.pixelPerfect = true; // [v0.8] yazı köşeleri piksel ızgarasına (CrispText ile)
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.None;
            var cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; cs.matchWidthOrHeight = 0.5f; cs.referencePixelsPerUnit = 100f;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<UIEventSystemGuard>();
            return (RectTransform)go.transform;
        }

        static RectTransform SubCanvas(Transform parent, string name, int order, bool raycast)
        {
            var r = R(parent, name).Stretch();
            var c = r.gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.overrideSorting = true; c.sortingOrder = order; // [LEFTOVERS] kökten ayrılırsa dünya uzayına düşmesin
            if (raycast) r.gameObject.AddComponent<GraphicRaycaster>();
            return r;
        }

        static RectTransform ScreenRoot(Transform parent, string name, float backdropAlpha, out Image backdrop)
        {
            var r = R(parent, name).Stretch();
            backdrop = null;
            if (backdropAlpha > 0f)
            {
                backdrop = Img(r, "Backdrop", "UI_Shape_White", UIColors.A(UIColors.Night, 0f), false, true);
                backdrop.rectTransform.Stretch(-200, -200, -200, -200);
            }
            return r;
        }

        static PaperPanel Panel(RectTransform sheet, Vector2 hiddenOffset, float hiddenRot)
        {
            var p = sheet.gameObject.AddComponent<PaperPanel>();
            p.hiddenOffset = hiddenOffset; p.hiddenRotation = hiddenRot; p.startHidden = true;
            return p;
        }

        static Text Header(Transform parent, string text, float y, int size = 30, float x = 0f, bool center = true, float w = 640f)
        {
            var t = Txt(parent, "Header", text, FontRole.Typewriter, size, Ink, center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, FontStyle.Bold);
            if (center) t.rectTransform.TC(x, y, w, size + 14f); else t.rectTransform.TL(x, y, w, size + 14f);
            t.Spaced(size * 0.2f).Jitter(0.9f, 0.6f, 0.2f);
            return t;
        }

        static Image Divider(Transform parent, float x, float y, float w, float alpha = 0.5f)
        {
            var d = Img(parent, "Divider", "UI_Decor_Divider", UIColors.A(Ink, alpha), true);
            d.rectTransform.TL(x, y, w, 14f);
            return d;
        }

        // ================================================================== ANA MENÜ
        public static GameObject BuildMainMenuRoot()
        {
            EnsureTextures();
            var skin = EnsureSkin();
            var root = CanvasRoot("MainMenuUI", 10, out _);
            var mm = root.gameObject.AddComponent<MainMenuController>();
            mm.skin = skin;
            BuildLogbook(root, mm);
            BuildHostPanel(root, mm);
            BuildJoinPanel(root, mm);
            mm.wardrobe = BuildWardrobe(root, skin);
            mm.settings = BuildSettings(root, true);
            mm.telegram = BuildTelegram(root);
            BuildMenuNote(root, mm);
            mm.confirm = BuildConfirm(root); // [v0.15.1] "Yeni sezon" onayı
            BuildCurtain(root);
            UIFxSetup.Apply(root.gameObject); // [UI/UX] DOTween: Settings PanelSlideIn
            CourseSceneBuilder.ApplyMenuJuice(root.gameObject); // [UI/UX] DOTween: ButtonPunch + TitleBreathe + net hiyerarşi adları
            MenuFitSetup.Apply(root.gameObject); // [UI/UX] 4:3 / 16:10: pages shrink to fit
            return root.gameObject;
        }

        static void BuildLogbook(RectTransform root, MainMenuController mm)
        {
            var sheet = Sheet(root, "Logbook");
            sheet.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 90f, 0f, 660f, 880f).Rot(-1.2f);
            sheet.localScale = Vector3.one * 0.93f;
            mm.logbook = Panel(sheet, new Vector2(-1000f, -80f), -10f);

            var ruled = Img(sheet, "Ruled", "UI_Background_Ruled", new Color(1, 1, 1, 0.85f));
            ruled.type = Image.Type.Tiled;
            ruled.rectTransform.Stretch(30, 96, 24, 300);
            var margin = Img(sheet, "Margin", "UI_Decor_InkLineVertical", UIColors.A(Red, 0.5f));
            margin.rectTransform.TL(104f, -22f, 6f, 836f);

            var em = Img(sheet, "Emblem", "UI_Icon_EmblemNavy", new Color(1, 1, 1, 0.9f));
            em.rectTransform.TLc(120f, 126f, 178f, 178f).Rot(-8f);
            // Ad: büyük "BEACON / KEEPERS" (iki satır) + dile göre küçük alt başlık (TR "Fener Bekçileri", EN "Lighthouse Authority").
            var t1 = Txt(sheet, "TitleText", "BEACON", FontRole.Heading, 58, Ink, TextAnchor.LowerLeft, FontStyle.Bold);
            t1.rectTransform.TL(218f, -24f, 430f, 70f); t1.Spaced(4f).Jitter(0.6f, 0.5f, 0.1f, 11);
            t1.gameObject.GetComponent<UIFont>().noTranslate = true;
            var t2 = Txt(sheet, "TitleTextAccent", "KEEPERS", FontRole.Heading, 58, Red, TextAnchor.LowerLeft, FontStyle.Bold);
            t2.rectTransform.TL(218f, -84f, 430f, 70f); t2.Spaced(4f).Jitter(0.6f, 0.5f, 0.1f, 12);
            t2.gameObject.GetComponent<UIFont>().noTranslate = true;
            var gs = Txt(sheet, "GameSubtitle", UIStrings.GameSubtitle, FontRole.Hand, 24, InkSoft, TextAnchor.UpperLeft);
            gs.rectTransform.TL(300f, -142f, 330f, 36f).Rot(-3f); gs.Jitter(0.8f, 0.5f, 0.2f, 13);
            var sub = Txt(sheet, "Subtitle", UIStrings.MenuSubtitle, FontRole.Typewriter, 15, Faded, TextAnchor.UpperLeft, FontStyle.Normal, true);
            sub.rectTransform.TL(222f, -194f, 400f, 44f); sub.Jitter(0.8f, 0.5f, 0.2f);
            Divider(sheet, 40f, -236f, 584f, 0.55f);
            // [A-LİSTESİ] oyuncu sayısı (defter başlığının altında, mürekkep kişi simgesiyle)
            var crewIcon = Img(sheet, "CrewIcon", "UI_Icon_Person", UIColors.A(Ink, 0.85f)); crewIcon.rectTransform.TL(222f, -250f, 24f, 24f);
            var crew = Txt(sheet, "CrewLine", UIStrings.MenuPlayers, FontRole.Typewriter, 17, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            crew.rectTransform.TL(254f, -248f, 380f, 28f); crew.Jitter(0.8f, 0.5f, 0.2f, 14);

            string[] labels = { UIStrings.MenuHost, UIStrings.MenuJoin, UIStrings.MenuWardrobe, UIStrings.MenuSettings, UIStrings.MenuQuit };
            var items = new InkMenuItem[5];
            for (int i = 0; i < 5; i++)
            {
                var it = InkItem(sheet, CourseSceneBuilder.MenuItemNames[i], labels[i], UIStrings.MenuEntryNumbers[i]); // [UI/UX] PlayButton, JoinButton ...
                float lineY = -344f - 88f * i;
                ((RectTransform)it.transform).At(new Vector2(0, 1), new Vector2(0, 0), 136f, lineY + 2f, 460f, 58f);
                items[i] = it;
            }
            mm.hostItem = items[0]; mm.joinItem = items[1]; mm.wardrobeItem = items[2]; mm.settingsItem = items[3]; mm.quitItem = items[4];

            var sw = Img(sheet, "KeeperSwatch", "UI_Shape_Swatch", PaperC);
            sw.rectTransform.TL(122f, -790f, 30f, 30f);
            mm.keeperSwatch = sw;
            var kl = Txt(sheet, "KeeperLine", UIStrings.F(UIStrings.MenuKeeperLine, "Bekçi"), FontRole.Typewriter, 18, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            kl.rectTransform.TL(164f, -788f, 440f, 32f); kl.Jitter(0.8f, 0.5f, 0.2f);
            mm.keeperLine = kl;
            var ver = Txt(sheet, "Version", UIStrings.MenuVersion, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleLeft);
            ver.rectTransform.TL(164f, -824f, 460f, 22f);
            mm.versionText = ver; // [DEMO CİLA] demoda "Defter No. Demo 0.12"

            Tape(sheet, 30f, 4f, -34f, 160f);
            Tape(sheet, 632f, 8f, 31f, 150f);
        }

        static RectTransform FormSheet(RectTransform root, string name, float w, float h, float rot, out PaperPanel panel)
        {
            var sheet = Sheet(root, name);
            sheet.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 800f, 20f, w, h).Rot(rot);
            panel = Panel(sheet, new Vector2(120f, -1300f), 12f);
            var clip = Img(sheet, "Clip", "UI_Decor_PaperClip");
            clip.rectTransform.TLc(74f, 6f, 46f, 124f).Rot(-9f);
            return sheet;
        }

        static void BuildHostPanel(RectTransform root, MainMenuController mm)
        {
            // [POLISH] "IP ile" arayüzden kaldırıldı (kod yolu StartHostIP / -autohost test için duruyor): Davet Kodu + Tek Başına.
            var sheet = FormSheet(root, "HostForm", 740f, 610f, 1.4f, out var panel); // [v0.15.1] +110: sezon kaydı satırları
            mm.hostPanel = panel;
            Header(sheet, UIStrings.HostTitle, -30f);
            var no = Txt(sheet, "FormNo", UIStrings.HostFormNo, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleRight);
            no.rectTransform.TR(-40f, -26f, 220f, 20f);
            Divider(sheet, 40f, -88f, 660f);
            var lead = Txt(sheet, "Lead", UIStrings.HostLead, FontRole.Body, 26, InkSoft, TextAnchor.MiddleLeft, FontStyle.Italic);
            lead.rectTransform.TL(50f, -108f, 450f, 44f);
            // [A-LİSTESİ] oyuncu sayısı (formun sağında, kişi simgesiyle)
            var crewIcon = Img(sheet, "CrewIcon", "UI_Icon_Person", UIColors.A(Ink, 0.85f)); crewIcon.rectTransform.TR(-198f, -118f, 24f, 24f);
            var crew = Txt(sheet, "Crew", UIStrings.PlayersRange, FontRole.Typewriter, 18, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            crew.rectTransform.TR(-36f, -114f, 156f, 32f);
            string[] labels = { UIStrings.HostRelay, UIStrings.HostSolo };
            string[] descs = { UIStrings.HostRelayDesc, UIStrings.HostSoloDesc };
            var buttons = new BrassButton[2];
            for (int i = 0; i < 2; i++)
            {
                float y = -182f - i * 140f;
                var b = Brass(sheet, "Btn_" + i, labels[i], 280f, 80f, 25);
                ((RectTransform)b.transform).TL(46f, y, 280f, 80f);
                buttons[i] = b;
                var d = Txt(sheet, "Desc_" + i, descs[i], FontRole.Body, 20, InkSoft, TextAnchor.MiddleLeft, FontStyle.Normal, true, 1.05f);
                d.rectTransform.TL(350f, y + 4f, 350f, 88f);
                if (i < 1) Divider(sheet, 46f, y - 110f, 648f, 0.28f);
            }
            mm.hostRelay = buttons[0]; mm.hostIP = null; mm.hostSolo = buttons[1];

            // [v0.15.1 SEZON KAYDI] "Defterde kaldığınız yer: 4. gece" + [x] Sezona devam et — 4. gece + Yeni sezon (onaylı). Metinleri kod doldurur.
            var block = R(sheet, "SeasonBlock"); block.Stretch();
            mm.seasonBlock = block;
            Divider(block, 46f, -424f, 648f, 0.28f);
            var where = Txt(block, "Where", Loc.T("season.fresh"), FontRole.Hand, 24, Ink, TextAnchor.MiddleLeft);
            where.rectTransform.TL(50f, -436f, 640f, 38f).Rot(-0.8f); where.Jitter(0.6f, 0.4f, 0.15f, 41);
            mm.seasonWhere = where;
            var tg = Toggle(block, "Continue", 50f, -484f);
            ((RectTransform)tg.transform).sizeDelta = new Vector2(440f, 52f);
            var lbl = tg.stateText; tg.stateText = null; tg.label = lbl;
            lbl.fontSize = 24; lbl.color = Ink; lbl.fontStyle = FontStyle.Bold;
            lbl.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 62f, 0f, 380f, 44f);
            lbl.text = Loc.F("season.continue", 4);
            lbl.GetComponent<UIFont>().noTranslate = true;
            mm.seasonContinue = tg; mm.seasonContinueLabel = lbl;
            var det = Txt(block, "Detail", "", FontRole.Typewriter, 15, Faded, TextAnchor.MiddleLeft);
            det.rectTransform.TL(112f, -540f, 440f, 24f);
            det.GetComponent<UIFont>().noTranslate = true;
            mm.seasonDetail = det;
            var nb = TextLink(block, "NewSeason", Loc.T("season.newSeason"), 21, Red, out var nbl, FontRole.Body, 200f, 38f);
            ((RectTransform)nb.transform).TL(500f, -490f, 200f, 38f);
            mm.seasonNewButton = nb; mm.seasonNewLabel = nbl;
        }

        static void BuildJoinPanel(RectTransform root, MainMenuController mm)
        {
            var sheet = FormSheet(root, "JoinForm", 740f, 440f, -1.1f, out var panel);
            mm.joinPanel = panel;
            Header(sheet, UIStrings.JoinTitle, -30f);
            var no = Txt(sheet, "FormNo", UIStrings.JoinFormNo, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleRight);
            no.rectTransform.TR(-40f, -26f, 220f, 20f);
            Divider(sheet, 40f, -88f, 660f);
            Label(sheet, UIStrings.JoinCodeLabel, 50f, -104f);
            var hint = Txt(sheet, "Hint", UIStrings.JoinCodeHint, FontRole.Typewriter, 14, Faded, TextAnchor.MiddleLeft);
            hint.rectTransform.TL(50f, -146f, 500f, 22f);

            var box = R(sheet, "Code"); box.TL(50f, -180f, 576f, 112f);
            var ce = box.gameObject.AddComponent<CodeEntry>();
            ce.boxes = new Text[6]; ce.marks = new Image[6];
            for (int i = 0; i < 6; i++)
            {
                var b = Img(box, "Box" + i, "UI_Frame_InkCheckbox", UIColors.A(Ink, 0.8f));
                b.rectTransform.TL(i * 97f, 0f, 84f, 94f);
                var l = Txt(box, "Letter" + i, "", FontRole.Typewriter, 56, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                l.rectTransform.TL(i * 97f, -2f, 84f, 94f); l.Jitter(2f, 1.5f, 0.15f, 31 + i);
                ce.boxes[i] = l;
                var mk = Img(box, "Mark" + i, "UI_Bar_Fill", UIColors.A(Ink, 0.4f), true);
                mk.rectTransform.TL(i * 97f + 12f, -100f, 60f, 10f);
                ce.marks[i] = mk;
            }
            var input = Input(box, "Input", 0f, 0f, 576f, 96f, 30, FontRole.Typewriter, "");
            input.textComponent.color = new Color(0, 0, 0, 0);
            ((Text)input.placeholder).color = new Color(0, 0, 0, 0);
            input.caretColor = new Color(0, 0, 0, 0);
            input.selectionColor = new Color(0, 0, 0, 0);
            var ul = input.transform.Find("Underline"); if (ul != null) UnityEngine.Object.DestroyImmediate(ul.gameObject);
            ce.input = input;
            mm.codeEntry = ce;

            var jb = Brass(sheet, "JoinCode", UIStrings.JoinByCode, 300f, 74f, 24);
            ((RectTransform)jb.transform).TL(50f, -316f, 300f, 74f);
            mm.joinCodeButton = jb;
            // [POLISH] "IP ile Bağlan" bölümü arayüzden kaldırıldı (JoinByIP / -autojoin test için duruyor).
            mm.ipField = null; mm.joinIPButton = null;
        }

        static WardrobePanel BuildWardrobe(RectTransform root, UISkin skin)
        {
            var scr = ScreenRoot(root, "Wardrobe", 0f, out _);
            var wp = scr.gameObject.AddComponent<WardrobePanel>();
            wp.blocksInput = false; wp.skin = skin;
            var sheet = Sheet(scr, "Sheet");
            sheet.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 790f, 0f, 1020f, 840f).Rot(0.8f);
            wp.panel = Panel(sheet, new Vector2(140f, -1300f), 11f);
            Header(sheet, UIStrings.WardrobeTitle, -26f, 30, 50f, false, 500f);
            Divider(sheet, 40f, -86f, 940f);
            var close = Brass(sheet, "Close", UIStrings.Close, 180f, 58f, 22);
            ((RectTransform)close.transform).TR(-40f, -20f, 180f, 58f);
            wp.closeButton = close;

            // kimlik kartı
            var card = Sheet(sheet, "IdCard", "UI_Panel_PaperSheet", UIColors.PaperWarm, true, 0.55f);
            card.TL(40f, -118f, 440f, 680f).Rot(-1.4f);
            var band = Img(card, "Band", "UI_Shape_White", UIColors.A(UIColors.InkBlue, 0.92f));
            band.rectTransform.TL(14f, -16f, 412f, 48f);
            var bt = Txt(band.transform, "Text", UIStrings.WardrobeCard, FontRole.Stamp, 20, UIColors.PaperWarm, TextAnchor.MiddleCenter, FontStyle.Bold);
            bt.rectTransform.Stretch(); bt.Spaced(3f);
            var photo = R(card, "Photo"); photo.TL(70f, -82f, 300f, 340f);
            var raw = R(photo, "Picture").Stretch(22, 22, 22, 22).gameObject.AddComponent<RawImage>();
            raw.color = new Color(1f, 0.95f, 0.86f, 1f); raw.raycastTarget = true;
            var frame = Img(photo, "Frame", "UI_Frame_Photo", Color.white, true);
            frame.rectTransform.Stretch();
            var prev = raw.gameObject.AddComponent<WardrobePreview>();
            prev.target = raw;
            prev.keeperPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visual + "Player_Visual.prefab");
            prev.hatPrefabs = new GameObject[8];
            for (int i = 0; i < 8; i++) prev.hatPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(Visual + "Hat_" + Fener.Visual.PlayerModelInfo.HatKeys[i] + ".prefab");
            wp.preview = prev;
            var ring = Img(card, "StampRing", "UI_Stamp_Ring", new Color(1, 1, 1, 0.6f));
            ring.rectTransform.TLc(340f, 404f, 150f, 150f).Rot(14f);
            var nl = Txt(card, "NameLabel", UIStrings.WardrobeName, FontRole.Typewriter, 14, Faded, TextAnchor.MiddleLeft);
            nl.rectTransform.TL(36f, -440f, 200f, 22f);
            wp.nickname = Input(card, "Nickname", 36f, -460f, 368f, 54f, 30, FontRole.Typewriter, "Bekçi");
            var cl = Txt(card, "ColorLabel", UIStrings.WardrobeColor, FontRole.Typewriter, 14, Faded, TextAnchor.MiddleLeft);
            cl.rectTransform.TL(36f, -536f, 180f, 22f);
            wp.cardColor = Txt(card, "ColorValue", "—", FontRole.Typewriter, 22, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            wp.cardColor.rectTransform.TL(36f, -560f, 190f, 30f);
            var hl = Txt(card, "HatLabel", UIStrings.WardrobeHat, FontRole.Typewriter, 14, Faded, TextAnchor.MiddleLeft);
            hl.rectTransform.TL(232f, -536f, 180f, 22f);
            wp.cardHat = Txt(card, "HatValue", "—", FontRole.Typewriter, 22, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            wp.cardHat.rectTransform.TL(232f, -560f, 200f, 30f);
            var iss = Txt(card, "Issued", UIStrings.WardrobeIssued, FontRole.Typewriter, 12, Faded, TextAnchor.MiddleLeft);
            iss.rectTransform.TL(36f, -626f, 380f, 20f);
            Tape(card, 220f, 2f, 3f, 140f);

            // renkler
            Label(sheet, UIStrings.WardrobeColor, 534f, -112f);
            wp.swatches = new SwatchButton[8];
            for (int i = 0; i < 8; i++)
            {
                float x = 548f + (i % 4) * 104f, y = -166f - (i / 4) * 96f;
                var r = R(sheet, "Swatch" + i); r.TL(x, y, 84f, 84f);
                var hit = r.gameObject.AddComponent<Image>(); hit.sprite = S("UI_Shape_White"); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
                var b = r.gameObject.AddComponent<Button>();
                var paint = Img(r, "Paint", "UI_Shape_Swatch", Color.white); paint.rectTransform.C(0, 0, 76f, 76f).Rot(i * 37f);
                var rg = Img(r, "Ring", "UI_Decor_InkRing", UIColors.A(Ink, 0.9f)); rg.rectTransform.C(0, 0, 104f, 104f);
                wp.swatches[i] = new SwatchButton { button = b, paint = paint, ring = rg };
            }
            // şapkalar
            Label(sheet, UIStrings.WardrobeHat, 534f, -362f);
            wp.hats = new HatButton[9];
            for (int i = 0; i < 9; i++)
            {
                float x = 556f + (i % 3) * 122f, y = -410f - (i / 3) * 112f;
                var r = R(sheet, "Hat" + i); r.TL(x, y, 104f, 100f);
                var hit = r.gameObject.AddComponent<Image>(); hit.sprite = S("UI_Shape_White"); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
                var b = r.gameObject.AddComponent<Button>();
                var frameI = Img(r, "Frame", "UI_Frame_InkCheckbox", UIColors.A(Ink, 0.45f)); frameI.rectTransform.Stretch();
                Image icon = null;
                if (i == 0)
                {
                    var none = Txt(r, "None", UIStrings.WardrobeNoHat, FontRole.Body, 17, InkSoft, TextAnchor.MiddleCenter, FontStyle.Italic);
                    none.rectTransform.Stretch();
                }
                else
                {
                    icon = Img(r, "Icon", "UI_Icon_Hat" + (i - 1), Color.white); icon.rectTransform.C(0, 2f, 92f, 92f); icon.preserveAspect = true;
                }
                var rg = Img(r, "Ring", "UI_Decor_InkRing", UIColors.A(Red, 0.9f)); rg.rectTransform.C(0, 0, 124f, 124f);
                var lockS = Stamp(r, "Lock", UIStrings.WardrobeLocked, 116f, 36f, 15, UIColors.A(Red, 0.88f), -16f, out _, out _);
                lockS.anchoredPosition = new Vector2(0, -6f);
                wp.hats[i] = new HatButton { button = b, icon = icon, ring = rg, lockStamp = lockS };
            }
            wp.hatHint = Txt(sheet, "HatHint", UIStrings.WardrobeRotate, FontRole.Body, 19, Faded, TextAnchor.UpperLeft, FontStyle.Italic, true);
            wp.hatHint.rectTransform.TL(534f, -756f, 450f, 64f);
            return wp;
        }

        // ================================================================== AYARLAR
        static SettingsPanel BuildSettings(RectTransform root, bool menu)
        {
            var scr = ScreenRoot(root, "Settings", menu ? 0f : 0.45f, out var backdrop);
            var sp = scr.gameObject.AddComponent<SettingsPanel>();
            sp.backdrop = backdrop; sp.blocksInput = !menu;
            var sheet = Sheet(scr, "Sheet");
            if (menu) sheet.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 790f, -24f, 1060f, 740f).Rot(0.6f);
            else sheet.C(0f, -20f, 1060f, 740f).Rot(-0.5f);
            sp.panel = Panel(sheet, new Vector2(120f, -1300f), 10f);

            string[] tabNames = { UIStrings.TabDisplay, UIStrings.TabControls, UIStrings.TabAudio, UIStrings.TabMic };
            sp.tabs = new SettingsTab[4];
            for (int i = 0; i < 4; i++)
            {
                var t = R(sheet, "Tab_" + i); t.TL(54f + i * 232f, 50f, 224f, 62f);
                t.SetSiblingIndex(1);
                var img = Img(t, "Tab", "UI_Button_Tab", Color.white, true, true); img.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0, 0, 224f, 62f);
                var b = t.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = img;
                var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
                var lbl = Txt(img.transform, "Label", UIStrings.Upper(tabNames[i]), FontRole.Typewriter, 19, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                lbl.rectTransform.Stretch(0, 14, 0, 0); lbl.Spaced(2f);
                sp.tabs[i] = new SettingsTab { button = b, tabImage = img, label = lbl };
            }
            Header(sheet, UIStrings.SettingsTitle, -28f, 30, 50f, false, 400f);
            var no = Txt(sheet, "FormNo", UIStrings.SettingsFormNo, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleRight);
            no.rectTransform.TR(-44f, -36f, 300f, 20f);
            Divider(sheet, 40f, -86f, 980f);

            RectTransform Page(int i) { var p = R(sheet, "Page_" + i); p.Stretch(0, 90, 0, 104); sp.tabs[i].page = p; return p; }
            float Row(int k) => -36f - k * 92f;
            const float LX = 70f, CX = 400f;

            // [POLISH] Görüntü sekmesine "Dil · Language" satırı (6 satır → biraz sık aralık).
            var p0 = Page(0);
            float R0(int k) => -30f - k * 82f;
            Label(p0, UIStrings.SetLanguage, LX, R0(0)); sp.language = Selector(p0, "Language", CX - 6f, R0(0));
            Label(p0, UIStrings.SetFullscreen, LX, R0(1)); sp.fullscreen = Toggle(p0, "Fullscreen", CX, R0(1));
            Label(p0, UIStrings.SetResolution, LX, R0(2)); sp.resolution = Selector(p0, "Resolution", CX - 6f, R0(2));
            Label(p0, UIStrings.SetFov, LX, R0(3)); sp.fov = Slider(p0, "Fov", CX, R0(3), 60f, 100f, true);
            Label(p0, UIStrings.SetUIScale, LX, R0(4)); sp.uiScale = Slider(p0, "UIScale", CX, R0(4), 0.7f, 1.2f);
            Label(p0, UIStrings.SetHideHud, LX, R0(5)); sp.hideHud = Toggle(p0, "HideHud", CX, R0(5));

            var p1 = Page(1);
            Label(p1, UIStrings.SetSensitivity, LX, Row(0)); sp.sensitivity = Slider(p1, "Sensitivity", CX, Row(0), 0.1f, 3f);
            Label(p1, UIStrings.SetInvertY, LX, Row(1)); sp.invertY = Toggle(p1, "InvertY", CX, Row(1));
            Label(p1, UIStrings.SetHeadBob, LX, Row(2)); sp.headBob = Toggle(p1, "HeadBob", CX, Row(2));
            Label(p1, UIStrings.SetHints, LX, Row(3)); sp.hints = Toggle(p1, "Hints", CX, Row(3));
            Label(p1, UIStrings.SetDestMarkers, LX, Row(4)); sp.destMarkers = Toggle(p1, "DestMarkers", CX, Row(4));
            // [EĞİTİM] sağ sütun: "Eğitimi göster" + "Eğitimi tekrar oyna / atla" (kulübe eğitimi, CabinTutorial)
            Label(p1, Loc.T("ctut.set.auto"), 640f, Row(1), 220f, 24); sp.tutorialAuto = Toggle(p1, "TutorialAuto", 850f, Row(1));
            var tutBtn = Brass(p1, "TutorialReplay", Loc.T("ctut.set.replay"), 330f, 60f, 19);
            ((RectTransform)tutBtn.transform).TL(640f, Row(2) - 4f, 330f, 60f);
            sp.tutorialButton = tutBtn;
            // [v0.15.2 JUICE] sağ sütun: "Kamera sarsıntısı" aç/kapa (GameSettings.CameraShake)
            Label(p1, Loc.T("set.cameraShake"), 640f, Row(3), 220f, 24); sp.cameraShake = Toggle(p1, "CameraShake", 850f, Row(3));
            // [İFADE ÇARKI] kontrol notu (daktilo, soluk)
            var emoNote = Txt(p1, "EmoteKeys", Loc.T("ui.SetEmoteKeys"), FontRole.Typewriter, 16, Faded, TextAnchor.MiddleLeft, FontStyle.Bold);
            emoNote.rectTransform.TL(LX, Row(5) + 26f, 900f, 26f);

            var p2 = Page(2);
            Label(p2, UIStrings.SetMaster, LX, Row(0)); sp.master = Slider(p2, "Master", CX, Row(0), 0f, 1f);
            Label(p2, UIStrings.SetSfx, LX, Row(1)); sp.sfx = Slider(p2, "Sfx", CX, Row(1), 0f, 1f);
            Label(p2, UIStrings.SetMusic, LX, Row(2)); sp.music = Slider(p2, "Music", CX, Row(2), 0f, 1f);
            Label(p2, UIStrings.SetVoice, LX, Row(3)); sp.voiceVol = Slider(p2, "Voice", CX, Row(3), 0f, 1f);
            Label(p2, UIStrings.SetUI, LX, Row(4)); sp.ui = Slider(p2, "UI", CX, Row(4), 0f, 1f);

            var p3 = Page(3);
            Label(p3, UIStrings.SetMicDevice, LX, Row(0)); sp.micDevice = Selector(p3, "MicDevice", CX - 6f, Row(0), 400f);
            Label(p3, UIStrings.SetMicMode, LX, Row(1)); sp.micMode = Selector(p3, "MicMode", CX - 6f, Row(1), 330f);
            Label(p3, UIStrings.SetMicThreshold, LX, Row(2)); sp.threshold = Slider(p3, "Threshold", CX, Row(2), 0.002f, 0.1f);
            var lvlLabel = Txt(p3, "LevelLabel", UIStrings.SetMicLevel, FontRole.Typewriter, 14, Faded, TextAnchor.MiddleRight);
            lvlLabel.rectTransform.TL(CX - 130f, Row(2) - 52f, 116f, 20f);
            var lvlBack = Img(p3, "LevelBack", "UI_Bar_Fill", UIColors.A(Ink, 0.15f), true);
            lvlBack.rectTransform.TL(CX + 16f, Row(2) - 56f, 416f, 12f);
            var lvl = Img(p3, "Level", "UI_Bar_Fill", UIColors.A(Ink, 0.55f));
            lvl.rectTransform.TL(CX + 16f, Row(2) - 56f, 416f, 12f);
            Filled(lvl, Image.FillMethod.Horizontal, 0, 0.3f);
            sp.levelFill = lvl;
            var test = Brass(p3, "Test", UIStrings.SetMicTest, 260f, 64f, 21);
            ((RectTransform)test.transform).TL(CX, Row(3) - 14f, 260f, 64f);
            sp.testButton = test;
            sp.micStatus = Txt(p3, "Status", "", FontRole.Body, 20, InkSoft, TextAnchor.MiddleLeft, FontStyle.Italic);
            sp.micStatus.rectTransform.TL(CX + 282f, Row(3) - 24f, 300f, 40f);

            var def = TextLink(sheet, "Defaults", UIStrings.SetDefaults, 22, InkSoft, out _, FontRole.Body, 260f, 42f);
            ((RectTransform)def.transform).BL(46f, 34f, 260f, 42f);
            sp.defaultsButton = def;
            var close = Brass(sheet, "Close", UIStrings.Close, 200f, 62f, 22);
            ((RectTransform)close.transform).BR(-40f, 30f, 200f, 62f);
            sp.closeButton = close;
            return sp;
        }

        // ================================================================== telgraf / bildiri / perde
        static TelegramStrip BuildTelegram(RectTransform root)
        {
            var r = R(root, "Telegram").Stretch();
            var tg = r.gameObject.AddComponent<TelegramStrip>();
            var strip = Img(r, "Strip", "UI_Panel_Telegram", Color.white, true);
            strip.rectTransform.BC(60f, 48f, 1120f, 62f).Rot(-0.6f);
            strip.Shadowed(new Color(0, 0, 0, 0.35f), 4f, -5f);
            var t = Txt(strip.transform, "Text", "", FontRole.Typewriter, 22, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.Stretch(58, 0, 40, 0); t.Jitter(1.1f, 0.8f, 0.22f, 77);
            tg.strip = strip.rectTransform; tg.text = t;
            strip.gameObject.SetActive(false);
            return tg;
        }

        /// <summary>[TELGRAF+OMUZ] HUD'da müdürlük telgrafı: üst ortada, uyarı şeridinin altında, daha küçük.</summary>
        static TelegramStrip BuildHudTelegram(RectTransform root)
        {
            var r = R(root, "TelegramHud").Stretch();
            var tg = r.gameObject.AddComponent<TelegramStrip>();
            var strip = Img(r, "Strip", "UI_Panel_Telegram", Color.white, true);
            strip.rectTransform.TC(0f, -186f, 1060f, 54f).Rot(0.5f);
            strip.rectTransform.localScale = Vector3.one * 0.82f;
            strip.Shadowed(new Color(0, 0, 0, 0.35f), 4f, -5f);
            var t = Txt(strip.transform, "Text", "", FontRole.Typewriter, 20, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.Stretch(48, 0, 30, 0); t.Jitter(1.1f, 0.8f, 0.22f, 78);
            tg.strip = strip.rectTransform; tg.text = t; tg.hiddenY = 160f; tg.typeSpeed = 70f;
            strip.gameObject.SetActive(false);
            return tg;
        }

        static void BuildMenuNote(RectTransform root, MainMenuController mm)
        {
            var sheet = Sheet(root, "MenuNote", "UI_Panel_PaperTorn", null, true, 0.7f);
            sheet.TR(-70f, -60f, 440f, 250f).Rot(3f);
            mm.menuNote = Panel(sheet, new Vector2(700f, 220f), 24f);
            Pin(sheet, 220f, 16f, 40f);
            var st = Stamp(sheet, "Stamp", UIStrings.MenuNoteTitle, 196f, 58f, 24, UIColors.A(Red, 0.9f), -6f, out _, out _);
            st.anchorMin = st.anchorMax = new Vector2(0, 1); st.pivot = new Vector2(0.5f, 0.5f); st.anchoredPosition = new Vector2(134f, -62f);
            var t = Txt(sheet, "Text", "", FontRole.Typewriter, 19, Ink, TextAnchor.UpperLeft, FontStyle.Bold, true, 1.1f);
            t.rectTransform.TL(36f, -104f, 370f, 96f); t.Jitter(1f, 0.6f, 0.2f);
            mm.menuNoteText = t;
            var ok = TextLink(sheet, "Ok", UIStrings.Ok, 20, InkSoft, out _, FontRole.Body, 120f, 36f);
            ((RectTransform)ok.transform).BR(-34f, 20f, 120f, 36f);
            mm.menuNoteClose = ok;
        }

        static LoadingCurtain BuildCurtain(RectTransform root)
        {
            var r = R(root, "LoadingCurtain").Stretch();
            var c = r.gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.overrideSorting = true; c.sortingOrder = 500; // [LEFTOVERS] perde kökten ayrılır: Overlay olmalı
            var cs = r.gameObject.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            r.gameObject.AddComponent<GraphicRaycaster>();
            var lc = r.gameObject.AddComponent<LoadingCurtain>();
            lc.canvas = c;
            var back = Img(r, "Backdrop", "UI_Shape_White", UIColors.Night, false, true);
            back.rectTransform.Stretch(-300, -300, -300, -300);
            lc.backdrop = back;
            var slip = Sheet(r, "Slip");
            slip.C(0f, 0f, 1000f, 300f);
            lc.slip = slip;
            var em = Img(slip, "Emblem", "UI_Icon_EmblemNavy", Color.white);
            em.rectTransform.TLc(160f, 150f, 210f, 210f).Rot(9f);
            lc.emblem = em.rectTransform;
            var msg = Txt(slip, "Message", UIStrings.LoadToIsland, FontRole.Typewriter, 36, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            msg.rectTransform.TL(300f, -96f, 660f, 56f); msg.Jitter(0.9f, 0.7f, 0.18f, 5);
            lc.message = msg;
            var foot = Txt(slip, "Footer", UIStrings.LoadFooter, FontRole.Typewriter, 15, Faded, TextAnchor.MiddleLeft);
            foot.rectTransform.TL(302f, -164f, 600f, 24f);
            lc.footer = foot;
            Divider(slip, 300f, -194f, 640f, 0.35f);
            var st = Stamp(slip, "Stamp", UIStrings.CurtainStamp + " No. 7", 230f, 64f, 24, UIColors.A(Red, 0.85f), -9f, out _, out _);
            st.anchorMin = st.anchorMax = new Vector2(0, 1); st.anchoredPosition = new Vector2(820f, -236f);
            Tape(slip, 40f, 4f, -30f, 140f);
            c.enabled = false;
            return lc;
        }

        // ================================================================== ADA ARAYÜZÜ
        public static GameObject BuildIslandRoot()
        {
            EnsureTextures();
            var skin = EnsureSkin();
            var root = CanvasRoot("IslandUI", 5, out var canvas);
            var ctrl = root.gameObject.AddComponent<IslandUIController>();
            ctrl.skin = skin;

            var hudRoot = SubCanvas(root, "HUD", 5, false);
            var hud = hudRoot.gameObject.AddComponent<HudController>();
            hud.canvas = canvas; hud.skin = skin;
            ctrl.hud = hud;
            BuildHud(hudRoot, hud);

            var screens = SubCanvas(root, "Screens", 20, true);
            ctrl.confirm = BuildConfirm(screens);
            ctrl.shop = BuildShop(screens, skin);
            ctrl.seasonLetter = BuildLetter(screens, "SeasonLetter");
            ctrl.results = BuildResults(screens, ctrl.seasonLetter);
            ctrl.firedLetter = BuildLetter(screens, "FiredLetter");
            ctrl.players = BuildPlayers(screens, ctrl.confirm);
            ctrl.pause = BuildPause(screens);
            ctrl.settings = BuildSettings(screens, false);
            ctrl.confirm.transform.SetAsLastSibling();
            ctrl.seasonLetter.transform.SetAsLastSibling();
            BuildCurtain(root);
            UIFxSetup.Apply(root.gameObject); // [UI/UX] DOTween: PanelPopIn / PanelSlideIn / quota TextPunchOnChange
            PlaytestFixSetup.Apply(root.gameObject); // [UI/UX] playtest fixes: minimap, fuel gauge at the top, Players "Back" button
            FinalScreensSetup.Apply(root.gameObject); // [UI/UX course] pause note (solo/online) + Restart / Main Menu on end screens
            return root.gameObject;
        }

        // ------------------------------------------------------------------ HUD
        static void BuildHud(RectTransform hudRoot, HudController hud)
        {
            // hayalet perdesi (en arkada)
            var vig = Img(hudRoot, "GhostVignette", "UI_Effect_Vignette", UIColors.A(UIColors.Ghost, 0f));
            vig.rectTransform.Stretch(-80, -80, -80, -80);
            vig.gameObject.SetActive(false);
            hud.ghost.vignette = vig;

            var world = R(hudRoot, "World").Stretch();
            hud.worldLayer = world;
            BuildPlates(world, hud);
            BuildPings(world, hud);
            BuildDestMarker(world, hud);
            BuildShipBearing(world, hud); // [M1]
            BuildFloating(world, hud);

            var main = R(hudRoot, "Main").Stretch();
            hud.mainGroup = main.gameObject.AddComponent<CanvasGroup>();
            hud.mainGroup.interactable = false; hud.mainGroup.blocksRaycasts = false;

            BuildFuel(main, hud);
            BuildVoice(main, hud);
            BuildWatch(main, hud);
            BuildSlip(main, hud);
            BuildStationTag(main, hud); // [M2 UI]
            BuildObjectives(main, hud);
            BuildTutorial(main, hud);
            BuildHub(main, hud);
            BuildPrompt(main, hud);
            BuildCatapultGauge(main, hud); // [M2 UI]
            BuildInstallGauge(main, hud); // [M3 UI]
            BuildColdGauge(main); // [M4 UI] soğuk barı (eskiden çalışma anında elle kuruluyordu)
            BuildCrosshair(main, hud);
            BuildStamina(main, hud);
            BuildTools(main, hud);
            BuildGhostHud(main, hud);
            BuildWarning(main, hud);
            BuildToasts(hudRoot, hud);
            hud.telegram = BuildHudTelegram(hudRoot); // [TELGRAF+OMUZ]
            BuildEmoteWheel(hudRoot);
        }

        // [İFADE ÇARKI] Kâğıt pusula kartı: maskelenmiş kâğıt daire, elle çizilmiş kenar halkası, mürekkep dilim çizgileri,
        // el yazısı ifade adları, seçilene kırmızı kalem halkası + karakalem gölgesi, ortada yakıt saatinin ibresi.
        static void BuildEmoteWheel(RectTransform hudRoot)
        {
            var host = R(hudRoot, "EmoteWheel").Stretch();
            var ew = host.gameObject.AddComponent<EmoteWheel>();
            var w = R(host, "Wheel"); w.C(0f, 10f, 540f, 600f).Rot(-1.4f);
            var grp = w.gameObject.AddComponent<CanvasGroup>(); grp.interactable = false; grp.blocksRaycasts = false;
            const float D = 470f;

            var sh = Img(w, "Shadow", "UI_Shape_Disc", new Color(0.03f, 0.04f, 0.08f, 0.42f)); sh.rectTransform.C(9f, 18f, D + 6f, D + 6f);
            // mürekkep kenar: biraz büyük koyu disk (kartın kesik kenarı gibi), üstünde kâğıt disk
            var edge = Img(w, "Edge", "UI_Shape_Disc", UIColors.A(Ink, 0.85f)); edge.rectTransform.C(1f, 29f, D + 14f, D + 12f);
            var face = Img(w, "Face", "UI_Shape_Disc", UIColors.Paper); face.rectTransform.C(0f, 30f, D, D);
            var inner = Img(face.transform, "InnerLine", "UI_Shape_Disc", UIColors.A(UIColors.PaperShade, 0.55f)); inner.rectTransform.C(0f, 0f, D - 26f, D - 26f);
            var inner2 = Img(face.transform, "InnerPaper", "UI_Shape_Disc", UIColors.Paper); inner2.rectTransform.C(0f, 0f, D - 32f, D - 32f);
            var wedge = Img(face.transform, "Wedge", "UI_Shape_Disc", UIColors.A(UIColors.Kraft, 0f)); wedge.rectTransform.C(0f, 0f, D, D);
            Filled(wedge, Image.FillMethod.Radial360, (int)Image.Origin360.Top, 1f / 6f); wedge.fillClockwise = true;
            var hub = Img(face.transform, "Hub", "UI_Shape_Disc", UIColors.A(UIColors.PaperShade, 0.75f)); hub.rectTransform.C(0f, 0f, 132f, 132f);

            for (int i = 0; i < 6; i++)
            {
                var arm = R(face.transform, "Arm" + i); arm.C(0f, 0f, 4f, 4f).Rot(-(i * 60f + 30f));
                var ln = Img(arm, "Line", "UI_Decor_InkLineVertical", UIColors.A(Ink, 0.5f));
                ln.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), (i % 2 == 0 ? 1f : -1f), 70f + (i % 3) * 2f, 6f, 154f - (i % 2) * 6f);
            }
            var hr = Img(face.transform, "HubRing", "UI_Decor_InkRing", UIColors.A(Ink, 0.7f)); hr.rectTransform.C(0f, 0f, 140f, 140f).Rot(-70f);

            string[] names = { Loc.T("ui.EmoWave"), Loc.T("ui.EmoPoint"), Loc.T("ui.EmoDance"), Loc.T("ui.EmoClap"), Loc.T("ui.EmoShrug"), Loc.T("ui.EmoSalute") };
            string[] keys = { "Z", "X", "C", "", "", "" };
            float[] tilt = { 2f, -3f, 1.5f, -1f, 3f, -2.5f };
            ew.slices = new EmoteWheel.Slice[6];
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad, r = 148f;
                var s = R(face.transform, "Slice" + i); s.C(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 170f, 90f).Rot(tilt[i]);
                var circ = Img(s, "Circle", "UI_Decor_InkCircle", UIColors.A(Red, 0.85f)); circ.rectTransform.C(0f, 3f, 168f, 74f).Rot(-tilt[i] * 1.5f);
                Filled(circ, Image.FillMethod.Horizontal, 0, 0f); circ.enabled = false;
                var lbl = Txt(s, "Label", names[i], FontRole.Hand, 25, InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
                lbl.rectTransform.C(0f, 6f, 176f, 44f);
                Text key = null;
                if (keys[i].Length > 0)
                {
                    key = Txt(s, "Key", keys[i], FontRole.Typewriter, 17, InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
                    key.rectTransform.C(0f, -22f, 60f, 18f);
                }
                ew.slices[i] = new EmoteWheel.Slice { root = s, label = lbl, key = key, circle = circ };
            }

            var needle = Img(face.transform, "Needle", "UI_Gauge_Needle"); needle.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.125f), 0f, 0f, 20f, 82f);
            needle.Shadowed(new Color(0, 0, 0, 0.3f), 2f, -3f);
            var pin = Img(face.transform, "Pin", "UI_Decor_Pin"); pin.rectTransform.C(1f, -1f, 26f, 26f);

            Tape(w, 270f, 26f, 5f, 120f);

            // alt fiş: nasıl kullanılır
            var slip = R(w, "HintSlip"); slip.C(0f, -258f, 380f, 52f).Rot(1.8f);
            var sp = Img(slip, "Paper", "UI_Panel_PaperTorn", Color.white, true); sp.rectTransform.Stretch();
            sp.Shadowed(new Color(0.05f, 0.06f, 0.1f, 0.4f), 3f, -4f);
            var ht = Txt(slip, "Text", Loc.T("ui.EmoHint"), FontRole.Typewriter, 15, InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
            ht.rectTransform.Stretch(14, 4, 14, 4);

            ew.wheel = w; ew.group = grp; ew.wedge = wedge; ew.needle = needle.rectTransform;
            w.gameObject.SetActive(false);
        }

        static void BuildFuel(RectTransform main, HudController hud)
        {
            var g = R(main, "FuelGauge"); g.BL(14f, 10f, 250f, 300f); g.localScale = Vector3.one * 0.78f;
            var dial = R(g, "Dial"); dial.At(Vector2.zero, new Vector2(0.5f, 0.5f), 125f, 178f, 236f, 236f);
            var face = Img(dial, "Face", "UI_Gauge_Dial"); face.rectTransform.Stretch();
            face.Shadowed(new Color(0, 0, 0, 0.45f), 4f, -6f);
            var danger = Img(dial, "Danger", "UI_Shape_Disc", UIColors.A(Red, 0f)); danger.rectTransform.C(0, 0, 192f, 192f);
            var e = Txt(dial, "Empty", UIStrings.GaugeEmpty, FontRole.Typewriter, 12, InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
            e.rectTransform.C(-50f, -58f, 50f, 16f);
            var f = Txt(dial, "Full", UIStrings.GaugeFull, FontRole.Typewriter, 12, InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
            f.rectTransform.C(50f, -58f, 50f, 16f);
            var pct = Txt(dial, "Percent", "%100", FontRole.Numbers, 20, UIColors.A(InkSoft, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
            pct.rectTransform.C(0f, 42f, 90f, 26f);
            var glow = Img(dial, "LampGlow", "UI_Effect_Glow", UIColors.A(UIColors.Warm, 0f)); glow.rectTransform.C(0f, -44f, 96f, 96f);
            var lamp = Img(dial, "Lamp", "UI_Icon_Lamp", UIColors.Warm); lamp.rectTransform.C(0f, -44f, 34f, 34f);
            var needle = Img(dial, "Needle", "UI_Gauge_Needle"); needle.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.125f), 0, 0, 24f, 96f);
            needle.Shadowed(new Color(0, 0, 0, 0.3f), 2f, -3f);
            var cap = Img(dial, "Cap", "UI_Decor_Pin"); cap.rectTransform.C(1f, -1f, 30f, 30f);
            var plate = Img(g, "Plate", "UI_Button_BrassNormal", Color.white, true);
            plate.rectTransform.At(Vector2.zero, new Vector2(0.5f, 0f), 125f, 6f, 176f, 48f);
            plate.Shadowed(new Color(0, 0, 0, 0.4f), 3f, -4f);
            var pt = Txt(plate.transform, "Text", UIStrings.Fuel, FontRole.Stamp, 21, UIColors.BrassInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            pt.rectTransform.Stretch(); pt.Spaced(3f).Shadowed(new Color(1f, 0.93f, 0.72f, 0.45f), 0f, -1.4f);
            hud.fuel.root = g; hud.fuel.needle = needle.rectTransform; hud.fuel.dial = face; hud.fuel.lampIcon = lamp; hud.fuel.lampGlow = glow;
            hud.fuel.dangerTint = danger; hud.fuel.plateText = pt; hud.fuel.percentText = pct;
        }

        static void BuildVoice(RectTransform main, HudController hud)
        {
            var v = R(main, "Voice"); v.BL(214f, 14f, 300f, 48f); v.localScale = Vector3.one * 0.85f;
            var mic = Img(v, "Mic", "UI_Icon_Mic", UIColors.Paper); mic.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 18f, 0f, 34f, 34f);
            mic.Shadowed(new Color(0, 0, 0, 0.6f), 1.5f, -2f);
            var slash = Img(v, "Slash", "UI_Shape_White", Red); slash.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 18f, 0f, 42f, 4f).Rot(45f);
            slash.gameObject.SetActive(false);
            hud.voice.levels = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var b = Img(v, "Level" + i, "UI_Shape_White", UIColors.A(UIColors.Paper, 0.25f));
                b.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 46f + i * 10f, 0f, 6f, 10f + i * 4f);
                hud.voice.levels[i] = b;
            }
            var key = R(v, "PttKey"); key.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 116f, 0f, 34f, 34f);
            var kc = Img(key, "Cap", "UI_Frame_Keycap", Color.white, true); kc.rectTransform.Stretch();
            var kt = Txt(key, "Key", "V", FontRole.Numbers, 18, Ink, TextAnchor.MiddleCenter, FontStyle.Bold); kt.rectTransform.Stretch(0, 2, 0, 0);
            var st = Txt(v, "Status", UIStrings.MicPtt, FontRole.Numbers, 16, UIColors.Paper, TextAnchor.MiddleLeft);
            st.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 142f, 0f, 200f, 30f);
            st.Shadowed(new Color(0, 0, 0, 0.7f), 1.4f, -1.6f);
            hud.voice.root = v; hud.voice.mic = mic; hud.voice.slash = slash; hud.voice.pttKey = key; hud.voice.status = st;
        }

        static void BuildWatch(RectTransform main, HudController hud)
        {
            var w = R(main, "Watch"); w.TR(-12f, -8f, 210f, 210f); w.localScale = Vector3.one * 0.74f;
            var face = Img(w, "Face", "UI_Gauge_PocketWatch"); face.rectTransform.Stretch();
            face.Shadowed(new Color(0, 0, 0, 0.45f), 4f, -6f);
            var hands = R(w, "Hands"); hands.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, (120f / 256f - 0.5f) * 210f, 10f, 10f);
            var hh = Img(hands, "Hour", "UI_Gauge_WatchHandHour"); hh.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 12f / 112f), 0, 0, 20f, 92f);
            var mh = Img(hands, "Minute", "UI_Gauge_WatchHandMinute"); mh.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 12f / 112f), 0, 0, 18f, 92f);
            var cap = Img(hands, "Cap", "UI_Decor_Pin"); cap.rectTransform.C(0, 0, 18f, 18f);
            hud.watch.root = w; hud.watch.hourHand = hh.rectTransform; hud.watch.minuteHand = mh.rectTransform;
        }

        static void BuildSlip(RectTransform main, HudController hud)
        {
            var s = R(main, "QuotaSlip"); s.TR(-30f, -170f, 336f, 134f).Rot(-2.4f); s.localScale = Vector3.one * 0.8f;
            var sh = Img(s, "Shadow", "UI_Effect_Shadow", new Color(1, 1, 1, 0.7f), true); sh.rectTransform.Stretch(-22, -32, -32, -18);
            var p = Img(s, "Paper", "UI_Panel_PaperTorn", Color.white, true); p.rectTransform.Stretch();
            var clip = Img(s, "Clip", "UI_Decor_PaperClip"); clip.rectTransform.TLc(30f, 6f, 30f, 82f).Rot(14f);
            var n = Txt(s, "Night", "1. GECE", FontRole.Typewriter, 15, InkSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
            n.rectTransform.TL(52f, -12f, 270f, 24f); n.Spaced(1f);
            var m = Txt(s, "Main", UIStrings.F(UIStrings.QuotaLine, 0, 150), FontRole.Typewriter, 19, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            m.rectTransform.At(new Vector2(0, 1), new Vector2(0, 0.5f), 26f, -56f, 300f, 30f); m.Jitter(1f, 0.7f, 0.2f, 41);
            var pb = Img(s, "ProgressBack", "UI_Bar_Fill", UIColors.A(Ink, 0.13f), true); pb.rectTransform.TL(26f, -76f, 280f, 8f);
            var pr = Img(s, "Progress", "UI_Bar_Fill", UIColors.A(Ink, 0.75f)); pr.rectTransform.TL(26f, -76f, 280f, 8f);
            Filled(pr, Image.FillMethod.Horizontal, 0, 0.4f);
            var sl = Txt(s, "StrikesLabel", UIStrings.Upper(UIStrings.StrikesLabel), FontRole.Typewriter, 14, InkSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
            sl.rectTransform.TL(26f, -94f, 80f, 26f);
            hud.slip.strikeMarks = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var bx = Img(s, "Box" + i, "UI_Frame_InkCheckbox", UIColors.A(Ink, 0.65f)); bx.rectTransform.TL(98f + i * 34f, -94f, 26f, 26f);
                var x = Img(s, "X" + i, "UI_Icon_InkCross", UIColors.A(Red, 0.95f)); x.rectTransform.TL(93f + i * 34f, -88f, 36f, 36f).Rot(i * 9f - 6f);
                hud.slip.strikeMarks[i] = x;
            }
            var ds = Stamp(s, "DoneStamp", UIStrings.Upper(UIStrings.QuotaDone), 176f, 48f, 17, UIColors.A(Red, 0.9f), -11f, out _, out var dt);
            ds.anchorMin = ds.anchorMax = new Vector2(0, 1); ds.anchoredPosition = new Vector2(258f, -108f); ds.localScale = Vector3.one * 0.58f; // [POLISH] fişin sağ kenarından taşmasın // [QA FIX] ihtar kutularının sağına (eskiden üstlerine biniyordu)
            ds.gameObject.SetActive(false);
            hud.slip.root = s; hud.slip.nightLine = n; hud.slip.mainLine = m; hud.slip.progress = pr; hud.slip.strikesLabel = sl; hud.slip.doneStamp = ds; hud.slip.doneStampText = dt;
        }

        // [M3 UI] İstasyon etiketi: kota fişinin altına raptiyeyle tutturulmuş küçük karton etiket. Kısa hâl tek satır
        // "İstasyon 3/7" + minik kutular; açık hâl 2 sütun liste (12 yuva, 11 kurulumu taşır). Kâğıt köke gerilir, boyu çalışma anında değişir.
        static void BuildStationTag(RectTransform main, HudController hud)
        {
            var s = R(main, "StationTag"); s.TR(-36f, -282f, 384f, 46f).Rot(1.4f); s.localScale = Vector3.one * 0.85f; // [M3 UI] 344 → 384: "Martı düdüğü 1/2" ikinci sütuna sığsın
            var grp = s.gameObject.AddComponent<CanvasGroup>(); grp.interactable = false; grp.blocksRaycasts = false;
            var sh = Img(s, "Shadow", "UI_Effect_Shadow", new Color(1, 1, 1, 0.55f), true); sh.rectTransform.Stretch(-18, -26, -26, -14);
            var p = Img(s, "Paper", "UI_Panel_PaperTorn", new Color(0.95f, 0.9f, 0.79f, 1f), true); p.rectTransform.Stretch();
            Pin(s, 364f, 10f, 26f);
            var t = Txt(s, "Title", Loc.F("st.hudShort", 0, 7), FontRole.Typewriter, 16, InkSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.TL(18f, -11f, 290f, 24f); t.Spaced(0.6f);
            const int n = 12;
            hud.stationTag.miniBoxes = new Image[n]; hud.stationTag.miniMarks = new Image[n];
            for (int i = 0; i < n; i++)
            {
                float x = 162f + i * 16.5f;
                var b = Img(s, "Mini" + i, "UI_Frame_InkCheckbox", UIColors.A(Ink, 0.9f)); b.rectTransform.At(new Vector2(0, 1), new Vector2(0.5f, 0.5f), x, -23f, 13f, 13f);
                var mk = Img(s, "MiniMark" + i, "UI_Shape_Disc", Ink); mk.rectTransform.At(new Vector2(0, 1), new Vector2(0.5f, 0.5f), x, -23f, 16f, 16f);
                hud.stationTag.miniBoxes[i] = b; hud.stationTag.miniMarks[i] = mk;
            }
            hud.stationTag.markPartial = S("UI_Shape_Disc"); hud.stationTag.markDone = S("UI_Icon_InkTick");
            hud.stationTag.boxes = new Image[n]; hud.stationTag.ticks = new Image[n]; hud.stationTag.labels = new Text[n]; hud.stationTag.highlights = new Image[n];
            for (int i = 0; i < n; i++)
            {
                float x = 18f + (i % 2) * 178f, y = -38f - (i / 2) * 26f;
                var hl = Img(s, "Highlight" + i, "UI_Decor_Underline", UIColors.A(UIColors.Warm, 0f));
                hl.type = Image.Type.Filled; hl.fillMethod = Image.FillMethod.Horizontal; hl.fillOrigin = 0; hl.fillAmount = 1f; hl.raycastTarget = false;
                hl.rectTransform.At(new Vector2(0, 1), new Vector2(0f, 0.5f), x + 16f, y - 14f, 120f, 40f);
                hl.gameObject.SetActive(false);
                var b = Img(s, "Box" + i, "UI_Frame_InkCheckbox", UIColors.A(Ink, 0.8f)); b.rectTransform.TL(x, y - 5f, 16f, 16f);
                var tk = Img(s, "Tick" + i, "UI_Icon_InkTick", UIColors.GoodInk); tk.rectTransform.TL(x - 2f, y + 1f, 22f, 22f).Rot(-4f);
                var l = Txt(s, "Label" + i, "", FontRole.Hand, 17, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                l.rectTransform.TL(x + 21f, y, 156f, 26f);
                hud.stationTag.boxes[i] = b; hud.stationTag.ticks[i] = tk; hud.stationTag.labels[i] = l; hud.stationTag.highlights[i] = hl;
                b.gameObject.SetActive(false); tk.gameObject.SetActive(false); l.gameObject.SetActive(false);
            }
            hud.stationTag.root = s; hud.stationTag.group = grp; hud.stationTag.title = t;
            hud.stationTag.compactHeight = 46f; hud.stationTag.topHeight = 38f; hud.stationTag.rowHeight = 26f; hud.stationTag.baseHeight = 82f;
            s.gameObject.SetActive(false);
        }

        // [M3 UI] Kurulum göstergesi: mancınık fişiyle aynı kâğıt, aynı yer (ipucunun altı). Vinç sepeti, sapan lastiği, düdük yayı, yağ.
        static void BuildInstallGauge(RectTransform main, HudController hud)
        {
            var g = R(main, "InstallGauge"); g.C(0f, -228f, 460f, 112f).Rot(-0.8f); g.localScale = Vector3.one * 0.9f;
            var grp = g.gameObject.AddComponent<CanvasGroup>(); grp.interactable = false; grp.blocksRaycasts = false;
            var p = Img(g, "Paper", "UI_Panel_PaperSheet", Color.white, true); p.rectTransform.Stretch();
            p.Shadowed(new Color(0.05f, 0.06f, 0.1f, 0.35f), 2f, -3f);
            Vector2 tl = new Vector2(0, 1), lm = new Vector2(0f, 0.5f);
            var lb = Txt(g, "Label", "", FontRole.Typewriter, 19, Ink, TextAnchor.MiddleLeft, FontStyle.Bold); lb.rectTransform.TL(20f, -8f, 300f, 28f);
            var val = Txt(g, "Value", "", FontRole.Numbers, 22, Ink, TextAnchor.MiddleRight, FontStyle.Bold); val.rectTransform.TR(-20f, -6f, 140f, 30f);
            const float bx = 40f, by = -52f, bw = 380f;
            var back = Img(g, "BarBack", "UI_Bar_Fill", UIColors.A(Ink, 0.2f), true); back.rectTransform.At(tl, lm, bx, by, bw, 13f);
            var fill = Img(g, "BarFill", "UI_Bar_Fill", UIColors.A(Ink, 0.75f)); fill.rectTransform.At(tl, lm, bx, by, bw, 13f);
            Filled(fill, Image.FillMethod.Horizontal, 0, 0.5f);
            var e0 = Img(g, "End0", "UI_Decor_InkLineVertical", UIColors.A(Ink, 0.8f)); e0.rectTransform.At(tl, new Vector2(0.5f, 0.5f), bx, by, 8f, 20f);
            var e1 = Img(g, "End1", "UI_Decor_InkLineVertical", UIColors.A(Ink, 0.8f)); e1.rectTransform.At(tl, new Vector2(0.5f, 0.5f), bx + bw, by, 8f, 20f);
            var th = Img(g, "Threshold", "UI_Decor_InkLineVertical", UIColors.A(Red, 1f)); th.rectTransform.At(tl, new Vector2(0.5f, 0.5f), bx, by - 1f, 12f, 28f).Rot(4f);
            var lo = Txt(g, "Low", "", FontRole.Typewriter, 12, Faded, TextAnchor.MiddleLeft, FontStyle.Bold); lo.rectTransform.TL(bx - 6f, by - 10f, 160f, 18f);
            var hi = Txt(g, "High", "", FontRole.Typewriter, 12, Faded, TextAnchor.MiddleRight, FontStyle.Bold); hi.rectTransform.TL(bx + bw - 154f, by - 10f, 160f, 18f);
            var hint = Txt(g, "Hint", "", FontRole.Hand, 17, InkSoft, TextAnchor.MiddleCenter); hint.rectTransform.TL(10f, -82f, 440f, 24f);
            hud.installGauge = new InstallGaugeView { root = g, group = grp, label = lb, value = val, lowEnd = lo, highEnd = hi, hint = hint, fill = fill, threshold = th.rectTransform, barWidth = bw };
            g.gameObject.SetActive(false);
        }

        // [M4 UI] Soğuk barı: sağ kenar ortasında raptiyeli yırtık kâğıt fiş + mürekkep termometre (tüp, hazne, çentikler, el yazısı "Soğuk").
        // Davranış ColdGauge'da (soğuk > 0 iken belirir, 0.75+ kırmızı nabız, titremede sallanır).
        static void BuildColdGauge(RectTransform main)
        {
            var g = R(main, "ColdGauge"); g.At(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), -30f, -30f, 66f, 196f).Rot(-1.2f);
            var grp = g.gameObject.AddComponent<CanvasGroup>(); grp.alpha = 0f; grp.interactable = false; grp.blocksRaycasts = false;
            var sh = Img(g, "Shadow", "UI_Effect_Shadow", new Color(1, 1, 1, 0.5f), true); sh.rectTransform.Stretch(-16, -22, -22, -12);
            var p = Img(g, "Paper", "UI_Panel_PaperTorn", new Color(0.95f, 0.9f, 0.79f, 1f), true); p.rectTransform.Stretch();
            Pin(g, 33f, 6f, 22f);
            Vector2 b = new Vector2(0.5f, 0f);
            var tubeInk = Img(g, "TubeInk", null, Ink); tubeInk.rectTransform.At(b, b, 0f, 46f, 16f, 122f);
            var tubeIn = Img(g, "TubeIn", null, UIColors.PaperShade); tubeIn.rectTransform.At(b, b, 0f, 49f, 10f, 116f);
            var fill = Img(g, "Fill", null, UIColors.InkBlue); fill.rectTransform.At(b, b, 0f, 49f, 10f, 0f);
            var bulbInk = Img(g, "BulbInk", "UI_Shape_Disc", Ink); bulbInk.rectTransform.At(b, b, 0f, 28f, 28f, 28f);
            var bulb = Img(g, "Bulb", "UI_Shape_Disc", UIColors.InkBlue); bulb.rectTransform.At(b, b, 0f, 31.5f, 21f, 21f);
            for (int i = 1; i < 5; i++) { var tk = Img(g, "Tick" + i, null, UIColors.A(Ink, 0.8f)); tk.rectTransform.At(b, b, 13f, 49f + i * 23f, 8f, 2f); }
            var lbl = Txt(g, "Label", Loc.T("cold.hud"), FontRole.Hand, 17, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            lbl.rectTransform.At(b, b, 0f, 5f, 74f, 22f); lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            var cg = g.gameObject.AddComponent<ColdGauge>();
            cg.root = g; cg.group = grp; cg.fill = fill; cg.bulb = bulb; cg.label = lbl; cg.fillMaxHeight = 116f;
        }

        // [M2 UI] Mancınık okuması: ipucunun altında küçük kâğıt fiş; sol: nişan (çizgi cetvel + kırmızı işaret), sağ: gerginlik (5 halka).
        static void BuildCatapultGauge(RectTransform main, HudController hud)
        {
            var g = R(main, "CatapultGauge"); g.C(0f, -218f, 460f, 86f).Rot(-0.8f); g.localScale = Vector3.one * 0.9f;
            var grp = g.gameObject.AddComponent<CanvasGroup>(); grp.interactable = false; grp.blocksRaycasts = false;
            var p = Img(g, "Paper", "UI_Panel_PaperSheet", Color.white, true); p.rectTransform.Stretch();
            p.Shadowed(new Color(0.05f, 0.06f, 0.1f, 0.35f), 2f, -3f);
            Vector2 tl = new Vector2(0, 1), mid5 = new Vector2(0.5f, 0.5f);
            var at = Txt(g, "Aim", "", FontRole.Typewriter, 19, Ink, TextAnchor.MiddleLeft, FontStyle.Bold); at.rectTransform.TL(20f, -8f, 210f, 28f);
            // nişan cetveli: ince mürekkep çizgi, orta çentik (= tam ağa), ±kademe çentikleri, kırmızı kalem işareti
            const float cx = 118f, cy = -58f;
            var track = Img(g, "AimTrack", "UI_Bar_Fill", UIColors.A(Ink, 0.6f), true); track.rectTransform.At(tl, mid5, cx, cy, 176f, 7f);
            var midN = Img(g, "AimCenter", "UI_Decor_InkLineVertical", UIColors.A(Ink, 0.95f)); midN.rectTransform.At(tl, mid5, cx, cy, 12f, 28f);
            for (int i = -2; i <= 2; i++) { if (i == 0) continue; var tk = Img(g, "AimTick" + i, "UI_Decor_InkLineVertical", UIColors.A(Ink, 0.7f)); tk.rectTransform.At(tl, mid5, cx + i * 40f, cy, 9f, 16f); }
            var mark = Img(g, "AimMarker", "UI_Decor_InkLineVertical", UIColors.A(Red, 1f)); mark.rectTransform.At(tl, mid5, cx, cy - 1f, 16f, 38f).Rot(4f);
            var v = Img(g, "Split", "UI_Decor_InkLineVertical", UIColors.A(Ink, 0.3f)); v.rectTransform.At(tl, mid5, 240f, -43f, 4f, 66f);
            var pt = Txt(g, "Tension", "", FontRole.Typewriter, 19, Ink, TextAnchor.MiddleLeft, FontStyle.Bold); pt.rectTransform.TL(258f, -8f, 196f, 28f);
            hud.catapultGauge.pips = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var pip = Img(g, "Pip" + i, "UI_Decor_InkRing", UIColors.A(Ink, 0.7f)); pip.rectTransform.At(tl, mid5, 274f + i * 34f, cy, 24f, 24f).Rot(i * 37f);
                hud.catapultGauge.pips[i] = pip;
            }
            hud.catapultGauge.root = g; hud.catapultGauge.group = grp; hud.catapultGauge.aimText = at; hud.catapultGauge.powerText = pt;
            hud.catapultGauge.aimMarker = mark.rectTransform; hud.catapultGauge.aimHalfWidth = 84f;
            hud.catapultGauge.pipFull = S("UI_Shape_Disc"); hud.catapultGauge.pipEmpty = S("UI_Decor_InkRing");
            g.gameObject.SetActive(false);
        }

        static void BuildObjectives(RectTransform main, HudController hud)
        {
            // [A-LİSTESİ] okunurluk: ölçek 0.82→0.9, satırlar 19→23 punto kalın, tam koyu mürekkep; yeni hedefe fosforlu kalem vurgusu
            var o = R(main, "Objectives"); o.TL(12f, -10f, 520f, 200f).Rot(0.8f); o.localScale = Vector3.one * 0.9f;
            var paper = Img(o, "Paper", "UI_Panel_PaperTorn", Color.white, true);
            paper.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), 0, 0, 520f, 200f);
            paper.Shadowed(new Color(0.05f, 0.06f, 0.1f, 0.4f), 5f, -7f);
            Tape(o, 262f, 2f, -3f, 150f);
            var title = Txt(o, "Title", UIStrings.ObjTitle, FontRole.Hand, 22, Red, TextAnchor.MiddleLeft);
            title.rectTransform.TL(40f, -12f, 300f, 40f);
            var ul = Img(o, "TitleLine", "UI_Decor_Underline", UIColors.A(Red, 0.55f)); ul.rectTransform.TL(34f, -48f, 180f, 12f);
            hud.objectives.titleLine = ul; hud.objectives.compactMaxChars = 40;
            hud.objectives.lines = new Text[3]; hud.objectives.bullets = new Image[3]; hud.objectives.highlights = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                // Fosforlu kalem darbesi (yazının ARKASINDA kalsın diye önce oluşturulur)
                var hl = Img(o, "Highlight" + i, "UI_Decor_Underline", UIColors.A(UIColors.Warm, 0f));
                hl.type = Image.Type.Filled; hl.fillMethod = Image.FillMethod.Horizontal; hl.fillOrigin = 0; hl.fillAmount = 1f;
                hl.raycastTarget = false;
                hl.rectTransform.At(new Vector2(0, 1), new Vector2(0f, 0.5f), 58f, -80f - i * 48f, 430f, 40f);
                hl.gameObject.SetActive(false);
                hud.objectives.highlights[i] = hl;
            }
            for (int i = 0; i < 3; i++)
            {
                var l = Txt(o, "Line" + i, "", FontRole.Hand, 23, Ink, TextAnchor.UpperLeft, FontStyle.Bold, true, 0.92f);
                l.rectTransform.TL(70f, -62f - i * 48f, 420f, 44f);
                hud.objectives.lines[i] = l;
                var b = Img(o, "Bullet" + i, "UI_Frame_InkCheckbox", UIColors.A(Ink, 0.75f));
                b.rectTransform.At(new Vector2(0, 1), new Vector2(0.5f, 0.5f), 48f, -78f - i * 48f, 24f, 24f);
                hud.objectives.bullets[i] = b;
            }
            hud.objectives.root = o; hud.objectives.paper = paper.rectTransform; hud.objectives.title = title;
            hud.objectives.bulletInfo = S("UI_Frame_InkCheckbox"); hud.objectives.bulletDanger = S("UI_Frame_InkCheckbox"); hud.objectives.bulletDone = S("UI_Icon_InkTick");
        }

        // [POLISH] İlk gece rehberi: yapılacaklar notunun altında daktilo başlıklı talimat fişi.
        static void BuildTutorial(RectTransform main, HudController hud)
        {
            var t = R(main, "Tutorial"); t.TL(16f, -196f, 500f, 150f).Rot(-0.9f); t.localScale = Vector3.one * 0.82f;
            var grp = t.gameObject.AddComponent<CanvasGroup>(); grp.interactable = false; grp.blocksRaycasts = false;
            var paper = Img(t, "Paper", "UI_Panel_PaperTorn", new Color(1f, 0.97f, 0.9f, 1f), true); paper.rectTransform.Stretch();
            paper.Shadowed(new Color(0.05f, 0.06f, 0.1f, 0.4f), 5f, -7f);
            var clip = Img(t, "Clip", "UI_Decor_PaperClip"); clip.rectTransform.TLc(36f, 8f, 30f, 82f).Rot(10f);
            var title = Txt(t, "Title", UIStrings.TutTitle, FontRole.Typewriter, 15, Red, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.rectTransform.TL(60f, -12f, 300f, 24f); title.Spaced(1f);
            var step = Txt(t, "Step", "1 / 4", FontRole.Typewriter, 14, InkSoft, TextAnchor.MiddleRight, FontStyle.Bold);
            step.rectTransform.TR(-26f, -12f, 130f, 24f);
            var ul = Img(t, "Line", "UI_Decor_Underline", UIColors.A(Red, 0.5f)); ul.rectTransform.TL(56f, -36f, 230f, 10f);
            var body = Txt(t, "Body", "", FontRole.Hand, 21, Ink, TextAnchor.UpperLeft, FontStyle.Normal, true, 0.95f);
            body.rectTransform.TL(34f, -48f, 440f, 70f);
            var skip = Txt(t, "Skip", UIStrings.TutSkip, FontRole.Typewriter, 12, Faded, TextAnchor.MiddleRight, FontStyle.Bold);
            skip.rectTransform.BR(-24f, 10f, 240f, 18f);
            var st = Stamp(t, "DoneStamp", Loc.T("tut.doneStamp"), 200f, 56f, 22, UIColors.A(Red, 0.9f), -9f, out _, out var stt);
            st.anchorMin = st.anchorMax = new Vector2(1, 0); st.anchoredPosition = new Vector2(-110f, 34f); st.localScale = Vector3.one * 0.7f;
            st.gameObject.SetActive(false);
            hud.tutorial = new TutorialSlipView { root = t, group = grp, title = title, step = step, body = body, skip = skip, stamp = st, stampText = stt };
            t.gameObject.SetActive(false);
        }

        static void BuildHub(RectTransform main, HudController hud)
        {
            var h = R(main, "Hub"); h.TC(0f, -10f, 660f, 152f).Rot(-0.4f); h.localScale = Vector3.one * 0.8f;
            var p = Img(h, "Paper", "UI_Panel_PaperSheet", Color.white, true); p.rectTransform.Stretch();
            p.Shadowed(new Color(0.05f, 0.06f, 0.1f, 0.4f), 5f, -7f);
            var t = Txt(h, "Title", "KULÜBE", FontRole.Typewriter, 21, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.TC(0f, -14f, 620f, 30f); t.Spaced(2.5f);
            hud.hub.readyPeople = new Image[4]; hud.hub.readyTicks = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var pp = Img(h, "Person" + i, "UI_Icon_Person", Ink); pp.rectTransform.TL(44f + i * 38f, -54f, 28f, 28f);
                var tk = Img(h, "Tick" + i, "UI_Icon_InkTick", Red); tk.rectTransform.TL(50f + i * 38f, -48f, 30f, 30f);
                hud.hub.readyPeople[i] = pp; hud.hub.readyTicks[i] = tk;
            }
            var r = Txt(h, "Ready", "", FontRole.Body, 21, Ink, TextAnchor.MiddleLeft); r.rectTransform.TL(210f, -50f, 420f, 34f);
            var hint = Txt(h, "Hint", "", FontRole.Hand, 18, InkSoft, TextAnchor.MiddleCenter); hint.rectTransform.TC(0f, -88f, 620f, 30f);
            var lead = Txt(h, "Leading", "", FontRole.Typewriter, 15, Faded, TextAnchor.MiddleCenter, FontStyle.Bold); lead.rectTransform.TC(0f, -120f, 620f, 22f);
            hud.hub.root = h; hud.hub.title = t; hud.hub.ready = r; hud.hub.hint = hint; hud.hub.leading = lead;

            var cs = R(main, "CodeSlip"); cs.TC(400f, -14f, 236f, 120f).Rot(3f); cs.localScale = Vector3.one * 0.8f;
            var csh = Img(cs, "Shadow", "UI_Effect_Shadow", new Color(1, 1, 1, 0.7f), true); csh.rectTransform.Stretch(-22, -32, -32, -18);
            var cp = Img(cs, "Paper", "UI_Panel_PaperTorn", Color.white, true); cp.rectTransform.Stretch();
            Pin(cs, 118f, 10f, 30f);
            var cl = Txt(cs, "Label", UIStrings.JoinCodeSlip, FontRole.Typewriter, 14, InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
            cl.rectTransform.TC(0f, -22f, 220f, 20f);
            var cc = Txt(cs, "Code", "------", FontRole.Typewriter, 34, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            cc.rectTransform.TC(0f, -44f, 230f, 42f); cc.Spaced(4f).Jitter(1.4f, 1f, 0.2f, 61);
            // [A-LİSTESİ] kodun altında oyuncu sayısı
            var cn = Txt(cs, "Players", UIStrings.PlayersRange, FontRole.Typewriter, 15, InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
            cn.rectTransform.TC(0f, -88f, 220f, 20f);
            hud.hub.codeSlip = cs; hud.hub.codeText = cc;
            h.gameObject.SetActive(false); cs.gameObject.SetActive(false);
        }

        static PromptRow PromptRowBuild(RectTransform parent, string name, float y, float scale)
        {
            var row = R(parent, name); row.C(0f, y, 1000f, 80f); row.localScale = Vector3.one * scale;
            // [POLISH] ipucu kutusu daha sıkı: yükseklik 86 → 62, ince gölge, yan boşluk az (yazı boyutu aynı)
            var bg = Img(row, "Paper", "UI_Panel_PaperSheet", Color.white, true); bg.rectTransform.C(0, -2f, 320f, 62f);
            bg.Shadowed(new Color(0.05f, 0.06f, 0.1f, 0.35f), 2f, -3f);
            var pr = new PromptRow { root = row, background = bg, segments = new PromptSegment[3], padX = 12f };
            for (int i = 0; i < 3; i++)
            {
                var seg = R(row, "Seg" + i); seg.At(new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), 0f, 0f, 200f, 48f);
                var ring = Img(seg, "HoldRing", "UI_Shape_Ring", Red); ring.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 22f, 0f, 62f, 62f);
                Filled(ring, Image.FillMethod.Radial360, (int)Image.Origin360.Top, 0f);
                var kc = Img(seg, "Keycap", "UI_Frame_Keycap", Color.white, true); kc.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 22f, 0f, 44f, 44f);
                var kt = Txt(kc.transform, "Key", "E", FontRole.Numbers, 22, Ink, TextAnchor.MiddleCenter, FontStyle.Bold); kt.rectTransform.Stretch(0, 3, 0, 0);
                var mouse = Img(seg, "Mouse", "UI_Icon_MouseLeft"); mouse.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 18f, 0f, 30f, 38f);
                var tag = Txt(seg, "HoldTag", UIStrings.HoldTag, FontRole.Typewriter, 12, InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
                tag.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 22f, -30f, 100f, 16f);
                var lbl = Txt(seg, "Label", "", FontRole.Body, 24, Ink, TextAnchor.MiddleLeft);
                lbl.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0f, 0.5f), 56f, 0f, 300f, 40f);
                pr.segments[i] = new PromptSegment { root = seg, keycap = kc, keyText = kt, mouse = mouse, holdTag = tag, label = lbl, holdRing = ring };
            }
            row.gameObject.SetActive(false);
            return pr;
        }

        static void BuildPrompt(RectTransform main, HudController hud)
        {
            var p = R(main, "Prompt"); p.C(0f, -118f, 10f, 10f); p.localScale = Vector3.one * 0.82f;
            hud.prompt.main = PromptRowBuild(p, "Main", 0f, 1f);
            hud.prompt.secondary = PromptRowBuild(p, "Secondary", -52f, 0.74f);
            hud.prompt.secondary.background.gameObject.SetActive(false); hud.prompt.secondary.background = null;
            hud.prompt.secondary.textColor = UIColors.PaperWarm;
            foreach (var sg in hud.prompt.secondary.segments) sg.label.Shadowed(new Color(0, 0, 0, 0.8f), 1.5f, -2f);
        }

        static void BuildCrosshair(RectTransform main, HudController hud)
        {
            var c = R(main, "Crosshair"); c.C(0f, 0f, 120f, 120f);
            var back = Img(c, "ChargeBack", "UI_Shape_Arc", UIColors.A(UIColors.Paper, 0.22f)); back.rectTransform.C(0, 0, 96f, 96f);
            Filled(back, Image.FillMethod.Radial360, (int)Image.Origin360.Bottom, 0.5f);
            var arc = Img(c, "Charge", "UI_Shape_Arc", UIColors.BrassLight); arc.rectTransform.C(0, 0, 96f, 96f);
            Filled(arc, Image.FillMethod.Radial360, (int)Image.Origin360.Bottom, 0f);
            back.gameObject.SetActive(false); arc.gameObject.SetActive(false);
            var dot = Img(c, "Dot", "UI_Shape_Dot"); dot.rectTransform.C(0, 0, 12f, 12f);
            hud.crosshair.dot = dot.rectTransform; hud.crosshair.chargeArc = arc; hud.crosshair.chargeBack = back;
        }

        static void BuildStamina(RectTransform main, HudController hud)
        {
            var s = R(main, "Stamina"); s.BC(0f, 138f, 320f, 8f); s.localScale = Vector3.one * 0.8f;
            var back = Img(s, "Back", "UI_Bar_Fill", UIColors.A(UIColors.Night, 0.5f), true); back.rectTransform.Stretch(-3, -3, -3, -3);
            var fill = Img(s, "Fill", "UI_Bar_Fill", UIColors.PaperWarm, true); fill.rectTransform.C(0, 0, 320f, 8f);
            hud.stamina.bar = s; hud.stamina.fill = fill; hud.stamina.back = back; hud.stamina.width = 320f;
            s.gameObject.SetActive(false);
        }

        static void BuildTools(RectTransform main, HudController hud)
        {
            // [CEP] 5 yuva (alet ya da küçük eşya yığını) + adet yazısı
            const int n = Fener.Player.PlayerInventory.SlotCount;
            var ts = R(main, "ToolSlots"); ts.BC(0f, 12f, 112f * n + 4f, 120f); ts.localScale = Vector3.one * 0.8f;
            hud.tools.slots = new SlotView[n];
            hud.tools.frameNormal = S("UI_Frame_Slot"); hud.tools.frameSelected = S("UI_Frame_SlotSelected");
            for (int i = 0; i < n; i++)
            {
                var s = R(ts, "Slot" + i); s.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), (i - (n - 1) * 0.5f) * 112f, 0f, 98f, 98f);
                var fr = Img(s, "Frame", "UI_Frame_Slot", Color.white, true); fr.rectTransform.Stretch();
                var ic = Img(s, "Icon", null, Color.white); ic.rectTransform.C(0, 0, 80f, 80f); ic.preserveAspect = true; ic.enabled = false;
                var nk = Img(s, "NumberCap", "UI_Frame_Keycap", Color.white, true); nk.rectTransform.At(new Vector2(0, 1), new Vector2(0.5f, 0.5f), 8f, -8f, 30f, 30f);
                var nt = Txt(nk.transform, "Number", (i + 1).ToString(), FontRole.Numbers, 16, Ink, TextAnchor.MiddleCenter, FontStyle.Bold); nt.rectTransform.Stretch(0, 2, 0, 0);
                var bat = R(s, "Battery"); bat.At(new Vector2(1, 0), new Vector2(0.5f, 0.5f), -15f, 22f, 12f, 26f);
                var bo = Img(bat, "Outline", "UI_Icon_Battery", UIColors.A(UIColors.Paper, 0.9f)); bo.rectTransform.Stretch();
                var bf = Img(bat, "Fill", "UI_Shape_White", UIColors.Warm); bf.rectTransform.Stretch(3, 3, 3, 6);
                Filled(bf, Image.FillMethod.Vertical, 0, 0.7f);
                var lamp = Img(s, "LampOn", "UI_Effect_Glow", UIColors.A(UIColors.Warm, 0.85f)); lamp.rectTransform.At(new Vector2(1, 1), new Vector2(0.5f, 0.5f), -12f, -12f, 38f, 38f);
                var cnt = Txt(s, "Count", "", FontRole.Numbers, 22, UIColors.Paper, TextAnchor.LowerRight, FontStyle.Bold);
                cnt.rectTransform.At(new Vector2(1, 0), new Vector2(1, 0), -8f, 4f, 70f, 30f);
                cnt.Shadowed(new Color(0, 0, 0, 0.8f), 1.5f, -2f);
                cnt.gameObject.SetActive(false);
                hud.tools.slots[i] = new SlotView { root = s, frame = fr, icon = ic, number = nt, battery = bat, batteryFill = bf, lampOn = lamp, count = cnt };
            }
            var name = Txt(ts, "ToolName", "", FontRole.Body, 22, UIColors.Paper, TextAnchor.MiddleCenter, FontStyle.Italic);
            name.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 116f, 400f, 32f);
            name.Shadowed(new Color(0, 0, 0, 0.75f), 1.5f, -2f);
            hud.tools.toolName = name; hud.tools.root = ts;
        }

        static void BuildGhostHud(RectTransform main, HudController hud)
        {
            var gh = R(main, "GhostPowers"); gh.BC(0f, 10f, 380f, 140f); gh.localScale = Vector3.one * 0.8f;
            hud.ghost.powers = new GhostSlotView[3];
            string[] labels = { UIStrings.GhostPush, UIStrings.GhostPing, UIStrings.GhostBoo };
            for (int i = 0; i < 3; i++)
            {
                var s = R(gh, "Power" + i); s.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), (i - 1) * 118f, 28f, 98f, 98f);
                var fr = Img(s, "Frame", "UI_Frame_Slot", new Color(0.72f, 1f, 1f, 1f), true); fr.rectTransform.Stretch();
                if (i == 1)
                {
                    var kc = Img(s, "Keycap", "UI_Frame_Keycap", Color.white, true); kc.rectTransform.C(0, 0, 54f, 54f);
                    var kt = Txt(kc.transform, "Key", "Q", FontRole.Numbers, 28, Ink, TextAnchor.MiddleCenter, FontStyle.Bold); kt.rectTransform.Stretch(0, 4, 0, 0);
                }
                else { var m = Img(s, "Mouse", i == 0 ? "UI_Icon_MouseLeft" : "UI_Icon_MouseRight"); m.rectTransform.C(0, 0, 46f, 58f); }
                var cd = Img(s, "Cooldown", "UI_Shape_Disc", UIColors.A(UIColors.Night, 0.86f)); cd.rectTransform.C(0, 0, 84f, 84f);
                Filled(cd, Image.FillMethod.Radial360, (int)Image.Origin360.Top, 0f);
                var sec = Txt(s, "Seconds", "", FontRole.Numbers, 30, UIColors.Paper, TextAnchor.MiddleCenter, FontStyle.Bold); sec.rectTransform.C(0, 0, 80f, 40f);
                sec.Outlined(new Color(0, 0, 0, 0.7f), 1.4f);
                var lbl = Txt(s, "Label", labels[i], FontRole.Stamp, 18, UIColors.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                lbl.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), 0f, -2f, 140f, 26f); lbl.Spaced(2f).Outlined(new Color(0, 0, 0, 0.6f), 1.2f);
                hud.ghost.powers[i] = new GhostSlotView { root = s, cooldown = cd, seconds = sec, label = lbl };
            }
            hud.ghost.root = gh;
            gh.gameObject.SetActive(false);

            var banner = R(main, "GhostBanner"); banner.TC(0f, -12f, 840f, 78f).Rot(-0.8f); banner.localScale = Vector3.one * 0.72f;
            var bg = Img(banner, "Strip", "UI_Panel_Telegram", Color.white, true); bg.rectTransform.Stretch();
            bg.Shadowed(new Color(0, 0, 0, 0.35f), 4f, -5f);
            var st = Stamp(banner, "Stamp", UIStrings.GhostHeader, 206f, 54f, 23, UIColors.A(Red, 0.92f), -5f, out _, out _);
            st.anchorMin = st.anchorMax = new Vector2(0, 0.5f); st.anchoredPosition = new Vector2(132f, 0f);
            var hint = Txt(banner, "Hint", UIStrings.GhostHint, FontRole.Typewriter, 19, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            hint.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 254f, 0f, 560f, 40f); hint.Jitter(1f, 0.6f, 0.2f);
            hud.ghost.banner = banner;
            banner.gameObject.SetActive(false);
        }

        static void BuildWarning(RectTransform main, HudController hud)
        {
            var w = R(main, "Warning"); w.TC(0f, -110f, 640f, 60f);
            w.gameObject.AddComponent<CanvasGroup>();
            var bg = Img(w, "Strip", "UI_Panel_Telegram", new Color(1f, 0.94f, 0.88f, 1f), true); bg.rectTransform.Stretch();
            bg.Shadowed(new Color(0, 0, 0, 0.4f), 4f, -5f);
            var t = Txt(w, "Text", "", FontRole.Stamp, 22, Red, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Stretch(40, 0, 40, 0); t.Spaced(1.5f).Jitter(1.2f, 0.8f, 0.2f);
            hud.warning.root = w; hud.warning.text = t; hud.warning.background = bg;
            w.gameObject.SetActive(false);
        }

        static void BuildToasts(RectTransform hudRoot, HudController hud)
        {
            var t = R(hudRoot, "Toasts"); t.TR(-14f, -368f, 440f, 100f); // [M2 UI] -292 → -368: istasyon etiketinin altına
            hud.toasts.root = t; hud.toasts.maxChars = 38; hud.toasts.spacing = 40f; hud.toasts.maxVisible = 2;
            hud.toasts.items = new ToastItem[5];
            for (int i = 0; i < 5; i++)
            {
                var it = R(t, "Toast" + i); it.At(new Vector2(1, 1), new Vector2(1, 1), 0f, 0f, 440f, 36f);
                var grp = it.gameObject.AddComponent<CanvasGroup>(); grp.interactable = false; grp.blocksRaycasts = false;
                var bg = Img(it, "Strip", "UI_Panel_Telegram", Color.white, true); bg.rectTransform.Stretch();
                bg.Shadowed(new Color(0, 0, 0, 0.35f), 2f, -3f);
                var box = Img(it, "TagBox", "UI_Stamp_Box", Red, true); box.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 60f, 0f, 112f, 32f).Rot(-2f); // [v0.8] yazı kutu kenarına değmesin
                var tag = Txt(it, "Tag", UIStrings.ToastInfo, FontRole.Stamp, 13, Red, TextAnchor.MiddleCenter, FontStyle.Bold);
                tag.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 60f, 0f, 84f, 24f).Rot(-2f); tag.Spaced(0.4f).Jitter(1f, 0.4f, 0.25f);
                var tx = Txt(it, "Text", "", FontRole.Typewriter, 14, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                tx.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 124f, 0f, 310f, 30f); tx.Jitter(0.9f, 0.6f, 0.2f, 90 + i);
                hud.toasts.items[i] = new ToastItem { root = it, text = tx, tag = tag, tagBox = box, group = grp };
                it.gameObject.SetActive(false);
            }
        }

        static void BuildFloating(RectTransform world, HudController hud)
        {
            hud.floating.items = new FloatItem[10];
            for (int i = 0; i < 10; i++)
            {
                var t = Txt(world, "Float" + i, "+45 akçe", FontRole.Numbers, 36, UIColors.Warm, TextAnchor.MiddleCenter, FontStyle.Bold);
                t.rectTransform.C(0f, 0f, 320f, 50f);
                t.Outlined(new Color(0.08f, 0.07f, 0.06f, 0.9f), 2f).Shadowed(new Color(0, 0, 0, 0.5f), 2f, -3f);
                t.gameObject.SetActive(false);
                hud.floating.items[i] = new FloatItem { text = t };
            }
        }

        static void BuildPings(RectTransform world, HudController hud)
        {
            hud.pings.items = new PingItem[7]; // [POLISH] son iğne ilk gece rehberinin kalıcı hedefi
            for (int i = 0; i < 7; i++)
            {
                var r = R(world, "Ping" + i); r.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), 0f, 0f, 64f, 88f);
                var pulse = Img(r, "Pulse", "UI_Decor_InkRing", UIColors.Warm); pulse.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), 0f, 0f, 96f, 36f);
                var fill = Img(r, "Fill", "UI_Icon_PingFill", UIColors.Warm); fill.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 6f / 88f), 0f, 0f, 48f, 66f);
                fill.Shadowed(new Color(0, 0, 0, 0.45f), 2f, -3f);
                var line = Img(r, "Line", "UI_Icon_PingOutline", Ink); line.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 6f / 88f), 0f, 0f, 48f, 66f);
                var d = Txt(r, "Distance", "34 m", FontRole.Numbers, 18, UIColors.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                d.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), 0f, -6f, 120f, 24f);
                d.Outlined(new Color(0, 0, 0, 0.75f), 1.4f);
                var ap = R(r, "ArrowPivot"); ap.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), 0f, 34f, 0f, 0f);
                var ar = Img(ap, "Arrow", "UI_Icon_ArrowRight", UIColors.Paper); ar.rectTransform.C(54f, 0f, 40f, 40f);
                ar.Shadowed(new Color(0, 0, 0, 0.6f), 1.5f, -2f);
                ap.gameObject.SetActive(false);
                r.gameObject.SetActive(false);
                hud.pings.items[i] = new PingItem { root = r, fill = fill, line = line, pulse = pulse, distance = d, arrow = ap };
            }
        }

        // [POLISH] bağlama duyarlı hedef işareti: ince turuncu aşağı üçgen + küçük mesafe yazısı
        static void BuildDestMarker(RectTransform world, HudController hud)
        {
            var r = R(world, "DestMarker"); r.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), 0f, 0f, 40f, 40f);
            // [LEFTOVERS] ince aşağı bakan ok (chevron, "V"): iki ince kol, mesafe yazısı yok
            var chev = R(r, "Chevron"); chev.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), 0f, 10f, 26f, 16f);
            var ar = Img(chev, "ArmL", null, DestinationMarkerView.Orange); ar.rectTransform.C(-5.2f, 2.5f, 15f, 3.2f).Rot(-38f);
            var ar2 = Img(chev, "ArmR", null, DestinationMarkerView.Orange); ar2.rectTransform.C(5.2f, 2.5f, 15f, 3.2f).Rot(38f);
            ar.Shadowed(new Color(0, 0, 0, 0.3f), 1f, -1.2f); ar2.Shadowed(new Color(0, 0, 0, 0.3f), 1f, -1.2f);
            var d = Txt(r, "Distance", "", FontRole.Numbers, 14, UIColors.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            d.rectTransform.At(new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), 0f, -2f, 80f, 18f);
            d.Outlined(new Color(0, 0, 0, 0.6f), 1f);
            d.gameObject.GetComponent<UIFont>().noTranslate = true;
            r.gameObject.SetActive(false);
            d.gameObject.SetActive(false);
            hud.dest = new DestinationMarkerView { root = r, arrow = ar, arrow2 = ar2, chevron = chev, distance = d };
        }

        // [M1] posta gemisi yön işareti: kâğıt rengi ince çift kol (chevron) + geçiş saati, mürekkep gölgeli; ufuk bandında
        static void BuildShipBearing(RectTransform world, HudController hud)
        {
            // [v0.10.1] kâğıt etiket: mürekkep gemi silueti + "Posta gemisi 04:25" (koyu gökte kâğıt zemin = okunur), dışında gemiye dönen ok
            var r = R(world, "ShipBearing"); r.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 280f, 50f);
            var tag = Img(r, "Tag", "UI_Panel_PaperSheet", Color.white, true); tag.rectTransform.C(0f, 0f, 270f, 46f).Rot(-1.2f);
            tag.Shadowed(new Color(0.02f, 0.03f, 0.06f, 0.55f), 3f, -4f);
            var icon = Img(r, "Ship", "UI_Icon_Ship", UIColors.A(Ink, 0.92f)); icon.rectTransform.C(-104f, 1f, 46f, 38f).Rot(-1.2f);
            var t = Txt(r, "Eta", "", FontRole.Numbers, 20, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 30f, 0f, 194f, 30f).Rot(-1.2f);
            t.gameObject.GetComponent<UIFont>().noTranslate = true;
            var chev = R(r, "Chevron"); chev.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, -36f, 36f, 22f);
            var al = Img(chev, "ArmL", null, ShipBearingView.Ink); al.rectTransform.C(-7f, 3f, 19f, 4f).Rot(-38f);
            var ar = Img(chev, "ArmR", null, ShipBearingView.Ink); ar.rectTransform.C(7f, 3f, 19f, 4f).Rot(38f);
            al.Shadowed(new Color(0.03f, 0.03f, 0.05f, 0.7f), 1.5f, -1.5f); ar.Shadowed(new Color(0.03f, 0.03f, 0.05f, 0.7f), 1.5f, -1.5f);
            r.gameObject.SetActive(false);
            hud.shipBearing = new ShipBearingView { root = r, chevron = chev, armL = al, armR = ar, label = t, tag = tag, icon = icon, chevronOffset = 152f, edgeMargin = 170f };
        }

        static void BuildPlates(RectTransform world, HudController hud)
        {
            hud.plates.items = new PlateItem[8];
            for (int i = 0; i < 8; i++)
            {
                var r = R(world, "Plate" + i); r.C(0f, 0f, 10f, 10f);
                var bg = Img(r, "Paper", "UI_Panel_PaperSheet", Color.white, true); bg.rectTransform.C(0, 0, 160f, 42f);
                bg.Shadowed(new Color(0, 0, 0, 0.4f), 3f, -4f);
                var n = Txt(r, "Name", "Bekçi", FontRole.Numbers, 20, Ink, TextAnchor.MiddleCenter, FontStyle.Bold); n.rectTransform.C(10f, 0f, 300f, 30f);
                var dot = Img(r, "Dot", "UI_Shape_Swatch", Color.white); dot.rectTransform.C(-60f, 0f, 22f, 22f);
                var gi = Img(r, "Ghost", "UI_Icon_Ghost", UIColors.InkBlue); gi.rectTransform.C(-60f, 0f, 26f, 26f);
                var sp = Img(r, "Speaker", "UI_Icon_Speaker", UIColors.Warm); sp.rectTransform.C(90f, 0f, 28f, 28f);
                sp.Shadowed(new Color(0, 0, 0, 0.6f), 1.5f, -2f);
                r.gameObject.SetActive(false);
                hud.plates.items[i] = new PlateItem { root = r, background = bg, name = n, dot = dot, speaker = sp, ghost = gi };
            }
        }

        // ------------------------------------------------------------------ ekranlar
        static ConfirmDialog BuildConfirm(RectTransform screens)
        {
            var scr = ScreenRoot(screens, "Confirm", 0.5f, out var back);
            var cd = scr.gameObject.AddComponent<ConfirmDialog>(); cd.backdrop = back;
            var sheet = Sheet(scr, "Sheet", "UI_Panel_PaperTorn"); sheet.C(0f, 0f, 660f, 320f).Rot(-1.2f);
            cd.panel = Panel(sheet, new Vector2(0f, -900f), -8f);
            Pin(sheet, 330f, 16f);
            var q = Txt(sheet, "Question", "", FontRole.Body, 27, Ink, TextAnchor.MiddleCenter, FontStyle.Normal, true, 1.1f);
            q.rectTransform.TC(0f, -50f, 560f, 130f);
            cd.question = q;
            var yes = Brass(sheet, "Yes", UIStrings.Confirm, 250f, 66f, 22); ((RectTransform)yes.transform).BC(-140f, 42f, 250f, 66f);
            var no = Brass(sheet, "No", UIStrings.Cancel, 220f, 66f, 22); ((RectTransform)no.transform).BC(140f, 42f, 220f, 66f);
            cd.yesButton = yes; cd.noButton = no;
            return cd;
        }

        static ShopScreen BuildShop(RectTransform screens, UISkin skin)
        {
            var scr = ScreenRoot(screens, "Shop", 0.45f, out var back);
            var sh = scr.gameObject.AddComponent<ShopScreen>(); sh.backdrop = back; sh.skin = skin;
            var sheet = Sheet(scr, "Catalog"); sheet.C(0f, -26f, 1320f, 950f).Rot(-0.7f); // [M3 UI] sekmeli: üstte dizin sekmeleri için yer
            sh.panel = Panel(sheet, new Vector2(0f, -1300f), 7f);
            // [M3 UI] kâğıt dizin sekmeleri (ayarlar ekranındaki gibi kâğıdın arkasından taşar): Yükseltmeler | Kurulumlar | Kurulumlar 2
            sh.tabs = new ShopTab[3];
            for (int i = 0; i < 3; i++)
            {
                var t = R(sheet, "Tab_" + i); t.TL(64f + i * 238f, 48f, 228f, 60f);
                t.SetSiblingIndex(1);
                var img = Img(t, "Tab", "UI_Button_Tab", Color.white, true, true); img.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0, 0, 228f, 60f);
                var b = t.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = img;
                var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
                string ln = i == 0 ? Loc.T("st.shop.tabUpgrades") : (i == 1 ? Loc.T("st.shop.tabInstalls") : Loc.F("st.shop.tabInstallsN", 2));
                var lbl = Txt(img.transform, "Label", UIStrings.Upper(ln), FontRole.Typewriter, 18, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                lbl.rectTransform.Stretch(0, 14, 0, 0); lbl.Spaced(1.6f);
                sh.tabs[i] = new ShopTab { button = b, tabImage = img, label = lbl };
            }
            var upg = R(sheet, "Page_Upgrades"); upg.Stretch(); sh.upgradesPage = upg;
            var title = Txt(sheet, "Title", UIStrings.ShopTitle, FontRole.Heading, 46, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.rectTransform.TL(60f, -34f, 760f, 60f); title.Spaced(5f).Jitter(0.5f, 0.4f, 0.08f);
            var sub = Txt(sheet, "Subtitle", UIStrings.ShopSubtitle, FontRole.Typewriter, 16, Faded, TextAnchor.MiddleLeft);
            sub.rectTransform.TL(62f, -98f, 700f, 24f);
            var coin = Img(sheet, "Coin", "UI_Icon_Coin"); coin.rectTransform.TR(-284f, -40f, 46f, 46f);
            var ml = Txt(sheet, "MoneyLabel", UIStrings.ShopMoney, FontRole.Typewriter, 14, Faded, TextAnchor.MiddleLeft);
            ml.rectTransform.TR(-60f, -36f, 220f, 20f);
            var money = Txt(sheet, "Money", "0 akçe", FontRole.Numbers, 30, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            money.rectTransform.TR(-60f, -56f, 220f, 38f);
            sh.moneyText = money;
            Divider(sheet, 40f, -130f, 1240f, 0.55f);
            sh.cards = new ShopCard[6];
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                var c = R(upg, "Card" + i); c.TL(52f + col * 408f, -150f - row * 300f, 392f, 280f);
                var icon = Img(c, "Icon", null, Color.white); icon.rectTransform.TL(6f, -10f, 130f, 130f); icon.preserveAspect = true;
                var t = Txt(c, "Title", "", FontRole.Body, 24, Ink, TextAnchor.UpperLeft, FontStyle.Bold, true, 0.95f);
                t.rectTransform.TL(146f, -18f, 236f, 64f);
                var d = Txt(c, "Description", "", FontRole.Body, 17, InkSoft, TextAnchor.UpperLeft, FontStyle.Italic, true, 1.02f);
                d.rectTransform.TL(146f, -84f, 236f, 80f);
                var pl = Txt(c, "PriceLabel", UIStrings.ShopCardFooter, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleLeft);
                pl.rectTransform.TL(12f, -184f, 120f, 18f);
                var price = Txt(c, "Price", "", FontRole.Numbers, 27, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                price.rectTransform.TL(12f, -204f, 180f, 36f);
                var buy = Brass(c, "Buy", UIStrings.ShopBuy, 180f, 58f, 19); ((RectTransform)buy.transform).TL(200f, -190f, 180f, 58f);
                var reason = Txt(c, "Reason", "", FontRole.Typewriter, 12, Red, TextAnchor.UpperLeft, FontStyle.Bold, true);
                reason.rectTransform.TL(12f, -246f, 370f, 30f);
                var stamp = Stamp(c, "Owned", UIStrings.ShopOwned, 236f, 84f, 34, UIColors.A(Red, 0.88f), -13f, out _, out _);
                stamp.anchorMin = stamp.anchorMax = new Vector2(0, 1); stamp.anchoredPosition = new Vector2(270f, -200f);
                stamp.gameObject.SetActive(false);
                if (col < 2) { var v = Img(upg, "VLine" + i, "UI_Decor_InkLineVertical", UIColors.A(Ink, 0.25f)); v.rectTransform.TL(448f + col * 408f, -158f - row * 300f, 5f, 262f); }
                sh.cards[i] = new ShopCard { root = c, icon = icon, title = t, description = d, price = price, buyButton = buy, ownedStamp = stamp, reason = reason };
            }
            Divider(upg, 40f, -444f, 1240f, 0.3f);
            BuildShopKits(sheet, sh);
            Divider(sheet, 40f, -848f, 1240f, 0.4f); // [M3 UI] alt şerit: geri bildirim + Kapat (sayfa içeriği bunun üstünde biter)
            var fb = Txt(sheet, "Feedback", UIStrings.ShopFooter, FontRole.Typewriter, 16, Faded, TextAnchor.MiddleLeft, FontStyle.Bold);
            fb.rectTransform.BL(60f, 38f, 860f, 30f);
            sh.feedback = fb;
            var close = Brass(sheet, "Close", UIStrings.Close, 210f, 62f, 22); ((RectTransform)close.transform).BR(-52f, 24f, 210f, 62f); // [M3 UI] alt şeritte, kâğıt kenarından pay
            sh.closeButton = close;
            Tape(sheet, 40f, 6f, -28f, 150f); Tape(sheet, 1280f, 6f, 26f, 150f);
            return sh;
        }

        // [M3 UI] Kurulumlar sekmesi: 4 sıra × 2 yuva ("aklı başında ↔ deli işi" çiftleri yan yana; sıralamayı ShopScreen.PairRows verir).
        // Yuva: el çizimi ikon, ad, "x/y takılı", tek satır açıklama, ikonun altında çift etiketi, en çok 3 parça satırı
        // (ad, sahip/gerekli, fiyat, Ismarla ya da aynı yerde kısa sebep), KURULDU damgası. 4 sıradan fazlası sonraki sekmeye.
        static void BuildShopKits(RectTransform sheet, ShopScreen sh)
        {
            var page = R(sheet, "Page_Installs"); page.Stretch(); sh.installsPage = page;
            var note = Txt(page, "KitsNote", Fener.Core.Loc.T("st.shop.kitsNote"), FontRole.Typewriter, 15, Faded, TextAnchor.MiddleLeft, FontStyle.Bold);
            note.rectTransform.TL(62f, -138f, 1200f, 24f);
            const int rowsN = 4, partsN = 3; const float y0 = -174f, rowH = 168f;
            sh.kits = new KitRow[rowsN * 2];
            for (int rr = 0; rr < rowsN; rr++)
            {
                float y = y0 - rr * rowH;
                if (rr > 0) Divider(page, 40f, y + 8f, 1240f, 0.22f);
                var v = Img(page, "KitVLine" + rr, "UI_Decor_InkLineVertical", UIColors.A(Ink, 0.22f)); v.rectTransform.TL(658f, y - 2f, 5f, 150f);
                for (int col = 0; col < 2; col++)
                {
                    int i = rr * 2 + col;
                    var r = R(page, "Kit_" + i); r.TL(52f + col * 622f, y, 596f, 156f);
                    var icon = Img(r, "Icon", null, Color.white); icon.rectTransform.TL(0f, -2f, 96f, 96f); icon.preserveAspect = true;
                    var tag = Txt(r, "Tag", "", FontRole.Hand, 18, UIColors.A(Red, 0.85f), TextAnchor.MiddleCenter);
                    tag.rectTransform.TLc(48f, 112f, 120f, 26f).Rot(-4f);
                    var t = Txt(r, "Title", "", FontRole.Body, 22, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                    t.rectTransform.TL(106f, -2f, 330f, 28f);
                    var parts = Txt(r, "Fitted", "", FontRole.Typewriter, 14, Faded, TextAnchor.MiddleRight, FontStyle.Bold);
                    parts.rectTransform.TL(436f, -4f, 156f, 24f);
                    var d = Txt(r, "Description", "", FontRole.Body, 16, InkSoft, TextAnchor.MiddleLeft, FontStyle.Italic);
                    d.rectTransform.TL(106f, -30f, 490f, 22f);
                    var rows = new PartRow[partsN];
                    for (int j = 0; j < partsN; j++)
                    {
                        var pr = R(r, "Part_" + j); pr.TL(106f, -58f - j * 31f, 490f, 30f);
                        var n = Txt(pr, "Name", "", FontRole.Body, 17, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                        n.rectTransform.TL(0f, 0f, 196f, 30f);
                        var cnt = Txt(pr, "Count", "", FontRole.Typewriter, 15, Faded, TextAnchor.MiddleLeft, FontStyle.Bold);
                        cnt.rectTransform.TL(198f, 0f, 48f, 30f);
                        var price = Txt(pr, "Price", "", FontRole.Numbers, 19, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                        price.rectTransform.TL(248f, 0f, 96f, 30f);
                        var buy = Brass(pr, "Buy", Fener.Core.Loc.T("st.shop.order"), 140f, 28f, 15); ((RectTransform)buy.transform).TL(348f, -1f, 140f, 28f);
                        var reason = Txt(pr, "Reason", "", FontRole.Typewriter, 13, Red, TextAnchor.MiddleCenter, FontStyle.Bold, true);
                        reason.rectTransform.TL(348f, 0f, 140f, 30f);
                        if (j > 0) { var hl = Img(pr, "Rule", "UI_Decor_Underline", UIColors.A(Ink, 0.12f)); hl.rectTransform.TL(0f, 2f, 486f, 4f); }
                        rows[j] = new PartRow { part = Fener.Gameplay.StationPart.None, root = pr, name = n, count = cnt, price = price, buyButton = buy, reason = reason };
                    }
                    var stamp = Stamp(r, "Built", Fener.Core.Loc.T("st.shop.builtStamp"), 210f, 74f, 30, UIColors.A(Red, 0.88f), -9f, out _, out _);
                    stamp.anchorMin = stamp.anchorMax = new Vector2(0, 1); stamp.anchoredPosition = new Vector2(474f, -98f);
                    stamp.gameObject.SetActive(false);
                    // [DEMO VİTRİNİ] demoda kilitli kurulum: Ismarla sütununun yerine kırmızı TAM SÜRÜMDE damgası
                    var full = Stamp(r, "FullOnly", Fener.Core.Loc.T("st.shop.fullOnly"), 232f, 66f, 24, UIColors.A(Red, 0.88f), -7f, out _, out _);
                    full.anchorMin = full.anchorMax = new Vector2(0, 1); full.anchoredPosition = new Vector2(500f, -102f);
                    full.gameObject.SetActive(false);
                    sh.kits[i] = new KitRow { id = "", root = r, icon = icon, title = t, description = d, tag = tag, parts = parts, builtStamp = stamp, fullStamp = full, partRows = rows };
                }
            }
            page.gameObject.SetActive(false);
        }
        static ResultsScreen BuildResults(RectTransform screens, LetterScreen season)
        {
            var scr = ScreenRoot(screens, "Results", 0.35f, out var back);
            var rs = scr.gameObject.AddComponent<ResultsScreen>(); rs.backdrop = back; rs.seasonLetter = season;
            var sheet = Sheet(scr, "Report"); sheet.C(-450f, 0f, 820f, 870f).Rot(-1f);
            rs.panel = Panel(sheet, new Vector2(-300f, -1300f), -9f);
            rs.sheet = sheet;
            var em = Img(sheet, "Emblem", "UI_Icon_EmblemNavy", new Color(1, 1, 1, 0.9f)); em.rectTransform.TLc(100f, 92f, 110f, 110f).Rot(-6f);
            var off = Txt(sheet, "Office", UIStrings.FiredLetterHead, FontRole.Typewriter, 15, InkSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
            off.rectTransform.TL(176f, -58f, 560f, 22f); off.Spaced(1.5f);
            rs.office = off;
            var date = Txt(sheet, "Date", UIStrings.LetterDate, FontRole.Typewriter, 14, Faded, TextAnchor.MiddleLeft);
            date.rectTransform.TL(176f, -84f, 400f, 22f);
            var h = Txt(sheet, "Header", "VARDİYA RAPORU — 1. GECE", FontRole.Typewriter, 29, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            h.rectTransform.TL(60f, -150f, 720f, 44f); h.Spaced(1.6f).Jitter(1f, 0.7f, 0.2f, 3);
            rs.header = h;
            Divider(sheet, 50f, -196f, 720f, 0.55f);
            var body = Txt(sheet, "Body", "", FontRole.Typewriter, 19, Ink, TextAnchor.UpperLeft, FontStyle.Bold, true, 1.28f);
            body.rectTransform.TL(60f, -216f, 700f, 380f); body.Jitter(0.9f, 0.6f, 0.22f, 9);
            rs.body = body;
            var ah = Txt(sheet, "AwardsHeader", UIStrings.ResultsAwards, FontRole.Hand, 25, Red, TextAnchor.MiddleLeft);
            ah.rectTransform.TL(56f, -536f, 400f, 40f);
            rs.awardsHeader = ah;
            var aw = Txt(sheet, "Awards", "", FontRole.Typewriter, 18, Ink, TextAnchor.UpperLeft, FontStyle.Bold, true, 1.2f);
            aw.rectTransform.TL(60f, -580f, 700f, 110f); aw.Jitter(0.9f, 0.6f, 0.22f, 13);
            rs.awards = aw;
            var splat = Img(sheet, "InkSplat", "UI_Shape_Swatch", UIColors.A(Red, 0f)); splat.rectTransform.TLc(440f, 738f, 420f, 190f).Rot(-8f);
            rs.stampInkSplat = splat;
            var st = Stamp(sheet, "Stamp", "BAŞARILI", 380f, 136f, 62, UIColors.A(Red, 0.9f), -11f, out var sb, out var stt);
            st.anchorMin = st.anchorMax = new Vector2(0, 1); st.anchoredPosition = new Vector2(440f, -738f);
            rs.stamp = st; rs.stampBox = sb; rs.stampText = stt;
            st.gameObject.SetActive(false);
            var auto = Txt(sheet, "Auto", "", FontRole.Typewriter, 14, Faded, TextAnchor.MiddleLeft);
            auto.rectTransform.BL(60f, 34f, 400f, 24f);
            rs.autoText = auto;
            var cont = Brass(sheet, "Continue", UIStrings.ResultsContinueHost, 270f, 66f, 22); ((RectTransform)cont.transform).BR(-44f, 26f, 270f, 66f);
            rs.continueButton = cont; cont.gameObject.SetActive(false);
            var wait = Txt(sheet, "Wait", UIStrings.ResultsWaitHost, FontRole.Typewriter, 18, InkSoft, TextAnchor.MiddleRight, FontStyle.Bold);
            wait.rectTransform.BR(-50f, 36f, 340f, 34f);
            rs.waitText = wait; wait.gameObject.SetActive(false);
            Tape(sheet, 410f, 4f, 2f, 160f);
            rs.voteBoard = BuildVoteBoard(scr);
            return rs;
        }

        static VoteBoard BuildVoteBoard(RectTransform scr)
        {
            var board = R(scr, "VoteBoard"); board.C(470f, 20f, 880f, 600f).Rot(1.2f);
            var sh = Img(board, "Shadow", "UI_Effect_Shadow", new Color(1, 1, 1, 0.85f), true); sh.rectTransform.Stretch(-26, -40, -42, -22);
            var cork = Img(board, "Cork", "UI_Background_Cork", Color.white, true, true); cork.rectTransform.Stretch();
            var vb = board.gameObject.AddComponent<VoteBoard>();
            vb.panel = Panel(board, new Vector2(1400f, 60f), 14f);
            var titleSlip = Sheet(board, "TitleSlip", "UI_Panel_PaperTorn", null, true, 0.6f);
            titleSlip.TC(0f, 26f, 520f, 92f).Rot(-1.5f);
            var tt = Txt(titleSlip, "Title", UIStrings.VoteTitle, FontRole.Typewriter, 23, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            tt.rectTransform.TC(0f, -14f, 500f, 34f); tt.Spaced(2f);
            var lead = Txt(titleSlip, "Lead", UIStrings.VoteLead, FontRole.Typewriter, 12, InkSoft, TextAnchor.MiddleCenter, FontStyle.Normal, true);
            lead.rectTransform.TC(0f, -50f, 470f, 34f);
            vb.lead = lead;
            Pin(titleSlip, 30f, 18f, 30f); Pin(titleSlip, 490f, 18f, 30f);
            var rowC = R(board, "Row"); rowC.C(0f, -42f, 10f, 10f);
            vb.notices = new VoteNotice[3];
            for (int i = 0; i < 3; i++)
            {
                var n = Sheet(rowC, "Notice" + i, "UI_Panel_PaperTorn", null, true, 0.6f);
                n.C((i - 1) * 274f, 0f, 252f, 400f);
                var hit = n.Find("Paper").GetComponent<Image>();
                var btn = n.gameObject.AddComponent<Button>(); btn.targetGraphic = hit;
                var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
                Pin(n, 126f, 18f, 36f);
                var tag = Txt(n, "Tag", UIStrings.VoteNotice, FontRole.Stamp, 15, Red, TextAnchor.MiddleCenter, FontStyle.Bold);
                tag.rectTransform.TC(0f, -40f, 200f, 22f); tag.Spaced(4f);
                var title = Txt(n, "Title", "", FontRole.Heading, 27, Ink, TextAnchor.MiddleCenter, FontStyle.Bold, true, 0.95f);
                title.rectTransform.TC(0f, -66f, 220f, 74f);
                var dv = Img(n, "Div", "UI_Decor_Divider", UIColors.A(Ink, 0.4f), true); dv.rectTransform.TC(0f, -142f, 190f, 12f);
                var d = Txt(n, "Desc", "", FontRole.Body, 17, InkSoft, TextAnchor.UpperCenter, FontStyle.Italic, true, 1.04f);
                d.rectTransform.TC(0f, -158f, 214f, 120f);
                var votes = Txt(n, "Votes", "0 oy", FontRole.Numbers, 24, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                votes.rectTransform.TC(0f, -294f, 220f, 34f);
                var mine = Img(n, "Mine", "UI_Decor_InkCircle", UIColors.A(Red, 0.85f)); mine.rectTransform.TC(0f, -280f, 200f, 64f);
                var mt = Txt(n, "MineText", UIStrings.VoteYours, FontRole.Hand, 15, Red, TextAnchor.MiddleCenter); mt.rectTransform.TC(0f, -334f, 200f, 24f);
                var hb = TextLink(n, "HostPick", UIStrings.VoteHostPick, 15, InkSoft, out var ht, FontRole.Typewriter, 180f, 30f);
                ((RectTransform)hb.transform).BC(0f, 12f, 180f, 30f);
                var hs = Stamp(n, "HostStamp", UIStrings.VoteHostPicked, 210f, 50f, 16, UIColors.A(UIColors.InkBlue, 0.9f), -9f, out _, out _);
                hs.anchorMin = hs.anchorMax = new Vector2(0.5f, 0f); hs.anchoredPosition = new Vector2(0f, 34f);
                hs.gameObject.SetActive(false);
                vb.notices[i] = new VoteNotice { root = n, voteButton = btn, title = title, description = d, votes = votes, mineCircle = mine, mineText = mt, hostButton = hb, hostText = ht, hostStamp = hs };
            }
            board.gameObject.SetActive(true);
            return vb;
        }

        static LetterScreen BuildLetter(RectTransform screens, string name)
        {
            var scr = ScreenRoot(screens, name, 0.55f, out var back);
            var ls = scr.gameObject.AddComponent<LetterScreen>(); ls.backdrop = back;
            var sheet = Sheet(scr, "Letter"); sheet.C(0f, 0f, 760f, 940f).Rot(0.7f); // [DEMO CİLA] 880 → 940: altta demo düğme sırası
            ls.panel = Panel(sheet, new Vector2(0f, -1300f), 9f);
            var crease = Img(sheet, "Crease", "UI_Overlay_Crease", Color.white); crease.rectTransform.Stretch(8, 8, 8, 8);
            var em = Img(sheet, "Emblem", "UI_Icon_EmblemNavy", Color.white); em.rectTransform.TC(0f, -34f, 124f, 124f);
            var lh = Txt(sheet, "LetterHead", UIStrings.FiredLetterHead, FontRole.Typewriter, 17, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            lh.rectTransform.TC(0f, -168f, 680f, 26f); lh.Spaced(3f);
            ls.letterHead = lh;
            Divider(sheet, 60f, -200f, 640f, 0.55f);
            var date = Txt(sheet, "Date", UIStrings.LetterDate, FontRole.Typewriter, 14, Faded, TextAnchor.MiddleRight);
            date.rectTransform.TR(-60f, -214f, 300f, 22f);
            var title = Txt(sheet, "Title", UIStrings.FiredTitle, FontRole.Heading, 50, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.rectTransform.TL(64f, -236f, 640f, 66f);
            ls.title = title;
            var subj = Txt(sheet, "Subject", UIStrings.FiredSubject, FontRole.Typewriter, 17, InkSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
            subj.rectTransform.TL(66f, -306f, 640f, 26f);
            ls.subject = subj;
            var body = Txt(sheet, "Body", "", FontRole.Body, 20, Ink, TextAnchor.UpperLeft, FontStyle.Normal, true, 1.12f);
            body.rectTransform.TL(66f, -348f, 630f, 330f);
            ls.body = body;
            var sign = Txt(sheet, "Signature", UIStrings.FiredSign, FontRole.Hand, 30, UIColors.InkBlue, TextAnchor.MiddleCenter);
            sign.rectTransform.TL(430f, -690f, 280f, 50f).Rot(-4f);
            ls.signature = sign;
            var stitle = Txt(sheet, "SignTitle", UIStrings.LetterSignTitle, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleCenter);
            stitle.rectTransform.TL(430f, -742f, 280f, 20f);
            var stamp = Stamp(sheet, "Stamp", UIStrings.FiredStamp, 340f, 110f, 42, UIColors.A(Red, 0.9f), 8f, out var sb, out var st);
            stamp.anchorMin = stamp.anchorMax = new Vector2(0, 1); stamp.anchoredPosition = new Vector2(236f, -748f); // [v0.8] gövdenin son satırına (İSTEK LİSTESİ) binmesin
            ls.stamp = stamp; ls.stampBox = sb; ls.stampText = st;
            stamp.gameObject.SetActive(false);
            var seal = Img(sheet, "WaxSeal", "UI_Stamp_WaxSeal", Color.white); seal.rectTransform.TLc(446f, 806f, 100f, 100f).Rot(-12f); // [v0.8] butonun soluna (eskiden "Ana menüye dön" üstüne biniyordu)
            ls.waxSeal = seal; seal.gameObject.SetActive(false);
            var foot = Txt(sheet, "Footer", "", FontRole.Typewriter, 14, Faded, TextAnchor.MiddleLeft);
            foot.rectTransform.BL(64f, 100f, 380f, 24f);
            ls.footer = foot;
            var btn = Brass(sheet, "Button", UIStrings.Continue, 220f, 62f, 22); ((RectTransform)btn.transform).BR(-40f, 24f, 220f, 62f);
            ls.button = btn;
            // [DEMO CİLA] Demo Sonu: Steam istek listesi + ana menü (yalnız Demo modunda görünür)
            var wish = Brass(sheet, "Wishlist", Loc.T("demo.wishlist"), 300f, 62f, 19); ((RectTransform)wish.transform).BR(-276f, 24f, 300f, 62f);
            ls.wishlistButton = wish; wish.gameObject.SetActive(false);
            var menu = TextLink(sheet, "MenuLink", Loc.T("demo.toMenu"), 19, InkSoft, out var menuText, FontRole.Typewriter, 130f, 40f);
            ((RectTransform)menu.transform).BL(40f, 35f, 130f, 40f);
            ls.menuLink = menu; ls.menuLinkText = menuText; menu.gameObject.SetActive(false);
            return ls;
        }

        static PauseScreen BuildPause(RectTransform screens)
        {
            var scr = ScreenRoot(screens, "Pause", 0.5f, out var back);
            var ps = scr.gameObject.AddComponent<PauseScreen>(); ps.backdrop = back;
            var folder = Sheet(scr, "Folder", "UI_Panel_Kraft"); folder.C(-10f, 0f, 620f, 740f).Rot(-2f);
            ps.panel = Panel(folder, new Vector2(-1200f, -200f), -14f);
            var ft = Txt(folder, "FolderLabel", UIStrings.PauseFolder, FontRole.Typewriter, 15, UIColors.A(UIColors.Ink, 0.7f), TextAnchor.MiddleLeft, FontStyle.Bold);
            ft.rectTransform.TL(34f, -14f, 400f, 24f); ft.Spaced(2f);
            var paper = Sheet(folder, "Sheet", "UI_Panel_PaperSheet", null, true, 0.5f); paper.TL(30f, -44f, 560f, 670f).Rot(2.6f);
            var title = Txt(paper, "Title", UIStrings.PauseTitle, FontRole.Typewriter, 38, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.TC(0f, -40f, 500f, 50f); title.Spaced(10f).Jitter(1f, 0.8f, 0.2f);
            var ul = Img(paper, "TitleLine", "UI_Decor_Underline", UIColors.A(Red, 0.7f)); ul.rectTransform.TC(0f, -92f, 220f, 16f);
            var note = Txt(paper, "Note", UIStrings.PauseNote, FontRole.Typewriter, 15, Faded, TextAnchor.MiddleCenter);
            note.rectTransform.TC(0f, -118f, 500f, 24f);
            string[] labels = { UIStrings.PauseResume, UIStrings.PauseSettings, UIStrings.PausePlayers, UIStrings.PauseLeave };
            var items = new InkMenuItem[4];
            for (int i = 0; i < 4; i++)
            {
                var it = InkItem(paper, "Item_" + i, labels[i], UIStrings.MenuEntryNumbers[i], 36, 400f, 54f);
                ((RectTransform)it.transform).At(new Vector2(0, 1), new Vector2(0, 0), 104f, -228f - i * 78f, 400f, 54f);
                items[i] = it;
            }
            ps.resumeItem = items[0]; ps.settingsItem = items[1]; ps.playersItem = items[2]; ps.leaveItem = items[3];
            var row = R(paper, "CodeRow"); row.TL(40f, -520f, 480f, 90f);
            Divider(row, 0f, 0f, 480f, 0.4f);
            var cl = Txt(row, "Label", UIStrings.JoinCodeSlip, FontRole.Typewriter, 15, InkSoft, TextAnchor.MiddleLeft, FontStyle.Bold);
            cl.rectTransform.TL(0f, -20f, 200f, 22f);
            var code = Txt(row, "Code", "------", FontRole.Typewriter, 36, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            code.rectTransform.TL(0f, -42f, 300f, 44f); code.Spaced(5f).Jitter(1.4f, 1f, 0.2f);
            var copy = TextLink(row, "Copy", UIStrings.Copy, 20, Red, out var copyText, FontRole.Body, 150f, 40f);
            ((RectTransform)copy.transform).TL(320f, -44f, 150f, 40f);
            ps.codeRow = row; ps.codeText = code; ps.copyButton = copy; ps.copyLabel = copyText;
            var ri = Txt(paper, "RoomInfo", "", FontRole.Typewriter, 15, Faded, TextAnchor.MiddleCenter);
            ri.rectTransform.BC(0f, 30f, 480f, 24f);
            ps.roomInfo = ri;
            var hint = Txt(paper, "Hint", UIStrings.PlayersHint, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleCenter);
            hint.rectTransform.BC(0f, 10f, 480f, 20f);
            Tape(folder, 560f, 20f, 36f, 140f);
            return ps;
        }

        static PlayersPanel BuildPlayers(RectTransform screens, ConfirmDialog confirm)
        {
            var scr = ScreenRoot(screens, "Players", 0.4f, out var back);
            var pp = scr.gameObject.AddComponent<PlayersPanel>(); pp.backdrop = back; pp.confirm = confirm;
            var sheet = Sheet(scr, "Sheet"); sheet.C(0f, 0f, 900f, 640f).Rot(0.8f);
            pp.panel = Panel(sheet, new Vector2(0f, 1200f), -10f);
            Header(sheet, UIStrings.PlayersTitle, -28f, 30, 50f, false, 500f);
            Divider(sheet, 40f, -84f, 820f);
            var c1 = Txt(sheet, "ColName", UIStrings.PlayersColName, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleLeft, FontStyle.Bold); c1.rectTransform.TL(104f, -100f, 200f, 20f);
            var c2 = Txt(sheet, "ColState", UIStrings.PlayersColState, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleLeft, FontStyle.Bold); c2.rectTransform.TL(396f, -100f, 200f, 20f);
            var c3 = Txt(sheet, "ColPing", UIStrings.PlayersColPing, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleRight, FontStyle.Bold); c3.rectTransform.TL(590f, -100f, 90f, 20f);
            pp.rows = new PlayerRow[8];
            for (int i = 0; i < 8; i++)
            {
                var r = R(sheet, "Row" + i); r.TL(40f, -128f - i * 56f, 820f, 54f);
                if (i > 0) { var d = Img(r, "Line", "UI_Background_Ruled", Color.white); d.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), 0f, 6f, 820f, 8f); d.type = Image.Type.Tiled; }
                var sw = Img(r, "Swatch", "UI_Shape_Swatch", Color.white); sw.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 32f, 0f, 32f, 32f).Rot(i * 41f);
                var gi = Img(r, "Ghost", "UI_Icon_Ghost", UIColors.InkBlue); gi.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 32f, 0f, 32f, 32f);
                var nm = Txt(r, "Name", "", FontRole.Body, 26, Ink, TextAnchor.MiddleLeft); nm.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 64f, 0f, 290f, 40f);
                var tg = Txt(r, "Tags", "", FontRole.Typewriter, 13, Red, TextAnchor.MiddleLeft, FontStyle.Bold); tg.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 356f, 0f, 160f, 30f); tg.Spaced(1f);
                var spk = Img(r, "Speaker", "UI_Icon_Speaker", UIColors.A(Ink, 0.85f)); spk.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 528f, 0f, 26f, 26f);
                var ping = Txt(r, "Ping", "", FontRole.Numbers, 19, InkSoft, TextAnchor.MiddleRight); ping.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 550f, 0f, 90f, 30f);
                var mb = TextLink(r, "Mute", UIStrings.PlayersMute, 18, InkSoft, out var mt, FontRole.Body, 100f, 36f);
                ((RectTransform)mb.transform).At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 664f, 0f, 100f, 36f);
                var kb = TextLink(r, "Kick", UIStrings.PlayersKick, 18, Red, out _, FontRole.Body, 60f, 36f);
                ((RectTransform)kb.transform).At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 768f, 0f, 60f, 36f);
                pp.rows[i] = new PlayerRow { root = r, swatch = sw, ghostIcon = gi, name = nm, tags = tg, speaker = spk, ping = ping, muteButton = mb, muteText = mt, kickButton = kb };
                r.gameObject.SetActive(false);
            }
            var hint = Txt(sheet, "Hint", UIStrings.PlayersHint, FontRole.Typewriter, 13, Faded, TextAnchor.MiddleLeft);
            hint.rectTransform.BL(50f, 22f, 400f, 20f);
            pp.hint = hint;
            Pin(sheet, 450f, 14f);
            return pp;
        }
    }
}
