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

GitHub's text-only editing connection cannot directly ingest this conversation's binary PNG attachments. The PNGs are provided alongside this development branch as **HellStudentArt_v1_ImportIntoUnity.zip** in the ChatGPT conversation. It has the matching \`Assets/Resources/HellStudent/\` paths.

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
- 3/4/5 keep legacy artwork. Formal Easy/Normal/Hard also keep legacy art.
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


## Red pen / Prefect trial: single-handed South attack

*Scope*: four-room Training **key 3**. No changes to the production modes or Prefect damage / lock-on behaviour.

The original user-supplied `Idle_custom-Create_an_8-frame_one-handed_a_south.gif` contains **9 frames, 124×124**. The raised arm is actually the **character's left hand** (screen-right in South), even though the original prompt had asked for right. The trial preserves the original student art instead of mirroring hairstyle/uniform. Hence both this weapon's walk overlay and attack overlay are **left-handed**.

The raw GIF's frame 8 introduces an unwanted sideways step. The trial game sheet maps animation columns to source GIF indices `[0,1,2,3,4,5,6,3,1]`, using frames 7–8 as a controlled return. The original user GIF is never changed.

Download **RedPen_Attack_Trial_Unity_Assets.zip** from this conversation and extract into the project's root, preserving `Assets/Resources/HellStudent/`. It contains:

- `RedPenOverlay.png`: 1116×992, 8 directions × 9 frames; **Heavy Walk**; per-frame approximated one-hand carry offsets.
- `StudentA_RedPenAttackSouth.png`: 1116×124, real one-handed South body attack, retained Idle + eight used animation poses.
- `StudentA_RedPenAttackSouth_Weapon.png`: 1116×124, per-frame matching weapon sprite poses.

Train/test: press **3** for a Prefect, observe 8-direction heavy carry while moving, one-handed South raising on `IsAiming`, hold at frame 4 during aim, frame 5 with the existing `ShotFlash` (the real rail is fired by existing `HellRangedEnemyCombat`), then frames 6–8 for recovery. Try evasions, deaths and gunfire after multiple attacks. If `RedPenOverlay.png` is missing, the legacy Prefect visual remains visible.

This is intentionally a **visual alignment trial**, not verified final art. The weapon was sourced from the earlier concept sheet, programmatically downscaled and anchored by estimated hand coordinates; side/back weapon placement and the line-of-fire silhouette require live Play Mode acceptance. There is **no bone rigging or AI/stat change**.
