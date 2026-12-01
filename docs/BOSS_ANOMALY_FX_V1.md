# Boss anomaly FX V1 — TRAINING only

Branch: feat/pixellab-enemy-visual-v1. PR #1 stays Draft.

Batch 1: atlas-clamped pixel outline, procedural broken ground ring and
successful-Warp source echo / destination contraction ring implemented.
Batch 2: double-palm release fragments/pulse/hold cores, cannon compression/
converging pixels/firing star/fade and damaged-event fragments implemented.
Batch 3: monotonic HP stages, sparse moving echoes, pooled final-stage leak
and disable/re-enable cleanup implemented. Runtime tuning remains pending.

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
Warp event. The event follows the Warp success check and all original decoy/cooldown
updates; no destination selection, attack or movement code is replaced.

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


## Final implementation and limits

HP stages latch on hit and in LateUpdate at <=67%, <=34% and <=10%. Healing
never reduces VisualStage. Stage increases only outline/ring brightness,
ring gap instability, sparse movement echo probability and final-stage tiny
finger leak/core. It cannot unlock the cannon. Phase echo chance per second
is .04/.22/.55/.55 by stage, with a .38s minimum gap and no emission while
both echo slots are occupied. Each lasts .15s, Warp echoes .2s, max two total.
Blink destination ring lasts .2s. Hit flash .14s / shards .15s.

Per Boss allocation cap: one FX root, one shared material, one quad mesh,
one ring mesh, one outline, one ground ring, two echoes, three pulses, five
core/star layers and 24 pooled squares. Runtime effects do not instantiate
new objects/materials/textures; filled pools skip pixels or recycle the oldest
pulse/echo. All renderers cast/receive no shadows and contain no Collider,
Rigidbody, damage callback or physics simulation. No Bloom, lights, external
textures, new character resources, animator or global screen filter.

On death the FX root is hidden immediately and all three event subscriptions
are removed; owned meshes/material/root are destroyed with the component.
Disable clears transient lifetimes; re-enable resubscribes once. Scene/reset
owner destruction removes all children and subscriptions. Gameplay pause
and tuning panel freeze the cosmetic clock, pools and stage updates.

## Delivery / Unity acceptance (not yet verified in Editor)

Pull the current feature branch; the shader and C# files are included. No
new manual asset import is required. Existing A/B/C character packs are
still necessary to test their actual bodies. The FX uses the chosen current
body and does not select or filter the A–S identity pool.

Use TRAINING's existing skin selection controls (see Training HUD) to summon
Boss **5** as A, B and C. Test 640×360, all eight directions, South book/finger
attacks, instant purple release and inner delay, charge/fire/fade, normal
rail and melee FX, successful blink, hits, healing, death, reset and scene exit.
Hide/remove character art to test HTML fallback. Check ordinary roles 1–4
and formal runs have no anomaly FX and confirm PR #1 remains Draft.

Pending runtime checks: C#/shader import and build compilation; Console free
of new errors; A/B/C palm/finger alignment; 1–2 source-pixel outline clarity;
ring height/feet occlusion on actual map; alpha/depth sorting during echoes;
GPU/draw-call cost with multiple Bosses; restart/death cleanup in Play Mode.
Source-canvas sockets are approximate visual defaults, not verified hand
tracking. Cosmetic cores never move the real cannon or its warning lane.
CannonAimDirection/CannonAimDistance are deliberately not used to draw any
additional beam or warning: the existing combat FX owns its limited tracking.


Static verification completed: pre-task Boss brain is byte-identical after
removing the training-only hookup, visual event declaration and post-success
notification. No new combat branch or random call was inserted. Pool caps,
threshold/healing monotonicity, atlas clamp guards and event-unsubscription
paths were checked. These are source/model checks, not Unity runtime tests.


## Runtime initialization fix (Nov 4)

The first Unity test exposed a native MaterialPropertyBlock allocation in
MonoBehaviour field initializers (CreateImpl exception). This aborted
construction, so Initialize and OnDisable then encountered null fields and
no FX were rendered. All property blocks, including pool blocks, are now
created explicitly inside Initialize on Unity's main thread. Cleanup guards
both incomplete pools and absent renderers; re-enable checks the root and
Boss reference. No gameplay or shader behavior changes in this fix.

Retest by stopping Play Mode, pulling the fix, waiting for compilation,
clearing Console, then entering TRAINING and summoning a fresh Boss with 5.
Check the always-present outline/ground ring first, then attacks and reset.
Unity runtime confirmation of this fix is still pending.
