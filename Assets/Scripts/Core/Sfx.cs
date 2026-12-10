// Ses köprüsü: oyun kodu Fener.Audio'ya doğrudan bağımlı olmadan ses çalar.
// Fener.Audio.AudioManager açılışta PlayHandler / PlayNetHandler / PlayUIHandler'a kendini bağlar; bağlı değilse sessizce atlanır.
using System;
using UnityEngine;

namespace Fener.Core
{
    public static class Sfx
    {
        /// <summary>(id, konum, ses, perde) — yerel çalma.</summary>
        public static Action<string, Vector3, float, float> PlayHandler;
        /// <summary>(id, konum) — sunucudan çağrılırsa herkeste çalar.</summary>
        public static Action<string, Vector3> PlayNetHandler;
        /// <summary>(id) — 2D arayüz sesi.</summary>
        public static Action<string> PlayUIHandler;

        public static void Play(string id, Vector3 pos, float vol = 1f, float pitch = 1f)
        {
            if (string.IsNullOrEmpty(id) || PlayHandler == null) return;
            try { PlayHandler(id, pos, vol, pitch); }
            catch (Exception e) { Debug.LogWarning($"[FENER] Sfx.Play({id}) hata: {e.Message}"); }
        }

        /// <summary>Sunucudan çağrılırsa herkeste çalar (AudioManager.PlayNet). İstemciden çağrılırsa davranış AudioManager'a bağlıdır.</summary>
        public static void PlayNet(string id, Vector3 pos)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (PlayNetHandler == null) { Play(id, pos); return; }
            try { PlayNetHandler(id, pos); }
            catch (Exception e) { Debug.LogWarning($"[FENER] Sfx.PlayNet({id}) hata: {e.Message}"); }
        }

        public static void PlayUI(string id)
        {
            if (string.IsNullOrEmpty(id) || PlayUIHandler == null) return;
            try { PlayUIHandler(id); }
            catch (Exception e) { Debug.LogWarning($"[FENER] Sfx.PlayUI({id}) hata: {e.Message}"); }
        }

        // Ses kimlikleri (yazım hatalarına karşı sabitler)
        public const string FootstepSand = "footstep_sand", FootstepWood = "footstep_wood", FootstepStone = "footstep_stone";
        public const string Jump = "jump", Land = "land", Ragdoll = "ragdoll", Grab = "grab", Throw = "throw", Drop = "drop";
        public const string ImpactWood = "impact_wood", ImpactMetal = "impact_metal", ImpactGlass = "impact_glass", BreakGlass = "break_glass";
        public const string LanternClick = "lantern_click", FlareIgnite = "flare_ignite", FlareLoop = "flare_loop", WrenchHit = "wrench_hit", Slap = "slap";
        public const string GhostWhoosh = "ghost_whoosh", GhostBoo = "ghost_boo", GhostPush = "ghost_push", Ping = "ping", Revive = "revive", EmoteWave = "emote_wave";
        public const string UIClick = "ui_click", UIHover = "ui_hover", PlayerJoin = "player_join", PlayerLeave = "player_leave";
    }
}
