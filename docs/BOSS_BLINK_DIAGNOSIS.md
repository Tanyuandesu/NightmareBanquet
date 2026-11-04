# Boss blink investigation and read-only diagnostics

Inspected baseline: 89562824b5b8d95460ccff7ebb6c11038db6ef59.
Branch: feat/pixellab-enemy-visual-v1. No trigger/range/cooldown changes.

## What the original design actually implements

Blink is an anti-stuck escape, not a scheduled retreat attack. Boss first
crosses 2/3 or 1/3 HP and begins retreat. TickRetreat requests BlinkEscape
only when retreatStuck reaches .42s. retreatStuck increases only when planar
travel is less than CurrentSpeed * dt * .22; otherwise it decays at 3*dt.
Since intended retreat speed is CurrentSpeed * 1.85, the threshold is only
about 12% of intended retreat displacement. A moving Boss being closely
chased does not qualify merely because it cannot gain distance.

Aim, melee warning and active cannon return before TickRetreat: deliberate
attack stops never add stuck time. The 12s retreat budget also ticks only
inside TickRetreat, not on every wall-clock frame. Outside retreat the code
never requests this escape. Blink cooldown must be zero, movement and agent
must be NavMesh-ready, and NavMeshAgent.Warp must return true.

Destination scoring rewards distance from the player and adds +7 for a
wall-hidden destination. Source decoy spawning is immediate after Warp;
generic warning audio, .45s BlinkFlash and (training only) .2s anomaly
echo/ring can be easy to miss. Source alone cannot establish whether a
particular user playthrough ever warped.

An edge case is also observable now: if destination projection yields no
useful remote point, the chooser can fall back near the current position;
a successful Warp API return is not by itself proof of visible displacement.
This investigation records that case without changing destination logic.

## New diagnostics

Press F10 DURING a live Boss encounter. The existing Console smoke report
now includes per-Boss retreatState, retreatLeft, stuck/0.420, peak,
blinkAttempts, blinkSuccesses, blinkCooldownBlocks, blinkNavBlocks,
blinkWarpFailures, blinkCooldown, lastBlink and blinkDistance.

| Evidence | Interpretation |
| --- | --- |
| retreat=0 | HP retreat threshold not triggered yet |
| attempts=0 and peak<.420 | Anti-stuck gate never reached; not a Warp failure |
| retreatState says aiming/firing | Deliberate combat stop; stuck clock is paused |
| cooldownBlocks>0 | Gate reached but 8s blink cooldown blocked the attempt |
| navBlocks>0 | Movement/agent not NavMesh-ready; Warp was not called |
| warpFailures>0 | Warp was attempted and returned false |
| successes>0 and distance meaningful | Blink really happened; inspect visibility/decoy feedback |
| lastBlink says without displacement | Warp returned true but moved less than .01 world units |

Attempt/success/block counts are cumulative since Boss Initialize. peak
tracks the current/most recent retreat and resets at the next HP phase.
When a retreat naturally ends, one summary is logged automatically. Existing
PHASE SHIFT success logs now include actual displacement and source/arrival.
No per-frame Console spam, forced Warp, cooldown bypass or extra RNG is added.
F10 is observational: it does not force the Boss to retreat or teleport.

## Test

TRAINING -> 5. Damage Boss below 2/3 HP, chase it and press F10. Repeat at
1/3 HP. Compare open-floor escape with a genuinely blocked corridor/corner.
Record the report while Boss is alive; F10 excludes already dead Bosses.
Check Console PHASE SHIFT and retreat-ended summaries as well.

Static checks preserve gate values, retreat movement, chooser, Warp call
count/order, cooldown, decoy creation and the Blinked visual notification.
Unity runtime counts and the exact reason in the user's playthrough remain
pending; do not infer a never-executed Warp purely from an unnoticed effect.
