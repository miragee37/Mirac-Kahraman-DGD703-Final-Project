// UIBuilder yardımcıları: RectTransform yerleşimi, sprite yükleme, Text (rol + efekt), kâğıt sayfası, pirinç buton, defter satırı,
// cetvel kaydırıcı, mürekkep kutucuk, oklu seçici, yazı bağlantısı. Tüm koordinatlar 1920×1080 referansında.
using Fener.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.EditorTools.UIBuild
{
    public static class K
    {
        public const int UILayer = 5;

        public static Sprite S(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            // All UI sprites follow UI_<Type>_<Purpose>: generated ones live in Art/UI/Gen, hand-made/baked ones in Art/UI.
            string p = UIGen.Folder + "/" + name + ".png";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (s == null) { p = UIGen.ArtFolder + "/" + name + ".png"; s = AssetDatabase.LoadAssetAtPath<Sprite>(p); }
            if (s == null) Debug.LogWarning("[FENER] UI sprite eksik: " + name);
            return s;
        }

        static readonly System.Collections.Generic.HashSet<string> GenericNames = new System.Collections.Generic.HashSet<string>
            { "Text", "Label", "Icon", "Button", "Image", "RawImage", "Panel", "GameObject", "New Game Object" };

        /// <summary>Hierarchy-friendly name: ASCII PascalCase (no spaces / Turkish letters), and generic names
        /// ("Text", "Label", "Icon", "Button" …) get their owner's name in front, e.g. "HostItem" + "Label" → "HostItemLabel".</summary>
        public static string ObjectName(Transform parent, string name)
        {
            string raw = string.IsNullOrEmpty(name) ? "GameObject" : name.Trim();
            string baseName = System.Text.RegularExpressions.Regex.Replace(raw, @"\s*\(\d+\)$", "");
            string clean = CourseSceneBuilder.CleanName(raw);
            if (parent == null || !GenericNames.Contains(baseName)) return clean;
            var ctx = parent;
            while (ctx != null && ctx.name == "Content" && ctx.parent != null) ctx = ctx.parent;
            string owner = CourseSceneBuilder.CleanName(ctx.name);
            string kind = baseName == "GameObject" || baseName == "New Game Object" ? "Object" : baseName;
            string suffix = clean.Substring(CourseSceneBuilder.CleanName(baseName).Length); // keeps "(3)" → "3"
            return (owner.EndsWith(kind) ? owner : owner + kind) + suffix;
        }

        public static RectTransform R(Transform parent, string name)
        {
            var go = new GameObject(ObjectName(parent, name), typeof(RectTransform));
            go.layer = UILayer;
            var r = (RectTransform)go.transform;
            if (parent != null) r.SetParent(parent, false);
            return r;
        }

        public static RectTransform At(this RectTransform r, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot;
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
            return r;
        }
        public static RectTransform TL(this RectTransform r, float x, float y, float w, float h) => r.At(new Vector2(0, 1), new Vector2(0, 1), x, y, w, h);
        public static RectTransform TR(this RectTransform r, float x, float y, float w, float h) => r.At(new Vector2(1, 1), new Vector2(1, 1), x, y, w, h);
        public static RectTransform TC(this RectTransform r, float x, float y, float w, float h) => r.At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), x, y, w, h);
        public static RectTransform BL(this RectTransform r, float x, float y, float w, float h) => r.At(new Vector2(0, 0), new Vector2(0, 0), x, y, w, h);
        public static RectTransform BR(this RectTransform r, float x, float y, float w, float h) => r.At(new Vector2(1, 0), new Vector2(1, 0), x, y, w, h);
        public static RectTransform BC(this RectTransform r, float x, float y, float w, float h) => r.At(new Vector2(0.5f, 0), new Vector2(0.5f, 0), x, y, w, h);
        public static RectTransform C(this RectTransform r, float x, float y, float w, float h) => r.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), x, y, w, h);
        /// <summary>Ebeveynin sol-üst köşesine göre merkezden yerleştir (tasarım koordinatı: x sağa, y aşağı pozitif).</summary>
        public static RectTransform TLc(this RectTransform r, float x, float y, float w, float h) => r.At(new Vector2(0, 1), new Vector2(0.5f, 0.5f), x, -y, w, h);
        public static RectTransform Stretch(this RectTransform r, float l = 0, float b = 0, float rr = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t);
            return r;
        }
        public static RectTransform Rot(this RectTransform r, float z) { r.localRotation = Quaternion.Euler(0, 0, z); return r; }

        public static Image Img(Transform parent, string name, string sprite, Color? color = null, bool sliced = false, bool raycast = false)
        {
            var r = R(parent, name);
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = S(sprite);
            i.color = color ?? Color.white;
            i.raycastTarget = raycast;
            if (sliced && i.sprite != null && i.sprite.border.sqrMagnitude > 0f) i.type = Image.Type.Sliced;
            i.preserveAspect = false;
            return i;
        }

        public static Image Filled(Image i, Image.FillMethod m, int origin = 0, float amount = 1f)
        {
            i.type = Image.Type.Filled; i.fillMethod = m; i.fillOrigin = origin; i.fillAmount = amount; i.fillClockwise = true;
            return i;
        }

        public static Text Txt(Transform parent, string name, string text, FontRole role, int size, Color color, TextAnchor align = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal, bool wrap = false, float lineSpacing = 1f)
        {
            var r = R(parent, name);
            var t = r.gameObject.AddComponent<Fener.UI.CrispText>(); // [v0.8] keskin yazı (ebeveyn ölçeği/eğimi telafisi)
            t.font = FontProvider.Builtin;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = lineSpacing;
            t.supportRichText = false;
            t.raycastTarget = false;
            var f = r.gameObject.AddComponent<UIFont>();
            f.role = role;
            return t;
        }

        public static Text Spaced(this Text t, float px) { var s = t.gameObject.AddComponent<LetterSpacing>(); s.spacing = px; return t; }
        public static Text Jitter(this Text t, float rot = 1.2f, float off = 0.7f, float dens = 0.16f, int seed = 0)
        {
            var j = t.gameObject.AddComponent<InkJitter>();
            j.rotation = rot; j.offset = off; j.density = dens; j.seed = seed != 0 ? seed : Mathf.Abs(t.text.GetHashCode() % 997) + 1;
            return t;
        }
        public static T Shadowed<T>(this T g, Color c, float x = 1.5f, float y = -1.5f) where T : Graphic
        {
            var s = g.gameObject.AddComponent<Shadow>(); s.effectColor = c; s.effectDistance = new Vector2(x, y); return g;
        }
        public static T Outlined<T>(this T g, Color c, float d = 1.6f) where T : Graphic
        {
            var s = g.gameObject.AddComponent<Outline>(); s.effectColor = c; s.effectDistance = new Vector2(d, -d); return g;
        }

        // ------------------------------------------------------------------ kompozitler
        /// <summary>Gölgeli kâğıt sayfası. Döndürülen kök içerik içindir; "Shadow" ve "Paper" çocukları arkadadır.</summary>
        public static RectTransform Sheet(Transform parent, string name, string sprite = "UI_Panel_PaperSheet", Color? tint = null, bool shadow = true, float shadowStrength = 0.8f)
        {
            var root = R(parent, name);
            if (shadow)
            {
                var sh = Img(root, "Shadow", "UI_Effect_Shadow", new Color(1, 1, 1, shadowStrength), true);
                sh.rectTransform.Stretch(-26, -40, -42, -22);
            }
            var p = Img(root, "Paper", sprite, tint ?? Color.white, true, true);
            p.rectTransform.Stretch();
            return root;
        }

        public static Image Tape(Transform parent, float x, float y, float rot, float w = 150f)
        {
            var t = Img(parent, "Tape", "UI_Decor_Tape");
            t.rectTransform.TLc(x, y, w, w * 0.31f).Rot(rot);
            return t;
        }

        public static Image Pin(Transform parent, float x, float y, float size = 38f)
        {
            var p = Img(parent, "Pin", "UI_Decor_Pin");
            p.rectTransform.TLc(x, y, size, size);
            return p;
        }

        public static BrassButton Brass(Transform parent, string name, string label, float w = 260f, float h = 70f, int fontSize = 24)
        {
            var r = R(parent, name);
            r.sizeDelta = new Vector2(w, h);
            var plate = r.gameObject.AddComponent<Image>();
            plate.sprite = S("UI_Button_BrassNormal"); plate.type = Image.Type.Sliced; plate.raycastTarget = true;
            var btn = r.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None; btn.targetGraphic = plate;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            var content = R(r, "Content"); content.Stretch();
            var lbl = Txt(content, "Label", label, FontRole.Stamp, fontSize, UIColors.BrassInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            lbl.rectTransform.Stretch(14, 2, 14, 0);
            lbl.Spaced(1.5f).Shadowed(new Color(1f, 0.93f, 0.72f, 0.45f), 0f, -1.4f);
            var bb = r.gameObject.AddComponent<BrassButton>();
            bb.plate = plate; bb.content = content; bb.label = lbl;
            bb.normalSprite = S("UI_Button_BrassNormal"); bb.hoverSprite = S("UI_Button_BrassHover"); bb.pressedSprite = S("UI_Button_BrassPressed");
            return bb;
        }

        public static InkMenuItem InkItem(Transform parent, string name, string label, string number, int fontSize = 40, float w = 460f, float h = 58f)
        {
            var r = R(parent, name);
            r.sizeDelta = new Vector2(w, h);
            var hit = r.gameObject.AddComponent<Image>(); hit.sprite = S("UI_Shape_White"); hit.color = new Color(1, 1, 1, 0f); hit.raycastTarget = true;
            var btn = r.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.targetGraphic = hit;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            var ul = Img(r, "Underline", "UI_Decor_Underline", UIColors.A(UIColors.Ink, 0.85f));
            ul.rectTransform.At(new Vector2(0, 0), new Vector2(0, 0.5f), -10f, 2f, 300f, 22f);
            Filled(ul, Image.FillMethod.Horizontal, 0, 0f);
            var lbl = Txt(r, "Label", label, FontRole.Body, fontSize, UIColors.Ink, TextAnchor.LowerLeft);
            lbl.rectTransform.At(new Vector2(0, 0), new Vector2(0, 0), 0f, 6f, w, h);
            Text num = null;
            if (!string.IsNullOrEmpty(number))
            {
                num = Txt(r, "Number", number, FontRole.Typewriter, 19, UIColors.A(UIColors.StampRed, 0.75f), TextAnchor.LowerRight, FontStyle.Bold);
                num.rectTransform.At(new Vector2(0, 0), new Vector2(1, 0), -22f, 12f, 60f, 30f);
            }
            var it = r.gameObject.AddComponent<InkMenuItem>();
            it.label = lbl; it.number = num; it.underline = ul;
            return it;
        }

        public static Button TextLink(Transform parent, string name, string label, int size, Color color, out Text text, FontRole role = FontRole.Body, float w = 220f, float h = 40f)
        {
            var r = R(parent, name);
            r.sizeDelta = new Vector2(w, h);
            var hit = r.gameObject.AddComponent<Image>(); hit.sprite = S("UI_Shape_White"); hit.color = new Color(1, 1, 1, 0f); hit.raycastTarget = true;
            var btn = r.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.ColorTint;
            var cb = btn.colors; cb.normalColor = new Color(1, 1, 1, 0f); cb.highlightedColor = new Color(0.16f, 0.15f, 0.12f, 0.08f); cb.pressedColor = new Color(0.16f, 0.15f, 0.12f, 0.16f); cb.selectedColor = cb.normalColor; cb.disabledColor = new Color(1, 1, 1, 0); cb.fadeDuration = 0.06f; btn.colors = cb;
            btn.targetGraphic = hit;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            text = Txt(r, "Label", label, role, size, color, TextAnchor.MiddleCenter, FontStyle.Italic);
            text.rectTransform.Stretch();
            var ul = Img(r, "Underline", "UI_Decor_Underline", UIColors.A(color, 0.55f));
            ul.rectTransform.At(new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), 0f, 4f, w * 0.8f, 10f);
            return btn;
        }

        public static Text Label(Transform parent, string text, float x, float y, float w = 380f, int size = 26)
        {
            var t = Txt(parent, "Label_" + text, text, FontRole.Body, size, UIColors.Ink, TextAnchor.MiddleLeft);
            t.rectTransform.TL(x, y, w, 44f);
            return t;
        }

        public static BrassSlider Slider(Transform parent, string name, float x, float y, float min, float max, bool whole = false)
        {
            var r = R(parent, name); r.TL(x, y + 10f, 448f, 64f);
            var slider = r.gameObject.AddComponent<UnityEngine.UI.Slider>();
            var track = Img(r, "Track", "UI_Slider_RulerTrack", Color.white, true);
            track.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 0, 0, 448f, 40f);
            var fillArea = R(r, "FillArea"); fillArea.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 16f, 0f, 416f, 8f);
            var fill = Img(fillArea, "Fill", "UI_Bar_Groove", UIColors.A(UIColors.Warm, 0.9f), true);
            fill.rectTransform.Stretch();
            var handleArea = R(r, "HandleArea"); handleArea.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 16f, 0f, 416f, 60f);
            var handle = Img(handleArea, "Lever", "UI_Slider_LeverHandle", Color.white, false, true);
            handle.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), 0, 0, 34f, 56f);
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min; slider.maxValue = max; slider.wholeNumbers = whole; slider.value = max;
            slider.transition = Selectable.Transition.None;
            var nav = slider.navigation; nav.mode = Navigation.Mode.None; slider.navigation = nav;
            var hit = r.gameObject.AddComponent<Image>(); hit.sprite = S("UI_Shape_White"); hit.color = new Color(1, 1, 1, 0f); hit.raycastTarget = true;
            var val = Txt(r, "Value", "%100", FontRole.Numbers, 22, UIColors.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            val.rectTransform.At(new Vector2(1, 0.5f), new Vector2(0, 0.5f), 22f, 0f, 110f, 40f);
            var bs = r.gameObject.AddComponent<BrassSlider>();
            bs.valueText = val;
            return bs;
        }

        public static InkToggle Toggle(Transform parent, string name, float x, float y)
        {
            var r = R(parent, name); r.TL(x, y + 2f, 220f, 52f);
            var hit = r.gameObject.AddComponent<Image>(); hit.sprite = S("UI_Shape_White"); hit.color = new Color(1, 1, 1, 0f); hit.raycastTarget = true;
            var btn = r.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.targetGraphic = hit;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            var box = Img(r, "Box", "UI_Frame_InkCheckbox", UIColors.A(UIColors.Ink, 0.8f));
            box.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 0, 0, 44f, 44f);
            var tick = Img(r, "Tick", "UI_Icon_InkTick", UIColors.StampRed);
            tick.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 2f, 6f, 54f, 54f);
            Filled(tick, Image.FillMethod.Horizontal, 0, 1f);
            var state = Txt(r, "State", UIStrings.On, FontRole.Body, 22, UIColors.InkSoft, TextAnchor.MiddleLeft, FontStyle.Italic);
            state.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 62f, 0f, 150f, 40f);
            var t = r.gameObject.AddComponent<InkToggle>();
            t.box = box; t.tick = tick; t.stateText = state;
            return t;
        }

        public static ArrowSelector Selector(Transform parent, string name, float x, float y, float valueWidth = 330f)
        {
            var r = R(parent, name); r.TL(x, y + 4f, valueWidth + 110f, 52f);
            var sel = r.gameObject.AddComponent<ArrowSelector>();
            Button Arrow(string n, string sp, float px)
            {
                var a = Img(r, n, sp, UIColors.A(UIColors.Ink, 0.9f), false, true);
                a.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), px, 0, 46f, 46f);
                var b = a.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = a;
                var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
                return b;
            }
            sel.left = Arrow("Left", "UI_Icon_ArrowLeft", 23f);
            sel.right = Arrow("Right", "UI_Icon_ArrowRight", valueWidth + 87f);
            var v = Txt(r, "Value", "—", FontRole.Numbers, 24, UIColors.Ink, TextAnchor.MiddleCenter);
            v.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 55f, 0f, valueWidth, 44f);
            var under = Img(r, "Under", "UI_Decor_Divider", UIColors.A(UIColors.Ink, 0.35f), true);
            under.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), 60f, -22f, valueWidth - 10f, 12f);
            sel.value = v;
            return sel;
        }

        /// <summary>Lastik damga: çerçeve + yazı (renklendirilebilir).</summary>
        public static RectTransform Stamp(Transform parent, string name, string text, float w, float h, int size, Color color, float rot, out Image box, out Text label)
        {
            var r = R(parent, name); r.sizeDelta = new Vector2(w, h); r.Rot(rot);
            box = Img(r, "Box", "UI_Stamp_Box", color, true);
            box.rectTransform.Stretch();
            label = Txt(r, "Text", text, FontRole.Stamp, size, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.Stretch(8, 2, 8, 0);
            label.Spaced(size * 0.12f).Jitter(1.8f, 1.2f, 0.32f);
            return r;
        }

        public static InputField Input(Transform parent, string name, float x, float y, float w, float h, int size, FontRole role, string placeholder)
        {
            var r = R(parent, name); r.TL(x, y, w, h);
            var bg = r.gameObject.AddComponent<Image>(); bg.sprite = S("UI_Shape_White"); bg.color = new Color(1, 1, 1, 0f); bg.raycastTarget = true;
            var line = Img(r, "Underline", "UI_Decor_Divider", UIColors.A(UIColors.Ink, 0.6f), true);
            line.rectTransform.At(new Vector2(0, 0), new Vector2(0, 0.5f), 0, 4f, w, 14f);
            var text = Txt(r, "Text", "", role, size, UIColors.Ink, TextAnchor.LowerLeft);
            text.rectTransform.Stretch(6, 8, 6, 0);
            text.supportRichText = false;
            var ph = Txt(r, "Placeholder", placeholder, role, size, UIColors.A(UIColors.Ink, 0.3f), TextAnchor.LowerLeft, FontStyle.Italic);
            ph.rectTransform.Stretch(6, 8, 6, 0);
            var f = r.gameObject.AddComponent<InputField>();
            f.textComponent = text; f.placeholder = ph; f.targetGraphic = bg;
            f.transition = Selectable.Transition.None;
            f.caretColor = UIColors.StampRed; f.customCaretColor = true; f.caretWidth = 3;
            f.selectionColor = UIColors.A(UIColors.Warm, 0.45f);
            var nav = f.navigation; nav.mode = Navigation.Mode.None; f.navigation = nav;
            return f;
        }
    }
}
