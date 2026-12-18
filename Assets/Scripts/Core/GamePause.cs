// [UI/UX course] Real pause for SOLO play: Time.timeScale = 0 + AudioListener.pause while the pause menu is open.
// Only IslandUIController calls Set(); in online multiplayer it is never set (the world can't freeze for everyone).
// Netcode's ServerTime runs on unscaled time, so server systems whose timers are ServerTime deadlines (night clock, results
// auto-continue, faint revive, rogue wave, SOS, telegrams, flares) add FrozenDelta to their deadlines every frame while paused.
// Safety: restored on scene change and on domain/play-mode reset, so the main menu can never stay frozen.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fener.Core
{
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }
        public static event Action<bool> OnChanged;

        /// <summary>Seconds of real time to push server deadlines forward this frame (0 when not paused).</summary>
        public static float FrozenDelta => IsPaused ? Time.unscaledDeltaTime : 0f;

        public static void Set(bool on)
        {
            if (on == IsPaused) return;
            IsPaused = on;
            Time.timeScale = on ? 0f : 1f;
            AudioListener.pause = on;
            OnChanged?.Invoke(on);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsPaused = false; OnChanged = null;
            Time.timeScale = 1f; AudioListener.pause = false;
            SceneManager.activeSceneChanged -= HandleSceneChanged;
            SceneManager.activeSceneChanged += HandleSceneChanged;
        }

        static void HandleSceneChanged(Scene a, Scene b) => Set(false);
    }
}
