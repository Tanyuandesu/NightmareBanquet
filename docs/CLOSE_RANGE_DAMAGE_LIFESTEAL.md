# Close-range damage lifesteal replaces close-kill healing

The target is approximately 10 HP for an entire normal enemy's HP bar,
if ALL of its HP is damaged within the close-range radius. This is not
10 HP per bullet or an automatic 10 HP per kill.

## Rules

- Formula: `heal = 10 * realEnemyHpRemoved / enemyMaxHp`.
- Range: Easy 3.0 cells, Normal/Hard 2.7 cells, measuring the horizontal
  distance between the player's root and the enemy's root on each hit.
- Effective damage is captured from the enemy's HP before and after
  `HellHitbox.ApplyShot`. Overkill damage, later pellets hitting a dead
  enemy, and hits against inanimate practice dummy targets grant NO extra HP.
- The revolver, shotgun's 12 pellets, and all headshots work naturally.
  Shotgun pellets contribute their actual damage one by one.
- When the enemy regenerates HP, damaging that regenerated HP can grant
  lifesteal again. There is no hard lifetime 10 HP cap for the enemy,
  retaining the original attrition gameplay's two-sided regeneration.
- Actual player healing is capped to maximum player HP.
- Bosses and real Boss-generated decoys are included, and a full Boss
  HP bar also corresponds to 10 HP if damaged entirely at close range.
- The old +6 HP kill reward is removed in normal runs AND TRAINING.
  Close kills still affect score/combo and Pressure exactly as before.
  The existing `HellRunProfile.Heal` field remains for legacy compatibility
  but is no longer used to heal in the regular death handlers.
- F10 shows `lifestealFullBar=10` and `lifestealActual`. The latter
  is the actual HP regained, excluding overheal, since weapon reset.

## Worked numbers

For a 150 HP enemy:
- 30 actual close-range damage: 2 HP healed
- 75 actual close-range damage: 5 HP healed
- 150 actual close-range damage in total: 10 HP healed
- A final shot dealing raw 44 damage on 10 remaining HP: 0.667 HP
  healed, not 2.933 HP
- Killing the enemy at range produces zero automatic kill healing

If only 50% of the enemy's bar is dealt at close range, the healing
received is only 5 HP, even if a distant shot later finishes it.

## Required Unity test

1. Recompile in Unity 6000.0.26f1 and check for errors.
2. TRAINING: damage enemies at distances just below/above 2.7/3.0.
3. Verify no +6 HP kill reward, including distant kills.
4. Verify 12 shotgun pellets never reward more than the real HP lost,
   even if several hit a dead enemy on the same trigger pull.
5. Allow an enemy to regenerate and hit again to verify recurring sustain.
6. Test near Boss and decoys, full-player-HP cap, and normal Hard wins.
7. Inspect `lifestealActual` in F10 before/after close hits.
8. Compare completed Hard run player damage, heal amount, and clear time.

GitHub static checks were completed; no local Unity compilation or
Play Mode test has been performed.
