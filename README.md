# Candy Parkour

> A parkour game set on dinner plates where the player collects coins and jumps toward the main food.

Name: Miraç Kahraman · Student No: 240404049 · GitHub: [GitHub Username]  
Unity version: 6000.3.12f1  
Figma board: [Figma Board Link]  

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
```text
Assets/
  Scenes/     MainMenu, Lobby, Game
  Scripts/    MainMenuController.cs, SettingsController.cs
  Art/UI/     BackgroundPhoto, ExitPhoto, SettingsPhoto, GameNamePhoto, SettingsNamePhoto, PlayPhoto.
  Fonts/      None
  Prefabs/    None
