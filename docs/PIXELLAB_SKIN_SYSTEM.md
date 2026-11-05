# Multi-character PixelLab skin adapter

2026-11-04 | Branch: `feat/pixellab-enemy-visual-v1` | PR #1 **Draft**.

## Visual / gameplay separation

`HellStudentSkinDefinition` resolves art by character ID; the
`HellStudentSkinTag` is assigned **before** the enemy brain's existing
`HellStudentSpriteVisual` initializes. Character identity has no effect on
enemy archetype, navigation, HP, AI, damage or projectile timings.

TRAINING: press **F6** to select imported StudentA..StudentS Body skins;
press **1..5** for Rusher/Shooter/Prefect/Warden/Boss. F6 only changes
**future summons**. Formal runs stay on legacy art pending Unity validation.
`PickRandomSkin(System.Random)` exists but remains unused in formal modes.

## Shared overlay priority

For Bat and Megaphone ONLY, load resources in this order:

1. `HellStudent/StudentB/BatOverlay` (per-skin custom art, when supplied)
2. `HellStudent/Shared/BatOverlay` (optional reusable library)
3. `HellStudent/BatOverlay` (**existing Student A flat resource**)

The same applies to MegaphoneOverlay. For **Student A**, the old flat
path is checked before the optional Shared folder for compatibility.
**Only weapon overlays are shared.** Body, South attack sheets and
per-frame `BatAttackSouth_Weapon` are **never borrowed from Student A**.
If a shared overlay is missing/invalid, the old complete enemy art stays
visible instead of making a weapon disappear.

This lets Student B immediately preview Rusher and Shooter with its own
Body and existing shared weapons. The old procedural weapon attack motion
also runs, using a **temporary Student A grip (47,74)** when the new skin
does not provide one. This is a visual baseline, NOT hand alignment
approval. Normal projectile spawn and melee strike timings are untouched.

## Per-character alignment without copying PNGs

Create optional text files inside
`Assets/Resources/HellStudent/StudentB/`:

`WeaponGrip.txt`:
```text
47,74,47,74
```
Four absolute South-frame hand pivot coordinates (in pixels, top-left
origin): bat X, bat Y, megaphone X, megaphone Y. No flipping or rescaling.
The default shared-weapon preview uses Student A's 47,74 for both.
A student with its OWN overlay and no grip holds the authored weapon
stationary instead of using an uncalibrated rotation.

`WeaponOffsets.txt` (optional, zero if absent):
```text
# Role, Direction(0..7), Frame(0..8), DeltaX, DeltaY
Bat,*,*,0,0
Megaphone,*,*,0,0
# More specific adjustments override broad entries; examples:
# Bat,0,0,2,-1
# Bat,0,4,-3,2
# Megaphone,2,*,1,0
```
Positive DeltaX means **right on screen** and positive DeltaY means
**down** relative to original overlay. This is a delta, not a new
position. The offsets follow the current eight-direction and frame
indices, and are applied after any existing procedural weapon rotation.
Use 0..7 order: South, SE, E, NE, N, NW, W, SW; 0=idle and 1..8=walk.
Per-frame South attack weapon overlay offsets also use direction 0,
frame 1..8. Keep the wildcard defaults FIRST and refinements AFTER.
Edit and restart Play Mode for the next summons to load new values.

## Student B import contract

```text
Assets/Resources/HellStudent/StudentB/
  Body.png                    1116x2108 required
  FingerAttackSouth.png       1116x124 required Prefect/Boss
  BookAttackSouth.png         1116x124 required Warden/Boss
  BatAttackSouth.png          1116x124 optional real Rusher body attack
  BatAttackSouth_Weapon.png   1116x124 optional matching attack weapon
  MegaphoneAttackSouth.png    1116x124 optional Shooter body attack
  WeaponGrip.txt              optional
  WeaponOffsets.txt           optional
```

One shared BatOverlay (1116x992) and one shared MegaphoneOverlay
(1116x992) still need to exist somewhere under the priority paths
above. They are supplied by the original Student A local artwork pack;
those images are NOT committed in this GitHub repository. Do not
install the old Student B ZIP alone and expect weapon overlays.

Body: 9 columns × 17 rows, 124px cells. Row 0 = eight-direction Idle;
rows 1..8 = eight-direction Light Walk; rows 9..16 = Heavy Walk.
Column 0 of each walk row = idle/reference; columns 1..8 animate.
Weapon overlay: nine columns × eight direction rows, one full transparent
124px cell per frame. South attacks: one nine-cell row, Idle + 8 frames.
No mirroring. Student B's Prefect gesture uses its **right** hand
(whereas Student A's existing pose uses the left); cosmetic fingertip
placement needs Editor verification. Prefect/Boss remain unarmed.
Warden book is shared via current generated Closed/Open textures.

Student A flat legacy file names remain supported, including historical
`StudentA_RedPenAttackSouth.png` (the unarmed finger attack).

## Missing art and Unity acceptance

- Missing StudentB Body: legacy visual. Missing shared Bat/Megaphone
  overlay: legacy Rusher/Shooter visual, **clear warning**.
- Missing StudentB real BatAttackSouth: existing procedural Rusher
  swing + shared walking overlay. Shooter retains procedural lift.
- Missing StudentB Finger/Book attack: Prefect/Warden/Boss fall back
  to original legacy visual, not a Student A substitute.
- Install both the original Student A artwork and Student B import
  ZIP, run four-room TRAINING, press F6 to select StudentB, and test
  keys 1..5. Check 8 directions, idle, walk frames, attack windups,
  shared weapon alignment, hand/grip, casting, death and reset.
- Temporarily remove shared PNGs and then individual StudentB PNGs:
  ensure fallback is visible and Console warnings are clear.
- Test custom WeaponOffsets on a single direction/frame and inspect
  whether correction matches the rendered weapon position.
- Confirm AI, movement speed, difficulty, collision, cooldowns, damage,
  projectiles and Boss special timings are identical to prior version.

No Unity Editor or local C# compiler is available in this environment.
Do not merge PR #1 or enable formal mode art until actual Play Mode tests.

## Student B Rusher attack + frame-based connection repair (2026-11-04)

**Problem:** Previous StudentB ZIP omitted `BatAttackSouth.png`, so the
visual adapter had no real South Rusher body animation to invoke and only
performed a procedural overlay weapon swing. The old shared weapon attachment
used the weapon's idle column 0 while attacking, so offsets targeting actual
body attack frames were never read.

**Solution:**
- The new local `StudentB_Unity_AttackAndSockets_v2.zip` adds
  `StudentB/BatAttackSouth.png` (1116×124, original Idle + 8 attack cells).
  Source frames 0,1,2,3,4,6,7,8 are copied **pixel-identically** from the
  supplied PixelLab animation. Source frame 5 embeds a sword/slash; rather
  than contaminate the separate-weapon body, atlas frame 5 repeats original
  source frame 6. This creates one duplicated moment, subject to visual
  acceptance; no character art was regenerated.
- Adds `WeaponGrip.txt` measured from Student B's South idle right-hand
  position (47.5,75.2). Shared weapon texture is still required.
- Adds `WeaponOffsets.txt` with a *first-pass* per-direction, per-frame
  hand-motion correction for `Bat` Heavy Walk and `Megaphone` Light Walk,
  plus an **independent** `BatAttack` South frame correction (1..8).
- The adapter now reads the actual **body attack frame** for `BatAttack`
  offsets even though the SHARED bat overlay still uses UV idle column 0.
  The original procedural weapon swing is retained, but double procedural
  torso tilt is disabled while authentic South body attack art plays.
- All correction settings operate on weapon visuals only and do not modify
  the attack trigger, melee warning, strike window, navigation, damage,
  cooldown or gameplay root.
- `BatAttackSouth_Weapon.png` is still NOT present, since the new workflow
  intentionally reuses the existing bat overlay. The visual consistency of
  the procedural bat while the real body attacks must be verified in Editor.

**Use:** Install the new ZIP on top of the original Student A weapon pack.
Extract `Assets/` to project root, replacing older Student B Body/Finger/
Book art files only with the same source-accurate versions.
TRAINING → F6 StudentB → key 1. Watch first windup (source frames 1-4),
strike (source frame 6 used for slots 5 and 6), recovery (7-8), and return
to Heavy Walk. Also use keys 2-5 to test regressions.

For alignment corrections edit
`Assets/Resources/HellStudent/StudentB/WeaponOffsets.txt`.
`BatAttack,0,4,-12,-34.7` means the shared bat overlay will be shifted
left by 12px and up by 34.7px while actual South attack frame 4 is
displayed, separate from the `Bat,0,4` walking correction. The current
values are estimated from skin-colored hand clusters in source frames and
are NOT Unity Play Mode-validated; they may require adjustment.
Source archive contaminated frame 5 remains only in the package's
`REVIEW_NOT_FOR_ASSETS` directory.

**Local artifact SHA-256:**
`1038b87108a78f919287352ddba37c0a3d353ef8f88512482c1cd9c3f7f394f3`.
No binary PNG committed to GitHub, as with earlier local Student B art packages.
Keep PR #1 Draft until local Editor compilation, all-frame grip check,
animation acceptance and existing combat behavior are tested.

Updated art ZIP safety pass: Student B walk-offset estimates were constrained
to +/-8 pixels and one-frame wrong-hand jumps were smoothed (22 offsets
revised). The separate BatAttack hand offsets retain their original full
swing amplitude, so the weapon can cross the body during the real strike.
This is still an estimated visual alignment until Unity is inspected.

## Student B melee trajectory v3: fix for reversed bat (2026-11-04)

User's Unity test identified opposite bat motion despite the real South
body animation and a separate attack socket table. The old adapter rotated
a full-cell Student A bat by a generic `-142° → +16°`, then translated the
weapon. That rotation does not correspond to Student B's changing hand
pose or the reversed UV image X axis.

**Fix:** Import `StudentB/BatAttackAngles.txt` with the nine-angle series
`0,45,95,130,130,-50,-50,-25,0`. In the current billboard, positive
angles lift a downward-pointing bat toward IMAGE LEFT. Each real South
body frame takes its position from `BatAttack` in WeaponOffsets.txt,
and angles orient the bat while its handle stays pinned.

The weapon quad is translated by
`targetGripLocal - poseRotation * sourceGripLocal`. The original
shared bat's source grip remains **Student A's (47,74)** while the
destination follows **Student B's own idle grip + frame offsets**.
Both image X-right and image Y-down are converted to negative
billboard-local coordinates. This avoids the previous pivot reversal.

The override is enabled only for an actor with both a valid
`BatAttackSouth.png` and `BatAttackAngles.txt`, and only when the
shared bat's procedural preview would otherwise run.
Student A's existing animation is unaffected. No changes to AI,
attack timing, hitboxes, damage, velocity or projectiles.

Updated ChatGPT import pack:
`StudentB_Unity_AttackTrajectory_v3.zip`.
Retains Body/Finger/Book/BatAttack sheets, WeaponGrip and
WeaponOffsets; adds `BatAttackAngles.txt`. Shared original bat and
megaphone PNGs must still be present in the local Unity project.
The source animation still substitutes a clean copy of source frame 6
for its sword-contaminated frame 5. Unity Editor / Play Mode acceptance
remains pending. If the source bat's actual idle tip direction differs,
edit the nine degrees without modifying game logic.

**V3 ZIP verification:** SHA-256
`4f145854435a20bb6ce77f3843db5c4f92d900b66fbdb297b07d3ad48d2f6f45`.
The source BatAttackSouth PNG matches v2 byte for byte. The all-nine-frame
mathematical anchor test confirms calculated weapon-grip positions coincide
with the specified Student B target hand pixels under each new rotation
(within floating-point precision). **This is a geometry check, NOT a Unity
Editor visual acceptance**: exact weapon sprite grip art and angle direction
still must be inspected in Play Mode.


## Student C (Nov 4)

Third character's clean Body/attack atlases, sharing Bat/Megaphone overlays,
with independent hand/angle configuration and explicit import checklist:
[Student C asset audit](PIXELLAB_STUDENT_C_ASSET_AUDIT.md).
Binary PNGs are delivered as a ZIP in the ChatGPT conversation and are
**not in this GitHub branch**. Unity Play Mode acceptance is outstanding.


## Three-character formal playtest (2026-11-04)

Student A/B/C are now the **only** selectable formal-mode appearance
pool when all required sheets pass size checks. All five existing combat
roles use the single visual adapter. See
[formal playtest guide](FORMAL_STUDENT_POOL_PLAYTEST.md) for the separate
cosmetic RNG, art fallback, Inspector toggle, Boss anomaly handling and
Unity Editor acceptance plan. This is a Draft test, **not** a merge to main.


## Fist-only male Student D (2026-11-05)

`StudentD/MeleeStyle.txt` containing `Fists` selects a **visual-only**
no-bat Rusher presentation. It requires `StudentD/FistAttackSouth.png`
(1116x124), while the original Rusher combat/Heavy Walk stays unchanged.
StudentD is included in the formal visual pool with A/B/C only after all
required assets are imported. See
[Student D art audit and installation](STUDENT_D_MAN1_FISTS.md).


## Student E / second fists-only student (2026-11-05)

A fifth skin, `StudentE`, can now join the formal art pool once its
`Assets/Resources/HellStudent/StudentE/` folder is imported. Like StudentD,
it uses `MeleeStyle.txt = Fists`, `FistAttackSouth.png` and Heavy Walk
for Rusher, no BatOverlay. All other roles reuse existing animation
adaptors. See [Student E import guide](STUDENT_E_MAN2_FISTS.md). This
submission is unique relative to man1; the first man2 duplicate diagnosis
has been superseded by the newly supplied art archive.
