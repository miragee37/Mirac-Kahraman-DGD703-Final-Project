# Beacon Keepers

> A 1–4 player online co-op game where clumsy new lighthouse keepers must keep the lamp burning through a stormy, haunted night until the mail ship gets safely past the rocks.

Name: Miraç Kahraman · Student No: 240404049 · GitHub: [miragee37](https://github.com/miragee37)  
Unity version: 6000.3.12f1  
Figma board: [DGD703-final on Figma](https://www.figma.com/design/guRyFOCGyR5gi3mvwv52MH/DGD703-final?node-id=0-1&p=f&t=jPXNBHAshiyOMQHk-0)  
Gameplay video: [Video/Mirac-Kahraman-Gameplay.mp4](Video/Mirac-Kahraman-Gameplay.mp4)

---

## 1. Concept

Beacon Keepers (Turkish: *Fener Bekçileri*) is a physics-comedy co-op game with a light horror flavour, played online with 1–4 friends (Unity Relay invite code, IP join, or solo). The players are newly hired, rather clumsy keepers of an old lighthouse on a foggy island. Each night they must keep the lamp fuelled and repaired, collect salvage for the nightly quota and deal with fog wraiths, gulls and crabs, all while a mail ship slowly approaches the rocky passage. The UI is themed as the paperwork of a lighthouse authority: logbook pages, telegrams, rubber stamps and brass buttons.

## 2. Core Mechanic

- **The player:** a lighthouse keeper (first person) who walks, sprints, jumps, crouches, picks up and carries physics objects (fuel cans, barrels, salvage, pipe parts), pours fuel into the lamp, repairs breakdowns, installs station parts bought from the shop, and delivers valuables to the Delivery Chest on the pier. Light freezes the fog wraiths. A keeper who faints becomes a ghost who can push objects, ping and scare small enemies, and can be revived at the Spirit Bell.
- **Win when:** the night reaches dawn (06:00) with the lamp lit, the mail ship has passed the rocks, and the night's money quota has been delivered. The shift report is stamped **PASSED**. Finishing the 3-night season shows the **Season Complete** letter, after which endless mode continues.
- **Lose when:** the lamp stays dark too long, the mail ship is wrecked, every keeper is down, or the quota is missed. The night is stamped **STRIKE**: the team keeps half its earnings and replays the night. On the 3rd strike the **"You're Fired!"** letter appears and the run resets (cosmetics are kept).

## 3. Controls

| Action | Key / Input |
|---|---|
| Move | W A S D / Arrow keys |
| Look | Mouse |
| Sprint | Left / Right Shift |
| Jump | Space |
| Crouch | Left / Right Ctrl |
| Interact / pick up / pour / repair | E (hold E for timed actions) |
| Use item / throw (hold to charge) | Left mouse button |
| Drop held item | Right mouse button |
| Inventory slots (bag) | 1 – 5 |
| Throw tool (hold to charge, release to throw) | G |
| Lantern | F |
| Ping / mark a spot | Q |
| Emotes (wave / point / dance) | Z / X / C |
| Emote wheel | Hold middle mouse button |
| Push-to-talk (proximity voice chat) | V |
| Player roster | Tab |
| Photo mode / take photo | P |
| Hide HUD | F1 |
| Skip tutorial (host) | F2 |
| Pause menu / back / close panel | ESC |

## 4. UI Vision

**Feel:** cosy but tense. The whole interface looks like the official paperwork of the "Island Lighthouse Authority": aged paper panels, ink-coloured typewriter text with slight per-letter jitter, red rubber stamps, brass plate buttons and telegram strips. Against the dark navy night it reads like a keeper's logbook lit by a warm lamp, which makes the scary night feel funny and handmade instead of a generic sci-fi HUD.

**Inspiring games:**

| Game | What was taken from it |
|---|---|
| R.E.P.O. | A lean HUD: only the quota, the money counter and the item in hand are on screen. |
| PEAK | Small in-world prompts and warnings instead of big pop-ups that cover the view. |
| Lethal Company | Terminal / monospace text for system messages → our typewriter telegram strip and toasts. |
| Papers, Please | Paper documents and a rubber-stamp verdict → our Shift Report with the PASSED / STRIKE stamp. |
| Return of the Obra Dinn | Logbook-page menus and a sepia ink look → our paper-panel Main Menu, Settings and Pause folder. |
| DREDGE | A calm dark-sea menu and clear gauge widgets → our lamp-fuel bar and cold gauge. |

**How the UI helps at a glance:** the fuel bar, night clock and quota line are always on screen. Every object you look at shows a short prompt under the crosshair (e.g. "[E] Carry", "[LMB hold] Throw  [RMB] Drop"). Danger messages arrive as colour-coded telegram toasts (WIRE / GOOD / ALERT / URGENT), banners such as "LAMP OUT! Pour fuel within N s" carry a countdown, and the end-of-night report uses one big stamp (PASSED / STRIKE / DISMISSED) so the outcome is readable in a second.

## 5. Style Guide

| Element | Choice |
|---|---|
| Font(s) | System fonts loaded at runtime (no font files bundled): **Georgia** (fallback Cambria / Times New Roman) for headings and body, **Bahnschrift** (fallback Segoe UI / Arial) for numbers, labels and stamps, **Courier New** for typewriter text, **Segoe Print** for handwriting. |
| Colours | Paper `#E9DFC7` · Ink `#2A2620` · Stamp red `#B3362C` · Brass `#B88A3E` · Night navy `#141A2E` (accent: warm lamp light `#FFC867`) |
| Button style | Brass plate buttons with engraved text: glow on hover, and on press the text "sinks" 3 px. No Unity default colour transitions or default sprites. Main menu entries are ink lines on a logbook page, with a DOTween punch on click. |
| Reference resolution | 1920 × 1080, CanvasScaler "Scale With Screen Size", Match Width/Height 0.5 (the in-game "Interface size" setting rescales it) |

## 6. Project Structure

```
Assets/
├── Scenes/          Splash, MainMenu, Game
├── Scripts/         C# scripts (UI, Player, Gameplay, Network, Visual, Audio...)
├── Art/
│   └── UI/          UI sprites and panel textures
├── Fonts/           (fonts are loaded from the OS at runtime)
├── Prefabs/         UI and gameplay prefabs
├── Audio/           SFX and music
└── Plugins/
    └── Demigiant/   DOTween
```

**Build order:** 0 Splash · 1 MainMenu · 2 Game

**Naming rules:** PascalCase for scenes, scripts, prefabs and folders (e.g. `MainMenuController.cs`, `PauseScreen`); type prefixes for assets (`Mat_`, `SFX_`, `UI_`); no spaces or Turkish characters in file names.

## 7. Screen List

Status: Planned / Wireframed / In Unity / Done

| # | Screen | What is on it | Goes to | Status |
|---|---|---|---|---|
| 1 | Splash | The new "Mirage Studio" studio logo fades and scales in, a loading bar fills, then the game moves to the Main Menu automatically. | Main Menu (automatic) | Done |
| 2 | Main Menu | Keeper's logbook page with emblem and the game title. Menu lines: **Open a Shift** (host: Invite Code via Relay / By IP / Solo), **Join a Lighthouse** (enter a 6-character invite code or an IP address), **Keeper's Locker** (name, overall colour, hat, rotating character preview), **Settings**, **Go Home** (quit). The connection status appears as a typewriter telegram strip. | Game Play (Open a Shift / Join), Settings, Keeper's Locker, Quit | Done |
| 3 | Settings | Paper panel with tabs: **Display** (fullscreen, resolution, field of view, interface size, hide HUD, language TR/EN), **Controls** (mouse sensitivity, invert Y, head bob, hints, destination markers, emote keys), **Audio** (master, effects, music, voice chat, interface), **Microphone** (device, push-to-talk / open mic, threshold, level meter, "Hear Myself" test), plus "Restore defaults" and a **Back** button that returns to the Main Menu (or Pause). Opens with a slide + fade, closes faster with a fade out (DOTween). | Main Menu or Pause (Back) | Done |
| 4 | Game HUD | **Minimap** (bottom-left, added after the playtest), lamp fuel gauge (top-right), lamp fuel bar (with a DARK warning), night label and clock, quota line "Tonight: x / y gold", team till, strikes, station progress, interaction prompts under the crosshair, telegram toasts, cold gauge (storm night), voice/mic indicator, ghost-mode panel (Push / Ping / Scare). In the cabin: "Preparing for Night N", keepers-ready counter, invite code slip, shop catalogue and vote board. | Pause (ESC), Game Over / Win (end of night) | Done |
| 5 | Pause | "BREAK" folder opened with ESC. **In solo the game stops** (time, physics, night clock and sound freeze; the note reads "Game paused — the lamp waits for you"). Online it cannot freeze for everyone, so the note says "Online: the game keeps running". Buttons: Resume, Settings, Players (roster; the host can kick), Back to Main Menu (with confirmation). Shows the invite code with a Copy button when hosting via Relay. | Game Play (Resume), Settings, Main Menu | Done |
| 6 | Game Over / Win | **Shift Report — Night N**, typed line by line: delivered vs. quota, ships saluted/wrecked, items delivered/broken, fuel poured, repairs, revives, commendations of the night, then a big stamp (**PASSED** or **STRIKE**). Buttons: **Restart** (STRIKE: replay the night; You're Fired: reset the run) or **Back to the Cabin** (PASSED), and **Main Menu** (with confirmation). Only the host can restart; other players see "Waiting for the captain". Separate letters for **Season Complete** (stamp "COMMENDED") and **You're Fired!** (stamp "DISMISSED"). | Game Play (Restart / Back to the Cabin), Main Menu | Done |

## 8. Juice List

| # | Effect | Where | DOTween | Trigger | Status |
|---|---|---|---|---|---|
| 1 | Button punch | Main Menu buttons | `DOPunchScale` | Button click | Done |
| 2 | Title breathing | Main Menu title | `DOScale` + `SetLoops(-1, LoopType.Yoyo)` | Always, while the menu is open | Done |
| 3 | Logo fade / scale in | Splash | `DOFade`, `DOScale` | Splash scene start | Done |
| 4 | Loading bar fills, then punches | Splash | `DOFillAmount`, `DOPunchScale` | While loading / when the bar is full | Done |
| 5 | Panel pop-in (scale from 0.85 + fade) | Pause ("BREAK" folder) | `DOScale` (OutBack), `DOFade` on a CanvasGroup | ESC / opening Pause | In Unity |
| 6 | Panel slide-in + fade | Settings (from Main Menu and from Pause) | `DOAnchorPos` (OutCubic), `DOFade` | Opening Settings | Done |
| 7 | Panel scale in + fade | Game Over / Win (Shift Report, Season Complete, You're Fired letters) | `DOScale`, `DOFade` | End of night / season / run | In Unity |
| 8 | Quota / money text pop | Game HUD | `DOPunchScale` | Delivered amount or money goes up | In Unity |
| 9 | Menu line colour states: brass highlight on hover, red flash on press (matches the Figma style guide) | Main Menu + Pause menu lines | `DOColor` | Hover / press | In Unity |
| 10 | Panel close: quick fade out + slide back (Settings) / shrink + fade out (Pause), faster than opening (0.14 s) | Settings, Pause | `DOFade`, `DOAnchorPos`, `DOScale` (InBack) | Back / Continue / ESC | Done |
| 11 | Minimap pop-in (scale from 0.8 + fade) | Game Play HUD, bottom-left | `DOScale` (OutBack), `DOFade` on a CanvasGroup | HUD appears | Done |
| 12 | Lighthouse icon pulse on the minimap | Game Play HUD minimap | `DOScale` + `SetLoops(-1, LoopType.Yoyo)` | Always, while playing | Done |
| 13 | End-screen buttons pop in one after another (fade + scale) after the stamp lands | Game Over / Win (Shift Report, letters) | `DOFade`, `DOScale` (OutBack), staggered `SetDelay` | Stamp lands | Done |
| 14 | Camera shake (trauma-based Perlin shake, directional punch, short hit-stop) | Player camera | custom (no DOTween) | Hits, falls, waves | Done |
| 15 | Item squash-and-stretch landing + dust ring; pocketed items shrink and fly into the bag | World items | custom (no DOTween) | Dropping / throwing / placing / pocketing an item | Done |
| 16 | HUD pops: money counts up, "+80" pop, springy quota bar that bounces/sparkles when full, strike box "thud" | Game HUD | custom (no DOTween) | Delivering items, meeting the quota, getting a strike | Done |
| 17 | Interaction prompt springs open; the [E] key pulses and presses in while held | Game HUD | custom (no DOTween) | Looking at an interactable / holding E | Done |
| 18 | Results stamp slam (scale hit, slight rotation, paper shake) after the typewriter lines | Results screen | custom (no DOTween) | End of night | Done |
| 19 | Brass button hover glow and press sink | Menus | custom (no DOTween) | Hover / press | Done |
| 20 | Install "pop" sparks + completion celebration; hit sparks, splinters and dust puffs | World | custom (no DOTween) | Installing station parts, tool hits | Done |

## 9. Playtest

*Filled in class on 17 December.*

| Tester | What confused them | What they liked | What I changed |
|---|---|---|---|
| Taha Berk Yıldız (classmate) | Could not find the lighthouse; the island felt too big to find the way. Suggested a minimap. Also asked for Back buttons on the in-game screens too, not only in Settings. | The UI. | **Done:** minimap added (bottom-left). Every in-game panel now has a brass **Back** button: Settings, Shop, Wardrobe and the Players roster (new button). |
| Selman Erdoğdu (classmate) | Did not know where to go. | The interfaces and the game's graphics. | **Done:** minimap with the player arrow and a pulsing lighthouse icon, so "where am I / where do I go" is visible at a glance. |
| Enes Yoraz (instructor of another course) | The game felt too dark; suggested a brighter colour palette. Not clear where the player is: add a minimap, or "You are here" map boards around the island. Suggested moving the fuel gauge out of the bottom-left (smaller, at the top) and putting the minimap in the bottom-left. | The UI. | **Done:** minimap in the bottom-left; fuel gauge moved to the top-right (next to the pocket watch) and made 40% smaller. *Planned for the final:* brighter night palette. |

**Main finding:** all three testers had trouble with navigation, so the minimap was the first fix: a north-up paper chart of the island in a brass ring (same style as the other gauges), showing the local player (red arrow, turns with the camera), the lighthouse (pulsing), the delivery chest and the other keepers. It pops in with DOTween. Checked at 16:9 and 4:3: nothing overlaps.

## 10. AI Use

Claude (Anthropic) via Claude Code was used as a coding assistant for: scripts, project restructuring, the splash screen, the settings screen, DOTween juice (menu, panels, minimap, end-screen buttons), the playtest fixes (minimap, fuel gauge, Back buttons), making Pause stop the game and adding Restart / Main Menu buttons, the naming and import-settings cleanup, compressing the gameplay video to 720p with the built-in Windows encoder, setting up the Figma board pages, and drafting this README. The playtest sessions and the gameplay recording were done by me.

## 11. Credits & Licences

| Asset | Author / Source | Licence |
|---|---|---|
| DOTween (free version) | Demigiant | [http://dotween.demigiant.com/license.php](http://dotween.demigiant.com/license.php) |
| Unity packages: Netcode for GameObjects 2.14, Unity Transport 2.7, Unity Multiplayer Services 2.5 (Relay), Input System 1.19, URP 17.3, uGUI 2.0, AI Navigation 2.0 | Unity Technologies | Unity Companion License, see link: [unity.com/legal](https://unity.com/legal) |
| Fonts: Georgia, Bahnschrift, Courier New, Segoe Print (and fallbacks) | Microsoft (Windows system fonts) | Not bundled with the project; read from the player's OS at runtime. See link: [Microsoft font FAQ](https://learn.microsoft.com/typography/fonts/font-faq) |
| 3D models, materials, textures, UI graphics, sound effects | Generated by the project's own code (Miraç Kahraman) | Original work |
| "Mirage Studio" logo | Miraç Kahraman | Original work |
