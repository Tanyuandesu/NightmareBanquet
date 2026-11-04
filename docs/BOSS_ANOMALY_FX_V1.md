# Boss anomaly FX V1 — TRAINING only

Branch: feat/pixellab-enemy-visual-v1. PR #1 stays Draft.

Batch 1: atlas-clamped pixel outline, procedural broken ground ring and
successful-Warp source echo / destination contraction ring implemented.
Batch 2: double-palm release fragments/pulse/hold cores, cannon compression/
converging pixels/firing star/fade and damaged-event fragments implemented.
Batch 3: monotonic HP stages, moving phase echoes and final tuning pending.

Resources: Assets/Resources/HellBossAnomaly.shader is included in Git and
loaded via Resources to prevent build stripping. No manual texture import.
Existing per-character Body / BookAttackSouth / FingerAttackSouth still
come from the installed art packs. No character/role selection is changed.

Read-only body snapshots expose the active texture, current atlas cell and
quad transform in HellStudentSpriteVisual and legacy HellBossVisual. Alpha
sampling is clamped within that cell with half-texel insets. Outline samples
1.5 source pixels outside alpha, never tints the original body. Both South
attack swaps and eight-way walks use the same live frame contract.

HellBossBrain only gains a training-only Initialize hookup and a successful
Warp event. The event follows the Warp success check and precedes existing
decoy code; no destination selection, attack or movement code is replaced.

Pools per Boss: two silhouette echoes, three mesh pulses. Material, quad and
broken-ring mesh are allocated once, property blocks reused. Ground radius
.238 equals 1.15 times the .207 Boss radius; it has no collider. Echoes retain
world position, cell and camera-facing pose from capture, expire in .2s.

TRAINING: press 5; use existing skin selection for A/B/C. Walk around Boss,
watch outline at every direction and South frame; provoke a successful blink
and verify an echo at departure, contraction at arrival. Test missing art
for legacy fallback, pause, death, reset and scene exit. Keys 1–4 and formal
modes must have no anomaly FX. Play Mode/640×360 acceptance is pending.


Batch 2 notes: all attack cues read existing state outputs. Purple burst is
edge-detected from PurpleVisualRemaining; no windup is introduced. Cannon
reads IsChargingCannon/IsFiringCannon/AimProgress, retains the existing beam
and warning unchanged, and fades its core in .15s. Cores are source-canvas
anchors (palms .33/.67 x, .61 y; finger .645 x, .40 y), visual-only and need
per-character alignment review. They never move a projectile or hitbox.
Damaged event adds .14s outline flash and five .15s square fragments; body
red hit tint remains untouched. 24 pooled squares, skipped when exhausted.
System.Random is local to this FX and does not advance combat/global RNG.
