# Paint Strike 🎯

A bright 3D **paintball shooter** made in **Unity 6 (URP)** for the Game Programming final semester project.

Fight enemy paintball bots in a sunny **container port + construction site + brick town** map.
Play in **Third Person** or **First Person** (press **V** to switch).

## Team
| Name | SAP ID |
|---|---|
| Muhammad Abbas | 67014 |
| Malik Muhammad Danish | 63275 |
| Syed Hassan Shah | 65912 |

**Course:** Game Programming — **Instructor:** Sir Muhammad Usman — Riphah International University (BS CS 5-1)

## Game Modes
- **Free Style** – endless waves of bots. Waves get bigger and faster. No timer. Game over when you are hit too many times. Beat your high score!
- **Mission** – 5 levels. Reach the green destination before the timer ends. Bots spawn at random points on every try. **Level 5 has a Boss.**

## Controls
| Key | Action |
|---|---|
| W A S D | Move |
| Mouse | Look / Aim |
| Left Click | Shoot paintball |
| R | Reload |
| Shift | Sprint |
| Space | Jump |
| V | Switch 1st / 3rd person |
| Esc | Pause |

## Features (in progress)
- Third / First person camera switch
- Physics-based paintballs (Rigidbody + gravity arc) with paint splats
- Enemy AI bots using NavMesh (patrol, chase, shoot)
- Health, ammo, score, timer, high score
- Main Menu, Level Select, Settings, Pause, Win and Game Over screens
- Windows build

## How to Run
1. Open the project in **Unity 6 (6000.6.0f1)** with Unity Hub.
2. Open `Assets/_PaintStrike/Scenes/MainMenu.unity`.
3. Press **Play**.

## Folder Structure
```
Assets/_PaintStrike/
  Scripts/      C# scripts (Player, Weapons, Enemies, Game, UI, Editor)
  Scenes/       MainMenu, Gameplay, GameOver / Win
  Prefabs/      Player, Bot, Paintball, Splat, pickups
  Materials/    Colours and paint materials
  Models/       3D models
  Animations/   Animator controllers and clips
  Audio/        Sound effects and music
  UI/           Sprites and fonts for menus/HUD
docs/           Project status, report, screenshots
```

## Status
See [`docs/PROJECT_STATUS.md`](docs/PROJECT_STATUS.md).
