# B prototype: random cowardice (2026-11-02)

The B experiment is implemented for Rusher, Shooter, Prefect and Warden,
including the same enemy brains in TRAINING. Boss keeps its original
HP-threshold retreat / blink / cannon behaviors.

## Rules

- Per enemy personality weights: calm 15% (0.5x), ordinary 55% (1x),
  frightened 25% (1.5x), extreme 5% (2x).
- On resolving each melee attack or launching a volley: 3% base chance.
- On receiving a hit: 8% base chance. Hit callbacks within 0.09 seconds
  count as one ordinary damage event, preventing a 12-pellet shotgun
  blast from being treated as 12 panic rolls.
- First crossing 35% maximum HP: 35% base chance; this is evaluated once.
  If damage and low HP occur together, combine probabilities in one roll.
- Retreat speed: `HellCowardice.RetreatSpeedMultiplier = 1.85f` times
  each enemy's difficulty/Pressure-adjusted basic movement speed (previously
  1.10x). The four types retain exactly their original speed ratios.
  At default F3 enemy speed 1.0 and Hard Pressure 0, the unweighted
  four-type average is ~2.60 cells/s: Rusher 3.84, Shooter 2.49,
  Prefect 2.17, Warden 1.90. Hard Pressure 100 raises these by 16%
  (~3.02 cells/s average). Player walk remains 3.8 cells/s.
  These are requested NavMesh speeds, not guaranteed actual displacements.
- Retreat duration: 2.5-4.5 seconds, or 5-8 on the critical HP trigger.
- Once a retreat starts, wait for its end plus 8 seconds before another.
- Seek a reachable location roughly 4-8 world units away and at least
  1.5 units farther from the player. Prefer positions without line of sight.
  If no route exists, do not enter the retreat state.
- While retreating, regular attacks and windups are **not disabled**.
  The brain merely substitutes retreat travel for usual chase/strafe.
  Dead enemies never retreat. The retreat does not despawn anyone.
- The initial roster, HP, enemy regeneration, Pressure, spawn cadence,
  attack damage/cooldowns, and player close-range kill heal are unchanged.

## Toggle and diagnostics

Set `HellCowardice.Enabled = false` in code to restore original regular
enemy behavior (or change the static default to false before Play Mode).
F10 reports `cowardEnabled` and `cowardFleeing`; Console logs each retreat
as `HELL COWARD`. This is a source-level toggle, not an F3 menu setting.

## Editor checks still required

1. Import/recompile with Unity 6000.0.26f1, verify zero errors.
2. Training: spawn each regular type, hit it repeatedly, then trigger
   different attack patterns; confirm panic fires but no enemy disappears.
3. Verify the first 35% HP crossing can cause a longer retreat and
   repeated same-frame shotgun pellets do not cause repeated rolls.
4. Try narrow single-cell corridors: fleeing must not cause a navigation
   deadlock; enemies unable to find a retreat route continue attacking.
5. Compare Hard/Normal with `Enabled=true` and `Enabled=false` on
   identical map seeds, including kill count, clear time, damage, Pressure,
   simultaneous nearby enemies and last-survivor hunting time.

No local Unity Editor / Play Mode compile or testing has been performed.
