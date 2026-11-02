# Phase 3: Per-enemy randomized combat distance (2026-11-02)

This is a small, independently switchable AI movement experiment built on
Phase 2 narrow-corridor yielding and the earlier B cowardice system.

## What changes

All randomized preferences are sampled ONCE at enemy initialization from
a dedicated seed stream; no extra samples are taken from existing attack,
hit-reaction, navigation or cowardice RNGs.

- Shooter: randomized retreat threshold 3.3..4.9 cells and transition from
  strafe to pursue at 6.2..9.1 cells (original: 4 and 7.5).
- Prefect: randomized retreat threshold 4.3..6.0 and strafe-to-pursue at
  8.4..11.6 cells (original: 5 and 10).
- Warden: about 35% prefer to pause at a random 3.7..5.0-cell distance when
  the player is visible. Others keep the original close pursuit. The pause
  never occurs below 3.2 cells, so if the player rushes the Warden it
  continues closing into its original melee range. Holding has a small
  0.5-cell hysteresis to avoid rapid chase/stop oscillation.
- Rusher: unchanged, because it must reach the original melee range.
- Boss: unchanged; existing retreat, blink, aim and cannon rules intact.

This stage changes MOVEMENT distance decisions only. Shooter orb range,
Prefect rail conditions (3 < d < 17), Warden amber/melee conditions, damage,
cadence, regeneration, Pressure, spawning and player healing remain the same.

No tactical group coordination, crowd avoidance, new spawns or new weapon
balances were introduced.

## Toggle / comparison

Set \`HellRangedEnemyBrain.EnableRandomCombatRange = false\` to restore
the pre-Phase-3 ranged movement thresholds. It is independent of
\`HellCowardice.Enabled\` and
\`HellEnemyMovement.EnableCorridorYielding\`.

F10 logs \`combatRangeRandom\`, \`rangedAlive\`, \`wardenStandoff\` and
up to 3 enemy sample distance bands (including hold range for Warden).

## Validation checklist (Unity 6000.0.26f1)

1. Compile with the Unity Editor; verify zero C# errors.
2. In TRAINING spawn several Shooters, Prefects and Wardens, observing
   different approaches with F10 and actual movement.
3. Disable the new toggle in source and verify original thresholds 4/7.5,
   5/10, and ordinary Warden pursuit behavior.
4. Test Warden moves again if a player closes within 3.2 cells; confirm it
   can still use melee and its original five-shot amber volleys.
5. Check narrow corridors: where sidestepping is impossible, enemies may
   hold or pursue as before; do not expect a new path from this feature.
6. Compare Hard and Normal on the same seeds for encounter duration,
   average/peak local crowding, damage taken, regen loops and win rate.
7. Confirm B panic, Phase 2 yielding, Boss special attacks, and Normal
   final-spawn Boss behavior remain unchanged.

Source-level checks only were performed when committing. GitHub operations
do not compile or Play-test a Unity project.
