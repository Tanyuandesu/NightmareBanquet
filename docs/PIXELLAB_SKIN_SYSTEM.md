# Multi-character PixelLab skin adapter

2026-11-04 | Branch: `feat/pixellab-enemy-visual-v1` | PR #1 stays Draft.

## Implementation

`HellStudentSkinDefinition` loads art by `skinId`. New characters use
`Assets/Resources/HellStudent/StudentB/` etc. The catalog auto-discovers
valid Body atlases in StudentA through StudentS (19 possible identities).
`HellStudentSkinTag` selects the identity BEFORE enemy brain initialization;
the EXISTING `HellStudentSpriteVisual` remains the only animation adapter.
The combat class selects Heavy/Light, overlays and attack timing; skin selects
only PNGs. None of the five production enemy brains, combat, navigation,
damage, projectile timing or enemy tuning are changed.

In four-room TRAINING, press **F6** to cycle imported skins, then **1..5** to
spawn Rusher, Shooter, Prefect, Warden or Boss. The panel and announcement
show skin ID. F6 affects FUTURE summons only. Existing summons keep their skin.
Production run art remains legacy until local Editor validation. The optional
`PickRandomSkin(System.Random)` draws identity independently of any class,
but is intentionally NOT activated in formal mode yet.

## Student B import ZIP contract

```text
Assets/Resources/HellStudent/StudentB/
  Body.png                    1116x2108
  BatOverlay.png              1116x992
  MegaphoneOverlay.png        1116x992
  BatAttackSouth.png          1116x124
  BatAttackSouth_Weapon.png   1116x124
  FingerAttackSouth.png       1116x124
  BookAttackSouth.png         1116x124
  MegaphoneAttackSouth.png    1116x124 (OPTIONAL)
  WeaponGrip.txt              optional: batX,batY,megaphoneX,megaphoneY
```

All source sprites: transparent PNG, 124x124 cell, Point/no mipmaps/no
compression. The existing `HellStudentArtImporter` supports nested paths.
Body: row 0 eight-direction Idle, rows 1..8 Light Walk, rows 9..16 Heavy
Walk. Walk column 0 is Idle/reference; 1..8 are motion frames.
Overlay: rows 0..7 eight directions, full transparent 124px cells
individually aligned to the character's hands, columns 0..8.
South attack: one horizontal row, Idle column 0 + eight action frames.
Direction order: South, SE, E, NE, N, NW, W, SW.
Keep the original left hand for Prefect, no image mirroring.
If a character uses procedural bat/megaphone weapon rotation, provide an
optional `WeaponGrip.txt` (example: `47,74,47,74` for Student A).
Coordinates are per-South-cell pixel positions measured from top-left.
Without this file on StudentB..S, the weapon uses its authored full-cell
overlay without borrowing Student A's pivot, so procedural swing/lift is
suppressed until calibrated; real per-frame bat attacks still work.
No weapon for Prefect/Boss. Warden shares code-generated Closed/Open book.
Boss reuses that character's Book attack and Finger attack. No extra Boss art.

StudentA backward compatibility: new `StudentA/Name.png` takes priority,
but old flat files remain supported: `StudentA.png`, `BatOverlay.png`,
`MegaphoneOverlay.png`, `StudentA_BatAttackSouth.png`,
`StudentA_BatAttackSouth_Weapon.png`,
`StudentA_RedPenAttackSouth.png` (maps to Finger),
`StudentA_BookAttackSouth.png` and optional
`StudentA_MegaphoneAttackSouth.png`.
The RedPen historical enum/filename DOES NOT imply a red-pen weapon.

Missing/incorrect Body or required overlay: leave complete legacy art visible.
Missing/invalid Finger or Book South for Prefect/Warden/Boss: retain legacy.
Missing Rusher/Shooter South: use procedural weapon-only fallback when a
valid grip is available, otherwise show the unrotated, hand-aligned overlay.
Warnings contain skin ID / expected path. Never silently mix Student A
art into Student B. `MegaphoneAttackSouth` is optional.

## Unity acceptance checklist (NOT YET RUN)

1. Checkout the SAME feature branch; import Student A's local PNG pack.
2. Open four-room TRAINING. Spawn StudentA + all five classes (keys 1..5).
3. Import the user's **actual** StudentB ZIP and confirm F6 finds StudentB.
   Spawn StudentB + each of the five classes, inspecting every animation,
   left/right hands, per-frame overlay positions and both Boss attacks.
4. Temporarily remove one required StudentB PNG. Verify clear warning and
   full legacy fallback, not an invisible enemy or mixed student art.
5. Change F6 while enemies live: older summons keep their existing skin.
6. Compare attack cadence, velocities, projectiles, collisions, damage,
   health and UI against the previous branch, including death and restart.
7. Only after successful tests opt formal modes into independent random
   skin selection, without changing enemy class probabilities.

**Outstanding:** No StudentB ZIP was attached in this conversation.
No StudentB PNG exists in this commit, and no Unity Editor compilation or
Play Mode test has been performed. Keep PR #1 as Draft.
