# Boss purple ultimate: twin curved wings

The purple Boss `Fan()` attack is no longer a collection of straight rays. It now launches two mirrored groups of **physically curving projectiles**, with a brief violet tail showing each flight path.

## Player-facing behaviour

- At launch, a purple barrage splits into **left and right wings**. Each shot begins near the line between Boss and player, then arcs progressively *outward* to its designated side.
- Both wings use signed, gradually turning velocity over approximately **1.32–1.55 seconds**, covering a total bend of approximately **0.68–0.98 radians** (39°–56°). After the bend, each shot continues along its final tangent. **No homing or turn-back toward the player** is added.
- A fan of 5, 7 or 9 shots remains the **same number of physical projectiles** as before. When the count is odd, the extra shot alternates wings on consecutive fans so one side does not stay disproportionately strong.
- Each shot keeps its original damage, speed (including Boss difficulty/Pressure multiplication and the old ±6% variation), collision radius of **0.12**, and up to six-second lifespan. Existing Normal blue Shooter orbs, Boss blue-orb ability, Warden amber shots and all red/violet rails remain straight.
- A short, translucent **0.36-second violet trail** follows the real projectile transform to make its trajectory readable. It shares the existing Boss rail-halo material, adds no lights/colliders and disappears when the shot hits a wall/player or the level is reset.

### Implementation

`HellBossBrain.Fan()` maps every shot to its left or right wing, picks a lane angle, then calls `HellEnemyProjectileField.FireBossArc(..., signedTurnRadians, curveSeconds)`. All existing fan call sites automatically use the new pattern: 9-shot close burst, 7+5-shot mid-range combo, 5-shot long-range burst, and 7-shot retreat burst.

`HellEnemyProjectileField` now stores turn speed and remaining turn per purple fan shot. During the **existing ≤0.07-cell collision substeps**, the actual velocity is rotated by a small angle before advancing. This avoids the common visual-only trap where the bullet glows in a curve but its collision ray still goes straight. After remaining turn reaches zero, the regular straight flight loop resumes with its new tangent velocity. All other `Fire` call sites invoke the same underlying code with zero curvature.

`HellProjectileVisualFactory` adds a `TrailRenderer` to purple `HellShotKind.Boss` projectiles only and moves the trail owner to each actual projectile position. The first update clears the trail to avoid an unwanted line from world origin. The existing glowing orb follows the same path. F10 diagnostic output now includes `purpleArcs=N`, the number of currently alive purple fan shots, and `activeEnemyBullets=N`.

## Unity verification

1. Pull → Play → select **Hard**. Approach a Boss to within ~4–9 cells, with enough room to see projectiles.
2. Watch its purple 5, 7 and 9-shot volleys: they should **split left and right** and follow visible arc-shaped trajectories. The two sides should be mirror images, not a V-shaped straight fan.
3. Press **F10** while purple bullets are in flight: Console should include `purpleArcs` greater than zero. After wall impacts, expiry, or restart, the count should fall back to zero.
4. Stand near a wall, confirm each curving bullet is destroyed at its **actual curved collision position**, not beyond the wall. Dash guard and player damage should remain unchanged.
5. During Boss retreat, verify 7-shot volleys use the same curved pattern. Blue slow orbs and straight purple Boss rail must still fly exactly as before.
6. Pause with Esc or open F3 while a curved volley is airborne: it should freeze and resume from the same location. Return to Title and restart: trails must not persist or connect across levels.
7. In the Unity Profiler, observe multiple Boss fans. Trail mesh/vertex counts should stay bounded because each trail lasts .36 seconds and is destroyed with its projectile.

**Verification limit:** cross-file source checks passed. Actual Unity Editor compilation, projectile appearance, and combat dodge balance need a Play-mode test. These changes intentionally do not alter attack cooldowns or damage.
