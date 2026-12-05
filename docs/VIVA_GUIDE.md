# Paint Strike – Viva Guide

Short, simple answers. Read once before the viva.

## 1. Game in one line
**Paint Strike** is a 3D paintball shooter in Unity 6 (URP). You fight AI bots in a container port, construction site and brick town. There are two modes: **Free Style** (endless waves) and **Mission** (5 levels with a timer, and a Boss in Level 5).

## 2. Guideline checklist (what to show)
| Requirement | Our answer |
|---|---|
| 3 scenes | **MainMenu**, **Gameplay**, **GameOver** (Win and Lose share it) |
| Player | Soldier with CharacterController (`PlayerController.cs`) |
| 5 interactive objects | Bots, Boss, Health pickup, Ammo pickup, Paint barrel, Destination flag |
| 5+ scripts | 20 runtime scripts (see the list below) |
| 3+ prefabs | Player, Bot, Boss, Paintball, Splat, Pickups, Barrel, Destination, FX |
| 2 input actions | `PaintStrikeControls.inputactions`: Move, Look, Fire, Reload, Jump, Sprint, SwitchView, Pause |
| 2 collisions, Rigidbody/Collider | Paintball `OnCollisionEnter` (damage + splat); pickups and destination `OnTriggerEnter` |
| 2 animations | Character **Animator with a Blend Tree** (Idle/Walk/Run), pickup float/spin Animator, HUD banner pop, menu title animation |
| 4 UI elements | Health bar, ammo, score, timer, crosshair, objective arrow, boss bar, menus |
| 5 mechanics | Move/sprint/jump, shoot + reload, camera switch, AI enemies, waves, timer + destination, pickups, exploding barrels |
| Score / timer / health | All three are on the HUD |
| 2 SFX | shoot, splat, hurt, pickup, reload, explode, wave, win, lose + music |
| Win / fail / restart | Mission: reach the flag = win; time up or eliminated = fail. Free Style: eliminated = game over. Retry / Next Level / Main Menu buttons |
| Windows build | `Builds/Windows/PaintStrike.exe` |

## 3. Scripts – what each one does
**Player**
- `PlayerController` – reads the Input System actions; moves with a CharacterController; gravity + jump (v = √(2gh)); shoots, reloads, pauses.
- `CameraRig` – third-person over-the-shoulder camera with wall collision (SphereCast), and first-person mode. `GetAimPoint()` raycasts from the screen centre (the crosshair).

**Weapons**
- `PaintGun` – fire rate, magazine, reload (coroutine), spread. Spawns Paintball prefabs. Used by the player AND the bots.
- `Paintball` – Rigidbody bullet with a gravity arc. On collision: damages the other team's Health, leaves a splat, plays a sound.
- `SplatDecal` – paint mark on walls. Keeps only the newest N splats (performance).
- `HandAttach` – keeps the gun in the character's right hand and points it at the aim point.

**Enemies**
- `BotAI` – state machine **Patrol → Chase → Attack** with a NavMeshAgent. Sight = distance + field of view + raycast (no wall in between). Strafes while shooting. Flashes white when hit. The Boss uses the same script with bigger values.

**Game**
- `GameManager` – spawns the player, starts the selected mode, keeps score/time, pause, ends the match, loads GameOver.
- `GameSession` (static) – keeps data between scenes (mode, level, last result) and saves the high score and unlocked level with **PlayerPrefs**.
- `WaveSpawner` – Free Style: every wave adds more bots and makes them faster, more accurate and more damaging (with caps).
- `MissionDirector` – Mission: level data (start, destination, time, bot count). Spawns bots at **random points along the route** every try. Level 5: spawns the Boss and locks the flag until the Boss dies.
- `Destination` – trigger zone; the player enters it → win.
- `Pickup` – Health / Ammo trigger.
- `PaintBarrel` – explodes when shot: `OverlapSphere` area damage + splats.
- `Health` – shared by player, bots and barrels; uses **events** (OnDamaged, OnDied).
- `CharacterAnimator` – sends speed to the Animator ("Speed" parameter of the blend tree).
- `AudioManager` – plays SFX (2D and 3D) and music.

**UI**
- `HUD`, `PauseMenu`, `MainMenuUI`, `GameOverUI`.

**Editor tool**
- `PaintStrikeBuilder` (Scripts/Editor) – our editor tool that builds the map, prefabs, UI and scenes from code. Menu: *Paint Strike > Build Everything*. This keeps everything consistent and easy to rebuild.

## 4. Likely questions
**Q: How does the enemy see the player?**
It checks the distance, then the angle (field of view), then shoots a raycast from its eyes to the player's chest. If the first thing the ray hits is the player, it can see you.

**Q: How do bots find a path?**
The map has a baked **NavMesh** (NavMeshSurface). Containers and buildings are marked "Not Walkable", so the NavMeshAgent walks around them.

**Q: Why Rigidbody for paintballs and not a raycast?**
Real paintballs are slow and drop with gravity. A Rigidbody gives a visible arc and real travel time. Continuous collision detection stops fast balls from passing through walls.

**Q: How is friendly fire stopped?**
Every Health and every Paintball has a **Team** (Player / Enemy / Neutral). A ball only damages a Health of a different team. The shooter's own colliders are ignored with `Physics.IgnoreCollision`.

**Q: How does the camera switch work?**
`CameraRig.SetFirstPerson()` moves the camera to head height, shows the first-person gun, hides our body (only the shadow stays) and changes the field of view. Press **V**.

**Q: How are levels different if it is one map?**
Each level has its own start point, destination, timer, number of bots and bot speed/fire rate. Bots spawn at random places on every try. Level 5 adds the Boss.

**Q: How do you keep good FPS? (CCPC 1)**
Graphics setting (Low/Medium/High) changes the quality preset, shadow distance and max splats. Splats are recycled. Max 12 bots alive. Map objects are static (batching).

**Q: How is data passed between scenes?**
The static `GameSession` class keeps the mode, level and result. PlayerPrefs saves the high score and unlocked levels.

**Q: What are events and why use them?**
`Health` raises `OnDamaged` / `OnDied`. The HUD, BotAI and GameManager listen. Health does not need to know who is listening, so the systems stay separate (loose coupling).

## 5. Credits / assets
- Characters: Soldier and X-Bot (Mixamo models from the three.js examples), imported with **glTFast**.
- Textures, UI icons, sound effects and music: made for this project (generated).
- Fonts: Bungee and Oswald (Google Fonts, free license).
