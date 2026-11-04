# Student B imported source audit (2026-11-04)

Branch: `feat/pixellab-enemy-visual-v1`. PR #1 remains Draft.
Source archive received in chat: `A_clean_anime_pixel_art-A_clean_anime_pixel.zip`
SHA-256: `31dcdf034e57f1179db108d26ed76130d1993bc398942b79124a4e957d51d044`

## Inspected input

189 ZIP entries: eight 96×96 idle rotations; two **complete** sets of
72 frames each (eight directions × nine frames, 124×124); four nine-frame
124×124 South gestures; plus metadata.json. Every 124×124 animation frame
has RGBA transparency. Both walk sources have pixel-identical frame 000
for all eight directions. No weapon overlay PNG exists in this archive.

## Created outside GitHub, ready for local Unity import

Download from the associated ChatGPT conversation:
`StudentB_Unity_Partial_Import.zip` (SHA-256
`da86d3eb4cc1c7e7012bab73c2d26bcf5b00b924868b6f6c5d145f14188c1f06`).

Extract its `Assets/` folder into the Unity project root. This ZIP is an
**art import deliverable**, not committed binary art. It contains:
- `Assets/Resources/HellStudent/StudentB/Body.png` (1116×2108)
- `Assets/Resources/HellStudent/StudentB/FingerAttackSouth.png` (1116×124)
- `Assets/Resources/HellStudent/StudentB/BookAttackSouth.png` (1116×124)
- `REVIEW_NOT_FOR_ASSETS/` with two **non-importable** alternate attack
  sheets (source preservation only)
- `README_IMPORT.md` and `ASSET_AUDIT.json` (provenance, checksums)

No image pixels were synthesized or rescaled; frames were only stitched.
Source rotations are 96×96 and were deliberately NOT scaled to 124×124.

## Exact source mapping

- Body Light Walk (atlas rows 1..8): PixelLab animation
  `Animate_the_exact_existing_pixel-art_character_wal`
- Body Heavy Walk (rows 9..16):
  `Create_an_8-frame_walking_animation_for_this_exist`
- Body Idle: either animation's identical direction-specific frame 000
- FingerAttackSouth: `Raise_the_right_arm_forward_to_shoulder_height_int`
- BookAttackSouth: `Raise_the_right_hand_to_the_chest_then_bring_up_th`

Direction order: South, SE, E, NE, N, NW, W, SW.
The assigned Heavy/Light labels and attack-role mapping are reviewable
artistic choices: exported metadata does not label the animation groups by
gameplay archetype. Prefect's source gesture uses its **right arm**, unlike
Student A's left-hand pose. The resource is unmirrored.

## Missing / review requirements

1. No **BatOverlay.png** or **MegaphoneOverlay.png** exists in ZIP.
   Rusher and Shooter are expected to keep the **legacy visual** rather
   than mix Student A weapon overlays with Student B body.
2. No **BatAttackSouth_Weapon.png** exists.
3. The candidate Rusher source
   `Shift_weight_slightly_backward_while_bending_knees`
   contains a sword/slash-shaped baked effect in frame 5. This violates
   independently layered bat weapon design, so it is **not imported** as
   `BatAttackSouth.png`. A review copy is preserved in the ZIP.
4. The alternate double-hand South gesture
   `Create_an_8-frame_south-facing_gesture_animation_f` holds its
   palms together at frame 4; the existing Warden/Boss logic holds
   frame 4 to release volleys, so the first open-palm group was selected.
5. A few source animation frames contain small stray dark pixels in
   transparent margins. They have not been retouched in this package.

## Local acceptance

- Checkout this branch and keep the previously imported Student A assets.
- Install ZIP's `Assets/` folder, then play four-room TRAINING.
- F6 selects StudentB. Keys 3, 4, 5 should show StudentB with prefector
  gesture, open-palms Warden, and both Boss animations.
- Keys 1 and 2 should retain legacy art with missing weapon overlay
  warnings. **Do not claim five finished StudentB art modules.**
- Recheck all 8-way idle/walk frames, correct facing, body transparency,
  Prefect hand/fingertip, Boss transition, ammo/projectiles and death/reset.
- No Unity Editor compiler/Play Mode is available in this integration
  environment. PR remains Draft; formal runs remain legacy art.

Future StudentC..S should supply per-character Bat and Megaphone overlays
and validated clean melee attack art in the standardized folder to qualify
for all five visual archetypes.

## Update: shared weapon fallback (2026-11-04)

The first audit's “Rusher/Shooter remain legacy” is **superseded** for
projects where the original Student A `BatOverlay.png` and
`MegaphoneOverlay.png` are already installed.

The new skin loader reuses those two existing weapon overlay textures
when StudentB does not contain character-specific copies. StudentB now
can render with its own Body for all five enemy professions. Rusher
retains the original procedural bat strike when no clean StudentB
South attack is supplied, while Shooter retains its procedural
megaphone firing animation. Default weapon alignment is an **untested
Student A preview**, not a claim of correct per-frame placement.
Use optional `StudentB/WeaponGrip.txt` and
`StudentB/WeaponOffsets.txt` to refine hand alignment after Unity tests.
The source Rusher slash frame is still rejected; no weapon was baked into
the Body. See `docs/PIXELLAB_SKIN_SYSTEM.md`.

The original Student A PNGs are NOT in this repository; both original
local art import and the StudentB PNG import are needed for a five-class
TRAINING preview.

## Updated Student B test artifact (2026-11-04)

Latest local chat attachment: `StudentB_Unity_SharedWeapons_Import.zip`
SHA-256: `6f0d685b22a15464cdbf4cc1f14c4cc02e3aaf4bee4eb12df6b41993a755ce14`.
It carries the **same three original Student B PNGs** plus an editable
zero-default `StudentB/WeaponOffsets.txt`, instructions, and non-importable
review frames. It does **not** contain Student A's two weapon Overlay PNGs.
Those must already exist in the user's local Unity project.

With the shared-weapon resolver in this branch, Student B Rusher and
Shooter can preview Student B's Body with shared Bat/Megaphone textures,
instead of immediately falling back to legacy (assuming the original
Student A art pack is locally present). Neither the preview pivot nor
the hand alignment has been approved in Unity Editor. The source Rusher
South clip still contains a baked slash and is excluded, so Rusher
currently uses the existing procedural swing.

## Student B attack remediation (2026-11-04)

The earlier omission of the real Rusher attack atlas is now corrected **in
an attached local import ZIP**, not in Git binary assets. See
`docs/PIXELLAB_SKIN_SYSTEM.md` for the details, replacement of the sword-
contaminated original source frame 5 with a clean existing source frame 6,
and the separate `BatAttack` attachment-offset table. This is a source-
faithful compromise with a duplicated frame, not a new animation design.
Rusher's attack is now eligible to play real body frames once the ZIP is
imported and Unity Editor compiles the updated visual adapter.

## Student B melee trajectory v3 (2026-11-04)

Reported reversed bat swing was traced to a generic procedural weapon arc
not following the real South hand, compounded by the UV X reversal.
The new adapter supports `BatAttackAngles.txt` plus exact target-grip
placement from `BatAttack` offsets in `WeaponOffsets.txt`.
See `docs/PIXELLAB_SKIN_SYSTEM.md`. Unity Play Mode check still pending.
