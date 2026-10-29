# UI and combat balance patch: HTML Dash, spawn distance and blue-orb frequency

**Scope:** presentation and combat timing only, plus dynamic spawn safety. No changes to bullet velocity, projectile size, HP/damage, map generation or Boss abilities beyond blue-orb shot cadence.

## HUD: bottom-right Dash charge cells

`HellPrototypeHud.DrawDashPips()` replaces the original left-side long recharge bar with the original HTML v7.4 `#resourceBars2` layout:

- `right:20px; bottom:82px` with two charge cells `53 × 11px`, `10px` spacing and cyan-blue `#6e9da5` fill;
- a `DASH x/2` label precedes the cells; Guard tints the label/charge glow brighter;
- each cell has its own fill: at two charges both are full; at one charge the first is full and the second recharges; at zero charges the first recharges, then the second;
- the weapon name, reload state and hit count are moved **below** the Dash strip to prevent overlap. Shotgun ammunition stays beside the shotgun muzzle, independent from Dash.

This adapts the HTML CSS and `hud()` charge logic. Input, immunity window and recharge duration remain unchanged.

## Spawn safety: live player position, not a stale queued cell

**Minimum horizontal spawn distance: 9 world units / map cells** measured at the actual spawn event, including later Boss blink decoys. The queued `SpawnRequest.Position` is only a starting preference, not a guaranteed location.

`HellRunDirector.TrySafeSpawn()` now selects a valid, NavMesh-projectable cell with the following preference:

1. At least nine cells away **and hidden behind a wall** from the player's current position.
2. If none, at least nine cells away and **outside the player's forward field of view** (roughly 72° full horizontal).
3. Only if the map has no other safe positions, permit a clearly distant visible cell. This prevents stalls in very open or constrained maps while **never lowering the nine-cell threshold**.

New positions also maintain at least 1.6 cells from other live enemies; they are chosen only from the existing BFS-connected set of walkable cells, and are validated after NavMesh projection. 48 seeded random probes per tier are followed by a complete search, so a few unlucky choices do not prematurely reduce the enemy total.

If no position satisfies the hard nine-cell radius, the enemy remains **pending** and the existing safe retry system tries again after 0.5s. Failure is never silently reported as a kill or victory. The map, seed, enemy classes, spawn cadence (first ten approximately 1.5s each, later .75s) and total enemy count do not change. F4/F5/F6 explicit debug trial positioning is **not** changed; those are manually invoked close-range test waves, not automatic live-run spawns.

**F10 verification** adds `lastSpawnDist`, `spawnRelocated`, and a runtime check of the last actual spawn distance against 9 cells.

## Blue Shooter and Boss's blue orb: +60% sustained attack frequency

Shared constant: `HellEnemyArchetypes.BlueOrbFrequencyMultiplier = 1.6f`.
The applied cooldown duration is divided by 1.6, i.e. multiplied by **0.625**. This changes the firing **rate** by +60%, not merely the cooldown by 60%.

| Blue-orb source | Prior base cooldown | New base cooldown (before difficulty/Pressure scaling) | Projectile velocity |
| --- | --- | --- | --- |
| Blue Shooter | 1.65–2.20 s | 1.031–1.375 s | unchanged: `2.55 * ProjectileFactor` |
| Boss ordinary **blue Orb** mode | 1.05–1.33 s | 0.656–0.831 s | unchanged: `2.8 * ProjectileFactor` |

The shared multiplier affects **only** Shooter's `HellShotKind.Orb` cooldown and the Boss's `OrdinaryShot(false)` orb mode. The Boss's purple barrage, gold Warden fan, red rail, other action priority and the blue orb's damage, radius, slow flight and homing/lead calculation remain as before. The Boss's *overall* attack rate can still be limited by other AI phases and chosen attacks.

## Unity Play-mode acceptance checklist

1. Play Easy/Normal and press Shift twice. Verify the two blue Dash cells at the lower right; the first refills at 0 charges and the second at 1 charge. Ensure the right-hand weapon text below and gun-side shotgun ammunition do not overlap them.
2. Start a formal F7/F8/F9 run. Follow newly spawned enemies while moving around the school; no **new** enemy may materialize closer than nine cells to the current player, including after the initial spawn wave. F10 should show `lastSpawnDist >= 9.0` after spawning and increasing `spawnRelocated` when the old queued position becomes unsafe.
3. Confirm preference for wall-hidden spawn. Walk into a corridor/room where only open distant positions exist; spawning may occur outside the view or, as a final fallback, far in view, but never within nine cells.
4. Stand in an extremely small reachable area surrounded by walls or during a tight map configuration. If no safe distant cell exists, the spawn request must remain pending and retry (no false ALL QUIET).
5. Fight the blue Shooter. With unchanged projectile velocity, the base cycle should average about 1.20s rather than 1.93s before difficulty/Pressure modifiers. Dodge timing should still be possible.
6. On Hard, trigger Boss blue `Orb` shots and compare the cadence; each ordinary blue-orb cooldown should be 62.5% of the old value while Boss rail, purple barrages and Warden-style attacks remain on their existing cadence.
7. Trigger Boss blink decoy while standing near its origin. A decoy should not materialize next to the player; it can be relocated to a safe location, and must still count as a live enemy for ALL QUIET.
8. R/T several times, and open F3/Pause/Title. Confirm no lingering Dash fill, orphan enemies or duplicate spawn waves. Check Unity Console after each cycle.

**Verification:** GitHub source and cross-file contract checked only. Actual Unity Editor compilation, visual alignment at 640×360 and stress test at 36/80 enemies remain to be performed.
