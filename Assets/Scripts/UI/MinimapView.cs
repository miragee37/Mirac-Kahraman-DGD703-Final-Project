// [UI/UX] Playtest fix (17 Dec): all three testers got lost on the island, so the HUD has a round minimap at the bottom-left.
// The map is a fixed, north-up chart of the whole island (UI_Map_Island.png, baked from the island shape by PlaytestFixSetup),
// drawn in the game's paper/ink style, so it stays readable at night (a live top-down camera would be almost black at night).
// Icons: local player arrow (rotated by where the player looks), lighthouse (slow DOTween pulse, clamped to the map edge),
// other keepers as coloured dots, delivery chest. The panel pops in with DOTween when a local player appears.
// Hidden when there is no local player (main menu, loading). F1 "hide interface", HUD scale and the "screens open" fade
// come for free because the panel lives under HUD/Main.
using System.Collections.Generic;
using DG.Tweening;
using Fener.Gameplay;
using Fener.Player;
using Fener.Visual;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [DisallowMultipleComponent]
    public class MinimapView : UIWidget
    {
        [Header("Parts")]
        [Tooltip("Frame + map + icons (scaled by the entrance tween)")] public RectTransform frame;
        [Tooltip("Map area; icons are placed inside it (pivot centre)")] public RectTransform mapArea;
        [Tooltip("Fades the whole minimap")] public CanvasGroup group;
        public RectTransform playerIcon;
        public RectTransform lighthouseIcon;
        [Tooltip("Glow behind the lighthouse icon (DOScale yoyo pulse)")] public RectTransform lighthousePulse;
        public RectTransform chestIcon;
        [Tooltip("Small dots for the other keepers")] public Image[] otherDots;

        [Header("World area shown by the map (metres)")]
        [Tooltip("World X/Z at the map centre")] public Vector2 worldCenter = new Vector2(0f, -6f);
        [Tooltip("World distance from the centre to the map edge")] public float worldRadius = 116f;
        [Tooltip("Icons stay this many px inside the round edge")] public float edgePadding = 14f;

        [Header("DOTween")]
        [Min(0.01f)] public float popDuration = 0.45f;
        [Range(0.3f, 1f)] public float popFromScale = 0.8f;
        [Min(0.1f)] public float pulseDuration = 0.9f;
        public float pulseScale = 1.35f;

        HudController m_Hud;
        bool m_Shown;
        Tween m_Pulse;
        readonly List<PlayerController> m_Others = new List<PlayerController>();

        protected override void OnInit()
        {
            m_Hud = GetComponentInParent<HudController>(true);
            SetShown(false, false);
        }

        void OnEnable() { StartPulse(); }

        void OnDisable()
        {
            if (m_Pulse != null && m_Pulse.IsActive()) m_Pulse.Kill();
            m_Pulse = null;
            if (lighthousePulse != null) lighthousePulse.localScale = Vector3.one;
        }

        void StartPulse()
        {
            if (!Application.isPlaying || lighthousePulse == null) return;
            if (m_Pulse != null && m_Pulse.IsActive()) return;
            lighthousePulse.localScale = Vector3.one;
            m_Pulse = lighthousePulse.DOScale(pulseScale, pulseDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Shows/hides the map. Showing plays the DOTween pop + fade (only in play mode).</summary>
        void SetShown(bool on, bool animate)
        {
            m_Shown = on;
            if (frame != null) frame.gameObject.SetActive(on);
            if (group == null) return;
            group.DOKill();
            if (frame != null) frame.DOKill();
            if (!on) { group.alpha = 0f; return; }
            if (animate && Application.isPlaying)
            {
                group.alpha = 0f;
                group.DOFade(1f, popDuration * 0.6f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
                if (frame != null)
                {
                    frame.localScale = Vector3.one * popFromScale;
                    frame.DOScale(1f, popDuration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
                }
                StartPulse();
            }
            else
            {
                group.alpha = 1f;
                if (frame != null) frame.localScale = Vector3.one;
            }
        }

        bool Demo => m_Hud != null && m_Hud.demoMode;

        protected override void Step(float dt)
        {
            var lp = PlayerController.Local;
            bool want = Demo || (lp != null && lp.IsSpawned);
            if (want != m_Shown) SetShown(want, want);
            if (!m_Shown || mapArea == null) return;

            // --- local player
            Vector3 pPos; float yaw;
            if (Demo) { pPos = IslandAnchors.Crossroads + new Vector3(4f, 0f, -14f); yaw = 20f; }
            else
            {
                pPos = lp.transform.position;
                Transform look = lp.Look != null && lp.Look.Camera != null ? lp.Look.Camera.transform : lp.transform;
                Vector3 f = look.forward; f.y = 0f;
                yaw = f.sqrMagnitude > 1e-4f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : lp.transform.eulerAngles.y;
            }
            Place(playerIcon, pPos);
            if (playerIcon != null) playerIcon.localRotation = Quaternion.Euler(0f, 0f, -yaw);

            // --- lighthouse (always shown; clamped to the edge if ever outside the map)
            Vector3 lh = Lighthouse.Instance != null ? Lighthouse.Instance.transform.position : IslandAnchors.LighthouseBase;
            Place(lighthouseIcon, lh);

            // --- delivery chest
            if (chestIcon != null)
            {
                bool has = Demo || DeliveryChest.Instance != null;
                UIUtil.SetActive(chestIcon, has);
                if (has) Place(chestIcon, DeliveryChest.Instance != null ? DeliveryChest.Instance.transform.position : IslandAnchors.DeliveryChestPos);
            }

            // --- other keepers
            if (otherDots != null)
            {
                m_Others.Clear();
                if (!Demo)
                    foreach (var p in PlayerController.All)
                        if (p != null && p != lp && p.IsSpawned) m_Others.Add(p);
                for (int i = 0; i < otherDots.Length; i++)
                {
                    var d = otherDots[i];
                    if (d == null) continue;
                    bool on = Demo ? i < 2 : i < m_Others.Count;
                    UIUtil.SetActive(d, on);
                    if (!on) continue;
                    if (Demo)
                    {
                        Place(d.rectTransform, i == 0 ? IslandAnchors.BarnDoor : IslandAnchors.LighthouseDoor + new Vector3(-6f, 0f, -10f));
                        d.color = PlayerCosmetics.GetColor(i == 0 ? 4 : 2);
                    }
                    else
                    {
                        var o = m_Others[i];
                        Place(d.rectTransform, o.transform.position);
                        d.color = o.IsGhost ? UIColors.A(UIColors.InkBlue, 0.6f) : PlayerCosmetics.GetColor(o.ColorIndex);
                    }
                }
            }
        }

        /// <summary>World position → map position, clamped inside the round edge.</summary>
        void Place(RectTransform icon, Vector3 world)
        {
            if (icon == null || mapArea == null) return;
            float r = Mathf.Min(mapArea.rect.width, mapArea.rect.height) * 0.5f;
            var v = new Vector2(world.x - worldCenter.x, world.z - worldCenter.y) / Mathf.Max(1f, worldRadius) * r;
            float max = Mathf.Max(0f, r - edgePadding);
            if (v.magnitude > max) v = v.normalized * max;
            icon.anchoredPosition = v;
        }
    }
}
