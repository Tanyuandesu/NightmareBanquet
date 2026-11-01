# Subtle left/right player-hit references and authoritative hit evidence

## The visual

The HUD renders **exactly two tiny dots**, one to the left and one to the
right of the crosshair. They are faint, warm grey-red at rest (approximately
26% opacity). When an enemy attack **actually calls the existing player
damage function**, the point on the contact's player-relative side briefly
brightens for **0.20 seconds**. A nearly centered hit flashes both. Guarded
Dash hits use the existing pale-blue guard tint; melee/contact damage flashes
both faintly without pretending to come from a bullet.

The dots are **not new hit targets** and do **not** increase or change the
player's collision area. The real horizontal player radius is
`HellWorldScale.PlayerColliderRadius = 0.2` world cells.

**Important interpretation:** this is a first-person game with the camera
**inside** the player's physical collision cylinder. Two fixed HUD points
cannot be the exact perspective projection of the true hitbox at every
world depth and angle. To keep the reference discreet but connected to
the collision geometry, dot separation derives from the real player
radius and camera's horizontal FOV at a documented *reference plane*
4 cells forward:

`halfWidthPx = (playerRadius / referenceDepth) * screenWidth / (2*tan(horizontalFOV/2))`

This is just a consistent **visual measuring reference**. It is neither a
pair of gameplay colliders nor a substitute for the server-authoritative
or local geometric hit check. Never tell players that passing between the
two tiny points is the actual entire hitbox boundary at arbitrary range.

## The proof (F10)

Before `HellPlayerHealth.TakeDamage` is called by the enemy projectile
field, that **same original geometric condition** records one structured
hit-evidence snapshot; it is not a second overlapping hit test:

- **Moving enemy bullets:** snapshot enemy projectile kind, planar center
  distance between projectile and player, and the combined effective
  hit radius: `playerRadius (0.20) + projectileRadius`. The existing test
  remains `distance < combinedRadius`.
- **Boss Magic Cannon:** snapshot shortest planar distance from player's
  center to the beam's **current moving segment**, combined beam radius
  `0.52 + playerRadius (0.20) = 0.72`. This is recorded **only after**
  the original in-segment and wall line-of-sight checks succeeded.
- **Source side:** the signed local-right offset of the incoming bullet or
  nearest point of the beam relative to player's current rotation. Negative
  means **player-left**, positive means **player-right**. This drives the
  corresponding HUD dot, while the real circle/cylinder remains unchanged.
- **rawDamage** is pre-Dash-mitigation. `HellPlayerHealth` still applies
  its own mitigation and emits the usual `Damaged` event.
- The latest record includes a monotonically increasing hit sequence and
  an unscaled-time timestamp. It persists through death/clear so that
  **F10 on the result screen** can still report it, and resets on a
  new map/run.

Example (illustrative, not actual captured gameplay):

`HIT_PROOF #5 attack=WARDEN dist=0.272 limit=0.340 margin=0.068 side=-0.092 (positive=player-right) age=0.9s rawDamage=12.0`

The positive **margin = allowedRadius − distance** explicitly
demonstrates the contact lay inside the existing circular hit volume.
For beam hits the separate wall/segment predicates were also verified
*before* recording the snapshot.

## Verification checklist

1. Launch Normal or Training, summon Warden (4) and strafing Shooter (2).
   Confirm two **faint** points flanking crosshair, no new player collision
   targets, and no obstruction of shots or center crosshair.
2. Let a projectile pass clearly **outside** the player hitbox. No HP
   loss, no point flash, and no increment in F10 `projectileHits`.
3. Take a clear hit on player-left or player-right. Corresponding dot
   brightens briefly. F10 reports `HIT_PROOF` with its kind,
   `dist < limit`, positive `margin`, and signed `side`.
4. Receive multiple hits in **one frame**. The evidence sequence increases
   and both left/right events remain eligible for a pulse.
5. Force Boss <10% HP and stand in/out of rotating cannon:
   only actual unoccluded beam damage ticks create evidence. A wall
   should protect from cannon ticks and yield no hit proof from them.
6. Take Dash-guarded hits; the original 90% mitigation is unchanged,
   guard marker is subtle cyan, the proof records *raw* damage.
7. Take a fatal bullet; on result screen, press F10 and verify the
   last-hit proof still exists. Restarting clears the record.
8. Test 640×360 and higher resolutions, including the new red
   damage flash and Training results UI. Markers must stay small and
   never cover the reticle, minimap or weapon HUD.

**Verification status:** source and numerical checks only until tested
in Unity Editor Play Mode.
