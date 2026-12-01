# Student E / man2: unique male skin, fists-only Rusher

Date: 2026-11-05.
Branch: `feat/pixellab-enemy-visual-v1` (PR #1 stays Draft).

## Corrected source replaces the duplicate archive

The NEW source is `A_clean_anime_pixel_art-A_clean_anime_pixel(1).zip`,
SHA-256 `8759810edd49d217e36758879c31d6b60ae03839a0c8f11abc7ca1fa96e1ba80`.
It contains 179 PNGs plus metadata.json. Its PNG images do **not**
match the previous man1 source by image hash: 0 byte-identical PNGs.

The earlier `man2.zip` was a duplicate of man1 and is NOT the material
used to create Student E. That older diagnosis remains documented in
`STUDENT_E_MAN2_DUPLICATE_ASSET_AUDIT.md` for provenance and is now
superseded for the NEW archive.

## Deliverable

Chat attachment:
`StudentE_Man2_Fists_Unity_Import.zip`
SHA-256 `7249318fc30e28b8c9734006b6ffa36181bce8ec6be306bfbb820e8363a44a0a`.

Import the included `Assets/` hierarchy into the Unity project ROOT.

```text
Assets/Resources/HellStudent/StudentE/
  Body.png                  1116x2108; 9 columns x 17 rows
  FistAttackSouth.png       1116x124; 9 South frames
  FingerAttackSouth.png     1116x124; 9 South frames
  BookAttackSouth.png       1116x124; 9 South frames
  MeleeStyle.txt            Fists
  WeaponGrip.txt            provisional megaphone grip
  WeaponOffsets.txt         provisional megaphone offset
README_IMPORT.md
ASSET_AUDIT.json
```

Source walk groups:
- Light: `Create_an_8-frame_walking_animation_for_this_exist`
- Heavy: `Create_an_8-frame_walking_animation_for_this_exist-c5e77f82`
- Fists: `Shift_weight_slightly_backward_and_bend_the_knees`
- Prefect: `Raise_the_right_arm_forward_to_shoulder_height_ext`
- Book: `Raise_the_right_hand_to_the_chest_then_bring_up_th`

Every animation source frame is **124x124**. The two walk-group idle
frames match in all eight directions. Their original pixels were
stitched directly into the standard atlas without cropping, rescaling,
flipping or color edits.

**Art exception:** the source fist attack at frame 5 contains a
sword-shaped slash. To keep the melee actor unarmed, the final
`FistAttackSouth.png` repeats CLEAN source frame 6 in slot 5.
Source frames 0..4 and 6..8 remain unchanged. This deliberately creates
a duplicated gesture; artistic Unity playtest approval is required.

## Code integration

- `HellStudentSkinCatalog.AvailableFormalSkinIds()` now whitelists
  A/B/C/D/**E**. It validates all required textures before admitting
  each skin, with the `MeleeStyle.txt = Fists` marker mandatory for
  StudentD and StudentE.
- TRAINING automatically discovers StudentE via the Body texture.
  F6 cycles the art selection; keys 1..5 test the original professions.
- Rusher uses the existing unarmed `HeldWeapon.Fists` presentation
  with **Heavy Walk and FistAttackSouth**. Neither bat quad nor
  BatAttackSouth atlas is loaded for fists. Combat remains the SAME
  RusherBrain/RusherCombat: hitbox, AI, damage, cooldown and movement
  tuning are unchanged.
- Shooter uses original/shared MegaphoneOverlay (must exist in Unity).
  Prefect gets the finger atlas, Warden the book-cast atlas, and Boss
  shares finger and book poses with existing anomaly FX.
- Formal cosmetic RNG remains entirely separate from combat RNG and
  existing role selection. With five complete skins, each has
  **20% probability** on each independent appearance draw. A skin
  with missing/invalid art is excluded from the whole formal pool.

## Local Unity acceptance

1. Pull same Draft art branch, then import the new ZIP's `Assets/`
   folder once. Original A/B/C/D resources remain intact.
2. Run TRAINING, F6 until StudentE, then press key 1 for the unarmed
   Rusher. Watch the **frame 4->5->6** repeated pose and verify
   there is no sword, bat or ghosted overlay.
3. Test keys 2..5: shared megaphone, finger attack, open-palm book cast,
   Boss purple FX and finger cannon. Check all 8 walk directions.
4. Start formal Normal and inspect Console:
   `HELL FORMAL ART: random visual pool [StudentA, StudentB, StudentC, StudentD, StudentE]`
   if all art installed. If E missing, it should be excluded safely.
5. Observe full encounters with mixed professions, death/restart,
   headshots, Boss decoy and stage effects. The original difficulty
   must remain unchanged.
6. Verify `HellRunDirector` Inspector option
   `Enable Formal Student Art` OFF still restores legacy visuals
   on the next run.

No Unity Editor compilation or Play Mode was available for this
integration. GitHub source commit updates whitelist and documentation;
the four new PNG atlas binaries are in the user-download ZIP, not
currently committed into Git. Keep PR #1 Draft.
