// [UI/UX course] Uniformly scales a stretched content container down when its parent is narrower than designWidth
// (e.g. the night report + vote board side by side need ~1800 reference px; on 4:3 the canvas is only ~1660 wide).
// Never scales up. Ticks on unscaled UI time (UIWidget), so it also works while the game is paused and in previews.
using UnityEngine;

namespace Fener.UI
{
    [DisallowMultipleComponent]
    public class FitToParentWidth : UIWidget
    {
        [Tooltip("Width (reference px) the content needs at scale 1")] public float designWidth = 1800f;
        [Tooltip("Height (reference px) the content needs at scale 1 (0 = ignore)")] public float designHeight = 0f;

        void OnEnable() { Apply(); }
        void OnRectTransformDimensionsChange() { Apply(); }
        protected override void Step(float dt) { Apply(); }

        void Apply()
        {
            var p = transform.parent as RectTransform;
            if (p == null) return;
            var r = p.rect;
            float s = 1f;
            if (designWidth > 0f && r.width > 1f) s = Mathf.Min(s, r.width / designWidth);
            if (designHeight > 0f && r.height > 1f) s = Mathf.Min(s, r.height / designHeight);
            var cur = transform.localScale;
            if (Mathf.Abs(cur.x - s) > 1e-4f || Mathf.Abs(cur.y - s) > 1e-4f) transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
