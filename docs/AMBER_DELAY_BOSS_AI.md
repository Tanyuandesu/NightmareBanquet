# Amber delayed bullets and adaptive Boss attack selection

## Current amber design: visible formation and center-only release aim

**Latest refinement:** amber volleys no longer appear as overlapping light balls near their owner. They spawn as an evenly spaced three- or five-shot group, typically **0.46 world cells** apart laterally, centered **0.76 cells ahead** of the firing enemy. In narrow corridors, lateral spacing is compressed when a proposed position is inside the wall; the original close-start placement remains a fallback. The actual player's collision size does not change.

Every bullet visibly holds **0.45–0.85s** (formerly 0.2–0.6s), then releases in a clearly staged wave. Warden fires the 3/5 lanes in left-to-right or right-to-left order, chosen per volley, with distinct launch beats:

- Three lanes: **0.45 / 0.65 / 0.85 seconds** (or reverse).
- Five lanes: **0.45 / 0.55 / 0.65 / 0.75 / 0.85 seconds** (or reverse).
- Boss 3-shot borrowed amber attack uses the same three delays in its alternating lane order.

**Only the center projectile** of each odd-count volley receives a single aim correction at the exact moment its hold expires. It samples the player's position **that frame**, sets its velocity to point from the bullet's current position toward that position, and never adjusts again during flight. The other bullets retain their original directions. This is not a homing missile, predictive interception, or mid-flight tracking. All bullets keep their original flight speed, collision radius, and damage. During the hold, every bullet remains harmless and stationary.

The charging visual grows brighter and flickers near release; the center projectile alone gets a bright yellow-white aiming marker, while each release has a short **0.14s** luminous flash. The extra marker has no physics or collider.

**In-game acceptance:** Play Easy (three shots) or Normal/Hard (five shots) and wait for a Warden's amber volley. Confirm the separated static formation, the distinct stagger, and the center flare. Strafe across the center shot's intended line while it is waiting: **the center bullet should turn once toward your position at release**, then continue straight if you move again. The outer bullets should not correct. F10 reports `amberHolding=N` during the hold. Open F3/Esc while a volley is charging: release timer must freeze; R/T or Return to Title clears them all.

---

**Scope:** Warden amber volleys and Boss's borrowed amber volley; Boss decision logic. Other projectiles, HP, map, enemy counts and player abilities remain as before.

## Yellow / amber delayed projectiles

The Warden's 3-shot Easy / 5-shot Normal or Hard fan, plus the Boss's 3-shot amber fan, now behave like a readable Touhou-inspired **bullet stop**:

1. Projectile is instantiated immediately in a visible separated 3/5-shot formation ahead of its owner. Its initial direction is captured at launch; only the center may change at release.
2. Each orb waits **0.45–0.85 seconds** at that exact spot. During the wait it moves 0 units and cannot damage the player.
3. Once its timer expires it starts at the original speed: outer lanes keep their launch vector, while the marked center adjusts its direction once toward the player's release-time location. No mid-flight homing, acceleration, or teleport is added. The lanes are released in distinct ascending or descending delay order, creating a readable multi-beat wave. At 30–144 FPS, a frame straddling the release time advances for only the unused portion of that frame, avoiding an artificial one-frame jump.

The actual projectile collider check still uses the shared <=0.07-cell discrete motion substeps, walls still absorb shots, and the original amber collision radius, damage, speed and up-to-6s active flight remain intact. These changes affect `HellShotKind.Warden` **only through calls to `FireDelayedAmber`**. The shared `Fire` method, Shooters, blue orbs, rails, and curved purple Boss bullets are unchanged.

### Amber-only +20% firing frequency

Both Warden ranged volley and Boss borrowed Warden-mode volley cooldowns now use the same constant:

`HellEnemyArchetypes.AmberCooldownMultiplier = 1f / 1.2f` = 0.833333…

| Source | Original base cooldown | New base cooldown (before Hard/Pressure) |
| --- | ---: | ---: |
| Warden yellow volley | 3.10–3.75 s | 2.583–3.125 s |
| Boss yellow mode | 1.35–1.60 s | 1.125–1.333 s |

The frequency rises 20%. Warden melee strikes, Boss blue/purple/rail attack timing, and ordinary projectile velocities are not multiplied by this factor. Boss's adaptive choice can of course select amber **more often** strategically, in addition to its shorter amber-mode post-attack cooldown.

## Boss attacks now use threat-aware scoring

`HellBossBrain.ChooseAttack` selects among four existing ranged patterns, while its close-quarters melee remains the highest-priority defensive response inside 1.25 cells:

- **Purple curved wings:** area-denial priority against rapid sideways strafing, with the original burst cooldown preserved; no permanent spam.
- **Amber staggered fan:** punishes closing distance, lateral jukes and a **recently observed Dash**. The three shots fire on .45/.65/.85-second staggered pauses with alternating release order and a small movement-based lead calculated *when fired*.
- **Blue lead orb:** favors moderate/distant movement, retaining its previous +60% blue-mode frequency, low speed and predictive aiming.
- **Rail LOCK:** favors stationary opponents at medium-to-long range, but is disfavored while Dash's guard is active. It retains the visible lock windup and original ray/velocity; no automatic hit.
- **Combo memory:** the last two attacks influence subsequent scores, encouraging Purple → Amber/Blue or Amber → Rail/Blue rather than independent random spam. Very small seeded tie-break noise preserves variation.
- **Damage strafe fix:** taking a hit previously forced the Boss to strafe for up to ~1.2 seconds **without considering attacks**; it can now evade and use eligible ranged attacks concurrently, so constant player gunfire no longer produces a free offensive lockout.
- **Withdrawal preserved:** the two HP threshold retreats, moving retreat route, blink decoys and retreat-only attack rules still exist. Retreating Boss also uses the tactical selector, without using Rail LOCK during escape.

Boss attacks still respect existing `perception.PlayerVisible`, range and cooldown at launch. The center yellow bullet's one-off release-time snapshot can update its bearing while held; after release, no mid-flight tracking is introduced. More difficult tactics emerge from spacing, timing and combinations, not just higher damage.

## Unity Editor verification

1. Pull latest GitHub, Play, enter Hard, wait for an amber Warden. Its 3/5 amber bullets should **appear near the enemy, float still for .45–.85 seconds, then move** at exactly the old speed. Shooting them is not enabled and their waiting position must never trigger a player hit.
2. F10 during a Warden/Boss yellow volley: `amberHolding=N` should briefly rise, then fall as each bullet resumes.
3. Against Warden at range: time two consecutive **yellow volleys**. Without difficulty/Pressure factors, the base delay should now be ~2.58–3.13 seconds rather than 3.1–3.75 seconds. Warden melee timing is unchanged.
4. With a Boss at 5–12 cells: circle-strafe, then stand still, then Dash across its sightline. Observe different purple/amber/blue/rail choices. F10 now prints `bossTactic=...`, `choices=N` and `retreat=N`.
5. Repeatedly hit a Boss while it strafes. It should **continue attacking** during its evasive movement when line of sight and cooldown allow. Check that its melee, locked rail warnings and retreat still work.
6. Boss purple curved projectiles and blue slow orbs should **never stop** because of amber code; red rail and BossRail remain fast.
7. Open F3 or Esc while yellow bullets are suspended: they should freeze along with every other projectile. On resume, the remaining suspension should complete normally.
8. R/T or RETURN TO TITLE in the middle of hanging amber volleys. All bullets and visuals must clear. No old delayed bullets should be released into the next scene.
9. Profile a 36-enemy Hard fight with multiple suspended amber bullets and Boss bursts; verify no unexpected allocations in the per-shot update path and no Console exceptions.

**Verification status:** GitHub scripts and source contracts checked. This environment has not performed Unity Editor compilation or a player-tested balance pass.
