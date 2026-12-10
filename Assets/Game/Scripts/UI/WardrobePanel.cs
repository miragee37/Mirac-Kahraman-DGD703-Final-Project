// Bekçi Dolabı: kimlik kartı (canlı 3B fotoğraf), takma ad, 8 tulum rengi (boya lekesi), 8 şapka (kilitliler "MÜHÜRLÜ" + nasıl açılır ipucu).
// Değişiklikler yerel profile kaydedilir; oyundaysa sunucuya da gönderilir.
using System;
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class SwatchButton
    {
        public Button button;
        public Image paint;
        public Image ring;
    }

    [Serializable]
    public class HatButton
    {
        public Button button;
        public Image icon;
        public Image ring;
        public RectTransform lockStamp;
        [NonSerialized] public bool hovered;
    }

    public class WardrobePanel : UIScreen
    {
        public WardrobePreview preview;
        public InputField nickname;
        public Text cardName;
        public Text cardColor;
        public Text cardHat;
        public SwatchButton[] swatches;
        [Tooltip("İlki şapkasız (-1), sonra 0..7")] public HatButton[] hats;
        public Text hatHint;
        public BrassButton closeButton;
        public UISkin skin;

        int m_Hover = -99;

        protected override void OnInit()
        {
            if (closeButton != null) closeButton.AddListener(Close);
            if (nickname != null)
            {
                nickname.characterLimit = LocalProfile.MaxNicknameLength;
                nickname.onValueChanged.AddListener(_ => UISound.Type());
                nickname.onEndEdit.AddListener(v => { LocalProfile.Current.SetNickname(v); nickname.SetTextWithoutNotify(LocalProfile.Current.nickname); Refresh(); });
            }
            if (swatches != null) for (int i = 0; i < swatches.Length; i++)
                {
                    int idx = i; var s = swatches[i];
                    if (s.button == null) continue;
                    s.button.transition = Selectable.Transition.None;
                    s.button.onClick.AddListener(() => { UISound.Click(); LocalProfile.Current.SetColor(idx); PushToNetwork(); Refresh(); });
                    AddHover(s.button.gameObject, () => UISound.Hover(), null);
                }
            if (hats != null) for (int i = 0; i < hats.Length; i++)
                {
                    int hatIndex = i - 1; var h = hats[i]; int bi = i;
                    if (h.button == null) continue;
                    h.button.transition = Selectable.Transition.None;
                    h.button.onClick.AddListener(() =>
                    {
                        var p = LocalProfile.Current;
                        if (!p.IsHatUnlocked(hatIndex)) { UISound.Play("ui_click"); m_Hover = hatIndex; return; }
                        UISound.Click(); p.SetHat(hatIndex); PushToNetwork(); Refresh();
                    });
                    AddHover(h.button.gameObject, () => { UISound.Hover(); m_Hover = hatIndex; h.hovered = true; }, () => { h.hovered = false; if (m_Hover == hatIndex) m_Hover = -99; });
                }
        }

        static void AddHover(GameObject go, Action enter, Action exit)
        {
            var t = go.GetComponent<EventTrigger>() ?? go.AddComponent<EventTrigger>();
            var en = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter }; en.callback.AddListener(_ => enter?.Invoke()); t.triggers.Add(en);
            var ex = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit }; ex.callback.AddListener(_ => exit?.Invoke()); t.triggers.Add(ex);
        }

        static void PushToNetwork()
        {
            var lp = PlayerController.Local;
            var p = LocalProfile.Current;
            if (lp != null && lp.IsSpawned) lp.RequestCosmetics(p.colorIndex, p.hatIndex);
        }

        protected override void OnOpened()
        {
            if (preview != null) { preview.Build(); preview.SetActiveRendering(true); }
            if (nickname != null) nickname.SetTextWithoutNotify(LocalProfile.Current.nickname);
            Refresh();
        }

        protected override void OnClosedInternal() { if (preview != null) preview.SetActiveRendering(false); }

        public void Refresh()
        {
            EnsureInit();
            var p = LocalProfile.Current;
            if (cardName != null) cardName.text = p.EffectiveNickname;
            if (cardColor != null) cardColor.text = PlayerCosmetics.ColorNames[Mathf.Clamp(p.colorIndex, 0, 7)];
            if (cardHat != null) cardHat.text = p.hatIndex < 0 ? UIStrings.WardrobeNoHat : Achievements.HatName(p.hatIndex);
            if (swatches != null) for (int i = 0; i < swatches.Length; i++)
                {
                    var s = swatches[i];
                    if (s.paint != null) s.paint.color = PlayerCosmetics.GetColor(i);
                    if (s.ring != null) UIUtil.SetActive(s.ring, i == p.colorIndex);
                }
            var sk = skin != null ? skin : UISkin.Current;
            if (hats != null) for (int i = 0; i < hats.Length; i++)
                {
                    var h = hats[i]; int hatIndex = i - 1;
                    bool unlocked = p.IsHatUnlocked(hatIndex);
                    if (h.icon != null && hatIndex >= 0 && sk != null) { h.icon.sprite = sk.Hat(hatIndex); h.icon.enabled = h.icon.sprite != null; }
                    if (h.icon != null) h.icon.color = unlocked ? Color.white : new Color(0.35f, 0.33f, 0.3f, 0.55f);
                    if (h.ring != null) UIUtil.SetActive(h.ring, hatIndex == p.hatIndex);
                    if (h.lockStamp != null) UIUtil.SetActive(h.lockStamp, !unlocked);
                }
            if (preview != null) preview.SetLook(p.colorIndex, p.hatIndex);
        }

        protected override void Step(float dt)
        {
            if (hatHint == null) return;
            var p = LocalProfile.Current;
            int show = m_Hover;
            if (show == -99) { hatHint.text = UIStrings.WardrobeRotate; hatHint.color = UIColors.InkFaded; return; }
            string name = show < 0 ? UIStrings.WardrobeNoHat : Achievements.HatName(show);
            if (show >= 0 && !p.IsHatUnlocked(show))
            {
                hatHint.text = name + " — " + UIStrings.WardrobeLocked.ToLower(UIStrings.TR) + ": " + UIStrings.HatUnlockHints[Mathf.Clamp(show, 0, 7)];
                hatHint.color = UIColors.StampRed;
            }
            else { hatHint.text = name; hatHint.color = UIColors.Ink; }
        }

        /// <summary>Önizleme: imleç bir şapkanın üstündeymiş gibi.</summary>
        public void DemoHover(int hatIndex) { m_Hover = hatIndex; }
    }
}
