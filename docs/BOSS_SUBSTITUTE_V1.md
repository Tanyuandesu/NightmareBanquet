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
It can be killed normally before expiry. Natural expiry does not invoke damage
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
