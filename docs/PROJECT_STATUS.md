# Paint Strike – Project Status (updated 5 Dec 2026)

## Goal
Final semester Unity project (Game Programming, Sir Muhammad Usman). Bright 3D paintball shooter meeting every guideline requirement.

## Decisions
- Unity 6 (6000.6.0f1), URP, new Input System, glTFast for the Soldier model.
- Modes: Free Style (endless multi-direction waves) and Mission (5 levels: kill ALL enemies, then reach the flag; Boss in Level 5).
- GAME IS FEATURE-COMPLETE. No more gameplay changes unless a bug is found.
- GitHub: https://github.com/abbas236212/PaintStrike (private for now; make public before LinkedIn). 6 commits so far.

## Done
- Player: move/sprint/jump/crouch (C), 1st/3rd person (V), right-click zoom + sniper scope, 3 weapons (wheel / 1-2-3), paint grenades (G), recoil, footsteps.
- Two-hand gun holding (ArmIK), Animator blend tree (walk/run forwards + backwards).
- Bots: soldiers, NavMesh AI (patrol/chase/attack/strafe), cover when hurt, throw grenades, flinch, paint coverage, become statues with smart loot.
- Headshots, kill streaks, kill-based powers (Long Range, Speed, rare Mega Damage).
- Free Style waves; Mission: 5/7/9/11/12 enemies + flag guards, minimap, enemy counter, intro fly-over, victory celebration "PAINT CHAMPION!", stars.
- Health boxes on map (respawn), no health regen.
- UI: Main Menu, Settings (name, volume, sensitivity, graphics, difficulty), Leaderboard, How To Play, Level Select with stars, HUD, Pause, Loading screen, Game Over.
- Docs: VIVA_GUIDE.md, CCPC_MAPPING.md, LINKEDIN_POST.md, first report draft (Word + PDF).

## Pending (next session)
1. Windows .exe: turn OFF Smart App Control on this laptop (it blocks Unity.Linker.Api.dll), then Paint Strike > Build Windows EXE.
2. Report final (Word + PDF): user's cover page format, new screenshots, GitHub link, all new features.
3. Team contribution section (user will say who did what).
4. LinkedIn: final text + screenshots + short gameplay video; make repo public.
5. Viva preparation: update VIVA_GUIDE.md with new scripts/features.

## Notes
- Burst compilation is OFF (Smart App Control blocks Burst JIT dlls).
- Testing tools: Paint Strike > Unlock All Levels / Reset Progress.
