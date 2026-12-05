# Paint Strike – Project Status

## Goal
Final semester Unity project (Game Programming, Sir Muhammad Usman). Bright 3D paintball shooter that meets every guideline requirement.

## Decisions
- Engine: Unity 6 (6000.6.0f1), Universal 3D (URP), new Input System.
- Camera: Third person + First person, switch with **V**.
- Theme: Container port + construction site + Georgopol-style brick town, daytime, bright.
- Modes: **Free Style** (endless faster waves, no timer, score + high score) and **Mission** (5 levels, timer, destination, random bot spawn points every retry, Level 5 Boss).
- Scenes: MainMenu, Gameplay (FreeStyle + Mission levels), GameOver/Win.

## Guideline checklist
| Requirement | Plan | Done |
|---|---|---|
| 3 scenes | MainMenu, Gameplay, GameOver/Win | ☐ |
| 1 player | Paintball soldier | ☐ |
| 5 interactive objects | Bots, Boss, ammo/health pickups, destination flag, exploding paint barrels | ☐ |
| 5 C# scripts | Player, Camera switch, Gun, Paintball, Bot AI, GameManager, UI... | ☐ |
| 3 prefabs | Player, Bot, Paintball, Splat, Pickup | ☐ |
| 2 input actions | Move, Look, Fire, Reload, Jump, Sprint, SwitchView, Pause | ☐ |
| 2 collisions + Rigidbody/Collider | Paintball hits, pickups, destination trigger | ☐ |
| 2 animations | Character idle/run/shoot, UI/pickup animations | ☐ |
| 4 UI elements | Health bar, ammo, score, timer, crosshair, menus | ☐ |
| 5 mechanics | Move, shoot, reload, AI, waves, timer, pickups, view switch | ☐ |
| Score/timer/health | Yes | ☐ |
| 2 SFX | Shoot, hit, pickup, win, lose | ☐ |
| Win / fail / restart | Mission win/fail, Free Style game over, restart buttons | ☐ |
| Windows build | .exe | ☐ |

## Phases
- [x] Phase 0 – Unity project created
- [x] Phase 0 – Folders, docs, .gitignore, README (GitHub repo pending)
- [x] Phase 1 – Player (move, jump, sprint, TP/FP switch) – first version working
- [x] Phase 2 – Shooting (paintball physics, splats, ammo, reload) – first version working
- [x] Phase 3 – Bots (NavMesh AI, health, Animator blend tree) – first version working
- [x] Phase 4 – Map (container port + construction + brick town) – built by Editor builder
- [x] Phase 5 – Free Style waves – working
- [~] Phase 6 – Mission mode (5 levels + Boss) – Level 1 tested, 2-5 + Boss need testing
- [x] Phase 7 – UI & scenes (MainMenu, Gameplay, GameOver, HUD, Pause, Settings, Level Select)
- [ ] Phase 8 – Sound & polish
- [ ] Phase 9 – Build & test
- [ ] Phase 10 – Report, CCPC, LinkedIn, viva guide

## Notes
- Windows Smart App Control blocks Burst JIT dlls → Burst compilation turned off (warning only, game still works).

## How the project is built
- Menu **Paint Strike > Build Everything** (Scripts/Editor/Builder_*.cs) creates materials, prefabs, map, NavMesh, UI and the 3 scenes.
- Characters: Soldier.glb (player) + Xbot.glb (bots/boss) imported with glTFast (com.unity.cloud.gltfast), Animator Controller with Speed blend tree.
- Textures, UI sprites and sounds are original, generated for this project.

## Next steps
- Test Mission Levels 2-5 and the Boss; balance difficulty.
- Polish (muzzle flash, more SFX), check performance on Low/High graphics.
- GitHub repo + first commit, Windows build, report + CCPC, LinkedIn post, viva guide.
