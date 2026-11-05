> **UPDATED 2026-11-05:** This report concerns the **older**
> `man2.zip` which was a duplicate of `man1.zip`. The user later supplied
> a genuinely different PixelLab export, SHA-256
> `8759810edd49d217e36758879c31d6b60ae03839a0c8f11abc7ca1fa96e1ba80`.
> Student E is now implemented in the existing five-skin candidate pool.
> See [current Student E handoff](STUDENT_E_MAN2_FISTS.md).
> The historical duplication finding below remains valid for the older ZIP.

# Student E / man2 candidate: duplicate-art audit (2026-11-05)

## Result: HOLD new character admission

The user requested the next male character (proposed `StudentE`) as a
**fists-only Rusher**, just like `StudentD`. We examined the uploaded
`man2.zip` against the earlier source `man1.zip` (both uploaded in chat).

**All 179 PNGs are BYTE-FOR-BYTE identical.** Both ZIPs have 180 entries
(179 PNG + metadata.json); all filenames are the same. The sole
different file is `metadata.json`, and its sole changed value is
`export_date`:

- man1: `2026-11-05T04:21:06.716289`
- man2: `2026-11-05T04:20:25.097816`

Distinct archive SHA-256 values:

- `man1.zip`: `58b4f78eafb728c094d1c95011c7d10c0c557fa42c37eb24a769fa0dad6679a9`
- `man2.zip`: `b284d7c91fd240250d7a0c2c3cbc1d7c7d2e68af2ea09a35f4c2345a0fd44085`

The source pixel images are exactly the same despite differing archive
checksums. Importing as a separate `StudentE` would double the
selection weight of StudentD's appearance in the formal random pool,
contrary to the design intent of distinct random student identities.

## Pending

**Do not** add StudentE to `AvailableFormalSkinIds()`, copy StudentD's
sprites into a new StudentE folder, or claim that a fifth character has
been integrated. Keep current A/B/C/D pool unchanged.

A genuinely different PixelLab export is required to introduce StudentE.
Once it arrives, use the established data-driven fists interface:

```text
Assets/Resources/HellStudent/StudentE/
  Body.png               1116x2108
  FistAttackSouth.png    1116x124
  FingerAttackSouth.png  1116x124
  BookAttackSouth.png    1116x124
  MeleeStyle.txt         Fists
```

Shooter continues using the already-shared
`HellStudent/MegaphoneOverlay.png`, and Warden/Boss use the existing
Book/Finger attacks. Rusher is unarmed cosmetically but retains its
existing combat AI, melee hitboxes, damage, cooldown and Heavy Walk.

The current Unity implementation of `MeleeStyle.txt = Fists` already
works at the **code-interface level** for any imported student.
Only new unique art and play-mode acceptance are missing. No combat
logic or balance changes are required.
