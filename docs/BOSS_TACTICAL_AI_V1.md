# Boss tactical AI V1

Branch: feat/pixellab-enemy-visual-v1. Baseline: bf76da93108e6ea22c5c6248b71b19002e85f376.
This is an AI decision change, separate from the read-only anomaly FX system.
It applies to Boss brains on this branch in training and formal modes; main
is not merged and PR #1 remains Draft pending Play Mode acceptance.

## Changed behavior

- Observe visible player motion for a short-term circling / stationary habit
  and reversal memory. Losing visibility stops sampling and decays habits;
  reacquisition primes a fresh sample. Teleport-sized samples are discarded.
- Add situational weights to the existing attack scores. Sustained circling
  favors purple denial followed by blue lead shots; repeated reversal favors
  delayed amber; standing still makes a telegraphed rail more attractive.
  Currently dashing players are less attractive rail targets.
- Probe room on either side of the purple lane. Prefer an existing focused
  shot when a wide purple volley would mostly collide with nearby walls.
- Probe both lateral NavMesh segments before strafing. Prefer open floor and
  a stable useful side; consider observed circling without reading input.
  Both sides blocked: attempt a reachable forward/backward firing-lane move
  at the SAME movement speed, or stop if no direct segment is available.
- Hits request a side reevaluation instead of blindly reversing on every
  bullet. The original evasive duration, knockback and speed stay unchanged.
- When a straight 3-unit back-off is obstructed, choose a reachable diagonal
  side pocket. Existing speed multipliers remain unchanged. Local choices
  refresh on a .22s decision cadence and invalidate after teleport movement.
- Once an aim/melee/cannon attack has committed, do not issue a second
  movement command later in that same Update. Existing lock directions and
  warning/firing timers remain authoritative.

## Explicitly unchanged

HP, damage, regeneration, base/mode speed and all existing speed multipliers;
attack cooldowns/windups; projectile count, radius, speed, path and delays;
rail/cannon lock directions, beam tracking/duration/damage; melee radius;
HP phase thresholds, retreat duration/path, blink destination/cooldown and
decoy spawning. No new attack, homing shot, hidden-input read or faster shot.
Attack-scoring weights/navigation probes are decision parameters, not stat
buffs. No FX timer is used as an AI decision gate.

HellBossBrain is the only C# file changed. New helper methods:
ObservePlayerHabits, PurpleLaneRoom, TryTacticalPoint, TacticalRoom,
TacticalStrafe; RetreatFromPlayer now validates the direct/side route.
MovementIntent is a read-only diagnostic string for inspection, not game UI.
HellEnemyMovement, perception, projectiles, health and visual resources are
untouched. The existing four seeded attack-score tie-break RNG draws remain;
no extra combat RNG call is added, though new choices naturally change the
subsequent fight sequence.

## Verification and acceptance

Source comparison: Fan, Fire, OrdinaryShot, AimRail, Rail, AimCannon,
FireCannon, StartMelee, ResolveMelee, BeginRetreat, TickRetreat,
ChooseBlinkPoint, BlinkEscape, Configure, Cancel and OnDied are unchanged.
The attack execution switch, including every variant/cooldown assignment,
is identical to baseline. Base-stat declarations, RNG call count and the
cooldown selection gates match. Five deterministic score scenarios checked:
stationary at range -> rail; open sustained circle -> purple; circle after
purple -> blue; reversal after purple -> amber; confined moving lane -> blue.
These are source/model checks, not Unity compile or actual difficulty proof.

TRAINING -> 5: compare standing at range, continuously circling one way,
rapidly reversing, and closing into the Boss. In narrow corridors/corners,
check side selection, side-pocket retreat, no wall jitter or stuck route.
Test a hit during strafe, locked-shot windup, purple-to-rail transitions,
10% cannon phase, successful blink, reset and death. Repeat in formal Normal
and Hard before merging. Confirm unchanged shots/damage/HP/cooldowns and no
new Console errors. Unity compilation, NavMesh behavior, navigation CPU cost
and player-rated difficulty remain pending local Play Mode validation.
