# Paint Strike 🎯

A bright 3D **paintball shooter** made in **Unity 6 (URP)** for the Game Programming final semester project.

Fight enemy paintball soldiers in a sunny **container port + construction site + brick town** map.
Play in **Third Person** or **First Person** (press **V** to switch).

![Main Menu](docs/screenshots/01_main_menu.jpg)

## Team
| Name | SAP ID |
|---|---|
| Muhammad Abbas | 67014 |
| Malik Muhammad Danish | 63275 |
| Syed Hassan Shah | 65912 |

**Course:** Game Programming — **Instructor:** Sir Muhammad Usman — Riphah International University (BS CS 5-1)

## Game Modes
- **Free Style** – endless waves of bots coming from different sides. Every wave is bigger, faster and tougher. No timer – survive and beat your high score (Top 5 leaderboard).
- **Mission** – 5 levels. Eliminate **all** enemies (including flag guards), then reach the green flag before the timer ends. Earn up to **3 stars**. **Level 5 has a Boss.**

## Screenshots
| | |
|---|---|
| ![Free Style](docs/screenshots/04_free_style.jpg) | ![Mission](docs/screenshots/05_mission.jpg) |
| **Free Style** – HUD, minimap, wave and enemy counter | **Mission 1** – timer, flag distance, objective |
| ![First Person](docs/screenshots/06_first_person.jpg) | ![Level Select](docs/screenshots/02_level_select.jpg) |
| **First person** view with the paintball marker | **Level select** with stars and locked levels |
| ![Loading](docs/screenshots/03_loading.jpg) | ![Game Over](docs/screenshots/07_game_over.jpg) |
| **Loading screen** with tips | **Game Over** screen with stats |

## Controls
| Key | Action |
|---|---|
| W A S D | Move |
| Mouse | Look / Aim |
| Left Click | Shoot paintball |
| Right Click | Aim / Zoom (sniper scope) |
| Mouse Wheel / 1-2-3 | Switch weapon (Marker, Shotgun, Sniper) |
| R | Reload |
| Shift | Sprint |
| Space | Jump |
| C | Crouch |
| G | Throw paint grenade |
| V | Switch 1st / 3rd person |
| Esc | Pause |

## Features
- Third / First person camera with zoom, recoil and camera shake
- 3 weapons: **Marker** (automatic), **Shotgun** (7 pellets), **Sniper** (scope)
- Physics-based paintballs (Rigidbody + gravity arc) with paint splats and **headshots (x2)**
- Paint grenades and exploding paint barrels
- Enemy soldiers with NavMesh AI: patrol, chase, attack, take cover, throw grenades
- Defeated enemies turn into **statues** and drop loot (health only when the player is below 50%)
- No health regeneration – health and ammo boxes around the map
- Kill streaks and kill-based powers: **Long Range**, **Speed**, rare **Mega Damage**
- Minimap, enemy counter, boss health bar, mission stars, leaderboard
- Mission intro fly-over and **"PAINT CHAMPION!"** victory celebration
- Difficulty (Easy / Normal / Hard), graphics quality, volume and mouse sensitivity settings
- Animated soldier (walk / run forwards and backwards, two-hand gun hold, crouch)
- Loading screen, Main Menu, Pause, Win and Game Over screens
- Windows build (.exe)

## Technologies
Unity 6 (6000.6.0f1) • C# • Universal Render Pipeline (URP) • AI Navigation (NavMesh) • Input System • glTFast • Animator Controllers (blend trees) • uGUI

## How to Run
**Play the build:** download the Windows build, extract the zip and run `PaintStrike.exe`.

**Open in Unity:**
1. Open the project in **Unity 6 (6000.6.0f1)** with Unity Hub.
2. Open `Assets/_PaintStrike/Scenes/MainMenu.unity`.
3. Press **Play**.

## Folder Structure
```
Assets/_PaintStrike/
  Scripts/      C# scripts (Game, Player, Weapons, Enemies, UI, Editor)
  Scenes/       MainMenu, Gameplay, GameOver
  Prefabs/      Player, Bot, Boss, Paintball, Splat, Grenade, Barrel, Pickups, Destination
  Materials/    Materials and textures
  Models/       Soldier model
  Animations/   Animator controllers and clips
  Audio/        Sound effects and music
  UI/           Sprites and fonts for menus / HUD
  Resources/    Loading screen
docs/           Project documents and screenshots
```

## Credits
- Soldier model and animations: Mixamo (free)
- Fonts: Bungee and Oswald – Google Fonts (Open Font License)
- Textures, UI sprites, sound effects and music: made by our team
