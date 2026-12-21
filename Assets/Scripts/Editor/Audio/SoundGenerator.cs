// Ses üretici: tüm tarifleri çalıştırır, son işlem (DC temizleme, normalize, limiter, döngü güvenliği) uygular,
// 16-bit 44.1 kHz .wav yazar, kalite kontrolü (tepe, RMS, DC, döngü tıkı) yapar, SfxLibrary'yi ve AudioManager prefab'ını kurar.
// Menü: Fener/Audio/...   Batch: -executeMethod Fener.EditorTools.AudioGen.SoundGenerator.GenerateAll / Verify
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Fener.Audio;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.AudioGen
{
    public static class SoundGenerator
    {
        public const string AudioRoot = "Assets/Audio";
        public const string LibraryPath = "Assets/Settings/Game/SfxLibrary.asset";
        public const string PrefabPath = "Assets/Prefabs/Audio/AudioManager.prefab";
        public const float CeilingDb = -1.5f;

        /// <summary>Clip file name for a sound id: the code keeps snake_case ids ("axe_thunk"), the .wav files are PascalCase
        /// ("AxeThunk1.wav", "UIClick.wav"). variation 0 = single clip, 1..n = numbered variation. Must match ProjectCleanup.</summary>
        public static string ClipFileName(string id, int variation)
        {
            var sb = new StringBuilder();
            foreach (var part in id.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part == "ui") { sb.Append("UI"); continue; }
                sb.Append(char.ToUpperInvariant(part[0])).Append(part.Substring(1));
            }
            if (variation > 0) sb.Append(variation);
            return sb.ToString();
        }

        public sealed class Def
        {
            public string id;
            public string folder = "SFX";
            public int variations = 1;
            public Func<int, Clip> build;
            public SoundCategory cat = SoundCategory.Sfx;
            public float volume = 0.8f, pitchRandom = 0.05f, spatial = 1f, minDist = 2f, maxDist = 40f;
            public bool loop;
            public int maxInstances = 6;
            public float drive = 1.15f;     // tek seferlik: limiter'a sürme (yüksek = daha yüksek algılanan ses)
            public float targetRmsDb = -20f; // döngüler: hedef RMS
        }

        // ------------------------------------------------------------------ definitions
        static Def S(string id, Func<Clip> f, float vol, float min = 2f, float max = 40f, float pr = 0.05f, float drive = 1.15f, int inst = 6) =>
            new Def { id = id, build = _ => f(), volume = vol, minDist = min, maxDist = max, pitchRandom = pr, drive = drive, maxInstances = inst };
        static Def SV(string id, int count, Func<int, Clip> f, float vol, float min, float max, float pr, int inst = 8) =>
            new Def { id = id, variations = count, build = f, volume = vol, minDist = min, maxDist = max, pitchRandom = pr, maxInstances = inst };
        static Def S2D(string id, Func<Clip> f, float vol, SoundCategory cat, string folder = "SFX/UI", float pr = 0.02f, float drive = 1.1f) =>
            new Def { id = id, build = _ => f(), volume = vol, cat = cat, folder = folder, spatial = 0f, pitchRandom = pr, drive = drive, maxInstances = 4 };
        static Def SL(string id, Func<Clip> f, float vol, float min, float max, float rms = -18f) =>
            new Def { id = id, build = _ => f(), volume = vol, minDist = min, maxDist = max, loop = true, targetRmsDb = rms, pitchRandom = 0.02f, maxInstances = 8 };
        static Def SLV(string id, int count, Func<int, Clip> f, float vol, float min, float max, float rms = -18f) =>
            new Def { id = id, variations = count, build = f, volume = vol, minDist = min, maxDist = max, loop = true, targetRmsDb = rms, pitchRandom = 0.02f, maxInstances = 8 };
        static Def Amb(string id, Func<Clip> f, float vol, float rms, float spatial = 0f, float min = 2f, float max = 25f) =>
            new Def { id = id, build = _ => f(), volume = vol, cat = SoundCategory.Ambience, folder = "Ambience", spatial = spatial, minDist = min, maxDist = max, loop = true, targetRmsDb = rms, pitchRandom = 0f, maxInstances = 4 };
        static Def Mus(string id, Func<Clip> f, float vol, float rms) =>
            new Def { id = id, build = _ => f(), volume = vol, cat = SoundCategory.Music, folder = "Music", spatial = 0f, loop = true, targetRmsDb = rms, pitchRandom = 0f, maxInstances = 2 };

        public static List<Def> Definitions()
        {
            return new List<Def>
            {
                // Oyuncu / çekirdek
                SV("footstep_sand", 4, Recipes.FootstepSand, 0.5f, 1f, 18f, 0.08f),
                SV("footstep_wood", 4, Recipes.FootstepWood, 0.55f, 1f, 18f, 0.08f),
                SV("footstep_stone", 4, Recipes.FootstepStone, 0.5f, 1f, 18f, 0.08f),
                S("jump", Recipes.Jump, 0.5f, 1.5f, 20f, 0.06f),
                S("land", Recipes.Land, 0.7f, 1.5f, 22f, 0.08f),
                S("ragdoll", Recipes.Ragdoll, 0.85f, 2f, 30f, 0.1f),
                S("grab", Recipes.Grab, 0.5f, 1f, 15f, 0.08f),
                S("throw", Recipes.Throw, 0.6f, 1.5f, 20f, 0.08f),
                S("bush_rustle", Recipes.BushRustle, 0.45f, 1f, 14f, 0.12f), // [POLISH] çalılık
                S("drop", Recipes.Drop, 0.65f, 1.5f, 20f, 0.08f),
                S("impact_wood", Recipes.ImpactWood, 0.8f, 2f, 30f, 0.1f, 1.3f, 8),
                S("impact_metal", Recipes.ImpactMetal, 0.75f, 2f, 35f, 0.08f, 1.2f, 8),
                S("impact_glass", Recipes.ImpactGlass, 0.7f, 2f, 30f, 0.08f, 1.2f, 8),
                S("break_glass", Recipes.BreakGlass, 0.85f, 3f, 35f, 0.06f, 1.25f),
                S("lantern_click", Recipes.LanternClick, 0.55f, 1f, 12f, 0.05f),
                S("flare_ignite", Recipes.FlareIgnite, 0.85f, 2f, 35f, 0.05f),
                SL("flare_loop", Recipes.FlareLoop, 0.55f, 2f, 30f, -18f),
                S("wrench_hit", Recipes.WrenchHit, 0.8f, 2f, 30f, 0.08f, 1.3f),
                S("slap", Recipes.Slap, 0.8f, 2f, 25f, 0.1f, 1.3f),
                S("oof", Recipes.Oof, 0.85f, 2f, 28f, 0.1f, 1.25f), // [TELGRAF+OMUZ] omuz darbesi
                S2D("telegraph", Recipes.Telegraph, 0.6f, SoundCategory.UI, "SFX/UI", 0.02f), // [TELGRAF+OMUZ] telgraf geldi
                S("ghost_whoosh", Recipes.GhostWhoosh, 0.6f, 2f, 25f, 0.1f),
                S("ghost_boo", Recipes.GhostBoo, 0.9f, 3f, 35f, 0.08f, 1.2f),
                S("ghost_push", Recipes.GhostPush, 0.7f, 2f, 25f, 0.08f),
                new Def { id = "ping", build = _ => Recipes.Ping(), volume = 0.75f, spatial = 0.7f, minDist = 6f, maxDist = 150f, pitchRandom = 0.01f, maxInstances = 4 },
                S("revive", Recipes.Revive, 0.9f, 4f, 60f, 0.02f),
                S("emote_wave", Recipes.EmoteWave, 0.65f, 2f, 25f, 0.06f),
                S2D("ui_click", Recipes.UiClick, 0.55f, SoundCategory.UI, "SFX/UI", 0.04f),
                S2D("ui_hover", Recipes.UiHover, 0.3f, SoundCategory.UI, "SFX/UI", 0.04f),
                S2D("ui_type", Recipes.UiType, 0.5f, SoundCategory.UI, "SFX/UI", 0.08f),
                S2D("ui_stamp", Recipes.UiStamp, 0.75f, SoundCategory.UI, "SFX/UI", 0.04f),
                S2D("ui_paper", Recipes.UiPaper, 0.5f, SoundCategory.UI, "SFX/UI", 0.08f),
                S2D("photo_shutter", Recipes.PhotoShutter, 0.7f, SoundCategory.UI), // [POLISH] fotoğraf modu
                S2D("player_join", Recipes.PlayerJoin, 0.65f, SoundCategory.UI),
                S2D("player_leave", Recipes.PlayerLeave, 0.55f, SoundCategory.UI),

                // Oynanış
                S("coin", Recipes.Coin, 0.75f, 2f, 30f, 0.03f),
                S("deposit", Recipes.Deposit, 0.8f, 2f, 30f, 0.03f),
                S("fuel_pour", Recipes.FuelPour, 0.65f, 2f, 20f, 0.05f),
                S("fire_feed", Recipes.FireFeed, 0.8f, 2f, 28f, 0.08f, 1.2f, 4), // [M2] kamp ateşine odun
                SL("skewer_sizzle", Recipes.SkewerSizzle, 0.5f, 1.5f, 14f, -20f),          // [ŞİŞ]
                S("skewer_crunch", Recipes.SkewerCrunch, 0.75f, 1.5f, 18f, 0.08f, 1.2f, 4),
                S("skewer_yuck", Recipes.SkewerYuck, 0.75f, 1.5f, 18f, 0.1f, 1.2f, 4),
                S("skewer_cough", Recipes.SkewerCough, 0.8f, 1.5f, 20f, 0.08f, 1.2f, 4),
                S("catapult_creak", Recipes.CatapultCreak, 0.7f, 2f, 30f, 0.08f, 1.2f, 4),   // [M2] varil mancınığı
                S("catapult_whoosh", Recipes.CatapultWhoosh, 0.8f, 3f, 45f, 0.06f, 1.2f, 3),
                S("catapult_thunk", Recipes.CatapultThunk, 0.9f, 4f, 60f, 0.05f, 1.3f, 3),
                S("catapult_net", Recipes.CatapultNet, 0.85f, 3f, 45f, 0.08f, 1.25f, 3),
                S("catapult_wheee", Recipes.CatapultWheee, 0.95f, 4f, 70f, 0.12f, 1.2f, 4), // [M2] oyuncu fırlatma
                S("catapult_boing", Recipes.CatapultBoing, 0.9f, 3f, 50f, 0.08f, 1.25f, 3),
                SLV("crank_ratchet", 3, Recipes.CrankRatchet, 0.6f, 2f, 25f, -18f),      // [v0.13] fener dişlisi
                SL("wipe", Recipes.Wipe, 0.5f, 1.5f, 18f, -19f),
                SV("wrench_tighten", 3, Recipes.WrenchTighten, 0.7f, 2f, 25f, 0.05f),
                SV("valve_squeak", 3, Recipes.ValveSqueak, 0.55f, 2f, 25f, 0.06f),
                SV("valve_turn", 4, Recipes.ValveTurn, 0.65f, 2f, 22f, 0.05f),           // [v0.13] boru tamiri tiki
                SV("leak_fixed", 3, Recipes.LeakFixed, 0.75f, 2f, 28f, 0.04f),           // [v0.13] sızıntı kapandı
                SV("gear_unjam", 3, Recipes.GearUnjam, 0.85f, 3f, 35f, 0.04f),           // [v0.13] dişli kurtuldu
                SLV("well_winch", 3, Recipes.WellWinch, 0.6f, 2f, 22f, -19f),            // [v0.13] kuyu çıkrığı
                SV("door_creak", 3, Recipes.DoorCreak, 0.55f, 2f, 22f, 0.06f), // [Kapılar]
                SV("door_thump", 3, Recipes.DoorThump, 0.7f, 2f, 28f, 0.06f),
                SV("pick_hit_rock", 3, Recipes.PickHitRock, 0.8f, 2f, 30f, 0.06f),       // [M3] kazma / kaya / balta / bodrum
                S("rock_break", Recipes.RockBreak, 0.95f, 4f, 60f, 0.05f, 1.25f, 3),
                S("rock_rumble", Recipes.RockRumble, 1f, 10f, 140f, 0.03f, 1.2f, 2),
                SV("axe_thunk", 3, Recipes.AxeThunk, 0.8f, 2f, 30f, 0.06f),
                S("trapdoor_creak", Recipes.TrapdoorCreak, 0.7f, 2f, 24f, 0.05f, 1.15f, 3),
                SLV("crane_winch", 2, Recipes.CraneWinch, 0.6f, 2f, 26f, -18f),          // [M3] vinç / zipline / sapan / yağlayıcı (RecipesInstallsM3.cs)
                S("crane_bell", Recipes.CraneBell, 0.85f, 4f, 70f, 0.02f, 1.15f, 3),
                S("rope_snap", Recipes.RopeSnap, 0.95f, 4f, 60f, 0.04f, 1.25f, 2),
                SV("rope_creak", 3, Recipes.RopeCreak, 0.6f, 2f, 26f, 0.06f, 4),
                SL("zip_whirr", Recipes.ZipWhirr, 0.6f, 2f, 30f, -19f),
                S("zip_bump", Recipes.ZipBump, 0.85f, 3f, 40f, 0.06f, 1.2f, 3),
                S("sling_stretch", Recipes.SlingStretch, 0.6f, 2f, 24f, 0.05f, 1.15f, 3),
                S("sling_twang", Recipes.SlingTwang, 0.9f, 3f, 50f, 0.06f, 1.25f, 3),
                S("hay_flump", Recipes.HayFlump, 0.8f, 2f, 30f, 0.08f, 1.2f, 3),
                S("oil_glug", Recipes.OilGlug, 0.7f, 2f, 20f, 0.05f, 1.15f, 3),
                SV("oil_drip", 3, Recipes.OilDrip, 0.4f, 1f, 8f, 0.06f, 4),
                S("shift_bell", Recipes.ShiftBell, 0.95f, 8f, 160f, 0.01f, 1.1f, 2),
                S("spirit_bell", Recipes.SpiritBell, 0.9f, 5f, 80f, 0.01f, 1.1f, 3),
                S("ship_horn", Recipes.ShipHorn, 1f, 30f, 450f, 0.03f, 1.1f, 3),
                S("fog_horn", Recipes.FogHorn, 1f, 35f, 500f, 0.01f, 1.1f, 2),
                S("fog_horn_hand", Recipes.FogHornHand, 1f, 30f, 600f, 0.01f, 1.15f, 3),     // [M3] el sis düdüğü (RecipesFog.cs)
                SL("foghorn_crank", Recipes.FoghornCrank, 0.6f, 2f, 22f, -19f),
                SL("autohorn_tick", Recipes.AutoHornTick, 0.5f, 1.5f, 14f, -24f),            // [M3] otomatik düdük saati (RecipesHorns.cs)
                S("gull_honk", Recipes.GullHonk, 1f, 12f, 320f, 0.04f, 1.2f, 3),              // [M3] martı düdüğü puarlı korna
                new Def { id = "thunder", variations = 3, build = Recipes.Thunder, volume = 1f, spatial = 0f, pitchRandom = 0.06f, maxInstances = 3, drive = 1.2f }, // [M4] fırtına (RecipesStorm.cs)
                S("lightning_crack", Recipes.LightningCrack, 1f, 15f, 400f, 0.05f, 1.3f, 2), S("lightning_charge", Recipes.LightningCharge, 0.85f, 3f, 40f, 0.04f, 1.15f, 2),
                new Def { id = "gust_whoosh", build = _ => Recipes.GustWhoosh(), volume = 0.7f, spatial = 0f, pitchRandom = 0.1f, maxInstances = 2, drive = 1.1f }, S("teeth_chatter", Recipes.TeethChatter, 0.6f, 1f, 10f, 0.1f, 1.15f, 3),
                Amb("storm_rain_heavy", Recipes.StormRainHeavy, 0.8f, -20f), Amb("storm_wind_howl", Recipes.StormWindHowl, 0.75f, -21f),
                new Def { id = "fog_rumble", build = _ => Recipes.FogRumble(), volume = 0.9f, spatial = 0f, pitchRandom = 0f, maxInstances = 1, drive = 1.1f },
                new Def { id = "wave_warning", build = _ => Recipes.WaveWarning(), volume = 0.95f, spatial = 0f, pitchRandom = 0f, maxInstances = 1, drive = 1.1f },
                new Def { id = "wave_crash", build = _ => Recipes.WaveCrash(), volume = 0.95f, spatial = 0.75f, minDist = 20f, maxDist = 250f, pitchRandom = 0.05f, maxInstances = 3, drive = 1.2f },
                S("ship_crash", Recipes.ShipCrash, 1f, 15f, 250f, 0.05f, 1.25f, 3),
                // [M4–M6 eksik sesler] (RecipesM4M6.cs)
                SL("gen_engine", Recipes.GenEngine, 0.6f, 3f, 35f, -18f),
                SV("gen_pull", 3, Recipes.GenPull, 0.8f, 2f, 30f, 0.05f, 4),
                S("gen_start", Recipes.GenStart, 0.85f, 3f, 35f, 0.04f, 1.15f, 3),
                SV("gen_sputter", 3, Recipes.GenSputter, 0.75f, 3f, 40f, 0.06f, 4),
                S("gen_stop", Recipes.GenStop, 0.8f, 3f, 35f, 0.04f, 1.15f, 3),
                SV("lamp_line_on", 3, Recipes.LampLineOn, 0.6f, 2f, 30f, 0.04f, 4),
                S("flare_fuse", Recipes.FlareFuse, 0.75f, 2f, 25f, 0.04f, 1.15f, 3),
                SV("flare_whistle", 3, Recipes.FlareWhistle, 0.7f, 4f, 120f, 0.04f, 6),
                SV("flare_pop", 3, Recipes.FlarePop, 0.95f, 10f, 300f, 0.06f, 6),
                S("flare_dud", Recipes.FlareDud, 0.8f, 3f, 50f, 0.06f, 1.15f, 4),
                SL("cart_roll", Recipes.CartRoll, 0.6f, 2f, 30f, -18f),
                SV("cart_bump", 2, Recipes.CartBump, 0.85f, 3f, 40f, 0.06f, 3),
                SL("sled_slide", Recipes.SledSlide, 0.6f, 2f, 30f, -18f),
                SV("pipe_creak", 3, Recipes.PipeCreak, 0.6f, 2f, 26f, 0.05f, 3),
                S("pipe_burst", Recipes.PipeBurst, 0.9f, 3f, 50f, 0.04f, 1.2f, 2),
                SL("pipe_spray", Recipes.PipeSpray, 0.5f, 2f, 22f, -20f),
                S("tree_crack", Recipes.TreeCrack, 0.9f, 4f, 60f, 0.05f, 1.15f, 3),
                S("tree_fall", Recipes.TreeFall, 1f, 6f, 90f, 0.05f, 1.2f, 3),
                SL("radio_static", Recipes.RadioStatic, 0.45f, 1.5f, 16f, -22f),
                S("radio_sos", Recipes.RadioSos, 0.6f, 2f, 30f, 0.01f, 1.1f, 2),
                SV("radio_dial", 3, Recipes.RadioDial, 0.55f, 1.5f, 18f, 0.04f, 3),
                Amb("amb_eclipse_drone", Recipes.AmbEclipseDrone, 0.7f, -23f),
                new Def { id = "eclipse_surge", build = _ => Recipes.EclipseSurge(), volume = 0.7f, spatial = 0f, pitchRandom = 0.02f, maxInstances = 1, drive = 1.1f },
                S("flagship_horn", Recipes.FlagshipHorn, 1f, 40f, 650f, 0.01f, 1.1f, 2),
                S2D("finale_act", Recipes.FinaleAct, 0.75f, SoundCategory.Sfx, "SFX/Stings"),
                S("breakdown_alarm", Recipes.BreakdownAlarm, 0.75f, 5f, 80f, 0.01f, 1.1f, 2),
                S("lamp_on", Recipes.LampOn, 0.8f, 4f, 60f, 0.02f),
                S("lamp_off", Recipes.LampOff, 0.8f, 4f, 60f, 0.02f),
                S2D("fuel_low_warning", Recipes.FuelLowWarning, 0.6f, SoundCategory.Sfx, "SFX/UI"),
                S2D("purchase", Recipes.Purchase, 0.8f, SoundCategory.UI),
                S2D("modifier_select", Recipes.ModifierSelect, 0.8f, SoundCategory.UI, "SFX/Stings"),
                S2D("quota_reached", Recipes.QuotaReached, 0.85f, SoundCategory.UI, "SFX/Stings"),
                S2D("night_start", Recipes.NightStart, 0.9f, SoundCategory.Music, "SFX/Stings", 0f),
                S2D("dawn", Recipes.Dawn, 0.85f, SoundCategory.Music, "SFX/Stings", 0f),
                S2D("success_jingle", Recipes.SuccessJingle, 0.8f, SoundCategory.Music, "SFX/Stings", 0f),
                S2D("fail_jingle", Recipes.FailJingle, 0.8f, SoundCategory.Music, "SFX/Stings", 0f),
                S2D("fired", Recipes.Fired, 0.95f, SoundCategory.Music, "SFX/Stings", 0f),
                S2D("countdown_tick", Recipes.CountdownTick, 0.7f, SoundCategory.UI, "SFX/UI", 0f),

                // Yaratıklar
                SL("wraith_whisper", Recipes.WraithWhisper, 0.75f, 2f, 25f, -19f),
                S("wraith_freeze", Recipes.WraithFreeze, 0.8f, 2f, 30f, 0.06f),
                S("wraith_scream", Recipes.WraithScream, 1f, 3f, 50f, 0.06f, 1.2f, 3),
                SV("gull_caw", 2, Recipes.GullCaw, 0.65f, 3f, 60f, 0.1f, 4),
                S("gull_flap", Recipes.GullFlap, 0.5f, 2f, 30f, 0.1f),
                S("crab_click", Recipes.CrabClick, 0.5f, 1f, 12f, 0.12f),
                S("crab_pinch", Recipes.CrabPinch, 0.7f, 1f, 15f, 0.08f),
                S("bird_chirp", Recipes.BirdChirp, 0.55f, 2f, 25f, 0.08f),

                // Ambiyans
                Amb("amb_ocean", Recipes.AmbOcean, 0.8f, -21f),
                Amb("amb_wind", Recipes.AmbWind, 0.7f, -22f),
                Amb("amb_crickets", Recipes.AmbCrickets, 0.55f, -26f),
                Amb("amb_stove_crackle", Recipes.AmbStoveCrackle, 0.8f, -22f, 1f, 1.5f, 15f),
                Amb("amb_rain", Recipes.AmbRain, 0.7f, -22f),
                Amb("amb_lamp_hum", Recipes.AmbLampHum, 0.55f, -24f, 1f, 2f, 20f),

                // Müzik
                Mus("music_hub", Recipes.MusicHub, 0.75f, -18f),
                Mus("music_night", Recipes.MusicNight, 0.8f, -20f),
                Mus("music_menu", Recipes.MusicMenu, 0.75f, -19f),
                Mus("music_results", Recipes.MusicResults, 0.75f, -18f),
            };
        }

        // ------------------------------------------------------------------ entry points
        [MenuItem("Fener/Audio/Generate All Sounds")]
        static void MenuGenerate() => Run(false);
        [MenuItem("Fener/Audio/Regenerate (keep library settings)")]
        static void MenuGenerateKeep() => Run(true);
        [MenuItem("Fener/Audio/Verify Library")]
        static void MenuVerify() => VerifyInternal();
        [MenuItem("Fener/Audio/Rebuild AudioManager Prefab")]
        static void MenuPrefab() { var lib = AssetDatabase.LoadAssetAtPath<SfxLibrary>(LibraryPath); BuildPrefab(lib); }

        /// <summary>Batch giriş noktası: tüm sesleri üretir ve editörden çıkar.
        /// FENER_AUDIO_ONLY ortam değişkeni (virgüllü id listesi) verilirse yalnızca onları yeniden üretir.</summary>
        public static void GenerateAll()
        {
            int code = 0;
            try { if (!Run(false)) code = 1; }
            catch (Exception e) { Debug.LogError("[FENER] Audio generation failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        public static void Verify()
        {
            int code = 0;
            try { if (!VerifyInternal()) code = 1; }
            catch (Exception e) { Debug.LogError("[FENER] Audio verify failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        // ------------------------------------------------------------------ pipeline
        static void RmsRange(SoundCategory c, out float lo, out float hi)
        {
            if (c == SoundCategory.Music) { lo = -30f; hi = -12f; }
            else if (c == SoundCategory.Ambience) { lo = -34f; hi = -14f; }
            else { lo = -42f; hi = -5f; }
        }

        static bool Run(bool keepSettings)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            string only = Environment.GetEnvironmentVariable("FENER_AUDIO_ONLY");
            HashSet<string> onlySet = null;
            if (!string.IsNullOrEmpty(only)) onlySet = new HashSet<string>(only.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries));

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            var defs = Definitions();
            var reports = new List<AudioReport>();
            var files = new Dictionary<string, List<string>>();
            int written = 0;
            foreach (var d in defs)
            {
                var list = new List<string>();
                files[d.id] = list;
                for (int v = 0; v < d.variations; v++)
                {
                    string name = ClipFileName(d.id, d.variations > 1 ? v + 1 : 0);
                    string assetPath = AudioRoot + "/" + d.folder + "/" + name + ".wav";
                    list.Add(assetPath);
                    if (onlySet != null && !onlySet.Contains(d.id)) continue;
                    var t0 = sw.ElapsedMilliseconds;
                    Clip c;
                    try { c = d.build(v); }
                    catch (Exception e) { Debug.LogError("[FENER] Audio recipe '" + name + "' failed: " + e); return false; }
                    c.Loop = d.loop;
                    c = AudioPipeline.Process(c, d.drive, d.targetRmsDb);
                    RmsRange(d.cat, out float lo, out float hi);
                    reports.Add(AudioPipeline.Analyze(c, name, lo, hi));
                    string full = Path.Combine(projectRoot, assetPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(full));
                    AudioPipeline.WriteWav(full, c);
                    written++;
                    if (sw.ElapsedMilliseconds - t0 > 4000) Debug.Log("[Audio] " + name + " " + (sw.ElapsedMilliseconds - t0) + " ms");
                }
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // kütüphane
            var lib = AssetDatabase.LoadAssetAtPath<SfxLibrary>(LibraryPath);
            if (lib == null)
            {
                Directory.CreateDirectory(Path.Combine(projectRoot, "Assets/Settings/Game"));
                AssetDatabase.Refresh();
                lib = ScriptableObject.CreateInstance<SfxLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            var old = new Dictionary<string, SfxEntry>();
            foreach (var e in lib.entries) if (e != null && !string.IsNullOrEmpty(e.id)) old[e.id] = e;
            var entries = new List<SfxEntry>();
            int missing = 0;
            foreach (var d in defs)
            {
                var clips = new List<AudioClip>();
                foreach (var p in files[d.id])
                {
                    var ac = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                    if (ac != null) clips.Add(ac); else { missing++; Debug.LogWarning("[Audio] clip yüklenemedi: " + p); }
                }
                SfxEntry e;
                if (keepSettings && old.TryGetValue(d.id, out var prev))
                {
                    e = prev;
                }
                else
                {
                    e = new SfxEntry
                    {
                        id = d.id, volume = d.volume, pitchRandom = d.pitchRandom, spatialBlend = d.spatial,
                        minDistance = d.minDist, maxDistance = d.maxDist, category = d.cat, loop = d.loop, maxInstances = d.maxInstances
                    };
                }
                e.variations = clips.ToArray();
                entries.Add(e);
            }
            // tanımda olmayan ama kullanıcı tarafından eklenmiş girdileri koru
            var known = new HashSet<string>();
            foreach (var d in defs) known.Add(d.id);
            foreach (var kv in old) if (!known.Contains(kv.Key)) entries.Add(kv.Value);
            lib.entries = entries;
            lib.Invalidate();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();

            BuildPrefab(lib);
            LogSummary(reports, written, missing, sw.ElapsedMilliseconds);
            return missing == 0;
        }

        static void LogSummary(List<AudioReport> reps, int written, int missing, long ms)
        {
            string table = AudioPipeline.Summary(reps, out int bad);
            string head = "[FENER] Audio generated " + written + " files in " + (ms / 1000f).ToString("0.0") + " s (missing clips: " + missing + ", QC issues: " + bad + ")";
            Debug.Log(head + "\n" + table);
            try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library/FenerAudioReport.txt"), head + "\n" + table); } catch { }
            foreach (var r in reps) if (r.issues.Count > 0) Debug.LogWarning("[FENER] Audio QC " + r.file + ": " + string.Join(", ", r.issues));
        }

        // ------------------------------------------------------------------ prefab
        public static void BuildPrefab(SfxLibrary lib)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            Directory.CreateDirectory(Path.Combine(projectRoot, "Assets/Prefabs/Audio"));
            AssetDatabase.Refresh();
            var go = new GameObject("AudioManager");
            try
            {
                var am = go.AddComponent<AudioManager>();
                var so = new SerializedObject(am);
                so.FindProperty("library").objectReferenceValue = lib;
                so.ApplyModifiedPropertiesWithoutUndo();
                var amb = new GameObject("Ambience");
                amb.transform.SetParent(go.transform, false);
                amb.AddComponent<MusicController>();
                amb.AddComponent<AmbienceController>();
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath, out bool ok);
                if (!ok) Debug.LogError("[FENER] AudioManager prefab kaydedilemedi");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        // ------------------------------------------------------------------ verify
        static bool VerifyInternal()
        {
            var lib = AssetDatabase.LoadAssetAtPath<SfxLibrary>(LibraryPath);
            if (lib == null) { Debug.LogError("[FENER] Audio FAIL: SfxLibrary yok: " + LibraryPath); return false; }
            lib.Invalidate();
            int clips = 0; var missing = new List<string>();
            foreach (var d in Definitions())
            {
                if (!lib.TryGet(d.id, out var e)) { missing.Add(d.id); continue; }
                foreach (var c in e.variations) if (c != null) clips++;
                foreach (var c in e.variations) if (c == null) missing.Add(d.id + "(null clip)");
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) missing.Add("prefab " + PrefabPath);
            else
            {
                var am = prefab.GetComponent<AudioManager>();
                if (am == null || am.Library == null) missing.Add("prefab library reference");
                if (prefab.GetComponentInChildren<AmbienceController>() == null) missing.Add("prefab AmbienceController");
            }
            if (missing.Count > 0)
            {
                Debug.LogError("[FENER] Audio FAIL missing: " + string.Join(", ", missing));
                return false;
            }
            Debug.Log("[FENER] Audio OK " + clips + " clips (" + Definitions().Count + " ids)");
            return true;
        }
    }
}
