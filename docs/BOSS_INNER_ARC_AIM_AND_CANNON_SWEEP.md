# Boss upgrade: two aimed purple inner arcs and slow-sweeping Magic Cannon

## A. Purple wings: only the two innermost bullets gain release-time aiming

The Boss's existing `Fan(count,...)` attack is still split into an outward
left wing and right wing, with the original speed, curve signs, angular turn,
1.32–1.55 second curve duration and damage.

The **innermost bullet of each wing** is `lane == 0`, independent of whether
the full wing contains 5, 7 or 9 bullets, or which wing receives the odd extra
shot. Precisely those two shots use the Warden center-amber release rule:

1. They spawn visibly, separated 0.56 world units apart at about 0.72 units
   in front of the Boss. If that proposed spawn lies inside a wall, use the
   original muzzle placement for that projectile.
2. They remain harmless and stationary for **0.65 seconds**, visually
   charging with a **violet-white aiming marker**.
3. When the hold expires, they acquire the player's **current position once**,
   set their velocity toward that position at the unchanged original speed,
   and flash briefly on release.
4. They then continue the **original OUTWARD curved trajectory** of their wing
   with unchanged angular speed and total turn. They **do not track the player
   after release**.

Every outer purple bullet is untouched. Amber center-only one-shot aim is
untouched, including its own 0.45–0.85s staggered release.

## B. Magic Cannon: 9-degree-per-second active tracking

The threshold and rhythm remain unchanged: at **<=10% of Boss max HP**
a 1.25-second prefire warning freezes the shot's starting heading; then
a wide violet-white column fires for **1.8 seconds**.

While the column is **actually firing**, its direction smoothly rotates
toward the player's *current* horizontal bearing at **no more than 9 degrees
per second** (about **16.2 degrees maximum** during a full-length beam).
The warning phase never tracks, and the beam cannot snap to the new bearing.
The Boss stops moving during the cannon's active 1.8-second span and doesn't
slide when damaged, keeping the cannon attached to its source.

Crucially, the beam **recomputes its length to the first map wall each frame
at the NEW angle** and updates the two `LineRenderer` endpoints before any
damage check. The same `Origin, Direction, Length` are used for both visuals
and the horizontal cylindrical hit test. No hits through corners or cover.
The existing beam hit radius, per-tick damage, 0.26s damage cadence,
8-second reuse cooldown, and Dash damage mitigation are unchanged.

## How to test in Unity

1. Pull source and launch **Training**; press **5** to spawn a Boss. Use
   Normal or Hard for a realistic profile.
2. Stay in sight until the Boss uses its purple curved wing fan.
   Immediately press **F10** while the fan has just spawned:
   `purpleAimedHolding=2` should appear during the **0.65s** hold.
   The two inner bullets should flash violet-white and then re-aim at your
   new position when released. Their paths must STILL bend outward.
3. Move laterally **after** those inner shots have started travelling.
   They must not continuously turn toward you. The remaining purple
   bullets must use their previous uninterrupted arcs.
4. Reduce the Boss below 10% HP without killing it. During the 1.25s
   **MAGIC CANNON** warning the aim line should stay put.
5. When the column fires, strafe horizontally. Its beam must **slowly
   sweep** toward you without snapping; F10 reports
   `cannonTrackingDegPerSec=9`, `cannonFiring=True` and
   `activeCannon=1`. At 60 FPS the angular cap is ~0.15 degrees/frame.
6. Test turning *past the edge of a wall*. The glow and white core should
   stop at the same newly raycast wall, and **no tick damage** should pass
   through it.
7. While the beam is firing, shoot the Boss to check the fixed pivot.
   Kill the Boss or return to title to verify its active beam clears.
8. Test Esc/F3 pause, R/T restart, Easy/Normal/Hard formal matches,
   and 1–5 in Training. All existing weapons and non-Boss projectiles
   must behave unchanged.

**Verification note:** Programmatic source-level/static assertions were run
against the GitHub default branch. Unity Editor compilation and in-game
appearance/difficulty still require local Play Mode validation.
