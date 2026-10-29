# Amber delayed bullets and adaptive Boss attack selection

**Scope:** Warden amber volleys and Boss's borrowed amber volley; Boss decision logic. Other projectiles, HP, map, enemy counts and player abilities remain as before.

## Yellow / amber delayed projectiles

The Warden's 3-shot Easy / 5-shot Normal or Hard fan, plus the Boss's 3-shot amber fan, now behave like a readable Touhou-inspired **bullet stop**:

1. Projectile is instantiated immediately near the firing enemy as an existing glowing amber orb, with its intended world-space direction captured at launch.
2. Each orb waits **0.2–0.6 seconds** at that exact spot. During the wait it moves 0 units and cannot damage the player.
3. Once its personal timer expires it resumes **the original velocity immediately**, with no homing, acceleration or teleport. The projectiles are staggered independently, creating a readable multi-beat wave. At 30–144 FPS, a frame straddling the release time advances for only the unused portion of that frame, avoiding an artificial one-frame jump.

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
- **Amber staggered fan:** punishes closing distance, lateral jukes and a **recently observed Dash**. The three shots fire on .2/.4/.6-second staggered pauses with alternating release order and a small movement-based lead calculated *when fired*.
- **Blue lead orb:** favors moderate/distant movement, retaining its previous +60% blue-mode frequency, low speed and predictive aiming.
- **Rail LOCK:** favors stationary opponents at medium-to-long range, but is disfavored while Dash's guard is active. It retains the visible lock windup and original ray/velocity; no automatic hit.
- **Combo memory:** the last two attacks influence subsequent scores, encouraging Purple → Amber/Blue or Amber → Rail/Blue rather than independent random spam. Very small seeded tie-break noise preserves variation.
- **Damage strafe fix:** taking a hit previously forced the Boss to strafe for up to ~1.2 seconds **without considering attacks**; it can now evade and use eligible ranged attacks concurrently, so constant player gunfire no longer produces a free offensive lockout.
- **Withdrawal preserved:** the two HP threshold retreats, moving retreat route, blink decoys and retreat-only attack rules still exist. Retreating Boss also uses the tactical selector, without using Rail LOCK during escape.

Boss never fires through a wall just because a score is high; attack selection is gated by existing `perception.PlayerVisible`, range and cooldown. Neither accuracy cheats nor mid-flight tracking are introduced. More difficult tactics emerge from spacing, timing and combinations, not just higher damage.

## Unity Editor verification

1. Pull latest GitHub, Play, enter Hard, wait for an amber Warden. Its 3/5 amber bullets should **appear near the enemy, float still for .2–.6 seconds, then move** at exactly the old speed. Shooting them is not enabled and their waiting position must never trigger a player hit.
2. F10 during a Warden/Boss yellow volley: `amberHolding=N` should briefly rise, then fall as each bullet resumes.
3. Against Warden at range: time two consecutive **yellow volleys**. Without difficulty/Pressure factors, the base delay should now be ~2.58–3.13 seconds rather than 3.1–3.75 seconds. Warden melee timing is unchanged.
4. With a Boss at 5–12 cells: circle-strafe, then stand still, then Dash across its sightline. Observe different purple/amber/blue/rail choices. F10 now prints `bossTactic=...`, `choices=N` and `retreat=N`.
5. Repeatedly hit a Boss while it strafes. It should **continue attacking** during its evasive movement when line of sight and cooldown allow. Check that its melee, locked rail warnings and retreat still work.
6. Boss purple curved projectiles and blue slow orbs should **never stop** because of amber code; red rail and BossRail remain fast.
7. Open F3 or Esc while yellow bullets are suspended: they should freeze along with every other projectile. On resume, the remaining suspension should complete normally.
8. R/T or RETURN TO TITLE in the middle of hanging amber volleys. All bullets and visuals must clear. No old delayed bullets should be released into the next scene.
9. Profile a 36-enemy Hard fight with multiple suspended amber bullets and Boss bursts; verify no unexpected allocations in the per-shot update path and no Console exceptions.

**Verification status:** GitHub scripts and source contracts checked. This environment has not performed Unity Editor compilation or a player-tested balance pass.
