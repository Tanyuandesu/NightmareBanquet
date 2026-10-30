# Shotgun 12 / last-stand Magic Cannon / Normal final Boss

## Gameplay changes

### Shotgun pellet upgrade

- `HellShotgunBallistics.PelletCount`: **8 → 12** independently random-scattered pellets per trigger.
- F3 pellet damage remains **16** by default, giving a *theoretical* zero-range all-body hit of **192** rather than 128; all twelve headshots would total **345.6** (1.8× each) before range falloff.
- Existing 0.62-second cooldown, three-shell default capacity, automatic one-at-a-time recharge, spread angles, damage falloff, and shotgun kick remain unchanged.
- One trigger pull still counts as one shot in HUD, scoring and Pressure; up to twelve individual pellet hits are counted separately.

### Normal gets a true final Boss

- Normal **default count stays 36**, consisting of **35 normal enemies and one final Boss**. A customized F3 Normal count of N uses N−1 regulars plus the final Boss (minimum count 4).
- The final Boss is **always the last queued spawn**, never shuffled among ordinary enemies. **It appears as the 36th spawn on the normal timer, even if earlier regular enemies remain alive.** The previous additional condition requiring all 35 regulars to die was incorrect and has been removed. Boss spawn still respects the 9-cell player-safe radius and the ordinary retry queue.
- The Boss uses **Normal** profile values, including **624 starting HP** (Mathf.RoundToInt(430 × 1.45)), Normal speed, Normal damage, Normal pressure cadence and regeneration. It keeps the existing Boss AI, HP-threshold withdrawal, decoys, curved purple, staggered amber and blue/rail attacks.
- Hard remains 36 total with two Bosses scattered throughout the deck; Easy still has no Boss. The `HasBosses` boolean retains its Hard-only combat-scaling meaning, while `BossQuota` tracks 0/1/2 for UI and diagnostics.
- Normal's victory requires killing the final Boss **and any blink decoys** it summons. Boss HUD now shows 1/1 on Normal vs 2/2 on Hard.

### Final 10%: boss Magic Cannon

- When a Boss first drops to **10% max HP or less**, it permanently unlocks its last-stand Cannon phase. Pending weaker rail aiming is canceled, and its next eligible visible attack begins the cannon warning without the previous attack cooldown.
- Charge has **1.25 seconds** of visible `MAGIC CANNON` warning, a charging bar and a violet aiming line up to the first map wall. This direction is frozen **at charge start**; moving around the Boss or dodging during the warning works.
- The attack is a **stationary sustained violet-white column** rather than the original fast BossRail projectile. It reaches up to **28 world cells** and **stops at the first solid wall**. It renders with a pulsing **1.55-unit violet glow**, a **0.78-unit white-hot center**, and a physical collision radius of **0.52** world units plus player radius.
- The beam persists **1.8 seconds** and makes one damage check every **0.26 seconds**, first at about 0.12 seconds after ignition. Damage per successful tick is `34 × 0.18 × profile.Damage` = **about 10.1 HP on Normal / 11.1 HP on Hard**, *before Dash guard*. All repeated hits use the existing player `TakeDamage()` method, so Dash guard's 90% mitigation applies. Standing in its path for the entire attack can receive multiple ticks; stepping behind a wall, moving laterally outside the beam, or dashing out ends exposure.
- After charging, a Boss has an additional **8-second cannon-specific cooldown** before another charge can begin. Other original attack types, burst cadence and non-Boss projectile behaviour are unchanged.
- The beam is owned by the firing Boss: cancel/death marks its beam as expired without mutating the projectile field during damage callbacks. `Clear()` destroys all beam visuals, `ResetForRun()` is clean, and Esc/F3 pause blocks beam ticking/damage.

## Source files

- `Assets/Scripts/HellShotgunBallistics.cs`: pellet count
- `Assets/Scripts/HellWeaponController.cs`: shotgun trigger comment, existing twelve pellet loop
- `Assets/Scripts/HellRunProfile.cs`: BossQuota and Hard-only HasBosses
- `Assets/Scripts/HellRunDirector.cs`: final queued Boss, gating until regulars are gone, decoys
- `Assets/Scripts/HellBossBrain.cs`: 10% HP phase, warning/lock, launch and cooldown
- `Assets/Scripts/HellEnemyProjectileField.cs`: beam geometry, wall-blocked segment, repeated player hit test, visual cleanup
- `Assets/Scripts/HellBossVisual.cs`: visible warning aiming line and label
- `Assets/Scripts/HellPrototypeHud.cs`: 1/1 Normal, 2/2 Hard
- `Assets/Scripts/HellRunDiagnostics.cs`: F10 beam count, active cannon and Boss quota checks

## Unity Editor acceptance checklist

1. Enter Easy or training, shoot a stationary near-range target with the shotgun. It should emit **twelve** pellet traces and register no more than 12 hits for each single blast, while using only **one shell**. Max body hit 192, except range falloff. Test F3 with adjusted per-pellet damage.
2. Enter Normal using a fixed seed. F10 should report **planned=36**, `boss=1`; HUD displays `BOSS 1/1`. Continue playing until the **36th scheduled spawn**. The Boss should appear then regardless of whether previous regular enemies remain alive. The HUD shows a five-second FINAL BOSS HAS ENTERED announcement; F10 reports `bossAlive=1`, `bossQueued=0` and `spawned=36`.
3. The single Boss should spawn in a reachable location **at least 9 cells away**, preferring the **9–17-cell band**. It automatically pursues the player until the first visual encounter, so it cannot sit dormant far across the procedural map. Its appearance must not trigger `ALL QUIET`. It has approximately **624 max HP** on default Normal.
4. Kill Normal Boss and any decoys it created. Confirm victory occurs only after all enemies including the decoys are dead.
5. Enter Hard: F10 should still show **planned=36, boss=2** before Boss deaths, and Hard Boss maximum HP ~686. Neither Boss should be held until last.
6. Reduce either Boss to slightly above 10%, then deal a small single shot to cross the threshold without killing it. Confirm a **1.25s `MAGIC CANNON` warning** with frozen aiming line, followed by a thick **1.8s** violet-white beam.
7. Test walking out of the beam and behind a wall after it starts. No damage should occur outside the radius or behind the first wall. Remaining in the beam should cause repeated discrete damage. Dash guard should mitigate damage. Both aiming and beam must freeze during Esc/F3.
8. Kill Boss during charge, during active beam, or restart/return to title during the beam. Verify no leftover glow, timers, or player damage in the next run. F10 `activeCannon=0` once cleared.
9. Confirm ordinary purple arcs, amber delayed bullets, blue orbs, existing BossRail projectiles, Rusher/Prefect/Warden attacks and win conditions still work without errors.

**Verification status:** source-level cross-file checks passed. Unity Editor compile/Play Mode, visual quality and subjective difficulty balancing are not available in this environment and require in-editor validation.
