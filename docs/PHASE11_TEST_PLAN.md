# Phase 11: Unity Play-mode QA and regression checklist

**Project:** TaninSokuJigoku / 他人即地獄
**Unity target:** 6000.0.61f1, URP
**Status:** Code integrated into GitHub. Static source checks performed by the assistant; **Unity Editor compilation, actual gameplay and performance profiling have not been performed here**.

## The fixed game-breaking risks

1. **Lost NavMesh spawn silently counted:** `HellRunDirector.SpawnDue()` previously dequeued a pending enemy and incremented `Spawned` even when `Spawn()` aborted on NavMesh placement failure. A run could then report an incorrect total and eventually call ALL QUIET without spawning all planned combatants. Now `Spawn()` returns true/false; pending requests remain queued on failure, are retried in 0.5 seconds, and `SpawnRetries` records errors. This explicitly favors a diagnosable incomplete run over a false victory.
2. **Inaccessible floor cells in random layout:** The formal enemy queue previously selected from all `WalkableCells` whether or not a floor was connected to player spawn. Now a BFS from the actual generated player spawn chooses only reachable floor cells for initial placement and retry fallbacks. This does not change world generation or Seed, only which cells are eligible for enemy placement.
3. **Debugging impossible without Editor inspection:** Added a read-only **F10 smoke report** that checks the current generated school and run state while playing, with no restart, enemy spawn or modifications to combat values.

## F10 smoke report

**Press F10 while Unity is in Play mode, outside F3**, then open Window → General → Console. The message begins:

`HELL F10 SMOKE PASS checks=N/N | seed=... map=... reachable=N/N ...`

If any condition fails it says `HELL F10 SMOKE WARN` and lists specific failures; copy the **complete Console line** when requesting a repair. Checks include:
- NavMesh registered; current player is on an open grid cell and can project onto the NavMesh;
- Map size between 36 and 72; all walkable grid cells reachable from the spawn; re-generating the same Seed produces the same exact walls;
- Health in [0, max], magazine between 0 and capacity, Dash charges 0–2; minimap size matches school;
- In formal runs, `Spawned + Pending == Total` (original planned enemies only, excluding additional Boss decoys), alive count bounded by spawned plus decoys, Hard 36 and Boss count at most 2;
- Victory can only occur with no remaining living or pending enemies.
- On a failed NavMesh spawn, `spawnRetries` rises and `pending` stays nonzero; it should never silently disappear from Remaining.

The F10 report is **a runtime invariant check, not proof of a successful 36-enemy playthrough**. Connectedness of the original generator can vary by Seed. Disconnected floor cells are reported, but the spawn safeguard prevents formal enemies from being placed there.

## Manual test matrix

| ID | Setup | Action | Expected |
| --- | --- | --- | --- |
| A1 | Play, debug lobby | F10 | PASS, HP=220/220, shells=3/3, dash=2, map=50×50 |
| A2 | Play, debug lobby | F4 dummy, shoot its body and head | body/head damage, single hit marker, kill flash; no enemy scoring |
| A3 | F5 then F6 | Fight Rusher, Shooter, Prefect, Warden | red/gold double-swing arcs, distinct enemy missiles and warnings, no Console exceptions |
| B1 | F7 Easy | Watch first 10 spawns, then later ones | 30 planned by default; initial spawn ~1.5s, first 10 ~1.5s apart, later every .75s |
| B2 | F8 Normal | Fire, evade, press F10 | 36 planned, HP=150, Pressure increments, no spawn count loss |
| B3 | F9 Hard | Attack Boss through health thresholds | 36 planned including 2 Bosses, withdraw at 2/3 and 1/3, purple rail/fans, blink decoy |
| B4 | F9, Boss decoy alive | Clear other enemies | No ALL QUIET until every living decoy dies, even if original 36 finished spawning |
| B5 | Any run | Die while multiple enemy bullets travel | CONSUMED, cursor unlocked, no freeze/crash, R/T works |
| B6 | Any run | Kill final enemy as shotgun pellets land | ALL QUIET once, no null access or double-counted kill, F10 Remaining=0 |
| C1 | F3 open mid-projectile/strike | Let real time pass, close | Player, enemy movement, projectiles and timers paused, then resume correctly |
| C2 | F3, mouse 0.25x then 2.00x | Close panel, move mouse | Horizontal and vertical sensitivity respond immediately; no restart required |
| C3 | F3, capacity 8, Easy count 4, size 36 | APPLY / SAME; F7; F10 | Same Seed, 36×36 school, 8 shells, exactly 4 queued enemies |
| C4 | F3, Normal count 80, size 72 | APPLY / NEW; F8; F10 repeatedly | 80 planned, no false victory; report spawnRetries if placement fails |
| C5 | F3, Easy count 4 | APPLY / NEW; F9 | Hard still exactly 36, with two Bosses |
| D1 | Explore with M on | Walk, rotate, close/reopen M | Fog reveals only seen floors and walls, player icon aligns with camera yaw |
| D2 | Explore and clear a few rooms | T then M | Identical Seed/layout, explored fog cleared |
| D3 | Repeat D2 | R then M | Fresh Seed, fresh fog, no old enemies or UI |
| D4 | During Boss blink or projectile hit | R/T repeatedly, press F10 | No old decoys, stranded bullets, obsolete map/NavMesh or missing player position |
| E1 | Game View 640×360, 1280×720, free aspect | Compare HUD/F3/M | F3 fully usable, map and battle readout do not cover crosshair/weapon |
| E2 | 30–80 active or dead entities | Unity Profiler CPU/Memory | No unbounded frame-time/memory increase over restarts; note actual measured values |

## Bug report template

- **Unity Console error/warning**: paste full text and the first script+line.
- **Exact steps**: Seed, map size, difficulty, F3 overrides, input sequence and when it occurred.
- **F10 Console report**: run F10 immediately before/after if possible, paste the entire `HELL F10 SMOKE ...` line.
- **Expected vs actual**: one sentence each.
- **Screenshot/video**: especially for HUD occlusion, projectile/arc effects, frozen AI, unspawned enemies or input capture.

## Next work after QA

Only resolve **observed Editor exceptions and confirmed playthrough failures**, with the above report as reproduction data. No large new visual or combat features should be stacked onto an unverified build.
