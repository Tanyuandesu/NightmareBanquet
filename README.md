# 退魔盛宴 / Nightmare Banquet

**日本語展示名:** 退魔の饗宴（たいまのきょうえん）　|　**简体中文:** 退魔盛宴　|　**宣傳語:** 向心魔開火。

A retro first-person shooter set in a procedurally generated, anomalous school. The player confronts **faceless shadow apparitions and embodied nightmares**, not identifiable students. Every encounter becomes a grotesque banquet of fear, resistance and survival. Part of **Far East Madhouse / 遠東瘋人院**.

> **Brand transition:** Previously titled *他人即地獄 / Hell Is Other People*, briefly rebranded as *破魘 / Break the Nightmare*. This visual and title rebrand is being developed on `feat/nightmare-shadow-enemies-v1`, which preserves existing AI, combat rules, collision, procedural maps and animated silhouettes. Historical identifiers such as `TaninSokuJigoku` C# namespaces, asset names and old technical documents remain intact to avoid breaking Unity references. The Nightmare shader and new title need final native Unity visual verification.

## Quick start

- Unity **6000.0.61f1** / URP **17.0.4** / Windows D3D11.
- Open `Assets/Scenes/SampleScene.unity`, press Play and select **BEGIN**. The runtime builds the school automatically.
- The Japanese title screen uses **退魔の饗宴** with the slogan **心の闇を撃ち抜け。** and the English subtitle **NIGHTMARE BANQUET**; the Windows product name remains `NightmareBanquet`. The menu loads a Japanese-capable installed font or falls back to English rather than rendering missing-glyph squares.
- Preview the nightmare-enemy visuals against the **Lighting C Dramatic** environment. Bosses retain their established violet outlines. No student-uniform colors should be recognisable in formal combat.
- See [branding and trailer guide](docs/NIGHTMARE_BANQUET_BRANDING.md) for the official names, portfolio description and video-editing plan.

## Development history and technical reference

The project originated as the Unity migration of the verified HTML prototype **tanin_fps_work_v7_4_revolver_restart_crashfix.html**. That HTML file remains the authoritative historical behavioral reference; do not import mechanics from the V7.5 pathfinding experiment. The following sections preserve implementation and QA details from that period.

## Historical milestone: Phase 12 — title, difficulty, pause and return flow (superseded by later revisions)

- Unity **6000.0.61f1**, URP 17.0.4, Input System 1.14.2, AI Navigation 2.0.9.
- **Open Assets/Scenes/SampleScene.unity and press Play.** The bootstrap creates the whole temporary world at runtime. No scene setup, prefabs, imported art, or Inspector wiring is required.
- CharacterController FPS at **3.8 units/sec**, collision with real 3D walls, vertical mouse look with HTML sensitivity and pitch clamp. **Eye at 0.5 cell, body height 0.88 cell, collision radius 0.2 cell**, matching the scale of the 2D raycast rather than assuming the player is 1.65 cells tall. No sprint/jump added.
- HTML **72-degree horizontal FOV** (converted to Unity's vertical FOV based on the current aspect ratio).
- Seeded **50×50** school grid reproducing the HTML's room/hub/corridor generation rules. The geometry uses coalesced cubes to keep the number of GameObjects manageable. One HTML tile = one Unity world unit. **Wall height = 1 unit**, as in the HTML projection (`wallHeightOnScreen = projection / distance`); the first version incorrectly used 3.1-unit walls with a 1.52-unit camera.
- Player HP starts at **220/220** in Easy and **150/150** in Normal. Rusher and ranged enemies can damage the player. F4 diagnostic targets are shootable but harmless.
- **Revolver**: 44 damage, unlimited ammo, single clicks up to 4 shots/sec, held automatic fire up to 2.8 shots/sec, max ray 48 cells, first 8 cells of line-of-sight to nearest wall perfectly accurate, then 0.10 degree of triangular yaw spread per extra cell, capped at 2.4 degrees. Player pitch increases 0.022 radians when firing (prototype recoil).
- Temporary gun UI, muzzle flash, hit markers and shot/hit counters. **F4** toggles optional stationary test dummies (head/body hitboxes, 134 HP, no AI or enemy count). No test objects spawn automatically.
- Original scene/assets are preserved. Map, materials, player, view and all test objects are created at runtime.

## Visual parity checkpoint: HTML Rusher

The previous oversized 3D block-built humanoid was removed. `HellRusherVisual.cs` now draws the **same normalized colored rectangles from v7.4 `drawEnemy(e,p)`** into a 45×100 point-filtered runtime texture, shown as a camera-facing billboard. Its colors, hat, face, two dark eyes, red uniform, arm poses, pants and uniform trim come from the HTML's actual Rusher branch. It uses `project(e)`'s **0.86-cell sprite height and 0.45 width/height ratio**, accounting for the screen-space close-up clamp, instead of arbitrary 3D body proportions.

- This is still generated **without external art**. No image asset, sprite importer, or prefab is required.
- The head/body **hitboxes stay exactly the same size and world location** as before; gameplay and AI scripts are untouched.
- Temporary damage/regen tint and eight-stage wind-up arms are driven from the same events as the original test enemy. The HTML-style overhead STRIKE warning and wounded HP bar are drawn separately from the sprite to avoid making the character itself bigger.
- Compare the same seed at 16:9 to the original HTML prototype. Rectangles/colors and nominal projection are directly ported; subtle perspective and near-camera clamp differences between a 2D software renderer and Unity's 3D camera still require an Editor visual check.
- Only `HellRusherVisual.cs` was changed for this visual revision.

## Two subtle hit-zone reference dots + defensible collision evidence

- The player HUD now shows **two tiny, very faint points** to either side of the crosshair, derived from the existing 0.20-cell horizontal player radius. The reference is based on a 4-cell sample projection, **not** an exact 3D world-space hitbox projection at every depth.
- On a **real** enemy projectile hit the dot on the incoming side pulses briefly for 0.20s; nearly centered hits pulse both. Guarded hits remain cyan. The points are purely visual: no extra colliders, no changes to projectile radius or damage.
- Before applying player damage, enemy bullets and sustained Boss cannon ticks now record the **actual geometry proof**, including source, player-to-bullet or player-to-beam distance, combined allowed hit radius, resulting margin, local left/right offset, raw damage and timestamp. Hits through walls are not recorded.
- **F10** writes `HIT_PROOF #...`, `dist=...`, `limit=...`, `margin=...` and `side=...`. Evidence remains inspectable after death (results screen), and resets at the next map/run. Supports genuine bug reports and disputed hits without claiming that two screen-space dots are themselves damage sensors.
- See [docs/PLAYER_HIT_EVIDENCE_MARKERS.md](docs/PLAYER_HIT_EVIDENCE_MARKERS.md) for the exact rules, limitations and Unity Play Mode checks. Static checks passed; Unity Editor compilation/playtest pending.

---

## Boss upgrade: aimed inner purple arcs and slow magic-cannon tracking

- **Purple ultimate:** only the **innermost shot on each wing** (exactly two per fan) pauses for **0.65 seconds**, glows with a violet-white charge marker, then adjusts its direction **once** toward the player's position at release. Both continue on their original outward-curving trajectories; other bullets and their damage/speed are unchanged.
- **Magic Cannon:** the **1.25-second aiming warning remains fixed**. During its **1.8-second** active beam, the column slowly turns toward the player at **up to 9°/second** (at most about **16.2°** total). Its visible beam and hit volume re-clip against walls every frame; the Boss holds position while firing. Damage cadence, hit radius, and cannon cooldown remain unchanged.
- **F10:** `purpleAimedHolding=2` immediately after the fan, `cannonTrackingDegPerSec=9`, `cannonFiring=True` while the beam is active. Also available in the four-room Training mode (press **5** to spawn a Boss).
- **Test procedure:** [docs/BOSS_INNER_ARC_AIM_AND_CANNON_SWEEP.md](docs/BOSS_INNER_ARC_AIM_AND_CANNON_SWEEP.md). Static source checks passed; Unity Editor compilation and Play Mode validation remain pending.

---

## Four-room Training Mode (Unity)

The title now offers **TRAINING** as a separate mode from the old **TEST** diagnostics range. Pick Easy/Normal/Hard first, then select TRAINING: the fixed **36×36 four-room ring** is always the same connected layout, while the regular campaign keeps its procedural school maps. No formal wave timer, quotas or automatic victory.

**Press 1/2/3/4/5** to summon a production **Rusher / Shooter / Prefect / Warden / Boss**, one per key press, with a 24-living-enemy safety cap. All use the current production movement, HP, difficulty multipliers, firing patterns and Boss last-stand Magic Cannon. Monsters choose reachable NavMesh positions at least 4.5 cells from the player and engage normally. Player death opens a training-specific retry; R/T reset the arena, and Esc/F3 work as usual. Switch guns using **RMB or the mouse wheel**: 1 and 2 no longer select a weapon *inside* Training. Normal runs and the original TEST range retain their original controls and modes.

**Tests and details:** [docs/TRAINING_MODE_FOUR_ROOMS.md](docs/TRAINING_MODE_FOUR_ROOMS.md). Source and fixed-grid connectivity checks passed; Editor compilation and Play Mode still need local validation.

---

## Shotgun 12 / Normal final Boss / final-phase Magic Cannon

- **Shotgun:** twelve independently scattered pellets per blast (was eight). Default damage remains 16 per pellet, for a theoretical **192 HP** body hit / **345.6 HP** all-headshot blast at zero range before distance falloff. Still one shell per trigger with original scatter, range, recoil and recharge.
- **Normal:** by default 36 total enemies, now **35 regulars + one reserved final Boss**. The Boss is **the 36th timed spawn**, even if other enemies remain alive; it announces arrival on the HUD, prefers a safe 9–17-cell spawn location and immediately begins hunting the player. Boss HP uses Normal's multiplier (about **624 HP**). HUD reads BOSS 1/1. Hard stays 36 with 2 mixed-in Bosses; Easy remains Boss-free.
- **Final 10% Boss HP:** permanently unlocks **MAGIC CANNON**, a Marisa-inspired, distinctly telegraphed attack. The warning freezes direction for **1.25 seconds** and shows a violet targeting line; then a **1.8-second, 1.55-wide glowing beam** deals repeated narrow-interval damage (once each **0.26 seconds**) inside a **0.52-cell-radius** wall-clipped cylinder. A fresh cannon requires 8s cooldown, and the beam stops if its owner dies. Player Dash damage mitigation applies.
- **Testing:** F10 shows `activeCannon`, `cannonUnlocked`, `cannonCharging` and correct Normal/Hard Boss quota. Full validation plan: [docs/SHOTGUN12_MAGIC_CANNON_NORMAL_FINAL_BOSS.md](docs/SHOTGUN12_MAGIC_CANNON_NORMAL_FINAL_BOSS.md).
- **Verification:** source contract checks only; real Unity compilation, visuals and Play-mode tuning still need to be tested.

---

## Amber volley refinement: staggered formation and center release aim

The 3- and 5-shot yellow/amber volleys now spawn **0.46 cells apart** rather than overlapping beside the enemy. All shots hold visibly for **0.45–0.85 seconds** with a growing amber charging glow and a short flash on release. Warden uses clearly staged left-to-right/right-to-left releases (three lanes at .45/.65/.85s; five lanes at .45/.55/.65/.75/.85s). Boss uses the three-shot stagger.

**Exactly one shot, the center shot, re-aims once toward the player's current position at the instant its hold ends.** Its white-yellow center marker telegraphs that rule. The two/four outer shots retain their launch directions. After each shot begins moving, no projectile tracks the player, and damage, travel speed and the existing +20% amber attack cadence remain unchanged. In narrow passages, the formation reduces spacing to avoid placing bullets inside walls.

Unity Play tests and detail: [docs/AMBER_DELAY_BOSS_AI.md](docs/AMBER_DELAY_BOSS_AI.md). F10 `amberHolding` counts currently suspended yellow projectiles. **Static checks passed; actual Unity Editor compile/gameplay verification is pending.**

---

## Amber Touhou-style delayed bullets and smarter Boss tactics

Yellow Warden-type projectiles now **appear and hang motionless for 0.2–0.6 seconds** before moving at their original speed and direction. Each projectile has its own short delay, and the waiting bullets are visible but unable to hit the player. Normal/Hard Warden's 5-shot and Easy Warden's 3-shot fans both use this behaviour; the Boss's borrowed 3-shot amber attack staggers at 0.2/0.4/0.6s.

**Only the yellow ranged-attack cadence is +20%:** Warden amber volley base cooldown is 3.10–3.75 → **2.58–3.13s**; Boss amber mode is 1.35–1.60 → **1.125–1.333s** (before difficulty/Pressure scaling). Warden melee and every blue/purple/rail projectile retain previous speeds and cooldown rules.

Boss decision logic is now **adaptive rather than isolated random rolls**. It scores purple curved wings, yellow delayed traps, blue predictive shots and telegraphed rail locks using the player's range, strafe/closing speed, recently used Dash, and the previous two Boss attacks. Purple punishes repeated sideways evasion; amber punishes rushing and a just-used Dash; rail threatens stationary distant players. The Boss still respects visibility, existing attack cooldowns, its two HP-based withdrawals and Boss blink/decoy mechanics. A previously problematic post-hit strafe branch no longer prevents the Boss from attacking for a long window.

**F10** now prints `amberHolding=N` (yellow bullets currently suspended), `bossTactic=...` (last selected Boss move), and `choices=N` (tactical choices). Use these to check the behaviour in Hard. Details and tests: [docs/AMBER_DELAY_BOSS_AI.md](docs/AMBER_DELAY_BOSS_AI.md).

**Status:** static multi-file verification passed; actual Unity compilation and full Boss difficulty testing are still pending.

---

## Boss ultimate: two mirrored curving purple projectile wings

The Boss's large purple `Fan()` barrage has been strengthened with a **new two-wing curved bullet pattern**. Instead of firing straight radial rays, each purple projectile moves along an actual left- or right-curving trajectory for the first ~1.3–1.55s (39–56° of rotation), then continues along the resulting tangent. A short ~0.36s violet tail makes the path legible. **Both position and hit detection** follow the curve at the existing .07-unit collision substep, not just the visual sprite. This applies to its near, mid, far, and retreat fan patterns automatically; odd-sized volleys alternate the extra bullet's side.

Original projectile count (5/7/9 per `Fan`), speed, damage, lifetime, attack cooldowns and collision radius are preserved. Boss's *blue* slow orbs, red/violet rails, amber Warden shots and all non-Boss enemy projectiles are unchanged. No homing or extra hits are introduced.

In Play, use **F10** during a Boss fan to check `purpleArcs` (alive curving Boss bullets). Full test procedure: [docs/BOSS_CURVED_ULTIMATE.md](docs/BOSS_CURVED_ULTIMATE.md).

**Verification:** static source checks only. Unity Editor compilation and visual dodge tests remain pending.

---

## Combat tuning: lower-right Dash, safe enemy spawns and +60% blue-orb cadence

This patch addresses three pieces of playtest feedback without changing weapon damage, projectile velocity, level generation, or difficulty counts.

1. The Dash HUD follows the HTML v7.4 lower-right layout: **two independently filling cyan charge pips**, 53×11 pixels, 10px spacing, at `right:20px; bottom:82px`, with the weapon status below. The old left-side long Dash bar is removed. Shotgun shells remain anchored to the gun.
2. **Formal enemy spawns and Boss blink decoys must begin at least 9 cells from the player's *current* position**, not merely the location captured when the spawn deck was queued. Eligible positions are connected to the player start, separated from other alive enemies, projected to NavMesh, and selected by preference: **behind a wall → outside forward FOV → distant visible fallback**. If no position is available, the existing 0.5s retry retains the pending enemy and prevents false ALL QUIET. Explicit F4/F5/F6 close-range debug spawns are unchanged.
3. **Blue Shooter and Boss ordinary blue Orb** now fire 1.6× as frequently in sustained blue-attack mode. Cooldown is multiplied by `1/1.6 = .625` from **1.65–2.20s to ~1.03–1.38s** (Shooter), and **1.05–1.33s to ~.66–.83s** (Boss blue Orb), before difficulty/Pressure scaling. Both continue to fire the same deliberately **slow** projectile with identical size, damage and velocity. Other Boss abilities and Purple/Grove/Warden attacks are unchanged.

Press **F10** during a formal run to see `lastSpawnDist` and `spawnRelocated` and verify the latest successful enemy spawn passed the nine-cell safety check. This is an observational runtime check, not a substitute for a Unity Play-mode test.

See [docs/SPAWN_HUD_BLUE_ORB_BALANCE.md](docs/SPAWN_HUD_BLUE_ORB_BALANCE.md) for exact source parameters, fallback policies, and visual/regression test steps.

**Status:** source and cross-file static checks passed; still needs Unity Editor compile, Game View inspection and repeated live-play validation.

---

## Phase 12: real title screen, difficulty selection, pause and return to title

The game now opens to a **real title menu** rather than the always-live F4/F5/F6 test lobby. It does not require a new Unity scene, UI prefab or imported textures: `HellGameMenu.cs` draws a dark red/black 640×360-scaled title UI and a temporary procedural pixel-art abandoned-school corridor background. This is the first **functional** title design; final art and localization can be substituted later.

### Screen flow

- **TITLE**: view `他人即地獄 / OTHERS ARE HELL`, choose **EASY** (default 30), **NORMAL** (default 36) or **HARD** (36 including 2 purple Bosses). Click a difficulty and **BEGIN**, or press 1/2/3 and ENTER. Normal is selected by default. Displays enemy count/HP information and offers F3 SETTINGS and **TEST RANGE** as a separate explicit QA entry.
- **PLAYING**: full combat HUD, gun silhouette, F3 options, M minimap, F10 diagnostics, Esc pause, and the legacy R/T/F7/F8/F9 direct debug shortcuts remain usable.
- **PAUSED**: **Esc** opens a real pause overlay with **RESUME**, **F3 SETTINGS**, **RESTART / NEW SEED**, and **RETURN TO TITLE**. World clock is stopped (`Time.timeScale=0`), player/enemy/projectile updates are guarded, mouse is unlocked, and all movement/attacks/other debug hotkeys are blocked. Esc again resumes. Click into Game View after resuming to capture the mouse; first capture click is not an attack.
- **RESULTS**: on victory (**ALL QUIET**) or death (**CONSUMED**), the run is frozen, score/grade/kills are displayed, and the player can **RETRY / NEW SEED** or **RETURN TO TITLE**. **R** retries on a fresh seed and **T** retries on the same seed. Debug-range death uses a separate `TEST CONSUMED` result view and offers debug replay.
- **BACK TO TITLE**: the production director, optional debug trials, projectiles, transient kill flashes and camera shake are cleared, player is returned to spawn and disarmed/disabled, fog is reset and mouse is released. The next BEGIN rebuilds a fresh map, full HP/ammo/Dash and one clean enemy queue for the chosen difficulty. Hard Bosses and live blink decoys from a previous run do not carry over.

The `HellGameFlow` state machine explicitly separates `Title`, `Playing`, `Paused`, and `Results` to avoid the previous ambiguous "always in-game" behavior. F3 is reused from Title/Pause and retains the previous time scale when closed; applying F3 changes **does not accidentally resume** a paused run or launch a new game from Title. The menu's state transition code does not alter weapon ballistics, enemy stats or procedural map generation.

**Unity Editor regression plan:** [docs/PHASE12_MENU_TEST_PLAN.md](docs/PHASE12_MENU_TEST_PLAN.md) (20 smoke cases including Esc, F3, debug range, Bosses, R/T, death, victory and 15 repeated return-to-title cycles).

**Verification limit:** changes were written and checked via GitHub source inspection. Actual compile, button hitboxes and final visual presentation have **not yet been Play-tested in Unity Editor**.

---

## Phase 11: first full-run stability and QA pass

This phase prioritizes **finishing an entire Easy/Normal/Hard playthrough without false victory, stuck spawns or restart corruption**, rather than adding new combat mechanics. It repairs two source-confirmed ways for the formal queue to become unwinnable or inaccurate:

1. **Failed NavMesh placement no longer consumes an enemy**. `HellRunDirector.SpawnDue` now peeks at the pending queue; `Spawn` reports actual success. If placement fails, its enemy request is retained, a 0.5-second retry is scheduled and the retry count is reported. `Spawned` increments only on success. The game must never give ALL QUIET just because enemies silently failed to spawn.
2. **Disconnected grid pockets cannot hide unreachable enemies**. The production deck builds a BFS from the player's actual start cell and selects enemy floor positions only from accessible cells. The randomly generated school, its visible geometry, its walls and Seed are not modified.

**F10** now prints a read-only runtime health check in Unity's Console (no scene setup needed): NavMesh state, map determinism, reachable cell count, player position/HP, weapon magazine, Dash charges, scheduled/spawned/alive enemies, Bosses/decoys, and failed-spawn retry count. Look for `HELL F10 SMOKE PASS` or `HELL F10 SMOKE WARN`, then share the complete Console line if a failure appears. F10 does not change the play session and is ignored while F3 is open.

**Full step-by-step Play-mode tests:** see [docs/PHASE11_TEST_PLAN.md](docs/PHASE11_TEST_PLAN.md) for a 20-case matrix covering Easy 30, Normal 36, Hard 36/2 Bosses, F3 parameters, M map, R/T, death/win, high 80-enemy counts and graphics/performance.

**Verification limit:** source logic and cross-file contracts have been checked; this environment does not have Unity 6000 Editor, so the project **has not yet passed Unity compilation, complete real-time playthrough or Profiler benchmarking**. Runtime F10 reports will make the remaining failures reproducible rather than speculative.

---

## Phase 10.5: HTML F3 / NEXT RUN in-game tuning

**Press F3 at any time** in SampleScene to display the translucent original-style debug panel. Its opening restores the cursor, releases mouse lock, and **pauses the entire battle** (`Time.timeScale = 0`). AI and projectiles explicitly ignore input while F3 is open; FPS movement, weapon fire, debug F4/F5/F6 spawns, R/T, difficulty F7/F8/F9 and minimap M toggles are blocked. **F3 or Esc closes the panel**, restoring the previous time scale. Re-click the Game View to recapture the mouse.

The prototype now has actual *wired tuning values*, not decorative GUI fields. `HellTuneSettings.cs` stores the 18 original editable entries with exact HTML defaults and clamps. `HellTunePanel.cs` shows number boxes plus a dedicated **mouse sensitivity slider**. The **mouse sensitivity ratio is immediately previewed** when editing its numeric field or moving the slider, and survives CLOSE (the user-requested convenience; the HTML original applied every parameter only when restarting). All other tuning values take effect **only after APPLY / SAME or APPLY / NEW**; simply pressing CLOSE discards their draft edits.

| HTML field | Default | Allowed | Where Unity consumes it |
| --- | ---: | ---: | --- |
| Easy HP | 220 | 50–1000 | `HellRunProfile` player HP at next Easy run |
| Normal HP | 150 | 50–1000 | player HP at next Normal run |
| Hard HP | 150 | 50–1000 | player HP at next Hard run |
| Movement speed | 3.8 | 1–10 | `HellPlayerMotor` |
| **Mouse sensitivity** | **1.0** | **0.2–3.0** | `HellPlayerMotor` yaw **and** pitch immediately |
| Revolver damage | 44 | 1–300 | `HellWeaponController` |
| Revolver spread start | 8 | 0–40 | `HellRevolverBallistics` |
| Revolver spread per unit (deg) | .10 | 0–.5 | `HellRevolverBallistics` |
| Revolver max spread (deg) | 2.4 | 0–12 | `HellRevolverBallistics` |
| Shotgun damage / pellet | 16 | 1–100 | `HellWeaponController` |
| Shotgun capacity | 3 | 1–8 (integer) | magazine/recharge **and gun-side ammo display** |
| Easy enemy count | 30 | 4–80 (integer) | formal Easy spawn deck |
| Normal enemy count | 36 | 4–80 (integer) | formal Normal spawn deck |
| Hard enemies | 36 | **fixed, read-only** | Hard includes its two Bosses |
| Enemy speed multiplier | 1.0 | .3–3 | multiplies the existing difficulty-specific enemy speed/Pressure profile |
| Enemy damage multiplier | 1.0 | .2–4 | multiplies the existing difficulty-specific enemy damage |
| Regeneration delay (sec) | 18 | 0–120 | **Easy** enemy regen (Normal/Hard retain their difficulty profiles, as in HTML `prof()`) |
| Regeneration / max HP / sec | .04 | 0–.3 | **Easy** enemy regen rate |
| Map size | 50 | 36–72 (integer) | `HellMapGenerator.Build`, runtime geometry, navigation, minimap |

The panel also has a separate **Seed** text input (unsigned 32-bit integer, not one of the editable settings fields). **APPLY / SAME** reads that Seed, applies clamped values and restarts on that seed. **APPLY / NEW** applies the values and starts on a random new seed. Both preserve the current formal difficulty (F7/F8/F9); if still in the original debug playground they rebuild the debug playground without starting unwanted waves. **R/T** continue to reuse the current applied values and select fresh/same seeds respectively.

The enemy deck was made count-safe using the HTML `deck(count)` overflow trimming rule, so changing Easy/Normal to 4 or 80 enemies will schedule *exactly* that requested amount rather than inadvertently exceeding it because minimum class quotas are larger than the count. Hard stays fixed at 36. The new settings, GUI and two `.meta` files require no manual project configuration or imported assets. F3 settings reset to the original HTML defaults when a new Unity Play session starts; persistent settings storage is not yet implemented.

### F3 acceptance tests (Unity Editor not yet run here)

1. Pull → Play → **F3**: original panel with **18 editable values**, disabled Hard 36 and a Seed input. Check the 1.00× mouse sensitivity slider, 0.20× minimum and 3.00× maximum. The cursor should unlock and **all projectiles/enemies stop**.
2. Change sensitivity to **0.25×**, press CLOSE or F3, re-click Game View to lock cursor, and compare rotation. Reopen, change to **2.00×**, close and verify yaw and pitch are both faster. Neither change should require restarting.
3. Enter `Shotgun capacity = 8`, `Easy enemies = 4`, `Map size = 36`, `Revolver damage = 100` and press **APPLY / SAME**. Confirm same displayed Seed; map geometry actually becomes 36×36; shotgun has 8 shell cells; F7 starts with exactly four scheduled enemies.
4. Change Easy HP to 500 and enemy damage multiplier to 2.0, press APPLY / NEW then F7. Confirm HP=500; damage received increases. In Normal, custom enemy speed and damage multiply the existing Normal difficulty values, not replace them.
5. **Hard remains 36** even after changing Easy/Normal counts. Normal/Hard regen delay/rate remains difficulty-defined; Easy follows the two F3 regen values.
6. While F3 is open, press movement/fire/debug/mode keys and click UI: no movement, weapon switch, Dash, map toggle, AI chase, projectile impact or spawning. F3/ESC closes without resetting the current run. R/T after closing continues to use the new applied values.
7. During a Hard Boss fight, open/close F3 repeatedly, then APPLY / SAME during retreat or purple rail flight. No old enemies/projectiles, wrong NavMesh, or dangling UI objects should survive.
8. Verify in Unity Console for compile/runtime errors. This was tested by static source/contract inspection only; actual Unity Editor build and playthrough are still required.

---

## Phase 10: minimap and explored-only school map (HTML v7.4)

**Press M to show/hide the minimap** during the game. The original HTML starts with `showMap=false` and toggles it with `KeyM`, so this implementation intentionally starts hidden and does not consume the first mouse click or change cursor lock.

`HellMiniMap.cs` has its own `seenMap`-equivalent explored flags and a small point-filtered transparent texture. The entire map is sourced **directly from `HellMapGenerator.IsWall(x,y)`**, which is already authoritative for the randomly created Unity school. There is no second map generator, hand-authored room list or extra collision. Texture upload happens only when the explored set actually changes, rather than on every GUI repaint.

### Exact visibility and presentation rules

- **Exploration radius**: visit cells whose centers are within **3.9 grid units** of the player, provided the player has unobstructed line of sight. The LOS segment samples the same **0.12-unit** increments as the browser's `los()`. Player positions are converted from Unity `(x,z)` to HTML `(x,-z)`.
- **Neighbor reveal pass**: a previously seen open tile reveals its immediate four neighbors, including walls, using the original in-place scan of a local 11×11 area. The explored record persists when M is hidden and never reveals the school globally.
- **Cell tints**: explored walls are dark red `rgba(69,37,39,.96)`; explored floor is gray-tan `rgba(139,133,121,.77)`; unseen cells are fully transparent and display as the panel's nearly black background.
- **Placement**: the map has the HTML size factor `clamp(106 / mapSize, 1.18, 2.05)` and sits at the **upper right**, 13 reference pixels from the right and 12 from the top, against a dark panel and thin muted red border. It scales uniformly with the Game View relative to 640×360.
- **Player**: 4×4 off-white square at the player's **continuous** position, plus a 7-reference-pixel direction line. The line uses `transform.forward.x` and `-transform.forward.z`, so looking around updates the orientation correctly without misinterpreting camera pitch.
- **Threat signals**: when **only 1, 2 or 3 living enemies** remain, the map adds faint red radial blurs near their positions with the browser's seeded `hash()` jitter and a pulsing radius, plus `THREAT SIGNALS ×N` below the map. It never shows precise enemy markers when more than three remain. While M is visible the enemy list is sampled at most 8 times per second; when hidden it is not sampled.
- **Map and UI coexistence**: when M is shown in F7/F8/F9, the large top-right formal scoreboard switches to a compact version **immediately below the minimap**, keeping the Pressure meter and Boss counter while avoiding overlap with the gun and bottom-right weapon HUD. Close M to restore the larger readout.

### Reset behavior

HTML's `restart()` resets both `seenMap` and `showMap`. The Unity port follows this contract:
- **R**, new seed: new generated school, fresh unexplored flags, M hidden, reveal only the spawn area.
- **T**, same seed: identical generated school seed, **fresh unexplored flags**, M hidden; previously visited rooms are **not** carried over.
- **F7/F8/F9**, entering or switching formal difficulty: fresh exploration and the player spawn's initial reveal. Dying or winning does not itself erase the map; R/T does.
- **M**, toggle only: visibility changes; exploration continues even when the minimap is hidden.

### Unity acceptance tests

1. Pull, open `Assets/Scenes/SampleScene.unity`, press Play: the minimap is **initially hidden**. Press **M** and verify the upper-right panel contains only the spawn-area explored cells.
2. Walk through multiple rooms and corridors, briefly closing M during movement: reopening should reveal only the accessible, already explored paths and adjacent walls. **Closed doors/walls must block revealing distant rooms**, and the map texture must be right-side-up relative to the school.
3. Rotate the camera in place: the small off-white direction line should turn. Strafing, looking up/down, using two weapons and dashing must not alter the seed or fog except through actual player position.
4. F7/F8/F9: verify the minimap does not cover Pressure, enemy totals, Boss count, weapon name, gun-side shotgun shells or the crosshair. Toggle M repeatedly.
5. Reduce the formal run to 3 or fewer live enemies (or spawn three F5 Rushers): verify pulsing, **imprecise red threat signals** and the `THREAT SIGNALS` legend. At 4+ live enemies there should be no enemy signal; at zero it disappears.
6. Discover a distant room, then press **T** and **M**: the map layout should match, but explored distant tiles must be hidden again. Press **R** and **M**: a new layout with only spawn-area exploration should appear. Repeat after a loss or clear.
7. Inspect the Console for exceptions or rendering glitches when switching between M, F7/F8/F9, R/T, death/win, and changing Game View resolution. No new scene assets or user-authored prefabs are required.

**Verification:** original HTML logic and Unity source contracts have been compared and statically checked; **Unity Editor compilation, live gameplay, and the final Game View placement still require local validation**.

---

## Phase 9.5: combat visual feedback (procedural, no balance changes)

This iteration adds three **purely visual** feedback layers to the existing Phase 9 sound/combat systems. All generated assets are runtime-local; no ShaderGraph, manually imported PNG, prefab or serialized Unity scene changes are needed.

**1. Heavy melee slashes.** `HellHeavyMeleeArcFx.cs` extends the dual-sided red Rusher slash design to the other two melee attackers:
- **Warden:** two amber/gold arcs with light cores and moving tips. Its existing `.24s` swing remains the only timer; effects appear on attack resolution even when an attack misses.
- **Boss:** two purple/violet arcs, slightly larger than the Warden effect. Its existing `.23s` swing remains the only timer.
- Both are screen-space anchored to each enemy's actual pixel billboard at `top + h*.38`, and only draw if that enemy is visible and has clear wall line-of-sight. Rusher remains red and unchanged. No FX object is spawned on every swipe; the four procedural textures are shared between all heavy enemies and released with the last instance.

**2. Small recoil and hurt camera shake.** `HellCombatCameraShake.cs` listens to the existing `HellWeaponController.ShotFired` and `HellPlayerHealth.Damaged` events, applies a tiny camera-local **positional** shake (revolver: 0.012 units / .085s, shotgun: .040 units / .17s, ordinary hurt: .027 units / .14s; guarded hurt is much lighter). It is restricted to `RenderPipelineManager.beginCameraRendering` and **always restored** in `endCameraRendering`, before the next gameplay update. This does NOT add aim rotation or modify projectile rays/hitboxes, and works with the project's URP setup. On R/T restart, formal run switch, death or successful completion, transient shake is cleared.

**3. Enemy death burst.** `HellKillBurstFx.cs` uses one shared procedurally created 64x64 point-filtered spark sprite, transparent Unlit material and shared quad to produce a small camera-facing flash at each authentic enemy death. Normal kills appear warm red, headshots amber/gold. The flash expands and fades over **0.29s** and is tracked separately from dead enemies. No extra hitbox, damage, momentum or point light is created. The FX is spawned via the `HellEnemyHealth.KilledVisual` notification and cleaned up on run reset or scene destruction.

Also fixes the **duplicate hit confirmation** from Phase 9: `HellPrototypeHud` remains the sole white/gold crosshair marker renderer, and `HellRevolverView` retains only weapon muzzle/recoil and gun-side shotgun ammunition UI.

### Phase 9.5 regression checklist

1. Pull → Play → F5: Rusher still shows **both red glowing arcs** with the original 0.18s timing and unchanged STRIKE damage.
2. F6: Warden CRUSH windup ends with **both gold arcs**, which fade over 0.24s. Shooter cyan projectiles, Prefect red rail and their sound cues remain intact.
3. F9: Boss CRUSH shows **both violet arcs** for 0.23s. Its 2/3 and 1/3 HP retreat, blink/decoy, purple projectiles and result logic should behave as before.
4. Fire revolver and shotgun against F4/F5/F6 enemies: the **shotgun should induce more visible short camera shake** than revolver, but aiming and recoil numbers should not change. Only one center hit marker should appear after a shot; headshots remain gold.
5. Killing an enemy should spawn a small **red or amber/gold pixel burst** at its actual location, even for the final enemy; bursts must be occluded by school walls, fade within .29s, and never become shootable targets.
6. Start a new F7/F8/F9 run, press R/T repeatedly during recoil, enemy attacks, boss blink and active death flashes. The new school must have no old visual residue, duplicated glow overlays or stale camera displacement.
7. Verify FPS performance, Unity Console and URP shader compatibility. These changes passed source/contract inspection only and **have not been Unity Editor compiled or Play-tested**.

---

## Phase 9: original HTML combat sound and hit feedback

The prototype's combat now has a **procedural sound bank**, generated once at runtime by `HellCombatAudio.cs` and shared through one 2D Unity `AudioSource`. No imported samples, prefab, external package, WebAudio, AudioMixer, ShaderGraph or scene editing is required.

### Original HTML `tone()` / `noise()` palette

| Cue | Trigger | WebAudio shape recreated |
| --- | --- | --- |
| Revolver | Every legal trigger pull | 88 Hz sawtooth with downward glide + low-passed noise |
| Shotgun | Every legal eight-pellet blast | 61 Hz descending sawtooth + stronger low noise |
| Hit | Enemy or practice target takes damage | short square-wave ping |
| Kill | Enemy or practice target dies | 148 Hz descending sawtooth |
| Hurt | Player takes damage, including guarded hits | low triangle with soft noise |
| Dash | A charge is spent | rising sawtooth with high-cut noise |
| Orb / Rail | Ranged enemy shot, including Boss variants | original sine orb or brighter rail |
| Warn | Prefect LOCK, Boss phase retreat/blink/VOID LOCK | short high square alarm |
| Melee / Slash | Rusher/Warden/Boss begins or resolves a strike | low warning tone and separate sweeping noise |
| Step | Actual non-Dash player walking every .3s | low quiet triangle |
| Dry | Empty shotgun trigger | dry click, throttled |
| ShellReady / DashReady | One shell or charge recharges | original short rising sine |
| Victory | ALL QUIET only | .7-second descending sine |

Cues are synthesized as cached short **22,050 Hz mono PCM clips**; a quiet master level is applied through the single `AudioSource`. The original HTML waveform, duration, base frequency, pitch slide, tone/noise gain and filter cutoff were transcribed into `SoundProfile`; Unity's playback mixing and envelopes may differ slightly from browser WebAudio. There is a small per-cue cooldown to prevent eight shotgun pellets or multi-shot volleys from producing an uncomfortably loud pile-up. Every cue is **presentation-only**: actual damage callbacks, reload counters, projectile positions, attack timers and AI logic remain authoritative.

The crosshair now displays a small transient **white hit confirmation** when an enemy is hit, or **gold confirmation** for a headshot. One `ShotFired` event occurs after all eight shotgun rays; marker/UI updates do not trigger extra attacks. This visual change is independent of the existing player-damage flash.

### Phase 9 audio acceptance test

1. Pull → Play in `SampleScene`. Fire the revolver and shotgun: each should have a different short retro sound, with no audio file import or script errors.
2. F4 dummy shooting: hit pings, a kill cue and centered white/gold hit markers should work. Shotgun hit cue must not play eight deafening overlapping pings.
3. Press Shift and then wait for recharge; listen for the Dash start and ready notes. Run into a wall with WASD: no continuous footsteps. Running on clear floor should emit gentle steps every ~0.3 seconds.
4. Use F5: red Rusher should sound a warning during STRIKE, then a separate slash as both glowing arcs appear. Damage to the player plays a hurt tone.
5. Use F6: cyan/amber orb shots play an Orb cue; Prefect LOCK alerts, and red rail has a sharper sound. Normal/Hard and purple Boss attacks use the same bank.
6. Run F7/F8/F9 and kill the final enemy: hear the victory tone. On death, no victory tone should play.
7. R/T repeatedly before and during audio events. Sound playback should not spawn orphaned audio objects, change cooldowns or prevent restart. The bank persists once per Scene Play session and is destroyed when the bootstrap leaves the scene.

**Status:** source/contract regression checks have been performed; actual audible mix, relative cue loudness and frame-perfect alignment require testing inside Unity Editor. If sounds feel too loud/quiet, `HellCombatAudio.MasterVolume` controls the shared level; individual cues can be adjusted in `SoundProfile`.

---

### Rusher melee FX: dual red glowing arcs (visual only)

`HellMeleeArcFx.cs` now draws **two simultaneous mirrored arcs**, one on each side of the red Rusher. Both retain the original HTML `ctx.arc()` angles (`-.35` to `1.15` radians on the right; `PI+.35` to `PI-1.15` on the left), the original `w*.62` radius and the existing `0.18s` swing fade. This iteration intentionally overrides the HTML's left/right *either-or* choice to meet the new two-sided visual direction.

The effect is screen-space anchored to the enemy billboard at `top + h*.38`, so it scales correctly with viewing distance and camera pitch. A procedurally generated translucent red halo, sharp pink/white-hot center and two small highlights moving along the arcs make the slash appear luminous **without requiring URP Bloom, post-processing, a new shader, or a light source**. A second faint enlarged pass adds glow. The gradient textures are shared among all Rushers and released after the final Rusher is destroyed; no particle/collider/attack object is allocated when an individual Rusher swings.

**Regression check:** Pull → Play → F5 (or F7/F8/F9) → allow a Rusher to wind up STRIKE. On attack resolution, both red arcs should appear around its upper body, fading for 0.18s. Confirm wall occlusion, death cleanup, and repeated R/T restarts, and ensure no changes to HP loss, windup, range, lunge, Dash guard or AI. This is statically checked but not yet compiled in Unity Editor.

## Phase 8: Hard mode and 2 purple Bosses

**F9 launches Hard.** It is a complete 36-enemy production queue containing **13 Rushers, 10 Shooters, 7 Prefects, 4 Wardens and 2 Bosses**. The two Bosses are part of the original 36, not 36 + 2. F7 Easy and F8 Normal remain accessible and retain their original figures. Hard player HP is **150** (not reduced below Normal). Its enemy HP ×1.595, move ×1.43, damage ×1.815, attack cadence ×.70, projectile factor ×1.45, lock rail speed 18.5, last-seen memory 13s, regen after 6s at 8% max HP/s and hunter cap 8 exactly follow the provided v7.4 HTML.

### Boss behavior directly derived from the original HTML functions

- **Boss HP**: `round(430 × 1.595) = 686`. Speed: `1.05 × 1.43 = 1.5015` units/sec before Hard Pressure; planar NavMesh radius **0.207**. Boss is intentionally **90% of the ordinary enemy's sprite height**, not a giant 3D humanoid. `HellBossVisual` generates the same purple rectangle silhouette as `drawEnemy(boss)` (head, hat, tunic, shoulders, trousers, eyes, withdrawal stripe).
- **Two retreat phases:** on taking damage past **2/3 and 1/3** of maximum HP (once each), begin a **12-second** withdrawal. `HellBossBrain.RebuildRetreatRoute` uses breadth-first search on the current seeded walkable grid, scoring reachable waypoints using distance from player, path length and blocked line of sight. Retreat moves along those waypoints at **1.85×** normal Boss motion; re-route every **0.55s** nearby or **1.15s** otherwise.
- **Blink when stuck:** if the Boss makes insufficient progress for **0.42s** during retreat, blink to a far floor cell (prefer at least 7 cells from the player and 5 from the Boss, favor hidden locations) with an **8-second cooldown**. A short purple flash is shown. The previous location spawns a **real extra combatant**, randomly a Rusher, Shooter, Prefect or Warden, awake and able to attack after **0.25–0.60s**. Unlike a purely visual illusion, this decoy **must be killed** before ALL QUIET, as in HTML. The visible Boss counter counts both queued and living Bosses.
- **Retreat attacks:** while retreating and visible, switches between ordinary nearby-shot patterns and an occasional **7-projectile purple ultimate** (spread .82 radians, base speed 2.3 before profile scaling, base Boss damage ×.28), then resets burst cooldown.
- **Close range below 1.25:** melee windup `HardWardenWindup × .82`, reach **1.35**, .28 lunge and `34 × 1.15 × 1.815` damage.
- **Near range under 4.8:** powerful **9-projectile purple fan**, spread 1.05, followed by short-range amber triple shots when the ultimate is cooling down; Boss tries to retreat from the player.
- **Midrange under 9.5:** mixed **7- and 5-projectile purple fans** with separate speeds/spreads; between ultimates, it selects a Shooter-like or Warden-like ordinary pattern and sidesteps.
- **Long range under 20:** a lower-probability **5-projectile purple fan**, ordinary tracking fire, or **VOID LOCK** sniper warning. Aim direction is frozen before the shot. The fast purple `BossRail` is `18.5 × 1.08 = 19.98` world units/sec, **not additionally scaled by projectile factor**, and hits for `34 × .78 × 1.815` before Dash guard.
- **Hard Pressure:** +2.5 per player shot; rising at `(2 + .28 × min(8,hunters))/second` with pursuers, otherwise decaying by 7/sec. Its movement scale increases by `.0016 × pressure`, projectile factor by `.00135 × pressure` and attack cadence shortens by `.0034 × pressure`. Hard Shooter spread ±.011 radians, three concurrent Prefect LOCKs, five-shot Warden spread.
- **Purple projectile effects:** new **Boss violet orb and violet dual-layer rail** variants reuse `HellEnemyProjectileField` and `HellProjectileVisualFactory`. They have no colliders, and all damage still comes from the existing logical projectile stepping. Boss orb radius .12 and BossRail radius .075 / rail lifetime 1.65s match HTML. No extra scene editing, assets, actual lights or imported textures are required.

### Phase 8 Unity acceptance tests

1. Pull, open `SampleScene`, press Play, then **F9**. Check 150 HP; the run should queue **36**, with **2 Bosses** included. Regular enemies spawn after 1.5s, then at 1.5/0.75s intervals just like F7/F8.
2. Encounter a Boss: it should appear as a compact purple **HTML pixel sprite**, not a large primitive model. Check **686 HP**, the dark purple body and bright violet glowing projectiles.
3. Deal slightly more than one-third of its HP: the Boss should withdraw along the actual corridor network, display a purple withdrawal stripe, and gradually recover health after **6 seconds without damage**. Shoot it to cross the second threshold and verify its second withdrawal.
4. Trap a withdrawing Boss in a narrow dead-end. If movement remains blocked for .42s, a **purple blink** should move it far away and a live Rusher/Shooter/Prefect/Warden **decoy** should stand at the old position, chase and fight. A boss blink should never disable the event loop or strand a NavMeshAgent.
5. Fight at various distances: near melee CRUSH; under 4.8 large purple fan; under 9.5 overlapping fans; under 20 VOID LOCK purple rail/ordinary shots; withdrawal offers an alternate purple volley. Both purple orb and fast violet rail must hit walls correctly, and the **Dash 90% guard** must reduce their damage like every other enemy attack.
6. Check Hard Shooter projectile spread and leading, **Warden five-shot** fans and concurrent Prefect LOCK limit **3**. Pressure should add **2.5 per shot**, be more aggressive than Normal, and cap active hunters at 8.
7. Even if 36 originally queued enemies have all died, a Boss-generated **decoy still alive must prevent ALL QUIET**. Kill any remaining decoys before victory.
8. Restart with **R** (new seed) or **T** (same seed) during Boss retreat, blink, purple rail, after death and after victory. No old Boss, orphaned decoy, NavMesh path, projectile or special status should persist; difficulty remains Hard. F7/F8 must still start their original modes.

**Verification status:** source and cross-script static checks are possible here, but Unity 6000.0.61f1 Editor compile, shader rendering and runtime combat testing have **not** been executed. Behaviors above are intended implementations and test conditions, not claims of successful Play-mode verification. The current implementation uses Unity NavMeshAgent for route following and `Physics.Raycast` for combat hits, so it cannot be bit-for-bit identical to the HTML's software-raycast collision and movement.

---

## Phase 7: playable full runs (Easy 30 / Normal 36)

**F7 starts a new Easy run on the current generated school map. F8 starts a new Normal run.** The existing zero-setup SampleScene continues to start in a harmless debug playground so that F4/F5/F6 regression tests remain possible before entering a formal run.

The production run director (`HellRunDirector`) is distinct from the existing debug spawners. Once a formal run begins, F4/F5/F6 spawning is disabled until returning to the debug playground (stop and replay the Unity scene). The game ends with **ALL QUIET** only when the pending enemy queue is empty **and** all live regular enemies have been defeated. Death gives **CONSUMED**. Both freeze the player's motion and unlock the cursor; R/T starts a fresh attempt in the same selected difficulty.

### Exact HTML v7.4 queue and difficulty data

| Parameter | Easy F7 | Normal F8 |
| --- | --- | --- |
| HP | 220 | 150 |
| Enemy queue | 30 | 36 |
| Deck mix: Rusher / Shooter / Prefect / Warden | 14 / 8 / 6 / 2 | 16 / 10 / 7 / 3 |
| Enemy HP multipliers | 1.28 | 1.45 |
| Enemy movement multipliers | 1.18 | 1.30 |
| Enemy damage multipliers | 1.35 | 1.65 |
| Enemy attack-cadence multipliers | 1.0 | .86, further modified by Pressure |
| Last-seen memory | 6.25s | 10s |
| HP regeneration after last hit | 18s, 4% max HP/sec | 10s, 6% max HP/sec |
| Wake radius | 11 cells | 15 cells |
| Extra awakened by a first hit | 1–2 (max 6 active hunters) | 3 (max 7 active hunters) |
| Shotgun auto-load | 2.2s / shell | 2.8s / shell |
| Dash recharge | 1.1s / charge | 1.45s / charge |
| Close kill heal | +6 HP | +3 HP |
| Pressure system | Off | On |

The queue is seeded, shuffled and spaced at least **1.6 cells apart** where the random layout allows, with the same relaxed fallback for cramped layouts as HTML. The first enemy appears after **1.5 seconds**; the first 10 appear at 1.5-second cadence, then every **0.75 seconds** after that. Each entity is constructed with the already-tested NavMesh, damage, perception, AI and original HTML billboard graphics, not replacement gameplay.

### Normal Pressure

Normal Pressure starts at zero; firing increases it by **2**. With active hunters it rises each second by **1.5 + 0.22 × min(8, active)**, otherwise falls at **7/sec**. Kills lower it by **4**, or **8** for a close kill.

- Tier **HUNT** at 35 wakes 1 additional sleeping hunter, **LOCKDOWN** at 65 wakes 2, **REDLINE** at 85 wakes 3, subject to the active-hunter cap.
- At pressure above 25 with active hunters, remaining within **1.35 cells** of a point for **4.5 sec** triggers **PINNED**, adding 15 Pressure and waking up to two more hunters.
- Pressure also increases enemy vision, movement and projectile speed while shortening attack cadence. Normal Shooter uses limited player motion leading, the Warden fires five amber pellets, and at most two Prefects can be charging a LOCK simultaneously.
- There are no Bosses in Phase 7. **Hard is intentionally unavailable until Phase 8**, because the verified HTML Hard mode requires two unique Bosses and a separate combat profile.

### Run stats and completion UI

The formal HUD shows enemies remaining including those waiting to spawn, spawned count, kills, score, combo, time, and Normal Pressure meter. The result screen shows ALL QUIET / CONSUMED and HTML rank calculation (D on death, C/B/A/S on clear), plus kill, headshot, close-kill, max-combo and damage-taken totals. The weapon, gun-side shotgun ammo and Dash HUD remain in place.

### Phase 7 Unity acceptance tests

1. **Pull → SampleScene → Play → F7.** Check initial 220 HP, 30 enemies queued. At 1.5s one spawns; through enemy 10 the interval is 1.5s, then .75s. Never show fewer planned enemies due to debug target counts.
2. **F8 on the next attempt.** Check 150 HP, 36 enemies, a visible Normal Pressure meter. Firing increases Pressure even when missing; active enemies increase it faster, no hunters decrease it. Long stationary fights past 25 Pressure should invoke PINNED.
3. Shoot an enemy for the first time and watch for nearby sleeping enemies being alerted; verify Normal enemy HP, attack speeds and damage are higher than Easy.
4. Use the shotgun and Dash: **Easy** reload times 2.2/1.1 sec, **Normal** reload times 2.8/1.45 sec. Close kills restore 6 or 3 HP respectively. The new glowing enemy shots and HTML billboards must still render.
5. In both modes the victory counter includes **unspawned queue + alive enemies**. Eliminating the visible enemies must NOT win while the queue is still populated. Only after everyone has spawned and died may the screen say ALL QUIET.
6. Die to F7/F8 enemies while enemy projectiles are flying; there must be no frozen input loop, stale projectile collection or exceptions, and the result must be CONSUMED.
7. Repeatedly press **R** (fresh seed) and **T** (same seed) during spawn, chase, low HP, after win and after loss. Both rebuild the map and runtime NavMesh and restart **the same difficulty**, with full player HP, two Dash charges and three shotgun shells.
8. Stop and replay SampleScene, use F4 / F5 / F6 as before, and confirm their debug enemy counts and balancing remain unaffected by formal play.

**Known differences from the browser version:** the Unity generated map uses the same map rules, but production deck shuffle uses its own seeded PRNG stream rather than the HTML's global RNG consumption order, so exact placements/AI chance draws may differ for the same seed. Unity navigates with a runtime NavMesh rather than HTML's direct grid movement. HTML has a 2D raster z-buffer; Unity uses 3D raycasts and original pixel billboards. Production score and rank follow the HTML formulas but some HUD presentation is still temporary. A Unity Editor compile/playtest has **not** been run in this environment; the above are acceptance checks, not claimed live-test results.

---

### Phase 6 UI correction: HTML shotgun ammunition beside the gun

The original `shotgunAmmoUI(gunY)` was ported to `HellRevolverView.DrawShotgunAmmo`. The ammo display now appears **immediately to the right of the visible shotgun**, not only in the lower-right screen HUD. For the 3-shell Easy capacity it draws three narrow vertical cells, gold for fully loaded rounds and muted bronze filling upward while the next shell automatically recharges. The numeric label changes with the current count (`3/3`, `2/3`, `1/3`, `0/3`; red while empty).

Exact HTML layout values at the 640×360 reference resolution: slot 6×14px, 3px gap, start at `W/2+35` and `gunY-3`; widget follows the gun's existing recoil and scales with the weapon drawing. The right-side HUD now retains only the HTML-style `AUTO-LOAD READY` or `X.Xs AUTO-LOAD` status instead of duplicating ammo count. The bottom help legend occupies the left corner to avoid covering the gun-side display. This UI-only change does not touch capacity, recharge timing, shooting or saved state.

**Quick check:** Play → press `2` or RMB → confirm three gold cells beside the gun; shoot one shell → one cell empties and begins filling bottom-up; switch to revolver → the cells disappear, while auto-load continues; switch back → the correct count is displayed. Test R/T reset to 3/3.

## Phase 6: Shotgun, weapon switching, and Dash (Easy profile)

**Existing Phase 3 revolver and Phase 4-5 F4/F5/F6 trials remain available.**
`HellWeaponController` now owns two independent firing cooldowns and shotgun
autoloader state. `HellPlayerDash` owns charges, movement window and damage
reduction timer; `HellPlayerMotor` passes dash displacement into the SAME
CharacterController wall-collision sweep as regular motion.

| Behavior | v7.4 HTML Easy baseline | Current Unity port |
| --- | --- | --- |
| Switch weapons | Right-click toggle, 1/2, wheel up/down | Same |
| Revolver | 44 damage, infinite ammo, 4 tap/sec / 2.8 hold/sec | Existing behavior retained |
| Shotgun trigger | 8 pellets, 16 base damage/pellet | 8 3D rays fired per trigger, one shell used |
| Shotgun range & falloff | 14 cells; clamp(1 − planar enemy range/24, .42, 1) | Same |
| Shotgun spread | (rng+rng−1) × .09 radians horizontally, (rng+rng−1) × 38 virtual pixels vertically | Same distribution/virtual 640×360 screen projection, translated to 3D camera rays |
| Shotgun headshot | ×1.8 | Shared HellHitbox ×1.8 |
| Shotgun cooldown | .62 seconds | Separate from revolver cooldown |
| Shotgun capacity / reload | 3 shells; one auto-loaded every 2.2 sec on Easy, even while revolver equipped | Same; restarts full |
| Shotgun recoil | +.045 rad before tracing | Same pitch kick in HellPlayerMotor |
| Dash activation | Left/Right Shift once (no key repeat) | Same |
| Dash charges/recharge | 2 charges, 1.1 sec per charge Easy | Same |
| Dash motion | .18 sec at 13.5 cells/sec, diagonal normalized, no movement input → forward | Same; collision via CharacterController |
| Dash guard | .26 sec after activation, 90% reduction of ALL player damage | Same; HellPlayerHealth handles shared damage reduction |

The HTML trace() selects the target using 2D projection and software raycast; this
Unity stage uses physical 3D rays against the existing trigger hitboxes, so the
**mechanics, distributions, and numbers** match but exact hit counts at
particular silhouette edges are not bit-for-bit identical. Each shotgun shot is
one `ShotFired` event for view recoil/muzzle flash, but up to eight independent
hitbox damage events. `HellShotResult.Damage` sums all landed pellets.

### Phase 6 acceptance checks

1. Pull on GitHub, open `Assets/Scenes/SampleScene.unity` and Play. Verify existing **LMB revolver** still hits F4 targets and F5/F6 enemies; first click should only lock the cursor.
2. **RMB** toggles between Revolver/Shotgun; **1** and **2** select directly. Mouse wheel up selects revolver, down selects shotgun. The first right-click while unlocked should also request mouse lock.
3. With Shotgun selected, F4 dummy or F5/F6 enemies: one click launches **eight hitscan pellets** at once, visibly kicks the camera upward and consumes **one of three shells**. Hit counter counts landed pellets, while shot counter counts trigger pulls; HUD reports total damage of a blast.
4. Shoot all three shells: empty gun cannot damage until the next shell recharges. **2.2 sec per shell** auto-loading continues even after switching back to the Revolver. Firing from a full gun resets the recharge progress; firing another partially loaded shell does not.
5. **Hold fire**: shotgun fires no faster than one blast per .62s; revolver retains its 4/s tap and 2.8/s hold rules.
6. **Shift** with WASD dashes in the input direction; Shift alone dashes forward. The dash moves ~2.43 cells on unobstructed floor over .18s; walls stop it. Charges start at two and recharge individually at **1.1 sec** each.
7. Against F5 Rusher and F6 projectiles, use Dash shortly before damage. HP loss should be **10% of ordinary damage** within .26 seconds. After the guard expires, damage should be normal. HUD reports guard and cyan flash on protected hits.
8. Die while holding the trigger or mid-dash, then press **R** or **T**. Weapon goes back to Revolver, shells = 3, Dash charges = 2, no guard/stale movement remains. Repeat to check Console and no resumed dash or double-shots.
9. Retest **F6 projectile FX** after switching/dashing; the previous glowing orbs and red rail beam must remain unchanged.

**Phase 6 remains Easy-only**. Formal Normal/Hard profiles, Pressure, win
conditions, 30/36-enemy spawn deck, score/combo and Boss are later phases.
Shotgun spread is deterministic within the Unity run's own shot RNG stream;
exact random draw order against HTML's shared enemy/map RNG is still pending.
Unity Editor playtest is required to validate interaction and 3D hit accuracy.

---

## Phase 5.5: no-cube projectile visual pass (awaiting Unity Play verification)

The box-shaped F6 projectiles have been replaced by runtime-generated luminous effects, with **no gameplay tuning**:

- **Shooter:** a cyan-blue soft radial energy orb with a bright icy center.
- **Warden:** a slightly larger amber/orange energy orb with a warm center. Its existing 3-shot fan remains unchanged.
- **Prefect:** a fast red rail made from a soft outer streak, thin white-hot core and glowing projectile head. The beam is **attached to the moving rail projectile**, not a new hitscan weapon.
- **No external sprites, Unity ParticleSystem, additional point lights, Bloom settings, ShaderGraph or editor setup required.** The temporary effect uses transparent unlit procedural textures and billboarding. The quad has no colliders.
- **Code separation:** `HellEnemyProjectileField` still owns each shot's planar position/velocity, original hit-circle radius, damage, wall checks, time-to-live and array cleanup. `HellProjectileVisualFactory` alone owns shared textures, transparent materials, FX quads, camera-facing alignment and disposal.
- Projectile logic values remain: 2.55-unit/s Shooter orb, 2.05/2.18-unit/s Warden pellets, 14-unit/s Prefect rail; orb radius 0.11, Warden radius 0.14, rail radius 0.075; TTL 6 seconds for orbs/warden and 1.65 for rail; substeps at most 0.07 unit. Changing visual sizes does not change hitboxes or shot-wall collision.
- On F6 clear, R/T restart or death, the FX roots are immediately disabled when logical shots are cleared. Shared textures/materials/quad mesh are released on `HellEnemyProjectileField.OnDestroy`.

### Phase 5.5 visual and regression checks

1. Pull, open `SampleScene` and press Play, then **F6**. Shooter projectiles should be cyan soft orbs and Warden's volley amber orbs, **not cubes**.
2. Trigger a Prefect LOCK and watch for a **red tracer with bright core and hot tip**. It should move rapidly along the direction established at LOCK time.
3. Try dodging blue/orange/red shots and hiding behind walls. Enemy damage and wall collision should behave exactly as before, even where the glow is visually larger than the invisible hit circle.
4. Repeat F6 on/off, R new seed, T same seed and death/restart while a rail or volley is traveling. No ghost glow, frozen beams, Console errors or bullets continuing through the next run.
5. If effects appear **solid white squares instead of transparent circles**, report your Unity Console messages and confirm the scene uses the existing URP render pipeline. The visuals rely on transparent unlit blend state; this has not been Editor-tested in this environment.

---

## Phase 5: three further enemy types (HTML v7.4 / Easy test)

**F5 still spawns the original three Rusher test enemies. F6 now toggles a separate 3-enemy trial consisting of 1 Shooter, 1 Prefect, and 1 Warden.** No automatic full 30/36 wave is enabled yet; that is Phase 7.

| Enemy | Base HP × 1.28 | Move speed × 1.18 | Damage × 1.35 | Vision | Behavior copied from HTML |
| --- | ---: | ---: | ---: | ---: | --- |
| Shooter | 92 → 118 | .94 → 1.1092 | 13 → 17.55 / orb | 15 | Retreats within 4, strafes 4–7.5, seeks player at range, fires 2.55-unit/s orb under 13 units at 1.65–2.2s intervals |
| Prefect | 126 → 161 | .82 → .9676 | 30 → 40.5 / rail | 17 | Retreats within 5, strafes 5–10, locks target for .75s at 3–17 units and fires fixed-angle 14-unit/s rail; next LOCK in 2.4–2.95s |
| Warden | 285 → 365 | .72 → .8496 | 27 → 36.45 / melee | 18 | .58s CRUSH windup at under 1.12 distance, .18 lunge, 1.22 hit reach; otherwise a three-pellet volley (-.12, 0, +.12 radians) at 2.05/2.18 speed, each pellet dealing 21.141 on Easy |

- All three have the existing shared **18-second damage-free regen wait and 4% maximum HP per second** and 6.25s Easy sight memory. First hit wakes nearby sleepers in the F6 trial under the same Easy rules.
- `HellEnemyProjectileField` replicates HTML planar projectile lifetime/radius/speed, stepping no more than .07 units per movement sample, checking the logical map and player hit circle. Rail lifetime 1.65s; orb and warden shots 6s. The rendered test projectiles are temporary unlit shapes, not final sprite art.
- `HellEnemyPixelVisual` transcribes the **actual HTML drawEnemy() normalized color rectangles** for each type. Standard enemy sprite height is .86 world units and width .45 × height; Warden height is ×1.14 and width .56 × height. The sprites face the player and are point-filtered at runtime, with no imported assets or 3D humanoid placeholders.
- LOCK and CRUSH warnings, test HP bars and Prefect's muzzle flash are presentation-only. Damage, movement and shot logic do not depend on visual components.
- `HellEnemyRangedCombat` handles attacks; `HellRangedEnemyBrain` handles pursuit and strafe decisions; existing `HellEnemyHealth`, `HellEnemyPerception` and `HellEnemyMovement` are reused. `HellEnemyArchetypes` holds per-type HTML numbers. `HellRangedEnemyTrial` is the isolated F6 diagnostic entry.
- All R/T restarts clear trial enemies **and projectiles before** retiring the old NavMesh and geometry. Player death stops further attacks via player-health checks and stops active projectiles.

### Phase 5 Unity acceptance test

1. Pull from GitHub, open `SampleScene`, Play. Verify no **red** Unity Console errors and regular F5 Rusher behavior remains available.
2. Press **F6** in an open area. HUD should show `F6 TYPES: 3` when three reachable cells exist. A blue Shooter, dark gray Prefect, and brown Warden should appear, using slim HTML pixel silhouettes rather than 3D blocks.
3. Shooter: it launches small cyan orbs toward you, retreats when close, and sidesteps at medium range. Check orb collision with walls and with the player.
4. Prefect: under the right distance and visible conditions, a red **LOCK** telegraph charges ~.75 sec, then a fast red rail flies along the direction frozen at the start of the lock. Moving aside during the charge should evade it.
5. Warden: at distance fires three amber pellets in a fan; at under 1.12 units it shows **CRUSH**, lunges and checks whether you are within 1.22 units and not behind a wall.
6. Revolver: 44 body damage, 79.2 head damage. Check death/regen and 6-HP close-kill restoration, as in the existing F5 test.
7. F6 again while enemies are alive clears F6 enemies and outstanding shots; F5 continues to work independently. R and T should clear F4/F5/F6 targets, shots and regenerate a valid NavMesh with no ghosts or exceptions.
8. Die while projectiles are active; verify the game stops cleanly and R/T can restart again.

**Accuracy caveats:** Phase 5 is the **Easy-only isolated test** of three types. Normal/Hard pressure modifiers, target-leading, shotgun/dash evasion, global wake/soft-cap interactions, formal deck/cadence, scoring and whole-run victory still require their scheduled phases. In HTML, the entire game shares one PRNG; the Unity trial uses per-entity diagnostic RNG, so individual shot random sequences need not match an HTML run at the same seed. The HTML 2D-raycast uses software projection and screen-space z-buffer occlusion; pixel rectangles/world scales are transcribed directly, but Unity 3D rendering may differ subtly. Unity Editor verification is still necessary.

---

## Phase 4: Rusher integration

**Use SampleScene / Play. Press F5 to spawn three temporary Rusher enemies.** F5 again while they are alive removes them; after they all die F5 starts a new trial wave. These are not the production staged 30/36-enemy deck: Phase 7 will own actual spawning, pressure, scoring and victory.

- **NavMesh from the seeded map:** `HellRuntimeNavigation` builds walkable 3D NavMesh geometry from contiguous floor runs at runtime (no Editor bake and no manually assigned NavMeshSurface). Agent bake radius **0.23**, height **0.72**, voxel size **0.055**. Geometry renderer, grid data and navigation remain separate; the ordinary project default agent radius 0.5 is NOT used for this map.
- **Rusher HTML Easy values:** 105 base HP × 1.28 = 134 HP, speed 1.45 × 1.18 = 1.711 units/s; vision 14, idle patrol 28% speed, last-seen memory 6.25 s; within 5.8 units and visible, chase × 1.68; direct sight wakes independently of test-wave count; first hit wakes 1 or 2 nearby sleeping trial enemies within 11 units when possible.
- **Melee:** within 1 unit and visible, 0.38s warning → 0.28-unit lunge → damage only when within 1.08 and LOS remains clear; Easy attack deals 18 × 1.35 = **24.3 HP**; subsequent cooldown is 0.7–0.95 seconds times the Easy attack cadence. Movement stops while winding up.
- **Damage/regen/death:** same Phase 3 hitbox interface, 44 body or 79.2 headshot damage; regenerative healing starts 18s after last damage at 4% max HP/sec; flash tints for damage/regen; hit push, sideways reaction and 0.62s death cleanup; Easy kills within 2.7 units restore 6 player HP. One enemy takes four body hits or two headshots to kill if it cannot regenerate between hits.
- **Architecture:** `HellEnemyTuning` holds HTML values, `HellEnemyHealth` owns enemy damage and regen, `HellEnemyPerception` owns LOS and memory, `HellEnemyMovement` owns NavMesh motion/wander, `HellRusherCombat` owns telegraphed melee, `HellRusherBrain` coordinates the parts, `HellRusherVisual` is replaceable temporary artwork, and `HellRusherTrial` is only an F5 debug spawner. None of the enemy scripts depend on the HUD or a specific weapon.
- **Lifecycle:** on R/T, first disable and destroy all trial enemies, then remove previous navigation data, then remove previous geometry, then rebuild the layout/navigation and reset player/weapon/trial state. F4 stationary targets remain usable independently.
- **Known limitations:** combat trials only use the HTML Easy profile; normal/hard multipliers, formal spawn deck, Pressure, score/combo, final victory, multi-type enemy AI and the full player damage effects are later milestones. Placeholder enemy model intentionally has no completed 8-way pixel sprite or sound. Exact shared RNG-stream parity with HTML remains postponed.

### Phase 4 acceptance checklist

1. Pull GitHub, open `Assets/Scenes/SampleScene.unity`, press Play, and verify no red Console errors. If you see `HELL NavMesh` errors, capture their full text and the map seed.
2. Press **F5**. HUD should display up to three live trial Rushers. At least one is generated ahead in a visible corridor/room when a reachable unobstructed cell exists; otherwise explore the nearby rooms.
3. Shoot a Rusher: body **44**, head **79.2**. Four body shots or two headshots kill one. Other nearby Rushers should be alerted by the first hit if they are sleeping within 11 units.
4. Run around corners: Rusher should navigate narrow halls while it remembers the last sighting for approximately 6.25 seconds. When memory expires, it should return to slow wandering.
5. Let it get close: after a visible attack warning lasting roughly **0.38s**, it lunges and deals **24.3 HP** only within 1.08 units and without a blocking wall. Hiding behind a wall should prevent the melee hit.
6. Damage but do not kill a Rusher. Avoid shooting it for 18 seconds, then check the body tint: regeneration should start at **4% of max HP per second**.
7. Get close-range kills and check whether the player recovers 6 HP (if already hurt). F5 should toggle/delete active trials without leaving ghost enemies.
8. Repeatedly press **R** (new seed) and **T** (same seed) while Rushers are chasing, attacking, or dying. Check for stuck agents, duplicate enemies and Console exceptions. Esc releases the mouse.

**Next: Phase 5:** Shooter / Prefect / Warden will reuse these health, perception and navigation components; add specialized projectile/LOCK/Warden attacks without replacing the Rusher implementation.

---

### Testing

| Input | Result |
| --- | --- |
| Play in SampleScene | Generates new 50x50 school and player |
| First left click Game view | Locks mouse for FPS look; does not fire until mouse is released and clicked again |
| W / A / S / D | Move (normalized diagonals) |
| Mouse | FPS yaw / pitch |
| RMB / 1 / 2 / mouse wheel | Toggle or select weapon (Revolver/Shotgun) |
| Shift | Directional Dash (two charges, auto-recharge) |
| Left click / hold after locking | Revolver manual / 70%-speed held firing |
| F4 | Create or remove stationary test targets (none by default) |
| F5 | Toggle a 3-Rusher active combat trial (none by default) |
| F6 | Toggle a mixed Shooter, Prefect and Warden trial (none by default) |
| Esc | Release mouse |
| R | New seed and new school (even on death) |
| T | Replay the same seed/layout (even on death) |

**Expected:** corridors are solid/blocked by walls, there is a dark roof, movement is flat and works without falling through floors, the displayed seed stays the same on T and changes on R, and no errors appear in the Console. Compare one-cell corridors in HTML and Unity at **the same seed and 16:9 Game view**: horizontal width and collision clearance are intentionally unchanged, while height/eye level now matches the original projection. If it still feels narrow, diagnose viewpoint / viewport / wall projection before widening logical tiles.

**Not implemented in this milestone:** production waves, Shooter/Prefect/Warden/Boss, shotgun, dash, Pressure, minimap, scoring, difficulty UI, completed sound and sprite assets. The three F5 Rushers are fully interactive but intentionally test-only.

### Source-to-Unity map

| HTML function / constant | Unity |
| --- | --- |
| generate(), rect(), hallH(), hallV(), link(), mulberry() | HellMapGenerator.cs (pure grid, seed, spawn data) |
| 3D mesh / collider / material creation | HellSchoolGeometry.cs (view adapter, disposable on restart) |
| one-cell scale contract, eye, body, wall height | HellWorldScale.cs |
| settings.mapSize (50) | HellGameBootstrap.DefaultMapSize |
| updatePlayer(), look(), settings.moveSpeed (3.8) | HellPlayerMotor.cs |
| settings.fov (72 horizontal), pitch clamp (.78 rad) | HellPlayerMotor.cs |
| player hp, death lifecycle | HellPlayerHealth.cs |
| restart(), makeSeed() (early skeleton only) | HellGameBootstrap.cs |
| fire(), revolverShotAngle(), revolver settings | HellRevolverBallistics.cs + HellWeaponController.cs |
| ray() 2D distance to wall | HellMapGenerator.WallRayDistance() |
| trace() headshot/bodyshot dispatch | HellWeaponController.cs + HellHitbox.cs + IHellDamageReceiver |
| gun() temporary visual, muzzle flash | HellRevolverView.cs |
| F4 isolated range test | HellPracticeRange.cs + HellPracticeTarget.cs |
| temporary HP/seed/crosshair UI | HellPrototypeHud.cs (replaceable view, no game state ownership) |

### Phase 3 acceptance tests (Play in SampleScene)

1. **Mouse capture**: first click while unlocked locks cursor without shooting. Release and click again: one shot fires. ESC unlocks. Check that moving mouse up actually aims up.
2. **Shooting**: click repeatedly and verify the bottom-right counters. Holding fires slower than rapid clicking. No ammo limit. The view kick is 0.022 radians per shot in the same direction as the HTML.
3. **F4**: spawn temporary dummies. Aim at the body, one hit deals 44; hit the head to deal 79.2 (1.8x). The debug dummy has 134 HP and goes away on death. The hit marker and HUD `HITS / SHOTS` counter reflect hits.
4. **Occlusion**: shooting a wall in front of a target does not damage the target. Test far visible targets: the spread uses horizontal distance to the nearest wall along the *unspread* angle, not distance to a dummy.
5. **Restart**: R new seed and T same seed rebuild the school, clear debug targets and reset shot counters. Repeated R/T must not cause ghost hits or throw Console exceptions.
6. The school remains playable with no debug targets and all original movement/collision parameters.

**NEXT = Phase 4 (Rusher)**: runtime navigation, LOS, memory, melee windup, enemy HP/regen/death. Future EnemyHealth implements `IHellDamageReceiver`, attaching `HellHitbox` to body and head. Do not make the weapon controller depend on EnemyBrain.

**RNG parity caveat:** the revolver uses exactly the HTML's Mulberry32 algorithm, twice per shot, from the same seed, but its RNG stream is isolated for now. HTML uses a shared stream also consumed by procedural enemy deck/spawns and AI. Thus shot-by-shot spread for a given seed is deterministic *within Unity* but not guaranteed to match the HTML draw sequence until those systems are migrated. Formula/distribution/rates are preserved.

### Notes on restarts

This iteration deliberately deactivates old wall colliders before scheduling old geometry for destruction. Do not modify collections inside combat/projectile iteration during death/scene reset, following the fatal-loop bug fixed in the HTML reference.

## Architecture checkpoint (after corridor-scale fix)

- **Logical map**: `HellMapGenerator` owns the seeded 2D grid, walkable-cell enumeration, spawn and look direction. No Unity GameObjects, colliders, camera or materials are created there.
- **Geometry adapter**: `HellSchoolGeometry` reads the grid to create temporary walls/floors/ceiling. It is disposable and can later be followed by a runtime NavMesh baking step.
- **Player movement** and **health** are separate MonoBehaviours; health uses a `Died` event instead of calling the restart implementation directly.
- **Composition/lifecycle**: `HellGameBootstrap` creates the components, handles R/T, owns the current seed, and replaces the map view on restart without allowing old colliders to obstruct the new run.
- **View-only UI**: `HellPrototypeHud` reads health/seed/state through a Bind API instead of owning them.
- **Known technical debt (not concealed)**: bootstrap still hardcodes SampleScene and the Easy HP preset; the temporary camera and input polling live inside the motor; there is not yet an enemy spawn service, a proper state machine, NavMesh rebake, a full difficulty profile or automated Unity play tests. Add these as their respective phases arrive rather than pretending they already exist.
- **Scope of this revision**: the walkable grid, horizontal collision radius, speed, 72-degree horizontal FOV, and seed rules stay unchanged. Only the vertical scale and architecture boundaries were corrected. The code was committed and statically reviewed, but cannot be considered Unity play-tested until you Pull and run the project in your Editor.

### Phase 3 architecture note

The muzzle/view visuals subscribe to `HellWeaponController.ShotFired`. Ballistics and damage routing are independent of presentation; `IHellDamageReceiver` has no dependency on test targets. F4 targets are explicitly diagnostic, excluded from enemy spawning, scoring and difficulty. `HellGameBootstrap` owns the run reset and clears targets before replacing map geometry. Unity Editor play verification is still required.
