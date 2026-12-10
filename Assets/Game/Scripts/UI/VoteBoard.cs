// Mantar pano: başarılı geceden sonra yarın gecenin 3 koşul ilanı (değiştirici). Tıkla → oy; oy sayıları; kaptan zorla seçebilir.
using System;
using Fener.Gameplay;
using Fener.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class VoteNotice
    {
        public RectTransform root;
        public Button voteButton;
        public Text title;
        public Text description;
        public Text votes;
        public Image mineCircle;
        public Text mineText;
        public Button hostButton;
        public Text hostText;
        public RectTransform hostStamp;
        [NonSerialized] public float lift, hover;
    }

    public class VoteBoard : UIWidget
    {
        public PaperPanel panel;
        public VoteNotice[] notices;
        public Text lead;

        public bool demo;
        public ModifierType[] demoOffers = { ModifierType.ThickFog, ModifierType.LowGravity, ModifierType.Moonlight };
        public int[] demoVotes = { 2, 1, 0 };
        public int demoMine = 0, demoHostPick = -1;
        public bool demoIsHost = true;

        protected override void OnInit()
        {
            if (notices == null) return;
            for (int i = 0; i < notices.Length; i++)
            {
                int idx = i; var n = notices[i];
                if (n.voteButton != null)
                {
                    n.voteButton.transition = Selectable.Transition.None;
                    n.voteButton.onClick.AddListener(() =>
                    {
                        UISound.Click();
                        if (demo) { demoMine = idx; return; }
                        var ms = ModifierSystem.Instance; if (ms != null) ms.RequestVote(idx);
                    });
                    var trig = n.voteButton.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                    var en = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
                    en.callback.AddListener(_ => { n.hover = 1f; UISound.Hover(); });
                    var ex = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit };
                    ex.callback.AddListener(_ => n.hover = 0f);
                    trig.triggers.Add(en); trig.triggers.Add(ex);
                }
                if (n.hostButton != null) n.hostButton.onClick.AddListener(() =>
                {
                    UISound.Click();
                    if (demo) { demoHostPick = demoHostPick == idx ? -1 : idx; return; }
                    var ms = ModifierSystem.Instance; if (ms != null) ms.RequestHostPick(ms.HostPick == idx ? -1 : idx);
                });
            }
        }

        public bool HasOffer
        {
            get
            {
                if (demo) return true;
                var ms = ModifierSystem.Instance;
                return ms != null && ms.IsSpawned && ms.HasOffer;
            }
        }

        protected override void Step(float dt)
        {
            if (notices == null) return;
            var ms = ModifierSystem.Instance;
            bool live = !demo && ms != null && ms.IsSpawned && ms.HasOffer;
            if (!demo && !live) return;
            ulong me = PlayerController.Local != null ? PlayerController.Local.OwnerClientId : ulong.MaxValue;
            int mine = demo ? demoMine : ms.GetVoteOf(me);
            int hostPick = demo ? demoHostPick : ms.HostPick;
            bool isHost = demo ? demoIsHost : (ms.IsServer);
            int leading = -1, best = -1;
            for (int i = 0; i < notices.Length; i++) { int v = demo ? demoVotes[i] + (mine == i ? 0 : 0) : ms.GetVotes(i); if (v > best) { best = v; leading = i; } }
            if (hostPick >= 0) leading = hostPick;
            for (int i = 0; i < notices.Length; i++)
            {
                var n = notices[i]; if (n == null || n.root == null) continue;
                var m = demo ? demoOffers[i] : ms.GetOffer(i);
                int votes = demo ? demoVotes[i] : ms.GetVotes(i);
                if (n.title != null) n.title.text = ModifierCatalog.Name(m);
                if (n.description != null) n.description.text = ModifierCatalog.Description(m);
                if (n.votes != null) { n.votes.text = UIStrings.F(UIStrings.VoteVotes, votes) + "  " + Tally(votes); n.votes.color = votes > 0 ? UIColors.Ink : UIColors.InkFaded; }
                if (n.mineCircle != null) UIUtil.SetActive(n.mineCircle, mine == i);
                if (n.mineText != null) UIUtil.SetActive(n.mineText, mine == i);
                if (n.hostButton != null) UIUtil.SetActive(n.hostButton, isHost && hostPick != i);
                if (n.hostStamp != null) UIUtil.SetActive(n.hostStamp, hostPick == i);
                n.lift = Mathf.MoveTowards(n.lift, (i == leading ? 10f : 0f) + n.hover * 6f, dt * 80f);
                float baseRot = UIUtil.Rand(i * 31 + 7, -3.5f, 3.5f);
                n.root.localRotation = Quaternion.Euler(0, 0, baseRot + n.hover * 1.2f);
                float sc = 1f + (i == leading ? 0.03f : 0f) + n.hover * 0.02f;
                n.root.localScale = new Vector3(sc, sc, 1f);
                var p = n.root.anchoredPosition; n.root.anchoredPosition = new Vector2(p.x, n.lift);
            }
        }

        static string Tally(int v)
        {
            if (v <= 0) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < v && i < 8; i++) sb.Append(i % 5 == 4 ? "/ " : "|");
            return sb.ToString();
        }
    }
}
