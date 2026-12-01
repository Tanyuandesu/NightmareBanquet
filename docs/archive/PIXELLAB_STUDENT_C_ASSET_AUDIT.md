# Student C PixelLab artwork audit & Unity import

Date: 2026-11-04
Branch: `feat/pixellab-enemy-visual-v1` | PR #1 remains Draft.
This is an ART-ONLY addition. Formal modes remain legacy until Unity Editor
acceptance. None of the combat brains, hitboxes, damage, projectile logic,
movement speed or enemy-class probabilities are changed.

## Source

- Uploaded ZIP: `A_clean_anime_pixel_art-A_clean_anime_pixel (1).zip`
- Source SHA-256:
  `63b6dc5f3207dd8afe48a873aa1d9b6c6a545d745f8a6d27410af18ca231a16d`
- 189 entries: 8 original 96x96 rotations, 2 full sets of 8-direction
  9-frame walking animation (72 frames each), 4 South 9-frame gesture
  animations, and metadata.json.
- All animation source PNGs used for atlas have 124x124 RGBA cells.
  Both walk groups' frame_000 images are pixel-identical for EVERY direction.
- Student C appearance: short dark hair, blue/white sailor uniform. The
  Body includes no baked weapon. The 9 Rusher South frames are also clean;
  no frame substitution was necessary.

## Deliverable

The ChatGPT conversation includes `StudentC_Unity_FiveRoles_v1.zip`.
ZIP SHA-256:
`63a3911b20ea752aa38f9d954f17bc93391c3c6bb454ac1bdec27427a6eb6fab`.

Extract `Assets/` from that ZIP into the Unity project ROOT, not under a
second nested Assets directory.

```text
Assets/Resources/HellStudent/StudentC/
  Body.png                  1116x2108, 9 columns x 17 rows
  BatAttackSouth.png        1116x124, Idle + 8 unmodified melee frames
  FingerAttackSouth.png     1116x124, Idle + 8 finger-shot poses
  BookAttackSouth.png       1116x124, Idle + 8 casting poses
  WeaponGrip.txt            South idle hand/pivot estimates
  WeaponOffsets.txt         shared weapon walk + real melee hand positions
  BatAttackAngles.txt       9-frame bat attack angular track
```

The ZIP also provides `README_INSTALL.md`, `ASSET_AUDIT.json` and
`REVIEW_NOT_FOR_ASSETS/`. Do not extract review PNGs into Resources.
No shared weapon binaries were copied into this package or GitHub.

All atlas cells were stitched directly from the user's corresponding
source PNGs with **pixel-identical source frames**; original pixels are
not scaled, mirrored, regenerated or painted over.

## Source-to-role mapping

| Visual role | PixelLab animation folder |
|---|---|
| Light Walk (body rows 1-8) | `Create_an_8-frame_walking_animation_for_this_exist` |
| Heavy Walk (rows 9-16) | `Create_an_8-frame_walking_animation_for_this_exist-ebaa8224` |
| Rusher melee | `Create_an_8-frame_heavy_melee_attack_animation_for` |
| Prefect finger | `Raise_the_right_arm_forward_to_shoulder_height_wit` |
| Warden and Boss purple cast | `Raise_the_right_hand_toward_the_chest_follow_by_ra` |
| Unused alternative (review only) | `Raise_the_right_hand_toward_the_chest_then_bring_u` |

The selected Warden/Boss cast opens both palms at **frame 4**, the frame
which the existing code holds during the delay-volley release. The
alternative casts with palms open later (after frame 4), so it is not
selected. Boss finger/cannon reuses this Student C's Prefect South sheet.
The existing script uses its historical `RedPen` enum for the unarmed
Prefect; it DOES NOT load a red pen weapon.

## Shared weapons and first-pass hand attachments

Student C does NOT have local `BatOverlay.png` or
`MegaphoneOverlay.png`; the generic loader reuses the existing imported
Student A/shared weapon atlases. They must be installed locally:
`Assets/Resources/HellStudent/BatOverlay.png` and
`Assets/Resources/HellStudent/MegaphoneOverlay.png`, or the existing
`Shared/` equivalents. These PNGs are not committed in this repo.

`WeaponGrip.txt` sets the provisional South idle hand at `49,76`
for both weapons. `WeaponOffsets.txt` keeps shared walking atlas offsets
zero except for the South baseline (+2,+2), to avoid hallucinating per-frame
calibration from unavailable Student A's original body atlas.

For real Rusher South attack, `BatAttack` offsets track the apparent
Student C right-hand path at each source body frame. The recorded provisional
target pixels (image coordinates measured from cell top left) are:
`(49,76),(46,75),(40,70),(37,56),(41,48),(40,48),(39,49),(79,69),(79,70)`.
The hand shifts dramatically from sprite-left to sprite-right at source
frame 7; that is an actual source action, not code inventing a knockback.

`BatAttackAngles.txt` is a **first-pass** nine-frame rotation track:
`0,5,25,85,115,120,115,-55,-60` degrees.
The v3 shared-bat adapter uses the grip transform
`targetGripLocal - poseRotation * sourceGripLocal` with the source
weapon pivot (47,74), rather than Student A's old reversed procedural
swing. The handle position is therefore anchored geometrically for each
given pose, but the *artistic angle* is still unverified. Do not claim
Unity Play Mode alignment.

## Install and test (local Unity Editor needed)

1. Pull this existing art branch, at least commit `a051bae` (the
   CS0136 fix), then merge ZIP's `Assets/` into the project.
2. Ensure Student A shared `BatOverlay.png` and
   `MegaphoneOverlay.png` have been imported locally.
3. TRAINING, press **F6** until selected skin shows `StudentC`.
   Press **1..5** for the five professions.
4. Rusher: inspect all 8 directions Heavy Walk; play melee windup,
   strike and return. Inspect bat **frame 6 → 7** hand transfer and
   grip-to-handle connection. Adjust `WeaponOffsets.txt` /
   `BatAttackAngles.txt` ONLY if required.
5. Shooter: inspect Light Walk eight directions and procedural
   megaphone firing; shared overlay needs artist approval.
6. Prefect: ensure unarmed right-hand finger pose is not mirrored;
   confirm warning, rail and muzzle visually. Warden: book opens
   and palms remain spread during delayed volleys.
7. Boss: check both Warden purple and Prefect finger attack reuse,
   death, teleport and recovery; no extra Boss art is needed.
8. Change back to StudentA/StudentB via F6 and check regressions.
   Validate original timing, hitboxes, collision, damage, AI and speed.

No Unity Editor/compiler was available for this import. The PNG resource
package remains a downloadable CHAT attachment rather than GitHub
binary files, as in previous student imports. Do NOT merge Draft PR #1
until local compilation and Play Mode tests pass.
