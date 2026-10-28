# 他人即地獄 / Hell Is Other People

This is the Unity migration of the verified HTML prototype **tanin_fps_work_v7_4_revolver_restart_crashfix.html**. The HTML file remains the authoritative behavioral reference. Avoid importing mechanics from the V7.5 pathfinding experiment.

## Current milestone: Phase 3 — Revolver (pending user Unity playtest)

- Unity **6000.0.61f1**, URP 17.0.4, Input System 1.14.2, AI Navigation 2.0.9.
- **Open Assets/Scenes/SampleScene.unity and press Play.** The bootstrap creates the whole temporary world at runtime. No scene setup, prefabs, imported art, or Inspector wiring is required.
- CharacterController FPS at **3.8 units/sec**, collision with real 3D walls, vertical mouse look with HTML sensitivity and pitch clamp. **Eye at 0.5 cell, body height 0.88 cell, collision radius 0.2 cell**, matching the scale of the 2D raycast rather than assuming the player is 1.65 cells tall. No sprint/jump added.
- HTML **72-degree horizontal FOV** (converted to Unity's vertical FOV based on the current aspect ratio).
- Seeded **50×50** school grid reproducing the HTML's room/hub/corridor generation rules. The geometry uses coalesced cubes to keep the number of GameObjects manageable. One HTML tile = one Unity world unit. **Wall height = 1 unit**, as in the HTML projection (`wallHeightOnScreen = projection / distance`); the first version incorrectly used 3.1-unit walls with a 1.52-unit camera.
- HP component starts at **220/220** on this temporary Easy-only playground. The player cannot take enemy damage until Phase 4; debug targets are shootable but harmless.
- **Revolver**: 44 damage, unlimited ammo, single clicks up to 4 shots/sec, held automatic fire up to 2.8 shots/sec, max ray 48 cells, first 8 cells of line-of-sight to nearest wall perfectly accurate, then 0.10 degree of triangular yaw spread per extra cell, capped at 2.4 degrees. Player pitch increases 0.022 radians when firing (prototype recoil).
- Temporary gun UI, muzzle flash, hit markers and shot/hit counters. **F4** toggles optional stationary test dummies (head/body hitboxes, 134 HP, no AI or enemy count). No test objects spawn automatically.
- Original scene/assets are preserved. Map, materials, player, view and all test objects are created at runtime.

### Testing

| Input | Result |
| --- | --- |
| Play in SampleScene | Generates new 50x50 school and player |
| First left click Game view | Locks mouse for FPS look; does not fire until mouse is released and clicked again |
| W / A / S / D | Move (normalized diagonals) |
| Mouse | FPS yaw / pitch |
| Left click / hold after locking | Revolver manual / 70%-speed held firing |
| F4 | Create or remove temporary shootable test targets in visible cells (none by default) |
| Esc | Release mouse |
| R | New seed and new school (even on death) |
| T | Replay the same seed/layout (even on death) |

**Expected:** corridors are solid/blocked by walls, there is a dark roof, movement is flat and works without falling through floors, the displayed seed stays the same on T and changes on R, and no errors appear in the Console. Compare one-cell corridors in HTML and Unity at **the same seed and 16:9 Game view**: horizontal width and collision clearance are intentionally unchanged, while height/eye level now matches the original projection. If it still feels narrow, diagnose viewpoint / viewport / wall projection before widening logical tiles.

**Not implemented in this milestone:** real enemies, shotgun, dash, enemy spawn queue, Boss, Pressure, minimap, scoring, difficulty UI, formal sound and sprites. These are subsequent phases, not missing source features.

### Source-to-Unity map

| HTML function / constant | Unity |
| --- | --- |
| generate(), rect(), hallH(), hallV(), link(), mulberry() | HellMapGenerator.cs (pure grid, seed, spawn data) |
| 3D mesh / collider / material creation | HellSchoolGeometry.cs (view adapter, disposable on restart) |
| one-cell scale contract, eye, body, wall height | HellWorldScale.cs |
| settings.mapSize (50) | HellGameBootstrap.DefaultMapSize |
| updatePlayer(), look(), settings.moveSpeed (3.8) | HellPlayerMotor.cs |
| settings.fov (72 horizontal), pitch clamp (.78 rad) | HellPlayerMotor.cs |
| player hp, death lifecycle | HellPlayerHealth.cs |
| restart(), makeSeed() (early skeleton only) | HellGameBootstrap.cs |
| fire(), revolverShotAngle(), revolver settings | HellRevolverBallistics.cs + HellWeaponController.cs |
| ray() 2D distance to wall | HellMapGenerator.WallRayDistance() |
| trace() headshot/bodyshot dispatch | HellWeaponController.cs + HellHitbox.cs + IHellDamageReceiver |
| gun() temporary visual, muzzle flash | HellRevolverView.cs |
| F4 isolated range test | HellPracticeRange.cs + HellPracticeTarget.cs |
| temporary HP/seed/crosshair UI | HellPrototypeHud.cs (replaceable view, no game state ownership) |

### Phase 3 acceptance tests (Play in SampleScene)

1. **Mouse capture**: first click while unlocked locks cursor without shooting. Release and click again: one shot fires. ESC unlocks. Check that moving mouse up actually aims up.
2. **Shooting**: click repeatedly and verify the bottom-right counters. Holding fires slower than rapid clicking. No ammo limit. The view kick is 0.022 radians per shot in the same direction as the HTML.
3. **F4**: spawn temporary dummies. Aim at the body, one hit deals 44; hit the head to deal 79.2 (1.8x). The debug dummy has 134 HP and goes away on death. The hit marker and HUD `HITS / SHOTS` counter reflect hits.
4. **Occlusion**: shooting a wall in front of a target does not damage the target. Test far visible targets: the spread uses horizontal distance to the nearest wall along the *unspread* angle, not distance to a dummy.
5. **Restart**: R new seed and T same seed rebuild the school, clear debug targets and reset shot counters. Repeated R/T must not cause ghost hits or throw Console exceptions.
6. The school remains playable with no debug targets and all original movement/collision parameters.

**NEXT = Phase 4 (Rusher)**: runtime navigation, LOS, memory, melee windup, enemy HP/regen/death. Future EnemyHealth implements `IHellDamageReceiver`, attaching `HellHitbox` to body and head. Do not make the weapon controller depend on EnemyBrain.

**RNG parity caveat:** the revolver uses exactly the HTML's Mulberry32 algorithm, twice per shot, from the same seed, but its RNG stream is isolated for now. HTML uses a shared stream also consumed by procedural enemy deck/spawns and AI. Thus shot-by-shot spread for a given seed is deterministic *within Unity* but not guaranteed to match the HTML draw sequence until those systems are migrated. Formula/distribution/rates are preserved.

### Notes on restarts

This iteration deliberately deactivates old wall colliders before scheduling old geometry for destruction. Do not modify collections inside combat/projectile iteration during death/scene reset, following the fatal-loop bug fixed in the HTML reference.

## Architecture checkpoint (after corridor-scale fix)

- **Logical map**: `HellMapGenerator` owns the seeded 2D grid, walkable-cell enumeration, spawn and look direction. No Unity GameObjects, colliders, camera or materials are created there.
- **Geometry adapter**: `HellSchoolGeometry` reads the grid to create temporary walls/floors/ceiling. It is disposable and can later be followed by a runtime NavMesh baking step.
- **Player movement** and **health** are separate MonoBehaviours; health uses a `Died` event instead of calling the restart implementation directly.
- **Composition/lifecycle**: `HellGameBootstrap` creates the components, handles R/T, owns the current seed, and replaces the map view on restart without allowing old colliders to obstruct the new run.
- **View-only UI**: `HellPrototypeHud` reads health/seed/state through a Bind API instead of owning them.
- **Known technical debt (not concealed)**: bootstrap still hardcodes SampleScene and the Easy HP preset; the temporary camera and input polling live inside the motor; there is not yet an enemy spawn service, a proper state machine, NavMesh rebake, a full difficulty profile or automated Unity play tests. Add these as their respective phases arrive rather than pretending they already exist.
- **Scope of this revision**: the walkable grid, horizontal collision radius, speed, 72-degree horizontal FOV, and seed rules stay unchanged. Only the vertical scale and architecture boundaries were corrected. The code was committed and statically reviewed, but cannot be considered Unity play-tested until you Pull and run the project in your Editor.

### Phase 3 architecture note

The muzzle/view visuals subscribe to `HellWeaponController.ShotFired`. Ballistics and damage routing are independent of presentation; `IHellDamageReceiver` has no dependency on test targets. F4 targets are explicitly diagnostic, excluded from enemy spawning, scoring and difficulty. `HellGameBootstrap` owns the run reset and clears targets before replacing map geometry. Unity Editor play verification is still required.
