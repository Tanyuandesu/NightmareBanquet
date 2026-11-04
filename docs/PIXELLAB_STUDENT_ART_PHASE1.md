# PixelLab Student A + two weapon overlays (phase 1, **training only**)

Branch: \`feat/pixellab-enemy-visual-v1\`

## What changes

- Training key **1** Rusher: Student A, eight directions, **Heavy Walk**, a right-hand lowered bat overlay.
- Training key **2** Shooter: the same Student A, eight directions, **Light Walk**, a right-hand eight-view megaphone overlay.
- Movement speed and sprite FPS **do not affect each other**; the sprite cycle is currently 8 FPS.
- The two graphics are separate transparent quads and different texture atlases. There is **no skeletal rig**.
- The camera-facing *plane* still billboards. The drawn 8-way pose tracks actual travel direction during movement, including strafes and retreats. When halted or locked in a committed attack, it can turn toward the player. Facing interpolates at 480 degrees/sec with a 6-degree hysteresis to avoid visual snapping/flicker. This is a **visual-only** turn: NavMeshAgent and gameplay root rotation remain unchanged.
- When there is no artwork under Resources (or the atlas is an unexpected size), the original HTML-style enemy visual remains visible.
- Existing HTML visual components are **still created** for collision triggers, hitboxes, shot warnings, melee arcs and cleanup, then only their old art MeshRenderer is hidden when new graphics load successfully.
- Formal runs, other enemy types and Boss artwork are not changed in phase 1.
- The Rusher bat now performs a **timer-driven procedural windup → downward strike → recovery** animation, reading the EXISTING melee timers. The Shooter megaphone raises, recoils briefly at blue-orb firing, then lowers. The body has a subtle tilt. Original attacks/FX/hit detection continue unchanged. These are **temporary procedural visuals, not PixelLab hand/arm attack sprites**.
- An optional real PixelLab **South-only 8-frame attack** can be imported as `StudentA_BatAttackSouth.png` or `StudentA_MegaphoneAttackSouth.png`, each **1116×124 PNG**, nine 124px cells laid out horizontally (retained Idle image + 8 animation frames). If present, the code selects real body frames in sync with the weapon animation; otherwise, the visual-only procedural fallback continues.
- Attack images are NOT bundled in the first art ZIP. They still need to be generated in PixelLab; do not conflate the procedural motion with final art.

## Install binary art (needed for new visuals)

The original phase-1 PNGs are provided separately as **HellStudentArt_v1_ImportIntoUnity.zip** with matching `Assets/Resources/HellStudent/` paths. The later Warden South cast PNG is included directly in this branch.

1. Checkout this feature branch in your Unity project.
2. Extract the ZIP's **Assets** directory into the Unity project root, merging directories.
3. Confirm three imported Resources textures:
   - \`Assets/Resources/HellStudent/StudentA.png\` (1116×2108, 9 columns × 17 rows, 124px cell).
   - \`Assets/Resources/HellStudent/BatOverlay.png\` (1116×992, 9 columns × 8 direction rows).
   - \`Assets/Resources/HellStudent/MegaphoneOverlay.png\` (1116×992, same layout).
4. The Editor import processor ensures no mipmaps, Point filtering, uncompressed textures, intact transparent margins.
5. Open \`Assets/Scenes/SampleScene.unity\`, press Play, select TRAINING difficulty and TRAINING, then press 1 and 2.
6. If you see the old procedural characters, verify PNG names, folder path, atlas dimensions, and Unity Console warnings.

## Atlas contract

Directions always run \`South, South-East, East, North-East, North, North-West, West, South-West\`.

Body atlas:
- Row 0: Idle 8 direction images in columns 0–7.
- Rows 1–8: Light Walk by direction; column 0 is Idle/reference, columns 1–8 are 8 animation frames.
- Rows 9–16: Heavy Walk by direction, same 9-column arrangement.

Weapon overlays:
- Rows 0–7 = eight directions.
- Column 0 = Idle weapon; columns 1–8 = per-frame placement for matching walk.
- Each cell is a **full 124×124 transparent canvas**, already containing the frame-specific right-hand weapon offset. The body remains completely unmodified.

The overlay sheets are specific to Student A's hand positions. Future character additions should use the same interface with their own hand-offset overlay data, rather than treating the current atlas as universally aligned.

## Smoke test (compare to main)

- 1: correct front, side, back walk, bat follows hand; no foot drifting or sprite crop.
- 2: megaphone front bell / side flared bell / back shell; follows Light Walk.
- Idle when stopped, fixed 8-FPS walk animation while AI speed remains unchanged.
- Run behind a patrolling enemy and confirm rear view. During pursuit, enemy follows the actual travel vector, including sidesteps and retreats; when stopping or committing to a melee attack, enemy turns toward player.
- Turning smoke test: summon 1 and 2, run circles around them, watch cornering and retreating. Verify no obvious moonwalking, smooth intermediate 8-direction poses (not instant half-turns), no flicker near diagonal boundaries. Check walking does not pause every time Shooter fires.
- Hit head and body; headshot multiplier/HP behaves exactly as before.
- Observe slow blue projectiles, red melee warnings, attacks, death and reset with no errors.
- **Attack preview**: Rusher holds its bat in a visible raised anticipation (existing 0.38s/ difficulty-dependent windup), swings it down at its current melee timing (0.18s), then lowers it. Shooter raises the megaphone and recoils during its 0.12s `ShotFlash`. Red warning and projectiles still come from existing combat scripts. The character hands themselves remain static until South attack art is imported.
- **Optional art check**: place 1116×124 `StudentA_BatAttackSouth.png` or `StudentA_MegaphoneAttackSouth.png` in the same Resources directory; import and test attack. Remove files to verify auto fallback. Unity uses a single South attack, not eight attack directions.
- 3: unarmed Prefect, eight-direction Light Walk and South attack.
- 4: Warden, Light Walk, South casting animation and a floating two-state grimoire.
- 5: Boss, Light Walk with reused book / finger South attacks, no weapon.
- Formal Easy/Normal/Hard keep legacy art.
- Temporarily rename or remove \`StudentA.png\` then retry: old visuals automatically return.

## Validation

This phase was inspected statically. The connected environment does not have a Unity Editor/Unity C# compiler or game view, so actual import, compilation, camera orientation and runtime smoke tests **remain to be performed in the user's local Unity Editor**. Do not merge into main until Play Mode is tested.


## Real South bat attack, provided Nov 4 (v1 hand alignment)

The user supplied \`Idle_custom-Create_an_8-frame_heavy_melee_south.gif\` with **nine**
124×124 frames (original Idle frame + eight unique attack frames). Frame zero
is pixel-identical to the original South Idle. Transparent green GIF pixels
are normalized to alpha=0 PNG; there is no visible chroma-key background.

The separately downloadable \`StudentA_BatAttackSouth_Unity_Addon.zip\`
contains these files to extract under \`Assets/Resources/HellStudent/\`:

- \`StudentA_BatAttackSouth.png\` (1116×124; first idle + eight action frames)
- \`StudentA_BatAttackSouth_Weapon.png\` (1116×124; corresponding independently
  placed bat sprites for each action frame, initial artistic alignment)

When **both** textures exist, \`HellStudentSpriteVisual\` selects the
nine-cell attack body/weapon atlases **together** while the existing Rusher
combat timer drives action-frame progress. It disables procedural weapon
rotation during the supplied hand-aligned attack overlay to prevent double
motion. If the per-frame bat overlay is missing, the previous procedural
weapon movement is retained; if body attack art is missing, idle/old fallback
is used with a clear Console warning.

**Do not regenerate the animation.** Test this import directly in TRAINING
with key 1. Review hand grip especially at frames 4–8, as the grip markers
are hand-estimated from flat 2D sprites and have not been Unity Play Mode
validated. The character animation's motion looks more like a side-swing
than a strict overhead slam, so artistic acceptance is required. Original
AI windup/damage frames and actual hitboxes are never changed.


## Prefect: unarmed supernatural sniper (Nov 4)

Scope: four-room TRAINING **key 3**, on `feat/pixellab-enemy-visual-v1`.
Prefect now uses eight-direction **Light Walk**, with no weapon overlay.
The internal `HeldWeapon.RedPen` enum remains for compatibility with the
existing training spawner; it now selects the unarmed Prefect visual.

Required local art:

- `Assets/Resources/HellStudent/StudentA.png`: existing 9×17-cell body atlas.
- `Assets/Resources/HellStudent/StudentA_RedPenAttackSouth.png`: 1116×124,
  retained Idle + eight South attack poses. Keep this existing filename.

`RedPenOverlay.png` and `StudentA_RedPenAttackSouth_Weapon.png` are **never
loaded** by this adapter. Old copies may remain on disk without appearing.
The original South character is preserved without mirroring: the raised
hand is the character's **left hand**, on screen-right.

`IsAiming` raises the hand through columns 1–4 during the first 30% of the
existing windup, then holds column 4. The existing `ShotFlash` starts column
5 recoil followed by columns 6–8 recovery over 0.32 seconds. The body then
returns to Light Walk while moving, or eight-direction Idle while stopped.
The sheet retains the earlier controlled-return mapping `[0,1,2,3,4,5,6,3,1]`.

The red rail now fires from the **centered original gameplay origin**;
the left-hand cosmetic launch offset is no longer passed to the projectile
field. The raised-left-hand character animation stays unchanged.

During `IsAiming`, a thin red warning line starts at the center of the
character and follows the existing locked firing direction. The line is
wall-clipped and clipped against the camera near plane before projection.
Previously the entire line disappeared when its far endpoint went behind
the camera (common when aiming toward the player); that case now renders
the visible segment. Warning disappears once aiming ends.

AI, locked direction, collision, damage, speed, cooldown and difficulty
remain unchanged.

If the South attack sheet is missing or has invalid dimensions, initialization
returns false before creating PixelLab layers, leaving the complete legacy
Prefect visual and combat operational. No red-pen asset is required for this
fallback. Missing StudentA art also retains the legacy renderer.

### TRAINING acceptance checklist

- Press **3**: all eight movement directions use Light Walk; no pen remains.
- During aim: South single left-hand raise, then a stable aiming pose.
- On firing: red rail starts from the character center; recoil and recovery
  finish before returning to movement/Idle. Check from multiple distances.
- Verify a thin red aim warning starts at the center, including when its far
  endpoint crosses behind the camera; no character mirroring, repeated
  shots, retreats, damage, death and restart.
- Remove both obsolete weapon PNGs: the new visual must still load.
- Temporarily rename the South body attack PNG (also test invalid dimensions):
  legacy Prefect appears and attacks normally without exceptions.
- Compare to the previous branch head: AI and attack cadence, locked rail
  trajectory, damage and hit detection are unchanged.

Validation: source and diff checks only in the connected environment; no
Unity Editor/compiler is installed. Actual import, compilation, fingertip
alignment and TRAINING Play Mode acceptance remain pending locally.



## Warden: floating grimoire and first South cast (Nov 4)

Scope: TRAINING **key 4**, on the existing feature branch. Formal modes
remain on legacy artwork. Movement uses Student A's eight-direction Light
Walk, while every attack uses the supplied South cast without mirroring.

`Assets/Resources/HellStudent/StudentA_BookAttackSouth.png` is now committed
with the code. It packs all **nine original 124×124 GIF frames**, unchanged
and in order (Idle + eight action frames), into a 1116×124 transparent atlas.
Source: `A_clean_anime_pixel_custom-Create_an_8-frame_south-facing_south (1)(1).gif`.
No regeneration, pose replacement or weapon overlay is applied to the body.
The existing local `StudentA.png` body atlas is still required.

The book uses two code-generated, point-filtered 48×48 transparent textures,
`ClosedBook` and `OpenBook`: plum cover, gold trim and parchment pages. No
book PNG import, direction atlas or skeletal rig is needed. Its quad remains
camera-facing at screen-left, above the shoulder and clear of the face;
travel direction does not rotate or move it to another side. A small vertical
hover is purely cosmetic.

- Idle / movement: ClosedBook, Light Walk or Idle body pose.
- Volley generation: open immediately and begin South body frames 1–3 over
  0.16s; hold cast frame 4 until the longest existing amber delay finishes.
- Release / recovery: keep OpenBook through every delayed release and the
  additional 0.28s body recovery (frames 5–8), then close and restore walking.
- Existing close-range melee: use the same cast/open-book presentation during
  the original warning and swing, with no change to melee timing or hitboxes.
- Death / cancellation: existing combat cancellation clears the cosmetic cast
  timer; death hides both book and body, and textures are destroyed on cleanup.

Interface: `HellRangedEnemyCombat.WardenCastRemaining` counts down only for
visuals, starts at `AmberMaxDelay + WardenCastRecovery` when the existing
ranged volley spawns, and resets in Initialize/Cancel. No AI condition checks
this timer. `HeldWeapon.Grimoire` selects this adapter in the training spawner.
The book quad never uses the nine-column/eight-direction weapon atlas UVs.

Missing or malformed South cast / Student A art leaves the entire legacy
Warden renderer operational. The legacy hitboxes, HP UI, warning bars,
melee arcs and projectile effects continue to be owned by their old components.

### Warden acceptance

1. Pull this branch; keep the existing `StudentA.png` installed. No new manual
   attack-sheet import is needed because the new PNG is included in Git.
2. TRAINING → **4**: move around the Warden and confirm eight-direction Light
   Walk, one closed floating book, stable side placement and no face overlap.
3. At ranged distance: South gather → spread-arm cast → recovery; book opens
   at attack start and stays open until the last delayed amber bullet releases.
4. Test repeated volleys, close-range melee, pause, damage, death and restart.
   Bullet count, lane order, 0.2–0.6s delays, aimed center shot, speed, damage,
   cooldown, navigation and difficulty must match the previous branch head.
5. Remove/rename the South cast PNG, then also test invalid atlas dimensions:
   legacy Warden must remain visible and fully functional without exceptions.
6. Recheck training keys 1/2/3 and formal modes for unchanged behavior.

Validation: GIF-to-atlas pixel equality, timer/frame mapping, source/diff
checks. Unity Editor compilation and Play Mode acceptance remain pending;
this environment has no Unity Editor or C# compiler.



## Boss: reuse two existing South attacks (Nov 4)

Scope: current art branch, TRAINING **key 5**. No new body/weapon art is
created. All production Boss AI, attack selection, damage, hitboxes, bullet
counts, trajectories, delays, cannon charge and firing duration are unchanged.

Required existing local resources (all sheets use 124px cells):

- `HellStudent/StudentA`: eight-direction Idle + Light Walk body atlas.
- `HellStudent/StudentA_BookAttackSouth`: double-palms South cast, 1116×124.
- `HellStudent/StudentA_RedPenAttackSouth`: single-hand South finger shot,
  1116×124. The original character's raised left hand is preserved.

The Boss visual adapter creates **no visible weapon** and loads neither book
textures nor pen/bat/megaphone overlays. It uses Light Walk while moving,
Idle while stationary, and the existing 90% Boss silhouette scaling on the
visual quad only. Legacy Boss components still own original hitboxes, HP UI,
telegraphs, melee arcs and cleanup; only `drawEnemy(boss) rectangles` is hidden.
If any required sheet is missing/invalid, the complete legacy Boss stays visible.

### Timing contract

- **Purple wings:** the established `Fan()` releases immediately. At that
  same event, select the book attack's open-palms **frame 4**. There is no new
  preparatory delay. Hold through `BossInnerArcHoldSeconds` (0.65s), then
  play frames 5–8 over 0.28s and return to Light Walk/Idle.
- **Magic cannon:** use the first 30% of existing AimProgress to raise through
  finger frames 1–4, then hold frame 4. Existing `FireCannon()` enters firing
  **frame 5** without altering when the beam spawns. Hold that pose throughout
  the existing 1.8s beam, then recover through frames 5–8 over 0.28s.
- The existing ordinary Boss rail also uses the finger sheet for its lock,
  original release event and 0.28s recovery. Other attacks retain their
  existing gameplay and legacy FX; no additional animations are introduced.
- Finger/charging pose takes priority over a leftover purple visual recovery.
  Switching between the two attack sheets explicitly rebinds the material
  and invalidates cached UV cells even if both states are still attacking.
- Pause freezes the Boss-owned cosmetic timers with gameplay. Initialize and
  Cancel clear both timers; death hides the body and no book/weapon can remain.

Interface additions: `PurpleVisualRemaining`, `FingerVisualRemaining` and
`VisualRecoverySeconds` in `HellBossBrain` are animation-only outputs. No
attack or AI decision reads them. `HellStudentSpriteVisual.Initialize` adds
an optional trailing `bossCombat` parameter; all existing enemy calls remain
compatible. `HeldWeapon.Boss` selects the weaponless two-sheet adapter.

### Boss acceptance

1. TRAINING → **5**: eight-direction Light Walk, no floating book or pen.
2. Purple wings: open palms visible on the original release beat, hold across
   inner delayed-shot release, then recover and resume movement artwork.
3. Reduce HP below the existing 10% threshold: single-hand raise, aiming hold,
   firing pose during the original magic cannon, recovery, then Light Walk.
4. Observe successive purple / rail / cannon transitions with no stale atlas,
   wrong weapon, stalled pose, double firing or extra projectile delay.
5. Test pause, retreat/blink, death, restart, plus missing/invalid sheets for
   fallback. Confirm keys 1–4 and formal modes retain existing behavior.

Validation: source/diff and frame/timer checks only. No new PNGs are added or
replaced by this change; installed corrected Warden/Prefect sheets are reused.
Unity compilation and runtime acceptance require the local Unity Editor.
