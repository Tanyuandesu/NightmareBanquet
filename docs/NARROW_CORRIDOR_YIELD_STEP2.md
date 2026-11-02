# Phase 2: narrow-corridor yielding (2026-11-02)

Single-feature, independently switchable follow-up to the B cowardice experiment.
This stage does NOT add randomized combat distances or local-area flocking.

## Motivation

The generated formal map frequently contains one-cell corridors. The B panic
system may put a retreating ordinary enemy on a collision course with a pursuer.
Previously both would try to push forward. A blocked Strafe also repeatedly
reset a path and tried moving into the wall.

## Rules

- Only the four ordinary enemy brains call the new \`Retreat()\` method via
  \`HellCowardice\`. Boss behavior, including blink/cannon, is untouched.
- The retreating NavMeshAgent has lower collision-avoidance priority than
  ordinary agents (80 versus the existing 50; smaller priority number wins).
  This priority resets when the retreat ends or the agent is disabled.
- While retreating, check about every 0.22 seconds for a close oncoming
  non-retreating enemy in a narrow cell (2 or fewer open cardinal neighbors).
- If traffic conflicts, sample a small reachable side pocket 1.25-2.4 cells
  away, reject projection snapping back into the corridor, reject locations
  occupied by another living enemy, and require a complete NavMesh path.
- Follow that sidestep briefly, then resume the original B retreat target.
- If there is no valid side pocket, cancel *this* panic retreat immediately.
  The regular brain resumes its usual combat AI, including attacks, instead
  of forcing a nonviable escape path or waiting forever.
- Ordinary side strafing also checks lateral navigability when in a narrow
  cell. Try the opposite lateral direction if the requested one is blocked;
  if both are blocked, stop the failed movement without disabling attacks.
- A Pursue following a previous Stop can now reissue its destination even
  during the existing 0.22s repath throttle, preventing stale stopped paths.
- The total enemy counts, individual HP, damage, cooldowns, spawn schedule,
  normal AI attack decisions, Pressure, and both sides' regeneration/healing
  are unchanged.

## Toggle

\`HellEnemyMovement.EnableCorridorYielding = false\` disables this Step 2
routing experiment. B cowardice can stay enabled independently using
\`HellCowardice.Enabled\`. Both are source-level switches, not menu controls.

F10 now includes \`trafficEnabled\`, \`trafficSideSteps\`,
\`trafficRetreatAborts\`, and \`trafficYieldingNow\`. The event counts sum
currently live movement components and therefore are NOT whole-run totals.

## Limitations

This is a localized conflict guard, NOT a guarantee of global deadlock-free
routing. Agents in a completely blocked one-cell corridor can still obstruct
one another; canceling panic makes them fight instead of sitting permanently
in a retreat state. NavMesh correctness and actual spacing require Play Mode
verification, especially for Warden radius 0.31.

## Required Unity 6000.0.26f1 tests

1. Confirm compilation and all scenes import without errors.
2. Compare \`EnableCorridorYielding=true/false\` on the same formal map Seed.
   TRAINING's four connectors are four cells wide and do not reproduce the
   normal narrow corridor geometry.
3. Force a low-HP enemy to panic as other enemies chase from its escape route.
   Verify sidestep or combat fallback, no invisible teleport or permanent lock.
4. In a narrow hallway, put a Shooter/Prefect at preferred strafe distance;
   ensure it fires as usual and does not endlessly push into a wall.
5. Verify F10 stats and that disabling B or Step 2 does not break the other.
6. Test Boss retreat / cannon and 36-enemy Hard and Normal clear conditions.

Source reviewed and GitHub change prepared. No Unity Editor / Play Mode
compile or gameplay tests have been conducted here.
