// Tedarik kataloğu (Dükkân Panosu [E]): yükseltmeler, fiyat (akçe), alındı damgası, takım kasası; satın alma sonucu geri bildirimi.
// [M3 UI] Kâğıt dizin sekmeleri: "Yükseltmeler" | "Kurulumlar" (| "Kurulumlar 2" …). Kurulum sayfası UIBuilder'da 4 sıra × 2 yuva;
// sıralar "aklı başında ↔ deli işi" çiftleri (PairRows), bilinmeyen yeni kurulumlar sona ikişer eklenir, sığmayan sonraki sekmeye geçer.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class ShopCard
    {
        public RectTransform root;
        public Image icon;
        public Text title;
        public Text description;
        public Text price;
        public BrassButton buyButton;
        public RectTransform ownedStamp;
        public Text reason;
        [NonSerialized] public float stampT = -1f;
        [NonSerialized] public UpgradeType upgrade;
        [NonSerialized] public float punchT = -1f; // [v0.15.2 JUICE] satın alınca kart zıplar
        [NonSerialized] public Vector3 baseScale; [NonSerialized] public bool baseSet;
    }

    /// <summary>[GDD 2b] Kurulum bloğu: ikon, ad, açıklama, "x/y takılı", çift etiketi, parça satırları, KURULDU damgası.</summary>
    [Serializable]
    public class KitRow
    {
        public string id;
        public RectTransform root;
        public Image icon;
        public Text title;
        public Text description;
        public Text tag;
        public Text parts;
        public RectTransform builtStamp;
        [Tooltip("[DEMO VİTRİNİ] Demoda kilitli kurulum: Ismarla sütununun yerinde kırmızı TAM SÜRÜMDE damgası")] public RectTransform fullStamp;
        public PartRow[] partRows;
        [NonSerialized] public float stampT = -1f;
    }

    /// <summary>[GDD 2b] Tek parça satırı: ad, "sahip/gerekli", fiyat, Ismarla (ya da kısa engel sebebi).</summary>
    [Serializable]
    public class PartRow
    {
        public StationPart part;
        public RectTransform root;
        public Text name;
        public Text count;
        public Text price;
        public BrassButton buyButton;
        public Text reason;
        [Tooltip("Önizleme: sahip olunan (takılı + bekleyen)")] public int demoOwned;
        [NonSerialized] public float punchT = -1f; // [v0.15.2 JUICE] ısmarlayınca satır zıplar
        [NonSerialized] public Vector3 baseScale; [NonSerialized] public bool baseSet;
    }

    /// <summary>[M3 UI] Kâğıt dizin sekmesi.</summary>
    [Serializable]
    public class ShopTab
    {
        public Button button;
        public Image tabImage;
        public Text label;
    }

    public class ShopScreen : UIScreen
    {
        public ShopCard[] cards;
        [Tooltip("[M3 UI] Sekmeler: 0 = yükseltmeler, 1.. = kurulum sayfaları")] public ShopTab[] tabs;
        public RectTransform upgradesPage, installsPage;
        [Tooltip("[M3 UI] Kurulum yuvaları (sıra × 2 sütun)")] public KitRow[] kits;
        [Tooltip("Önizleme: kurulu kurulumlar (bit = yuva sırası)")] public int demoKitBuiltMask;
        public Text moneyText;
        public Text feedback;
        public BrassButton closeButton;
        public UISkin skin;

        Shop m_Shop;
        float m_FeedbackTimer, m_Shake;
        public bool demo;
        public int demoMoney = 340;
        public int demoOwnedMask;

        /// <summary>Çift sıraları: sol = aklı başında, sağ = deli işi (null = tek başına). M4 kurulumları buraya çift olarak eklenmeli.</summary>
        static readonly string[][] PairRows =
        {
            new[] { StationCatalog.Pipeline, StationCatalog.Catapult },
            new[] { StationCatalog.Crane, StationCatalog.Zipline },
            new[] { StationCatalog.AutoHorn, StationCatalog.GullHorn },
            new[] { StationCatalog.Generator, StationCatalog.FlareRamp }, // [M4 UI]
            new[] { StationCatalog.Rail, StationCatalog.Sled },
            new[] { StationCatalog.Oiler, null },
        };

        [Tooltip("[DEMO VİTRİNİ] Önizleme: boru hattı + mancınık dışındakiler TAM SÜRÜMDE damgalı")] public bool previewDemoLock;

        bool Locked(string id) => demo ? previewDemoLock && id != StationCatalog.Pipeline && id != StationCatalog.Catapult : StationCatalog.DemoLocked(id);

        int m_Tab;
        readonly List<string[]> m_Rows = new List<string[]>();
        readonly List<bool> m_RowPaired = new List<bool>();
        int m_LayoutFor = -1, m_AppliedPage = -1;

        protected override void OnInit()
        {
            if (closeButton != null) closeButton.AddListener(Close);
            if (cards != null)
                for (int i = 0; i < cards.Length; i++)
                {
                    var c = cards[i];
                    c.upgrade = (UpgradeType)i;
                    if (c.buyButton != null) c.buyButton.AddListener(() => Buy(c));
                }
            GameplayEvents.OnPurchaseResult += HandleResult;
            if (kits != null)
                foreach (var k in kits)
                    if (k != null && k.partRows != null)
                        foreach (var pr in k.partRows) { var kk = k; var pp = pr; if (pp != null && pp.buyButton != null) pp.buyButton.AddListener(() => BuyPart(kk, pp)); }
            StationManager.OnPartPurchaseResult += HandlePartResult;
            if (tabs != null)
                for (int i = 0; i < tabs.Length; i++) { int idx = i; if (tabs[i] != null && tabs[i].button != null) tabs[i].button.onClick.AddListener(() => { if (Application.isPlaying) UISound.Paper(); SelectTab(idx); }); }
            SelectTab(m_Tab);
        }

        protected override void OnDestroy() { base.OnDestroy(); GameplayEvents.OnPurchaseResult -= HandleResult; StationManager.OnPartPurchaseResult -= HandlePartResult; }

        // ---------------------------------------------------------------- [M3 UI] sekmeler
        int RowsPerPage => kits != null ? Mathf.Max(1, kits.Length / 2) : 1;
        int InstallPages => Mathf.Max(1, (m_Rows.Count + RowsPerPage - 1) / RowsPerPage);

        public void SelectTab(int i)
        {
            EnsureInit();
            int max = 1 + InstallPages - 1;
            m_Tab = Mathf.Clamp(i, 0, Mathf.Min(max, tabs != null ? tabs.Length - 1 : 0));
            if (upgradesPage != null) UIUtil.SetActive(upgradesPage, m_Tab == 0);
            if (installsPage != null) UIUtil.SetActive(installsPage, m_Tab > 0);
            m_AppliedPage = -1;
            RefreshTabs();
        }

        void RefreshTabs()
        {
            if (tabs == null) return;
            int pages = InstallPages;
            for (int k = 0; k < tabs.Length; k++)
            {
                var t = tabs[k]; if (t == null) continue;
                bool shown = k == 0 || k - 1 < pages;
                if (t.button != null) UIUtil.SetActive(t.button, shown);
                bool on = k == m_Tab;
                if (t.tabImage != null)
                {
                    t.tabImage.color = on ? Color.white : new Color(0.84f, 0.79f, 0.68f, 1f);
                    t.tabImage.rectTransform.anchoredPosition = new Vector2(t.tabImage.rectTransform.anchoredPosition.x, on ? 6f : 0f);
                }
                if (t.label != null)
                {
                    t.label.color = on ? UIColors.Ink : UIColors.InkFaded;
                    string s = k == 0 ? Loc.T("st.shop.tabUpgrades") : (pages > 1 ? Loc.F("st.shop.tabInstallsN", k) : Loc.T("st.shop.tabInstalls"));
                    t.label.text = UIStrings.Upper(s);
                }
            }
        }

        /// <summary>Kurulum id'lerinden çift sıraları kurar (önizlemede tüm katalog).</summary>
        void EnsureLayout(StationManager sm)
        {
            var ids = new List<string>();
            if (demo || sm == null || !sm.IsSpawned) { foreach (var r in PairRows) foreach (var id in r) if (id != null) ids.Add(id); }
            else foreach (var inst in sm.Installations) if (inst != null) ids.Add(inst.Id);
            int sig = ids.Count * 31 + (demo ? 1 : 0);
            if (sig == m_LayoutFor) return;
            m_LayoutFor = sig; m_AppliedPage = -1;
            m_Rows.Clear(); m_RowPaired.Clear();
            var left = new List<string>(ids);
            foreach (var r in PairRows)
            {
                string a = r[0] != null && left.Contains(r[0]) ? r[0] : null, b = r.Length > 1 && r[1] != null && left.Contains(r[1]) ? r[1] : null;
                if (a == null && b == null) continue;
                left.Remove(a); left.Remove(b);
                m_Rows.Add(a != null ? new[] { a, b } : new[] { b, null });
                m_RowPaired.Add(a != null && b != null);
            }
            for (int i = 0; i < left.Count; i += 2) { m_Rows.Add(new[] { left[i], i + 1 < left.Count ? left[i + 1] : null }); m_RowPaired.Add(false); }
            RefreshTabs();
        }

        static List<StationPart> DemoTypes(string id)
        {
            switch (id)
            {
                case StationCatalog.Pipeline: return new List<StationPart> { StationPart.PipeShort, StationPart.PipeLong };
                case StationCatalog.Catapult: return new List<StationPart> { StationPart.CatapultFrame, StationPart.CatapultArm, StationPart.CatchNet };
                case StationCatalog.Crane: return new List<StationPart> { StationPart.CraneMast, StationPart.CraneBoom, StationPart.CraneWinch };
                case StationCatalog.Zipline: return new List<StationPart> { StationPart.ZipPosts, StationPart.ZipCable, StationPart.SlingBand };
                case StationCatalog.AutoHorn: return new List<StationPart> { StationPart.HornClockwork, StationPart.HornBellows };
                case StationCatalog.GullHorn: return new List<StationPart> { StationPart.GullHut, StationPart.GullHorn };
                case StationCatalog.Oiler: return new List<StationPart> { StationPart.OilerTank, StationPart.OilerPipe };
                case StationCatalog.Generator: return new List<StationPart> { StationPart.Generator, StationPart.CableReel, StationPart.LampHead }; // [M4 UI]
                case StationCatalog.FlareRamp: return new List<StationPart> { StationPart.FlareRack, StationPart.FlareTubes, StationPart.FlareCrate };
                case StationCatalog.Rail: return new List<StationPart> { StationPart.RailSection, StationPart.BufferStop };
                case StationCatalog.Sled: return new List<StationPart> { StationPart.SledRunners, StationPart.GreaseBucket };
            }
            return new List<StationPart>();
        }
        static int DemoNeeded(StationPart p) => p == StationPart.PipeShort ? 3 : p == StationPart.PipeLong ? 2 : p == StationPart.RailSection ? 5 : p == StationPart.CableReel || p == StationPart.LampHead ? 3 : 1;

        void ApplyInstallPage(StationManager sm)
        {
            int page = m_Tab - 1;
            if (page == m_AppliedPage || kits == null) return;
            m_AppliedPage = page;
            int rpp = RowsPerPage;
            for (int s = 0; s < kits.Length; s++)
            {
                var k = kits[s];
                if (k == null || k.root == null) continue;
                int row = page * rpp + s / 2, col = s % 2;
                string id = row < m_Rows.Count ? m_Rows[row][col] : null;
                Installation inst = id != null && !demo && sm != null ? sm.Get(id) : null;
                var types = id == null ? null : (inst != null ? inst.PartTypes : DemoTypes(id));
                bool on = id != null && types != null;
                UIUtil.SetActive(k.root, on);
                if (!on) continue;
                if (k.id != id) k.stampT = -1f;
                k.id = id;
                if (k.tag != null)
                {
                    bool paired = row < m_RowPaired.Count && m_RowPaired[row];
                    k.tag.text = paired ? Loc.T(col == 0 ? "st.shop.tag.sane" : "st.shop.tag.mad") : "";
                }
                if (k.partRows != null)
                {
                    if (types.Count > k.partRows.Length) Debug.LogWarning("[FENER] Dükkân: " + id + " " + types.Count + " parça türü, yuvada " + k.partRows.Length + " satır var.");
                    for (int j = 0; j < k.partRows.Length; j++)
                    {
                        var pr = k.partRows[j];
                        if (pr == null || pr.root == null) continue;
                        bool has = j < types.Count;
                        UIUtil.SetActive(pr.root, has);
                        if (has) pr.part = types[j];
                    }
                }
            }
        }

        // ---------------------------------------------------------------- [GDD 2b] kurulum parçaları
        void BuyPart(KitRow k, PartRow p)
        {
            if (demo) { p.demoOwned++; demoMoney -= StationCatalog.PartPrice(p.part); HandlePartResult(k.id, p.part, true, Loc.F("st.shop.boughtSelf", StationCatalog.PartName(p.part))); return; }
            var sm = StationManager.Instance;
            if (sm != null) sm.RequestBuyPart(k.id, p.part);
        }

        void HandlePartResult(string id, StationPart part, bool ok, string msg)
        {
            if (feedback != null) { feedback.text = msg; feedback.color = ok ? UIColors.GoodInk : UIColors.StampRed; }
            m_FeedbackTimer = ok ? 4f : 3f;
            if (!ok) m_Shake = 1f;
            else if (Application.isPlaying) UISound.Stamp();
            if (ok)
            {
                m_FeedbackPop = 0f;
                if (kits != null)
                    foreach (var k in kits)
                        if (k != null && k.id == id && k.partRows != null)
                            foreach (var p in k.partRows) if (p != null && p.part == part) p.punchT = 0f;
            }
        }

        // ---------------------------------------------------------------- [v0.15.2 JUICE] kasa sayarak azalır + "-120" pop'u, satın alınan kart/satır zıplar
        float m_ShownMoney = -1f; int m_MoneyInt = int.MinValue, m_MoneyPrev = int.MinValue;
        Text m_MoneyDelta; float m_MoneyDeltaT = -1f; Vector2 m_MoneyDeltaBase; Vector3 m_MoneyScale = Vector3.one; bool m_MoneyScaleSet; float m_MoneyPunch;
        float m_FeedbackPop = -1f;

        void StepMoney(float dt, int money)
        {
            if (moneyText == null) return;
            if (!m_MoneyScaleSet) { m_MoneyScaleSet = true; m_MoneyScale = moneyText.rectTransform.localScale; }
            bool live = Application.isPlaying && IsOpen;
            if (m_ShownMoney < 0f || !live) { m_ShownMoney = money; m_MoneyPrev = money; }
            if (money != m_MoneyPrev)
            {
                int d = money - m_MoneyPrev; m_MoneyPrev = money;
                m_MoneyPunch = 1f;
                if (m_MoneyDelta == null)
                {
                    m_MoneyDelta = Instantiate(moneyText, moneyText.transform.parent);
                    m_MoneyDelta.name = "MoneyDelta"; m_MoneyDelta.raycastTarget = false;
                    m_MoneyDelta.horizontalOverflow = HorizontalWrapMode.Overflow;
                    m_MoneyDeltaBase = moneyText.rectTransform.anchoredPosition + new Vector2(0f, -moneyText.rectTransform.rect.height * 0.8f - 4f);
                }
                m_MoneyDelta.text = (d > 0 ? "+" : "") + UIStrings.Akce(d);
                m_MoneyDelta.color = d > 0 ? UIColors.GoodInk : UIColors.StampRed;
                m_MoneyDeltaT = 0f; UIUtil.SetActive(m_MoneyDelta, true);
            }
            float diff = money - m_ShownMoney;
            m_ShownMoney = Mathf.MoveTowards(m_ShownMoney, money, Mathf.Max(Mathf.Abs(diff) * 5f, 30f) * dt);
            int shown = Mathf.RoundToInt(m_ShownMoney);
            if (shown != m_MoneyInt || !live) { m_MoneyInt = shown; moneyText.text = UIStrings.Akce(shown); }
            m_MoneyPunch = Mathf.MoveTowards(m_MoneyPunch, 0f, dt * 3f);
            float s = 1f + UIUtil.EaseOutCubic(m_MoneyPunch) * 0.14f;
            moneyText.rectTransform.localScale = m_MoneyScale * s;
            if (m_MoneyDelta != null)
            {
                if (m_MoneyDeltaT < 0f) UIUtil.SetActive(m_MoneyDelta, false);
                else
                {
                    m_MoneyDeltaT += dt;
                    float u = Mathf.Clamp01(m_MoneyDeltaT / 1.3f);
                    m_MoneyDelta.rectTransform.anchoredPosition = m_MoneyDeltaBase + new Vector2(0f, -UIUtil.EaseOutCubic(u) * 22f);
                    float pop = m_MoneyDeltaT < 0.25f ? Mathf.LerpUnclamped(0.4f, 1f, UIUtil.EaseOutBack(m_MoneyDeltaT / 0.25f, 3f)) : 1f;
                    m_MoneyDelta.rectTransform.localScale = m_MoneyScale * pop;
                    UIUtil.SetAlpha(m_MoneyDelta, u < 0.6f ? 1f : 1f - (u - 0.6f) / 0.4f);
                    if (u >= 1f) { m_MoneyDeltaT = -1f; UIUtil.SetActive(m_MoneyDelta, false); }
                }
            }
        }

        /// <summary>Kart/satır "zıplama" ölçeği (t sn; 0.5 sn sonra -1 = bitti).</summary>
        static float PunchScale(ref float t, float dt)
        {
            if (t < 0f) return 1f;
            t += dt;
            if (t > 0.5f) { t = -1f; return 1f; }
            return 1f + 0.07f * Mathf.Exp(-7f * t) * Mathf.Sin(t * 24f + 0.6f) / 0.56f;
        }

        void StepKits(float dt, int money)
        {
            if (kits == null) return;
            var s = skin != null ? skin : UISkin.Current;
            var sm = StationManager.Instance;
            EnsureLayout(sm);
            if (m_Tab > InstallPages) SelectTab(InstallPages);
            if (m_Tab == 0) return;
            ApplyInstallPage(sm);
            for (int i = 0; i < kits.Length; i++)
            {
                var k = kits[i];
                if (k == null || k.root == null || !k.root.gameObject.activeSelf) continue;
                var inst = !demo && sm != null ? sm.Get(k.id) : null;
                bool built = demo ? (demoKitBuiltMask & (1 << i)) != 0 : (inst != null && inst.IsComplete);
                bool locked = !built && Locked(k.id); // [DEMO VİTRİNİ]
                if (k.fullStamp != null) UIUtil.SetActive(k.fullStamp, locked);
                if (k.title != null) k.title.text = StationCatalog.Name(k.id);
                if (k.description != null) { string dk = "st.desc." + k.id; k.description.text = Loc.Has(dk) ? Loc.T(dk) : ""; }
                if (k.icon != null && s != null) { var sp = s.Kit(k.id); k.icon.sprite = sp; k.icon.enabled = sp != null; }
                if (k.parts != null)
                {
                    int total = 0, have = 0;
                    if (inst != null) { total = inst.Total; have = inst.InstalledCount; }
                    else if (demo) foreach (var p in DemoTypes(k.id)) { total += DemoNeeded(p); }
                    if (inst == null) have = built ? total : 0;
                    k.parts.text = Loc.F("st.shop.fitted", have, total);
                    k.parts.color = built ? UIColors.GoodInk : UIColors.InkFaded;
                }
                if (k.partRows != null)
                    foreach (var p in k.partRows)
                    {
                        if (p == null || p.root == null || !p.root.gameObject.activeSelf) continue;
                        if (p.punchT >= 0f) { if (!p.baseSet) { p.baseSet = true; p.baseScale = p.root.localScale; } p.root.localScale = p.baseScale * PunchScale(ref p.punchT, dt); }
                        int price = StationCatalog.PartPrice(p.part);
                        int need, owned; StationManager.PartBlock blk;
                        if (demo)
                        {
                            need = DemoNeeded(p.part); owned = built ? need : Mathf.Min(need, p.demoOwned);
                            blk = built ? StationManager.PartBlock.Built : locked ? StationManager.PartBlock.FullOnly : owned >= need ? StationManager.PartBlock.Enough : money < price ? StationManager.PartBlock.NoMoney : StationManager.PartBlock.None;
                        }
                        else if (sm == null || inst == null) { need = 0; owned = 0; blk = StationManager.PartBlock.Closed; }
                        else { need = inst.NeededOf(p.part); owned = Mathf.Min(need, sm.OwnedOf(inst, p.part)); blk = sm.PartBlockOf(k.id, p.part, out _); }
                        bool can = blk == StationManager.PartBlock.None;
                        bool full = blk == StationManager.PartBlock.Built || blk == StationManager.PartBlock.Enough;
                        if (p.name != null) p.name.text = StationCatalog.PartName(p.part);
                        if (p.count != null) { p.count.text = owned + "/" + need; p.count.color = full ? UIColors.GoodInk : UIColors.InkFaded; }
                        if (p.price != null) { p.price.text = UIStrings.Akce(price); p.price.color = full || locked ? UIColors.InkFaded : (money >= price ? UIColors.Ink : UIColors.StampRed); }
                        // Ismarla yalnız alınabilirken; değilse aynı yerde kısa sebep (eksiği yok / kasa yetmez / yalnız kulübede)
                        if (p.buyButton != null) { UIUtil.SetActive(p.buyButton, can); p.buyButton.Interactable = can; }
                        if (p.reason != null)
                        {
                            string r = "";
                            switch (blk)
                            {
                                case StationManager.PartBlock.Enough: r = Loc.T("st.shop.r.enough"); break;
                                case StationManager.PartBlock.NoMoney: r = Loc.T("st.shop.r.money"); break;
                                case StationManager.PartBlock.HubOnly: r = Loc.T("st.shop.r.hub"); break;
                                case StationManager.PartBlock.Closed: r = Loc.T("shop.closed"); break;
                            }
                            p.reason.text = built || locked ? "" : r;
                            p.reason.color = blk == StationManager.PartBlock.Enough ? UIColors.InkFaded : UIColors.StampRed;
                        }
                    }
                if (k.builtStamp != null)
                {
                    // ilk kez kurulu görülünce: dükkân açıksa damga vurulur, değilse yerinde durur
                    if (!built) k.stampT = -1f;
                    else if (k.stampT < 0f) k.stampT = IsOpen && Application.isPlaying && !demo ? 0f : 1f;
                    UIUtil.SetActive(k.builtStamp, built);
                    if (built)
                    {
                        k.stampT = Mathf.Min(1f, k.stampT + dt * 3.5f);
                        float sc = Mathf.LerpUnclamped(2.4f, 1f, UIUtil.EaseOutBack(k.stampT, 2.4f));
                        k.builtStamp.localScale = new Vector3(sc, sc, 1f);
                    }
                }
            }
        }
        public void OpenFor(Shop s) { m_Shop = s; Open(); transform.SetAsLastSibling(); }

        void Buy(ShopCard c)
        {
            if (demo) { HandleResult(c.upgrade, true, ""); return; }
            if (m_Shop == null) m_Shop = Shop.Instance;
            if (m_Shop != null) m_Shop.RequestPurchase(c.upgrade);
        }

        void HandleResult(UpgradeType u, bool ok, string msg)
        {
            if (cards == null) return;
            if (ok)
            {
                foreach (var c in cards) if (c.upgrade == u) { c.stampT = 0f; c.punchT = 0f; UISound.Stamp(); }
                m_FeedbackPop = 0f;
                if (demo) demoOwnedMask |= 1 << (int)u;
            }
            else
            {
                if (feedback != null) { feedback.text = msg; feedback.color = UIColors.StampRed; }
                m_FeedbackTimer = 3f; m_Shake = 1f;
            }
        }

        int PriceOf(UpgradeType u) => m_Shop != null ? m_Shop.PriceOf(u) : UpgradeCatalog.DefaultPrice(u);
        bool Owned(UpgradeType u) => demo ? (demoOwnedMask & (1 << (int)u)) != 0 : (NightManager.Instance != null && NightManager.Instance.HasUpgrade(u));
        int Money => demo ? demoMoney : (NightManager.Instance != null ? NightManager.Instance.TeamMoney : 0);

        protected override void Step(float dt)
        {
            if (!IsOpen && (panel == null || panel.IsFullyHidden)) return;
            if (m_Shop == null && !demo) m_Shop = Shop.Instance;
            var s = skin != null ? skin : UISkin.Current;
            int money = Money;
            StepMoney(dt, money); // [v0.15.2 JUICE] (eskiden: moneyText.text = Akce(money) her kare)
            if (cards != null && m_Tab == 0)
                foreach (var c in cards)
                {
                    if (c == null || c.root == null) continue;
                    if (c.punchT >= 0f) { if (!c.baseSet) { c.baseSet = true; c.baseScale = c.root.localScale; } c.root.localScale = c.baseScale * PunchScale(ref c.punchT, dt); }
                    var u = c.upgrade;
                    if (c.title != null) c.title.text = UpgradeCatalog.Name(u);
                    if (c.description != null) c.description.text = UpgradeCatalog.Description(u);
                    if (c.icon != null && s != null) { var sp = s.Upgrade(u); c.icon.sprite = sp; c.icon.enabled = sp != null; }
                    int price = PriceOf(u);
                    bool owned = Owned(u);
                    string reason = "";
                    bool can = demo ? (!owned && money >= price) : (m_Shop != null && m_Shop.CanBuy(u, out reason));
                    if (demo && !can && !owned) reason = Loc.F("shop.noMoney", money, price);
                    if (c.price != null) { c.price.text = UIStrings.Akce(price); c.price.color = owned ? UIColors.InkFaded : (money >= price ? UIColors.Ink : UIColors.StampRed); }
                    if (c.buyButton != null) { UIUtil.SetActive(c.buyButton, !owned); c.buyButton.Interactable = can; }
                    if (c.reason != null) { c.reason.text = owned ? "" : (can ? "" : reason); }
                    if (c.ownedStamp != null)
                    {
                        UIUtil.SetActive(c.ownedStamp, owned || c.stampT >= 0f);
                        if (c.stampT >= 0f)
                        {
                            c.stampT = Mathf.Min(1f, c.stampT + dt * 3.5f);
                            float k = Mathf.LerpUnclamped(2.4f, 1f, UIUtil.EaseOutBack(c.stampT, 2.4f));
                            c.ownedStamp.localScale = new Vector3(k, k, 1f);
                            if (c.stampT >= 1f && owned) c.stampT = -1f;
                        }
                        else c.ownedStamp.localScale = Vector3.one;
                    }
                }
            StepKits(dt, money);
            m_FeedbackTimer -= dt;
            if (feedback != null)
            {
                if (m_FeedbackTimer <= 0f) { feedback.text = NightManager.Instance != null && NightManager.Instance.Phase != GamePhase.Hub && !demo ? UIStrings.ShopClosedNight : UIStrings.ShopFooter; feedback.color = UIColors.InkFaded; }
                m_Shake = Mathf.MoveTowards(m_Shake, 0f, dt * 3f);
                var rt = feedback.rectTransform;
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 50f) * m_Shake * 2f);
                // [v0.15.2 JUICE] başarılı alım: teşekkür satırı küçükten yaylanarak belirir
                if (m_FeedbackPop >= 0f)
                {
                    m_FeedbackPop += dt;
                    float ps = m_FeedbackPop < 0.35f ? Mathf.LerpUnclamped(0.6f, 1f, UIUtil.EaseOutBack(m_FeedbackPop / 0.35f, 3f)) : 1f;
                    rt.localScale = new Vector3(ps, ps, 1f);
                    if (m_FeedbackPop >= 0.35f) { m_FeedbackPop = -1f; rt.localScale = Vector3.one; }
                }
            }
        }
    }
}
