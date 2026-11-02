# Phase 4: Independent Local Crowd Response (2026-11-02)

Implementation objective: reduce meaningless local enemy piles while keeping
enemy counts, damage, HP, firing, pursuit speed, Pressure, cowardice,
healing and the procedural map layout unmodified.

## Mechanics

- Four regular enemies can evaluate a local crowd; Boss movement and
  existing Boss tactic selection remain unchanged. Boss still counts as
  physical crowding for other enemies.
- A local crowd means THREE OTHER living enemies inside 2.5 world units.
- Scans are throttled (0.55-0.80 seconds), with independent, seeded
  random decisions per enemy. Crowd actions last at most 1.15 seconds;
  the next decision is delayed by about 2.1 additional seconds.
- On an eligible crowd decision, weighted choices:
  * 30% seek a side position;
  * 25% hold position, only if line of sight and weapon firing distance
    allow continued attacking; otherwise, use the side-position option;
  * 20% short back-off, allowed only if more than 3 units from player;
  * 25% completely ignore the crowd.
- For Rusher, the hold choice becomes a side-position attempt. Rushers
  never hold in place for crowd tactics. Close contact (<2.2 units) always
  overrides the crowd system, allowing the ordinary melee pursuit.
- Sidesteps and back-offs are only accepted if the projected destination
  really extends away from the current NavMesh point, has a complete path,
  is not occupied by other living enemy movers, and has LOWER local
  crowd density. Invalid candidates are abandoned immediately; default AI
  continues its former movement decision.
- The AI executes Combat.Tick BEFORE crowd movement handling. Attack
  windups and existing boss state machines are not interrupted by Step 4.
- An active B cowardice retreat takes priority over local crowd behavior;
  once the enemy leaves crowd proximity, the temporary response expires
  naturally. Step 2 narrow-corridor yielding still handles panic traffic.

## Source-level feature toggle

Set \`HellEnemyMovement.EnableLocalCrowdResponse = false\` to disable
this phase independently of:
- \`HellCowardice.Enabled\`
- \`HellEnemyMovement.EnableCorridorYielding\`
- \`HellRangedEnemyBrain.EnableRandomCombatRange\`

The flag is a code switch, not an F3 user-facing field.

F10 now includes \`crowdEnabled\`, \`crowdActive\`, \`crowdSide\`,
\`crowdHold\`, \`crowdBack\`, \`crowdIgnore\`.
The counters are totals among currently alive enemy movers, not
whole-run historical totals.

## Unity checks required

1. Open Unity 6000.0.26f1 and confirm no compile errors.
2. TRAINING: summon 5-8 enemies in one room, use F10 to confirm different
   individual decisions. Bullets should still fire while enemies hold.
3. Bring a Rusher within 2.2 cells, ensure it does not hold or back off
   indefinitely instead of using melee.
4. Run Normal and Hard on the same seed with the toggle true and false.
   Compare nearby enemy peak, time crowded, player damage, clear/death
   times, and last-survivor time.
5. Test one-cell corridors: a blocked sidestep must fail and revert to
   previous chase, without teleporting through walls.
6. Test B cowardice with its 1.85x retreat speed, Step 2 corridor yielding,
   Step 3 randomized combat distance, and both Boss types.
7. Disable the phase flag and confirm no local crowd response is issued.

This work has been statically checked and committed on GitHub.
No Unity Editor compile or Play Mode has been run here.
