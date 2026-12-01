# Boss pressure escape and single-attack substitute

Existing art branch; keep PR #1 Draft.

During active retreat, visible pursuit closer than 4.2 units for 1.5 seconds
without gaining .75 units of separation requests the EXISTING BlinkEscape.
Its 8s cooldown, destination choice and NavMesh checks remain authoritative.
Original .42s anti-stuck escape is retained. Attack windups/cannon are not
interrupted; only TickRetreat time counts. Successful blink resets pressure.
No changes to HP, damage, speed, projectile stats or ordinary attack cooldowns.

Both training and formal blink callbacks now tag their spawned regular enemy
as HellBossSubstitute. Spawn uses a NavMesh-projected departure point within
.55 units; it never relocates a substitute to a distant ordinary safe spawn.
Regular queued/summoned enemies keep their existing safety-distance checks.
Existing random four-role selection is retained; this is not a new attack.

Combat tracks actual attack resolution (including missed melee and whole
ranged volleys). SingleAttackOnly defaults false for ordinary enemies. A
substitute stops starting attacks after its first resolution, completes its
existing recovery / delayed release, then disappears. Spawned bullets retain
their original lifetime and hit detection. If it cannot attack within 12
unpaused seconds it expires rather than blocking completion indefinitely.
It disappears immediately on its first positive Damaged event, cancelling
any pending attack. Already released projectiles remain active. Natural expiry does not invoke damage
or Died, award kill/combo score, heal the player or reduce pressure. Both alive
counts rely on the destroyed Root, so it no longer blocks run completion.

TRAINING 5: lower HP through retreat threshold, keep visible and close for
1.5s without letting the Boss open distance. Check PHASE SHIFT, departure
substitute, exactly one resolved attack, recovery and disappearance. Repeat
with each random role, missed melee, Prefect warning, delayed amber volley,
pause, player kill, 12s unreachable expiry, R reset and formal victory.
No new art import. Source checks passed; Unity compilation and runtime/score/
victory validation remain pending. Departure overlap with player/map geometry
and spawn failure still require Play Mode checks; failed substitute placement
skips spawning instead of relocating it elsewhere.


## Substitute visibility and hit cancellation

Substitute render layers use a dedicated alpha-blended pixel shader at
exactly .5 alpha. This includes body and weapon layers, modern skin atlases
and legacy HTML fallback. Existing alpha-tested source materials cannot
produce real 50% opacity by changing tint alone. Source textures/UV animation
and RGB hit tint remain authoritative; cached property blocks copy texture
and tint after visual LateUpdate, with only alpha fixed at .5. Materials and
blocks allocate once on Initialize and owned materials are destroyed on exit.
Ordinary enemies/Boss materials are not modified.

First Damaged notification immediately disables and destroys the substitute,
cancels combat and movement, and unsubscribes. Natural expiry and nonlethal
hit disappearance do not fabricate a death event. An actually lethal player
hit retains the existing health death/scoring path. Attack recovery and 12s
unreachable timeout remain. Test four roles, attack-sheet changes, weapon
alpha, nonlethal and lethal hits, pause/reset and legacy fallback. Unity
shader/C# compilation, transparency sorting and runtime acceptance pending.
