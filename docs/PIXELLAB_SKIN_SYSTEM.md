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
