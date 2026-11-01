# Training results layout and damage flash

## Changes
- Keep the menu's existing 640x360 virtual coordinate system.
- Expand the results panel to (130,22,380,316). Give the session label,
  outcome, subtitle, details, retry, title button and footer separate rows.
- TRAINING / TEST RANGE is a small session label; CONSUMED is a separate
  30px, non-wrapping outcome heading. Formal wins still show ALL QUIET.
- Training retry text reflects its fixed four-room map. Existing button
  callbacks and R/T keyboard behavior are unchanged.
- Normal damage: red overlay peak alpha 0.34 (previously 0.0912),
  duration 0.38s (previously 0.24s), linear fade.
- Guarded damage retains cyan feedback: peak alpha 0.10, duration 0.18s.
- Flash uses unscaled frame time and clears outside Playing so it does not
  remain frozen behind menus. Existing dead-player/menu rendering guards remain.
- No changes to health, damage amounts, Dash guard duration or 90% reduction.

## Source validation
Validated against parent 514dc19ab017f3e43ec721b239877c07fb15ad78:
- Roslyn C# syntax parsing: zero syntax errors in both modified scripts.
- 14 static assertions passed: unchanged health/Dash source; seven result rows;
  panel containment and at least 4px vertical separation; viewport bounds at
  640x360, 1280x720, 1920x1080, 800x600 and 480x270; translucent increased
  red peak; normal/guard fade bounds and monotonic decay; retained render guards;
  no health mutation in HUD.
- This is source validation, not Unity compilation or rendered font measurement.
  Unity Editor play testing has not been performed.

## Unity follow-up
1. Set Game view to 640x360. Enter TRAINING and die after summoning enemies.
   Check separate mode, CONSUMED, description, buttons and footer.
2. Retry using button, R and T; confirm training mode and selected difficulty.
   Return to title; check TEST death, formal run death and ALL QUIET results.
3. Take ordinary damage: confirm a clear red full-screen flash fading in 0.38s.
   Take damage while Dash guarded: confirm lighter cyan feedback and unchanged
   10% damage. Try repeated hits, pause/resume, death and immediate retry.
4. Repeat results checks at 1280x720 and 800x600.
