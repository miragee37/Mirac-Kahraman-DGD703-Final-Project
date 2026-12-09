# Candy Parkour

> A parkour game set on dinner plates where the player collects coins and jumps toward the main food.

Name: Miraç Kahraman · Student No: 240404049 · GitHub: [miragee37]  
Unity version: 6000.3.12f1  
Figma board: [https://www.figma.com/design/guRyFOCGyR5gi3mvwv52MH/DGD703-final?node-id=14-31&t=a8gBkQMaFkQqokzi-1]  

## 1. Concept
An obstacle course game where the player advances by jumping across dinner plates. Across various levels, the player heads toward a different main food item in each stage while collecting gold coins along the way. Stars are earned based on the amount of gold collected.

## 2. Core Mechanic
- The player: Moves around, jumps over plates, and collects gold coins placed on plates while heading toward the main food.
- Win when: The player reaches the finish / main food.
- Lose when: The player dies 3 times.

## 3. Controls
| Key / Input | Action |
|-------------|--------|
| W / A / S / D | Move |
| Mouse | Look around |
| Space | Jump |

## 4. UI Vision
- What should the UI feel like? Playful, sweet, and rosy with bouncy candy-inspired feedback.
- Which games inspired your UI and what did you take from each? Inspired by Candy Crush's colorful candy aesthetic and visual appeal, adapted into a parkour game experience.
- How does your UI help the player? What can they understand at a glance? Clear, high-contrast buttons and visual cues help the player immediately recognize actions like Play, Settings, and Exit, as well as transition cleanly between screens.

## 5. Style Guide
- Font(s): LiberationSans
- Colours: #CE306A (Play button and game title accent), alongside rosy/pastel candy UI tones
- Button style: Rounded, juicy interactive UI buttons with hover scale and click feedback
- Reference resolution: 1920 × 1080, Match 0.5

## 6. Project Structure
text
Assets/
  Scenes/     SplashScreen,MainMenu, Lobby, Game (scenes in build order.)
  Scripts/    GearButtonJuice.cs, MainMenuController.cs, MainMenuEntrance.cs, PlayButtonAction.cs, PlayButtonHoverFade.cs, RectangleFillBar.cs, SettingsController.cs, SplashLoader.cs, StayInflatedOnHover.cs, TitleBreathing.cs
  Art/UI/     BackgroundPhoto, ExitPhoto, SettingsPhoto, GameNamePhoto, SettingsNamePhoto, PlayPhoto.
  Fonts/      None
  Prefabs/    None
  
## 7. Screen List
1-SplashLogo / title, loading progress bar, percentageMain Menu (auto)In Unity
2-Main MenuGame title, Play, Settings, QuitGame, Settings In Unity
3-SettingsVolume slider, music toggle, quality dropdown, BackMain Menu / Pause Planned
4-Game HUDScore, time, lives, Pause buttonPause, Game Over / Win Planned
5-PauseResume, Settings, Main MenuGame, Settings, Main MenuPlanned
6-Game Over / WinResult (Win/Lose), score, Restart, Main MenuGame, Main Menu Planned

## 8. Juice List
1-Main Menu buttonsPunch scaleClickDOPunchScalen In Unity
2-TitleBreathingAlways (loop)DOScale + SetLoops(-1, LoopType.Yoyo) In Unity
3-Splash barProgress fill / width animationScene startSplashController / RectangleFillBar In Unity
4-Score textPopScore changesDOPunchScalePlanned
5-Game Over / Win panelScale in + fadeGame endsDOScale, DOFade Planned

## 9. Playtest

## 10. AI Use
I used Gemini for generate images for the game, asked questions "how can i do this" and scripts.
# 11. Credits & Licences
DOTween: Demigiant (Unity Asset Store / package — keep in its own plugin folder)

Fonts / UI sprites / audio: Unity original


