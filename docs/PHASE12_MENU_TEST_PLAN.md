# Phase 12: real title, difficulty, pause and return-to-title acceptance plan

**Project:** TaninSokuJigoku / 他人即地獄
**Unity scene:** `Assets/Scenes/SampleScene.unity` (runtime-injected UI; no prefab/scene edits)
**Status:** GitHub source implemented and statically checked. **Unity Editor compilation and actual Play-mode UI verification remain pending.**

## State machine

`HellGameMenu.cs` contains both the `HellGameFlow` state and the visible screen adapter. Only **Playing** permits combat input, movement, AI and projectile updates.

| State | Input / navigation | Time.timeScale | World / GUI behavior |
| --- | --- | --- | --- |
| Title | 1/2/3 difficulty, ENTER or BEGIN, TEST RANGE, F3 SETTINGS | 0 | Player and weapon inactive; no debug spawn hotkeys; title overlay displayed |
| Playing | FPS controls; F3; Esc pauses; M map; F7/8/9 debug mode switches; R/T old direct restart | 1 | Normal gameplay, weapon/HUD/minimap and enemy combat active |
| Paused | Esc/RESUME, F3 SETTINGS, RESTART, RETURN TO TITLE | 0 | Freeze movement/AI/projectiles/run clock; title/pause GUI owns clicks; mouse unlocked |
| Results | RETRY / NEW SEED, RETURN TO TITLE, R new / T same | 0 | Existing run frozen; score/grade/kills displayed for formal runs; debug range deaths clearly labeled |

### Implementation constraints

- The menu uses 640×360 virtual coordinates and uniform scaling for wide/narrow Unity Game View sizes, backed by a **runtime-generated pixel corridor texture** (temporary visual; final illustrated title art can replace it later). Dark gray/red scheme matches the game without requiring imported UI art or altering the scene.
- The original formal `HellRunDirector.StartRun` still owns difficulty profiles, enemy deck, Bosses, Pressure, HP and full victory/loss behavior. The menu never rewrites combat numbers.
- Starting a new formal run from title/pause/results calls `run.Clear()` **before** replacing the generated map, preventing a second unwanted auto-restart from `ResetForMap`.
- Returning to Title clears all production enemies, F4/F5/F6 debug actors, in-flight projectile visuals, kill bursts and camera shake; resets player to spawn, disables input and relocks neither cursor nor firearm. No active game world runs behind Title.
- F3 from Title or Pause reuses the existing 18-field settings dialog. Opening it keeps the previous paused time scale on close. `APPLY / SAME` and `APPLY / NEW` rebuild the map but **do not** secretly transition Title/Paused to Playing. F3 is disabled on Results.
- R/T while Playing retain the old direct restart behavior. R/T while Results perform one menu-driven retry; the bootstrap suppresses the duplicate legacy restart in the same frame.
- Esc is handled by the central menu, **not** by `HellPlayerMotor`. To regain FPS mouse capture after RESUME, click inside the Game View; the first click locks instead of firing.
- TEST RANGE explicitly reactivates player and weapon after the title's input shutdown. A debug-range death now produces a result screen, and retry uses the proper debug range rather than launching a formal Easy run.

## Manual smoke cases

| Case | Steps | Expected |
| --- | --- | --- |
| T1 | Pull → Unity Play | Title is first, mouse unlocked; player cannot shoot/move; no enemy spawns |
| T2 | Click Easy/Normal/Hard | Selection highlight moves; count/HP/Boss descriptions agree with difficulty/F3 settings |
| T3 | Select Hard → BEGIN → F10 | Hard run starts with 36 planned enemies, 2 Bosses; FPS movement and weapon work |
| T4 | In a run press Esc | PAUSED overlay, cursor unlocked, timer/AI/projectiles do not advance |
| T5 | Leave paused for 10 real seconds | HP, spawn clock, dash timers and enemy positions unchanged |
| T6 | Esc or RESUME, click Game View | Pause disappears; first click locks cursor, gun does not fire from that same click |
| T7 | Pause → F3 SETTINGS → change sensitivity → CLOSE | Remains PAUSED; slider value used after RESUME |
| T8 | Title → F3 SETTINGS → APPLY / SAME | Remains Title; map/Seed updated; controls remain disabled |
| T9 | Pause → RESTART | Current mode starts fresh on a new Seed, only one production queue exists |
| T10 | Pause → RETURN TO TITLE | Title appears; no visible active enemies/bullets; cursor free |
| T11 | From Title start Normal after a Hard run | No old Boss/decoy, Pressure reset, 36 fresh Normal enemies |
| T12 | Win a full run | ALL QUIET screen with grade, kills, score, RETRY and RETURN TO TITLE |
| T13 | Die mid-projectile volley | CONSUMED screen, no crash or additional HP damage, R/T and menu buttons work |
| T14 | Results → R / T | R new seed, T same seed; no double restart or duplicated queues |
| T15 | Title → TEST RANGE → F4/F5/F6 | Old debug test waves still spawn, without counting toward formal wins |
| T16 | Die in TEST RANGE | TEST CONSUMED, with working debug retry and RETURN TO TITLE |
| T17 | Title / Pause while pressing F4–F9 / M | No hidden test spawn, difficulty swap or minimap updates |
| T18 | Resize Game View (640×360 / 1280×720 / wide window) | Menu buttons remain clickable; text and borders not cut off |
| T19 | Repeat 15 cycles: Title → Hard → pause → Title | No duplicate menus, cameras, enemies, orphaned projectiles or falling FPS |
| T20 | Stop Unity Play while Title/F3/Pause is displayed | Time.timeScale restored to 1; Unity Editor no longer frozen |

## Error reporting

For unexpected behavior, attach the full Unity Console error and the state/sequence that triggered it. In Play, run **F10** during gameplay to report `HELL F10 SMOKE ...` plus seed, map, ammo, live/pending enemy counts and NavMesh state.

**Known limitation:** The UI currently uses Unity IMGUI with a generated backdrop, not a finalized illustrated image, localized text assets, controller navigation or a standalone title Scene. Its state transitions are functional code but need visual/interaction verification inside Unity Editor.
