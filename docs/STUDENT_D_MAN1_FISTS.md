# Student D (man1): unarmed Rusher in TRAINING and formal runs

## Scope and design

Source `man1.zip` (SHA-256
`58b4f78eafb728c094d1c95011c7d10c0c557fa42c37eb24a769fa0dad6679a9`).
Artifact `StudentD_Man1_Fists_Unity_Import.zip` (SHA-256
`d223ebac3dc4c6a941f4c60aac3d3808adbee6cbb872cdd73c270ef80c7ba80e`).

**StudentD is an appearance, NOT an extra combat profession.** Rusher
continues to use HellRusherCombat and HellRusherBrain, with unchanged attack
distance, damage, warning duration, recovery, speed, AI and hitboxes.

StudentD specifies `MeleeStyle.txt` with the exact line `Fists`. A
character marked Fists displays only its real `FistAttackSouth.png`
when acting as Rusher; the existing weapon overlay renderer is disabled.
It still uses **Heavy Walk** whenever moving as a Rusher. All other roles
use Light Walk, Finger/Book attack animations, and the existing shared
megaphone/book. A new HeldWeapon.Fists visual enum value was APPENDED
to preserve every old enum numeric value.

This is data-driven: future students may use fists by supplying their own
`MeleeStyle.txt` plus `FistAttackSouth.png`. Other students keep their
original bat attack overlays. Existing Rusher UI telegraphs remain in place.

## Source audit and packing

Source ZIP contains 8 96x96 rotations, two nine-frame 8-direction walks
(72 frames each) and three South nine-frame actions (27 frames).
Total: 179 PNGs plus metadata.json = 180 entries.

- Light Walk: `Create_an_8-frame_walking_animation_for_this_exist`
- Heavy Walk: `Create_an_8-frame_walking_animation_for_this_exist-1fc94016`
- Fist Attack: `Shift_weight_backward_and_bend_the_knees_while_rai`
- Prefect: `Raise_the_right_arm_forward_to_shoulder_height_and`
- Warden/Boss purple: `Raise_the_right_hand_toward_the_chest_then_bring_u`

Each walk has 36 124x124 and 36 128x128 frames. The 128x128 ones contain
two fully transparent border pixels on every edge. Across the atlas build there were 80 center-crop read operations
(72 unique 128x128 walk frames plus 8 repeated idle reads), all 128→124,
with NO scaling and NO clipped opaque pixels; 8-direction idle frames in both
walk groups matched pixel for pixel after cropping. South action source
frames are already 124x124 and copied unmirrored/unmodified.

Artifacts inside the ZIP:

```text
Assets/Resources/HellStudent/StudentD/
  Body.png                 1116x2108 (8-way Idle + Light + Heavy)
  FistAttackSouth.png      1116x124 (Idle + 8 true fist frames)
  FingerAttackSouth.png    1116x124
  BookAttackSouth.png      1116x124
  MeleeStyle.txt           "Fists"
  WeaponGrip.txt           optional Shooter provisional anchor
  WeaponOffsets.txt        optional Shooter baseline (zero)
README_IMPORT.md
ASSET_AUDIT.json
```

No `BatOverlay.png`, `BatAttackSouth.png`, `BatAttackAngles.txt`,
or `BatAttackSouth_Weapon.png` is required for StudentD. There is
NO character-specific MegaphoneOverlay: he borrows the original/shared
Student A megaphone. The old shared weapon PNG must exist in the Unity
project. The book is shared with the current Warden visual logic.

## Gameplay integration

- TRAINING: import the ZIP, then use **F6** to select StudentD and
  **1–5** to test Rusher fists / Shooter / Prefect / Warden / Boss.
- Formal Easy, Normal and Hard: StudentD joins StudentA/B/C as the
  FOURTH independent, equal-probability cosmetic skin. If all four are
  complete the chance per spawn is 25% each. The random draw uses the
  already separate visual-only RNG, leaving gameplay RNG/roles intact.
- Formal pool validation accepts **either** a bat skin with bat overlay
  plus BatAttackSouth, **or** a fists skin with FistAttackSouth and a
  marker. For StudentD the marker is mandatory. All skins still need
  valid Body, MegaphoneOverlay, FingerAttackSouth and BookAttackSouth.
- Invalid/missing StudentD art excludes StudentD from formal pool,
  without substituting a bat or preventing the game from running.

## Local Unity acceptance

1. Pull the **same** Draft art branch, then unzip this Assets folder into
   the project root. Unlike A/B/C, the new D PNGs are delivered in this
   chat ZIP and are NOT included in the GitHub source commit.
2. Enter TRAINING, F6 to StudentD, key 1: ensure punch frames are used,
   **no bat** appears, no procedural bat rotation, and Heavy Walk plays.
3. Test keys 2–5: Shooter shared megaphone, Prefect unarmed finger,
   Warden casting/book, Boss both animation types and purple anomaly.
4. Test Easy/Normal/Hard formal runs. Console should show
   `HELL FORMAL ART: random visual pool [StudentA, StudentB, StudentC, StudentD]`
   if every art requirement passed. Old enemy professions retain their
   original probabilities; no forced role/presentation combinations.
5. In `HellRunDirector` enable `Log Formal Skin Assignments` to
   confirm the randomly spawned Rusher + StudentD is truly fist-only.
   Disable `Enable Formal Student Art` before a new run to compare
   the legacy visual without changing combat.
6. Compare enemy damage, warning visibility, melee collision,
   death/retry, all eight walk directions, shot timing and Boss decoys
   to the previous art branch. No Unity Editor compilation/Play Mode
   was available in this environment.

PR #1 remains Draft. Do not merge until local Editor compilation and
full in-game visual acceptance.
