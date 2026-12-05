# Paint Strike – CCPC Mapping

| CCPC | Where it appears in Paint Strike |
|---|---|
| **CCPC 1 – Performance vs graphics trade-off** | Settings has **Graphics: Low / Medium / High**. It changes the URP quality preset, shadow distance (25 / 60 / 110 m) and the max number of paint splats (40 / 80 / 150). Old splats are removed (queue). Wave mode caps alive bots at 12. Map objects are **static** for batching. |
| **CCPC 2 – Intelligent enemy behaviour (AI)** | `BotAI.cs` is a state machine: **Patrol → Chase → Attack**. It uses **NavMesh** path-finding, a **field-of-view check** and a **raycast line-of-sight** check. Bots strafe left/right while shooting, aim with error (accuracy), remember where they last saw the player and react when hit. The **Boss** uses the same AI with higher health, spread fire and longer sight. |
| **CCPC 3 – Physics simulation** | Paintballs are **Rigidbody** objects: gravity gives a real **arc**, continuous collision detection stops tunnelling, `OnCollisionEnter` applies damage and places splats. Player uses a **CharacterController** with gravity and jump (v = √(2gh)). Paint barrels use `Physics.OverlapSphere` for area damage. |
| **CCPC 8 – Many interdependent systems** | GameManager ↔ WaveSpawner / MissionDirector ↔ BotAI ↔ PaintGun ↔ Paintball ↔ Health ↔ HUD ↔ AudioManager. Systems talk through **events** (`Health.OnDamaged`, `OnDied`, `BotAI.OnBotDied`) so they stay loosely coupled. GameSession carries data between the 3 scenes and saves progress with PlayerPrefs. |
| **CCPC 5 – Conflicting requirements (difficulty vs fun)** | Free Style difficulty grows each wave (count, speed, fire rate, damage, accuracy) but has caps and pickups so it stays fair. Mission bots spawn at **random** positions every retry so levels stay fresh. |
