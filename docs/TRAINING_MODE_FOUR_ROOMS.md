# Four-room Training Mode (Unity)

## What it is

The title screen now has a **TRAINING** button, separate from the legacy **TEST** test range.
Choose **EASY / NORMAL / HARD** on the title first, then select TRAINING. The selected
difficulty determines the *real enemy* profile (HP, attack rates, damage, regeneration,
Boss phases), player HP, Dash timing and shotgun shell recharge.

The arena is **always the same connected four-room plan** (36×36 logical grid), no
matter the random Seed or the F3 map-size setting:

- Northwest room: X=2..16, Y=2..16 (player spawn at cell 9,9).
- Northeast room: X=19..33, Y=2..16.
- Southwest room: X=2..16, Y=19..33.
- Southeast room: X=19..33, Y=19..33.
- Four corridors, each 4 cells across, connect NW↔NE, SW↔SE, NW↔SW
  and NE↔SE. Players and NavMesh enemies can walk a complete loop.

The *same* `HellMapGenerator` grid drives the school geometry, raycasts, line
of sight, navigation, procedural wall textures and minimap, with no new hand-built
Unity scene or prefab. **Formal Easy/Normal/Hard runs still use randomized maps.**

## Controls

| Key | Training action |
| --- | --- |
| 1 | Summon 1 Rusher |
| 2 | Summon 1 Shooter (blue orbs) |
| 3 | Summon 1 Prefect (rail sniper) |
| 4 | Summon 1 Warden (delayed amber fan) |
| 5 | Summon 1 Boss (adaptive purple, amber, rail, magic cannon at 10% HP) |
| Left mouse | Fire existing Revolver / Shotgun |
| Right mouse / mouse wheel | Switch between guns |
| WASD, Shift | Normal player movement and Dash |
| R | Restart the training arena, clear enemies, reset health |
| T | Restart the same training layout and random seed |
| Esc | Pause / Resume; return to title or restart via pause menu |
| F3 | Tuning (applies on training restart) |
| M | Explored minimap |
| F10 | Smoke/diagnostics; includes `TRAINING`, `summoned`, `alive`, `kills` and `fourRooms=True` |

**1 and 2 never switch guns while Training is active**, preventing conflicts.
In standard game modes the original weapon shortcuts still work.
Legacy F4/F5/F6 debug spawning is disabled within Training and available
through the old TEST menu button.

## Enemy rules

Each keystroke adds **one living production enemy**, up to **24 simultaneous
living enemies** to keep the prototype stable. Summon again after killing one.
There is no timed wave, quota, automatic score/victory condition or time limit.
All five enemy types use their exact production enemy brain, health, movement,
hitboxes, visuals, attack scripts and current weapon / projectile service.
They alert and hunt the player immediately after spawn. Spawn positions must
be on the NavMesh and reachable, at least 4.5 logical units away, with 1.8
units clearance from living enemies. Current best effort prefers visible,
forward and about 7-unit-away positions. A failed placement shows a message
rather than placing an enemy inside a wall.

The Boss also retains its escape phases, decoys and low-HP magic cannon.
Boss blink decoys join the same training spawn cap and active actor list.
Close kills use the current formal-run reward (6 HP; 3-cell radius in Easy,
2.7 in Normal/Hard). Training has no formal Pressure meter and passes a
constant zero pressure to the production enemy controllers.

If the player dies, the normal result screen appears. RETRY restarts the
four-room Training Mode at the selected difficulty, instead of returning to
the legacy test range. Return to title clears all training enemies, beam
visuals and projectiles; selecting a formal run rebuilds the random map.

## Source files

- `HellMapGenerator.cs`: `BuildTraining`, four connected chambers.
- `HellTrainingArena.cs`: 1–5 controls, production enemy initialization and
  difficulty profile, safety checks, on-screen panel and cleanup.
- `HellGameBootstrap.cs`: training map lifecycle, selected difficulty,
  F3 apply, R/T restart, death and title transitions.
- `HellGameMenu.cs`: title TRAINING button, old TEST button, training pause
  and training retry.
- `HellWeaponController.cs`: number-key reservation while training.
- `HellRusherTrial.cs`, `HellRangedEnemyTrial.cs`,
  `HellPracticeRange.cs`: debug test spawning isolation.
- `HellPrototypeHud.cs`: correct training mode title and shortcuts.
- `HellRunDiagnostics.cs`: deterministic four-room map regeneration check
  and training counters.

## Unity Editor play-test checklist

1. Choose Normal then TRAINING. Map is fixed, with exactly four connected
   chambers and four connectors. No monsters appear until you press 1–5.
2. Press 1, 2, 3, 4, 5. Observe one enemy of each kind, pursuing and attacking.
   Confirm the Boss actually uses its purple, blue, amber and rail modes and
   shows the magic cannon when reduced under 10% HP.
3. Press each key repeatedly: the HUD count updates and blocks further
   summons once 24 living enemies are present. Dead enemies stop counting.
4. Summon enemies in every room: each spawn is reachable via a real hallway,
   not through solid walls or on top of the player.
5. Press 1 while holding the Shotgun. It must stay equipped. RMB and mouse
   wheel must switch weapons. In a formal run, number keys 1/2 still switch.
6. Test R/T, Esc pause/retry/title, F3 APPLY, and death→RETRY. The mode and
   chosen difficulty remain consistent and old enemy/laser objects disappear.
7. F10 should pass fixed-map seed regeneration, reachability and NavMesh
   checks. Old TEST should still provide its F4/F5/F6 debug trials; standard
   game modes should still make procedural maps.
8. Return to Title then select Hard for a formal run. The standard enemy
   deck and Boss counts must remain independent of Training.

**Verification:** GitHub source static checks only; real Unity Editor compiler,
NavMesh bake, gameplay pacing, screen sizing, and visual placement need
in-Editor testing.
