# 他人即地獄 / Hell Is Other People

This is the Unity migration of the verified HTML prototype **tanin_fps_work_v7_4_revolver_restart_crashfix.html**. The HTML file remains the authoritative behavioral reference. Avoid importing mechanics from the V7.5 pathfinding experiment.

## Current milestone: Phase 1 + map skeleton (Phase 2)

- Unity **6000.0.61f1**, URP 17.0.4, Input System 1.14.2, AI Navigation 2.0.9.
- **Open Assets/Scenes/SampleScene.unity and press Play.** The bootstrap creates the whole temporary world at runtime. No scene setup, prefabs, imported art, or Inspector wiring is required.
- CharacterController FPS at **3.8 units/sec**, collision with real 3D walls, vertical mouse look with HTML sensitivity and pitch clamp. No sprint/jump added.
- HTML **72-degree horizontal FOV** (converted to Unity's vertical FOV based on the current aspect ratio).
- Seeded **50×50** school grid reproducing the HTML's room/hub/corridor generation rules. The geometry uses coalesced cubes to keep the number of GameObjects manageable. One HTML tile = one Unity world unit.
- HP component starts at **220/220** on this temporary Easy-only playground; no damage source exists before enemy integration.
- Original scene/assets are preserved. Map, materials, player and camera are created at runtime.

### Testing

| Input | Result |
| --- | --- |
| Play in SampleScene | Generates new 50x50 school and player |
| Left click Game view | Locks mouse for FPS look |
| W / A / S / D | Move (normalized diagonals) |
| Mouse | FPS yaw / pitch |
| Esc | Release mouse |
| R | New seed and new school (even on death) |
| T | Replay the same seed/layout (even on death) |

**Expected:** corridors are solid/blocked by walls, there is a dark roof, movement is flat and works without falling through floors, the displayed seed stays the same on T and changes on R, and no errors appear in the Console.

**Not implemented in this milestone:** left-hand weapon, shotgun, dash, enemy spawn queue, combat, Boss, Pressure, minimap, scoring, difficulty UI, audio, sprites. These are subsequent phases, not missing source features.

### Source-to-Unity map

| HTML function / constant | Unity |
| --- | --- |
| generate(), rect(), hallH(), hallV(), link(), mulberry() | HellMapGenerator.cs |
| settings.mapSize (50) | HellGameBootstrap.DefaultMapSize |
| updatePlayer(), look(), settings.moveSpeed (3.8) | HellPlayerMotor.cs |
| settings.fov (72 horizontal), pitch clamp (.78 rad) | HellPlayerMotor.cs |
| player hp, death lifecycle | HellPlayerHealth.cs |
| restart(), makeSeed() (early skeleton only) | HellGameBootstrap.cs |

### Next step

Port Revolver as hitscan: 44 damage, manual 4 shots/sec vs hold 70%, 8m guaranteed accuracy followed by triangular spread capped at 2.4 degrees. Then Rusher, with AI Navigation fitted to this runtime-generated maze. Keep regeneration and staged spawns for their planned phases.

### Notes on restarts

This iteration deliberately deactivates old wall colliders before scheduling old geometry for destruction. Do not modify collections inside combat/projectile iteration during death/scene reset, following the fatal-loop bug fixed in the HTML reference.
