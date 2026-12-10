// Split from HudWorldViews.cs (one type per file). World → HUD-local projection used by the world-anchored HUD views.
using UnityEngine;

namespace Fener.UI
{
    public delegate bool ProjectFn(Vector3 world, out Vector2 local, out bool behind);
}
