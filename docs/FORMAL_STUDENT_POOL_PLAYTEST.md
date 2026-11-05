# Formal-mode Student A/B/C art pool: Unity playtest

Date: 2026-11-04
Branch: `feat/pixellab-enemy-visual-v1`, PR #1 is intentionally Draft.

## Change overview

- **Easy, Normal and Hard** now opt into the PixelLab appearance pool,
  provided valid A/B/C textures are present. A temporary toggle on
  `HellRunDirector`: `Enable Formal Student Art` (serialized bool,
  defaults to ON). Turn OFF **before starting a new run** for the original
  HTML visuals while keeping all gameplay untouched.
- The pool is deliberately limited to **StudentA, StudentB, StudentC**.
  Other future skins do not enter by importing Body files alone.
- Every successful enemy spawn independently draws one of the eligible
  skins at equal probability. The chosen **class is not changed**:
  the original Rusher/Shooter/Prefect/Warden/Boss proportions, spawn
  queue/order, timing, map, NavMesh, difficulty, Boss tactics, decoys,
  HP, damage, hitboxes and projectiles remain owned by their original
  gameplay scripts.
- A SECOND `System.Random` handles appearance only, seeded from the
  map with a different constant. The original gameplay RNG is NOT
  consumed by appearance selection, so adding skins cannot shift the
  original tactical, spawn or map random sequences.
- A `HellStudentSkinTag` is added before the combat brain initializes.
  The existing `HellStudentSpriteVisual` is then reused by all five
  combat types, just as in TRAINING. **No per-student combat classes**.
- True Bosses retain their purple anomaly FX in formal mode, including
  shader-based outline/ring and existing blink/attack visual events.
  Boss substitutes use their existing one-attack role and separate
  substitute visual; appearance also draws independently.
- If an individual render adapter cannot load a required texture at
  runtime, the original legacy enemy visual stays visible and the
  original combat works.

## Strict pool eligibility

For each of A/B/C, ALL of the following must load as Texture2D with
exact dimensions:

| Logical texture | Expected atlas |
|---|---|
| Body | 1116 x 2108 |
| BatOverlay (character, Shared, or legacy flat path) | 1116 x 992 |
| MegaphoneOverlay (character, Shared, or legacy flat path) | 1116 x 992 |
| BatAttackSouth | 1116 x 124 |
| FingerAttackSouth | 1116 x 124 |
| BookAttackSouth | 1116 x 124 |

Student A uses the established flat art names when local nested files
are not present. Students B/C use their own Body/attacks and inherited
shared Bat/Megaphone overlays. Optional `BatAttackAngles.txt`,
`WeaponGrip.txt` and `WeaponOffsets.txt` stay character-specific.
Student A's pre-aligned per-frame bat weapon overlay stays unchanged.
`MegaphoneAttackSouth` remains optional.

If one skin fails any check, it is excluded from the WHOLE random
pool and a Console warning identifies which art is missing/invalid.
If ALL fail, the formal run keeps the old HTML enemy artwork.
Never substitute Student A's Body or South attacks for Student B/C.
The formal gameplay starts and runs regardless of art availability.

## Test plan on user's Unity 6 project

1. Fetch/Pull this existing feature branch (do not switch to main).
   Confirm no Unity Console C# compile errors before Play Mode.
2. Open SampleScene, run Easy / Normal / Hard and look for one Console
   message like:
   `HELL FORMAL ART: random visual pool [StudentA, StudentB, StudentC]`.
   Missing skins will be explicitly excluded by warnings.
3. For detailed visual pool sampling, in the Play Mode Inspector on
   `HellRunDirector` enable **Log Formal Skin Assignments** before a
   new run. Each spawned enemy logs `StudentX + Kind` without changing
   the actual class. Both Boss and their substitutes are logged.
4. In a real run, inspect all 3 skins as Rusher, Shooter, Prefect,
   Warden and Boss over repeated games. Equal-probability independent
   draws do NOT promise all 15 combinations in one run.
5. Confirm Stage-appropriate Boss purple anomalies on the randomly
   chosen student; check visual outline/ring, purple cast, finger
   cannon, blink and any substitute's ghost effect.
6. Verify Student B and C bat hand sockets and melee trajectories in
   real combat with camera movement; this is a **real-life visual
   acceptance**, not just static offset math.
7. Temporarily invalidate or rename a body or attack PNG and restart
   Unity Play Mode. The skin should be excluded from the pool, or
   fall back to original visuals without missing enemies.
8. Disable `Enable Formal Student Art` and start a NEW run. Verify
   original HTML visuals and Boss behavior. Re-enable to compare.
9. Check death, retry, pause, resetting a regenerated map, hitboxes,
   headshots, bullets, damage, score, AI pursuit and Boss teleports.
10. Only after local Unity Editor/Play Mode acceptance consider marking
    this Draft PR Ready or merging. Do not merge in this change.

## Changed scripts

`HellRunDirector.cs`: separate cosmetic RNG, strict three-skin pool,
per-spawn skin tags, Inspector toggle, optional debug logging.
`HellStudentSkinCatalog.cs`: formal cohort/texture validation.
`HellRusherBrain.cs`, `HellRangedEnemyBrain.cs`,
`HellBossBrain.cs`: allow tagged formal actors to use the existing
visual adapter without changing attack behavior.
`HellBossAnomalyFx.cs`: enable the visual-only FX for formal tagged
Bosses, still supporting the complete HTML fallback.

**Validation boundary:** GitHub source and static invariants only.
The connected environment has no Unity Editor or local build;
Unity compilation, runtime, FPS/performance and appearance balance
require an actual local playtest.


## Student D / bare fists (2026-11-05)

The formal cosmetic cohort is now StudentA/StudentB/StudentC/**StudentD**.
Student D is a male school-uniform skin that fights as a normal Rusher using
**unarmed South punch sprites**, NOT bat overlays. Other four professions are
unchanged. A student with `MeleeStyle.txt: Fists` must provide
`FistAttackSouth.png` (1116x124) instead of the bat overlay/attack sheet;
all skins must still have Body, MegaphoneOverlay, Finger/Book sheets.
A valid four-skin pool draws each with 25% probability per enemy appearance.
Source PNGs for D are shipped via the ChatGPT ZIP, not yet committed as Git
binaries. See [Student D import/test notes](STUDENT_D_MAN1_FISTS.md).


## Fifth student: Student E, fists-only (2026-11-05)

`StudentE` joins the formal appearance whitelist with A/B/C/D as soon as
its assets are imported and validated. It is a second **unique male**
student appearance, with `MeleeStyle.txt = Fists` and the unarmed
`FistAttackSouth.png`. As with StudentD, it does not need a BatOverlay.
The five identities each have 20% probability **when all five are eligible**.
An independent cosmetic RNG leaves the combat class and Boss probability
unchanged. See [Student E art/import handoff](STUDENT_E_MAN2_FISTS.md).

The new source replaces the prior duplicate-man2 export. Import the new
`StudentE_Man2_Fists_Unity_Import.zip` from chat before testing. The
original exported fist source frame 5 contained a sword-shaped effect,
so the atlas slot is filled with the clean source frame 6 (duplicate pose).
Unity visual acceptance is still required; PR stays Draft.
