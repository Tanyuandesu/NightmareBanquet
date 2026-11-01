using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Temporary Phase 1+2 HUD, kept outside GameManager so a future
    /// Canvas/UI Toolkit combat HUD can replace it without touching gameplay.
    /// </summary>
    public sealed class HellPrototypeHud : MonoBehaviour
    {
        private HellPlayerHealth health;
        private Func<uint> currentSeed;
        private Func<int> mapSize;
        private Func<bool> isDead;
        private HellWeaponController weapon;
        private HellPracticeRange practice;
        private HellRusherTrial rushers;
        private HellRangedEnemyTrial ranged;
        private HellEnemyProjectileField bullets;
        private HellPlayerDash dash;
        private HellRunDirector run;
        private HellTrainingArena training;
        private HellMiniMap miniMap;
        private float damageFlash;
        private const float DamageFlashDuration = .38f;
        private const float GuardFlashDuration = .18f;
        private const float DamageFlashPeakAlpha = .34f;
        private const float GuardFlashPeakAlpha = .10f;
        private bool lastDamageGuarded;
        // Two deliberately low-contrast left/right hit-radius references.
        // They do not perform collision: the projectile system alone does.
        private const float HitMarkerReferenceDepth = 4f;
        private const float ContactPulseDuration = .20f;
        private float leftContactPulse, rightContactPulse;
        private float lastEvidenceTimestamp = -1f;
        private int lastEvidenceSequence;
        private float hitMarkerTime;
        private bool hitMarkerHeadshot;

        public void Bind(HellPlayerHealth playerHealth, Func<uint> seedGetter,
                         Func<int> sizeGetter, Func<bool> deathGetter,
                         HellWeaponController revolver, HellPracticeRange debugRange,
                         HellRusherTrial rusherTrial, HellRangedEnemyTrial rangedTrial,
                         HellEnemyProjectileField projectileField, HellPlayerDash playerDash,
                         HellRunDirector director, HellMiniMap mapOverlay)
        {
            if (health != null) health.Damaged -= OnDamage;
            health = playerHealth;
            if (health != null) health.Damaged += OnDamage;
            currentSeed = seedGetter;
            mapSize = sizeGetter;
            isDead = deathGetter;
            if (weapon != null) weapon.ShotFired -= OnWeaponShot;
            weapon = revolver;
            if (weapon != null) weapon.ShotFired += OnWeaponShot;
            practice = debugRange;
            rushers = rusherTrial;
            ranged = rangedTrial;
            bullets = projectileField;
            dash = playerDash;
            run = director;
            training = director != null ? director.GetComponent<HellTrainingArena>() : null;
            miniMap = mapOverlay;
        }

        private void OnWeaponShot(HellShotResult shot)
        {
            // HTML-style confirmation after the current shot has completed
            // every raycast. The shotgun emits one event after twelve pellets.
            if (!shot.HitTarget) return;
            hitMarkerTime = shot.Headshot ? .19f : .13f;
            hitMarkerHeadshot = shot.Headshot;
        }

        private void OnDamage(float amount, bool guarded)
        {
            lastDamageGuarded = guarded;
            // Visual feedback only: amount is already reduced by player health.
            damageFlash = guarded ? GuardFlashDuration : DamageFlashDuration;

            // Read the exact preceding projectile/cannon geometric contact,
            // if there is one. Left/right reflects incoming contact's
            // player-local side, not the player's mouse aim or dodge input.
            if (bullets != null)
            {
                var hit = bullets.LastPlayerHit;
                // A volley can hit twice within one Unity frame, hence
                // compare both the timestamp and the monotonic hit counter.
                // When a new game resets the counter, its later timestamp
                // still identifies a fresh event.
                bool unseen = hit.Time > lastEvidenceTimestamp ||
                              (hit.Time == lastEvidenceTimestamp &&
                               hit.Sequence != lastEvidenceSequence);
                if (hit.Sequence > 0 && unseen &&
                    Time.unscaledTime - hit.Time < .15f)
                {
                    lastEvidenceTimestamp = hit.Time;
                    lastEvidenceSequence = hit.Sequence;
                    if (hit.SideOffset < -.045f)
                        leftContactPulse = ContactPulseDuration;
                    else if (hit.SideOffset > .045f)
                        rightContactPulse = ContactPulseDuration;
                    else
                        leftContactPulse = rightContactPulse = ContactPulseDuration;
                    return;
                }
            }
            // For melee/contact damage no projectile claim is made; both
            // points pulse faintly as a generic player-damage acknowledgment.
            leftContactPulse = rightContactPulse = ContactPulseDuration*.60f;
        }

        private void DrawHitRadiusReferences()
        {
            if (health == null || health.IsDead) return;
            // HUD is a reference cross-section at a documented 4-cell
            // visual depth. First-person camera sits INSIDE the real
            // 0.2-cell collision cylinder, so these are deliberately not
            // claimed to be an exact world-space hitbox projection.
            float focalPixels = Screen.width /
                (2f*Mathf.Tan(HellWorldScale.HorizontalFovDegrees*
                              .5f*Mathf.Deg2Rad));
            float halfWidth = Mathf.Clamp(
                HellWorldScale.PlayerColliderRadius*focalPixels/
                HitMarkerReferenceDepth, 9f, Screen.width*.06f);
            float scale = Mathf.Clamp(Screen.height/360f, .8f, 2.25f);
            float y = Screen.height*.5f + 20f*scale;
            float x = Screen.width*.5f;
            float dotSize = 2.4f*scale;
            DrawHitRadiusDot(x-halfWidth,y,dotSize,leftContactPulse);
            DrawHitRadiusDot(x+halfWidth,y,dotSize,rightContactPulse);
        }

        private void DrawHitRadiusDot(float x,float y,float size,float pulse)
        {
            // A tiny warm-grey pinpoint in normal play; brief red when the
            // REAL projectile hit was proven. No large intrusive markers.
            float intensity = Mathf.Clamp01(pulse/ContactPulseDuration);
            Color previous = GUI.color;
            GUI.color = lastDamageGuarded && intensity>0f
                ? new Color(.47f,.84f,.87f,.24f+.61f*intensity)
                : new Color(.84f,.55f,.56f,.26f+.56f*intensity);
            GUI.DrawTexture(new Rect(x-size*.5f,y-size*.5f,size,size),
                            Texture2D.whiteTexture);
            GUI.color = previous;
        }

        // HTML v7.4 #resourceBars2: right:20px, bottom:82px, two
        // 53x11 charge cells, 10px spacing and a cyan filling strip.
        // The first cell refills when both charges are gone; the second
        // refills while one charge remains. This replaces the old left bar.
        private void DrawDashPips()
        {
            if (dash == null) return;
            const float pipWidth = 53f, pipHeight = 11f;
            const float gap = 10f, labelWidth = 85f;
            const float right = 20f, bottom = 82f;
            float startX = Screen.width - right -
                           (labelWidth + gap * 2f + pipWidth * 2f);
            float y = Screen.height - bottom - pipHeight;
            Color prior = GUI.color;
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14, alignment = TextAnchor.MiddleRight,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(0,0,0,0)
            };
            style.normal.textColor = dash.Guarded
                ? new Color32(171, 230, 234, 255)
                : new Color32(155, 184, 190, 255);
            GUI.color = Color.white;
            GUI.Label(new Rect(startX, y - 4f, labelWidth, 20f),
                      "DASH " + dash.Charges + "/2", style);
            float recharge = Mathf.Clamp01(dash.RechargeProgress);
            float first = dash.Charges >= 1 ? 1f : recharge;
            float second = dash.Charges >= 2 ? 1f :
                           dash.Charges == 1 ? recharge : 0f;
            float pipsX = startX + labelWidth + gap;
            for (int i = 0; i < 2; i++)
            {
                float x = pipsX + i * (pipWidth + gap);
                GUI.color = new Color32(109, 98, 91, 255);
                GUI.DrawTexture(new Rect(x, y, pipWidth, pipHeight),
                                Texture2D.whiteTexture);
                GUI.color = new Color32(21, 19, 21, 255);
                GUI.DrawTexture(new Rect(x + 1f, y + 1f,
                                         pipWidth - 2f, pipHeight - 2f),
                                Texture2D.whiteTexture);
                float fill = i == 0 ? first : second;
                if (fill > 0f)
                {
                    GUI.color = dash.Guarded ? new Color32(137, 212, 224, 255)
                                             : new Color32(110, 157, 165, 255);
                    GUI.DrawTexture(new Rect(x + 1f, y + 1f,
                                    (pipWidth - 2f) * fill, pipHeight - 2f),
                                    Texture2D.whiteTexture);
                }
            }
            GUI.color = prior;
        }

        private void Update()
        {
            // Do not leave a frozen flash waiting behind results/pause menus.
            damageFlash = HellGameFlow.IsPlaying
                ? Mathf.Max(0f, damageFlash - Time.unscaledDeltaTime) : 0f;
            hitMarkerTime = Mathf.Max(0f, hitMarkerTime - Time.deltaTime);
            leftContactPulse = Mathf.Max(0f,leftContactPulse-Time.unscaledDeltaTime);
            rightContactPulse = Mathf.Max(0f,rightContactPulse-Time.unscaledDeltaTime);
        }

        private void OnGUI()
        {
            if (!HellGameFlow.IsPlaying || health == null || currentSeed == null || mapSize == null || isDead == null) return;

            GUIStyle text = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color32(225, 221, 211, 255) }
            };
            GUIStyle small = new GUIStyle(text) { fontSize = 11 };
            small.normal.textColor = new Color32(173, 155, 143, 255);

            Color before = GUI.color;
            GUI.color = new Color(0.025f, .027f, .03f, .9f);
            GUI.Box(new Rect(11, 11, 330, 200), GUIContent.none);
            GUI.color = before;
            string difficultyName = training != null && training.Active
                ? "TRAINING / " + training.Difficulty :
                run != null && run.HasStarted ? run.Profile.Name : "EASY · DEBUG";
            GUI.Label(new Rect(20, 17, 310, 22), difficultyName + "    HP " +
                      Mathf.CeilToInt(health.CurrentHp) + " / " + Mathf.CeilToInt(health.MaxHp), text);

            float ratio = Mathf.Clamp01(health.CurrentHp / health.MaxHp);
            GUI.color = new Color(.18f, .10f, .11f);
            GUI.DrawTexture(new Rect(20, 44, 300, 11), Texture2D.whiteTexture);
            GUI.color = new Color(.73f, .17f, .21f);
            GUI.DrawTexture(new Rect(20, 44, 300 * ratio, 11), Texture2D.whiteTexture);
            GUI.color = before;

            GUI.Label(new Rect(20, 61, 313, 18), "SEED " + currentSeed() +
                      "    MAP " + mapSize() + " x " + mapSize(), small);
            GUI.Label(new Rect(20, 80, 310, 18),
                training != null && training.Active
                    ? "FOUR ROOMS / PRESS 1-5 TO SUMMON"
                    : "PHASE 6  /  SHOTGUN + DASH", small);
            if (weapon != null)
            {
                GUI.Label(new Rect(20, 100, 310, 16),
                          "TAP " + weapon.ManualShots + "  HOLD " + weapon.HeldShots, small);
                if (weapon.ShotCount > 0)
                    GUI.Label(new Rect(20, 117, 310, 18),
                              "WALL " + weapon.LastShot.WallDistance.ToString("F1") +
                              "m  SPREAD " + weapon.LastShot.SpreadDegrees.ToString("+0.00;-0.00;0.00") + "°",
                              small);
                if (weapon.ShotCount > 0)
                    GUI.Label(new Rect(20, 134, 310, 16),
                              "LAST HIT " + (weapon.LastShot.HitTarget
                                  ? weapon.LastShot.Damage.ToString("F1") +
                                    (weapon.LastShot.Headshot ? "  HEAD" : "  BODY")
                                  : "MISS"), small);
            }
            if (rushers != null)
                GUI.Label(new Rect(20, 153, 310, 23),
                          "F5 RUSHERS: " + rushers.AliveCount + "  KILLS: " + rushers.Kills,
                          small);
            if (ranged != null)
                GUI.Label(new Rect(20, 174, 310, 20),
                          "F6 TYPES: " + ranged.AliveCount + "  KILLS: " +
                          ranged.Kills + "  BULLETS: " + (bullets != null ? bullets.ActiveCount : 0),
                          small);
            DrawDashPips();
            if (run != null && run.NormalBossArrivalRemaining > 0f)
            {
                // Obvious final-slot arrival notification, even when the
                // seeded map spawns the Boss behind a distant wall.
                float window = run.NormalBossArrivalRemaining;
                float fade = Mathf.Clamp01(window * 2f);
                float width = Mathf.Min(382f, Screen.width - 28f);
                float x = (Screen.width - width) * .5f;
                float y = Screen.height * .16f;
                GUI.color = new Color(.12f,.025f,.20f,.85f*fade);
                GUI.DrawTexture(new Rect(x,y,width,49f),Texture2D.whiteTexture);
                GUI.color = new Color(.94f,.58f,1f,fade);
                GUI.DrawTexture(new Rect(x,y,width,3f),Texture2D.whiteTexture);
                GUIStyle arrival = new GUIStyle(text)
                {
                    fontSize=18,alignment=TextAnchor.MiddleCenter
                };
                arrival.normal.textColor = new Color(.97f,.82f,1f,fade);
                GUI.color = Color.white;
                GUI.Label(new Rect(x,y+6f,width,28f),
                          "FINAL BOSS HAS ENTERED",arrival);
                GUIStyle hint = new GUIStyle(small)
                {
                    alignment=TextAnchor.MiddleCenter
                };
                hint.normal.textColor=new Color(.92f,.65f,.98f,fade);
                GUI.Label(new Rect(x,y+30f,width,15f),
                          "NORMAL  //  THE HUNT BEGINS",hint);
                GUI.color = before;
            }
            if (weapon != null)
            {
                GUIStyle right = new GUIStyle(text)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontSize = 15
                };
                right.normal.textColor = new Color32(224, 216, 196, 255);
                bool shotgun = weapon.SelectedWeapon == HellWeaponKind.Shotgun;
                GUI.Label(new Rect(Screen.width - 340, Screen.height - 55, 322, 23),
                          shotgun ? "02 · SHOTGUN" : "01 · REVOLVER", right);
                right.fontSize = 11;
                // HTML v7.4: ammo bars/count live beside the shotgun,
                // while the right HUD only states the auto-load status.
                string details = shotgun
                    ? (weapon.Shells < weapon.ShellCapacity
                        ? weapon.ShellSecondsRemaining.ToString("F1") + "s AUTO-LOAD"
                        : "AUTO-LOAD READY")
                    : "INFINITE · 44 DMG · PRECISE LONG RANGE";
                GUI.Label(new Rect(Screen.width - 340, Screen.height - 33, 322, 20),
                          details, right);
                GUI.Label(new Rect(Screen.width - 340, Screen.height - 16, 322, 16),
                          "HITS " + weapon.HitCount + " / SHOTS " + weapon.ShotCount,
                          right);
                if (practice != null && practice.LiveTargetCount > 0)
                {
                    GUI.Label(new Rect(Screen.width - 340, Screen.height - 117, 322, 20),
                              "F4 DEBUG TARGETS ACTIVE: " + practice.LiveTargetCount, right);
                }
            }

            // Keep the bottom-center area clear for shotgunAmmoUI(),
            // which follows the gun's recoil at X=center+35 in the HTML.
            // Phase 7 formal run counters are separate from the F4-F6 debug
            // targets, so test kills can never count toward ALL QUIET.
            if (run != null && run.HasStarted)
            {
                if (miniMap != null && miniMap.IsVisible)
                {
                    // The HTML minimap occupies the upper-right corner.
                    // Condense the formal scoreboard BELOW it rather than
                    // drawing another full-size box over the explored cells
                    // or the bottom-right firearm readout.
                    float rightX = Mathf.Max(10f, Screen.width - 325f);
                    float panelY = miniMap.PanelBottom + 3f;
                    bool pressureEnabled = run.Profile.PressureEnabled;
                    float panelHeight = pressureEnabled ? 97f : 75f;
                    GUI.color = new Color(.025f, .027f, .03f, .89f);
                    GUI.Box(new Rect(rightX,panelY,313f,panelHeight), GUIContent.none);
                    GUI.color = before;
                    GUI.Label(new Rect(rightX+10f,panelY+5f,292f,20f),
                              run.Profile.Name + "  ·  " +
                              (run.IsFinished
                                  ? (run.Won ? "ALL QUIET" : "CONSUMED")
                                  : "HUNT"), text);
                    if (run.Profile.BossQuota > 0)
                        GUI.Label(new Rect(rightX+210f,panelY+6f,94f,18f),
                                  "BOSS " + run.BossesRemaining + "/" + run.Profile.BossQuota, small);
                    GUI.Label(new Rect(rightX+10f,panelY+26f,295f,17f),
                              "REMAIN " + run.Remaining + "/" + run.Total +
                              "   SPAWN " + run.Spawned +
                              "   HEAD " + run.Headshots, small);
                    GUI.Label(new Rect(rightX+10f,panelY+44f,295f,17f),
                              "KILLS " + run.Kills +
                              "   SCORE " + run.Score +
                              "   COMBO ×" + Mathf.Max(1,run.Combo), small);
                    if (pressureEnabled)
                    {
                        GUI.Label(new Rect(rightX+10f,panelY+61f,295f,17f),
                                  "PRESSURE " + run.Pressure.ToString("F0") + "%  " +
                                  run.PressureState + "   HUNTERS " + run.ActiveHunters,
                                  small);
                        GUI.color = new Color(.22f,.15f,.15f);
                        GUI.DrawTexture(new Rect(rightX+10f,panelY+82f,288f,8f),
                                        Texture2D.whiteTexture);
                        GUI.color = run.Pressure >= 85f
                            ? new Color(.90f,.15f,.21f)
                            : run.Pressure >= 65f
                                ? new Color(.84f,.39f,.28f)
                                : new Color(.76f,.52f,.31f);
                        GUI.DrawTexture(new Rect(rightX+10f,panelY+82f,
                            288f*Mathf.Clamp01(run.Pressure/100f),8f),
                            Texture2D.whiteTexture);
                        GUI.color = before;
                    }
                    else
                    {
                        GUI.Label(new Rect(rightX+10f,panelY+61f,295f,13f),
                                  "TIME " +
                                  Mathf.FloorToInt(run.TimeElapsed/60f).ToString("00") +
                                  ":" + Mathf.FloorToInt(run.TimeElapsed%60f).ToString("00"),
                                  small);
                    }
                }
                else
                {
                float rightX = Mathf.Max(10f, Screen.width - 325f);
                GUI.color = new Color(.025f, .027f, .03f, .89f);
                GUI.Box(new Rect(rightX, 12f, 313f,
                                  run.Profile.PressureEnabled ? 152f : 116f),
                        GUIContent.none);
                GUI.color = before;
                GUI.Label(new Rect(rightX + 10f, 19f, 292f, 22f),
                          run.Profile.Name + "  ·  " +
                          (run.IsFinished ? (run.Won ? "ALL QUIET" : "CONSUMED") : "HUNT"),
                          text);
                GUI.Label(new Rect(rightX + 10f, 47f, 295f, 18f),
                          "REMAINING " + run.Remaining + " / " + run.Total +
                          "   SPAWNED " + run.Spawned, small);
                if(run.Profile.BossQuota > 0)
                    GUI.Label(new Rect(rightX + 210f, 19f, 96f, 22f),
                              "BOSS " + run.BossesRemaining + "/" + run.Profile.BossQuota, small);
                GUI.Label(new Rect(rightX + 10f, 67f, 295f, 19f),
                          "KILLS " + run.Kills + "   SCORE " + run.Score +
                          "   COMBO ×" + Mathf.Max(1, run.Combo), small);
                GUI.Label(new Rect(rightX + 10f, 88f, 295f, 18f),
                          "TIME " + Mathf.FloorToInt(run.TimeElapsed / 60f).ToString("00") +
                          ":" + Mathf.FloorToInt(run.TimeElapsed % 60f).ToString("00") +
                          "   HEAD " + run.Headshots, small);

                if (run.Profile.PressureEnabled)
                {
                    GUI.Label(new Rect(rightX + 10f, 108f, 280f, 17f),
                              "PRESSURE " + run.Pressure.ToString("F0") + "%  " +
                              run.PressureState + "   HUNTERS " + run.ActiveHunters,
                              small);
                    GUI.color = new Color(.22f, .15f, .15f, 1f);
                    GUI.DrawTexture(new Rect(rightX + 10f, 132f, 288f, 9f),
                                    Texture2D.whiteTexture);
                    GUI.color = run.Pressure >= 85f
                        ? new Color(.90f, .15f, .21f)
                        : run.Pressure >= 65f ? new Color(.84f, .39f, .28f)
                        : new Color(.76f, .52f, .31f);
                    GUI.DrawTexture(new Rect(rightX + 10f, 132f,
                                    288f * Mathf.Clamp01(run.Pressure / 100f), 9f),
                                    Texture2D.whiteTexture);
                    GUI.color = before;
                }
                } // no minimap: original full-size formal scoreboard
            }

            const string help = "F3 TUNE · M MAP · F10 CHECK\nF4-6 TEST · F7/8/9 RUN · R/T RESTART";
            string shownHelp = training != null && training.Active
                ? "1-5 SUMMON  ·  RMB/WHEEL SWITCH\nR RESET  ·  ESC PAUSE  ·  F3 TUNE"
                : help;
            if (training == null || !training.Active)
                GUI.Label(new Rect(16, Screen.height - 45,
                                   Mathf.Max(100f, Screen.width * .43f), 40f), shownHelp, small);
            // Training's dedicated panel already contains the controls;
            // duplicating help here would obscure it at 640x360.

            if (damageFlash > 0 && !isDead())
            {
                float duration = lastDamageGuarded ? GuardFlashDuration : DamageFlashDuration;
                float peakAlpha = lastDamageGuarded ? GuardFlashPeakAlpha : DamageFlashPeakAlpha;
                float fade = Mathf.Clamp01(damageFlash / duration);
                GUI.color = new Color(
                    lastDamageGuarded ? .23f : .90f,
                    lastDamageGuarded ? .68f : .025f,
                    lastDamageGuarded ? .78f : .045f,
                    peakAlpha * fade);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height),
                                Texture2D.whiteTexture);
                GUI.color = before;
            }
            // Draw after the damage-tint overlay, above it, but beneath
            // crosshair/menus. No collision, aim or input is modified.
            if (!isDead()) DrawHitRadiusReferences();

            if (run != null && run.IsFinished)
            {
                GUI.color = new Color(.045f, .015f, .02f, .94f);
                GUI.Box(new Rect(Screen.width / 2f - 230f,
                                 Screen.height / 2f - 112f, 460f, 225f),
                        GUIContent.none);
                GUI.color = before;
                GUIStyle center = new GUIStyle(text)
                {
                    alignment = TextAnchor.MiddleCenter, fontSize = 24
                };
                center.normal.textColor = run.Won
                    ? new Color32(225, 218, 207, 255)
                    : new Color32(181, 53, 62, 255);
                GUI.Label(new Rect(Screen.width / 2f - 215f,
                                   Screen.height / 2f - 94f, 430f, 37f),
                          run.Won ? "ALL QUIET" : "CONSUMED", center);
                center.fontSize = 17;
                GUI.Label(new Rect(Screen.width / 2f - 215f,
                                   Screen.height / 2f - 54f, 430f, 26f),
                          "GRADE " + run.Grade + "  ·  SCORE " + run.Score, center);
                center.fontSize = 13;
                GUI.Label(new Rect(Screen.width / 2f - 215f,
                                   Screen.height / 2f - 20f, 430f, 22f),
                          run.Profile.Name + "  ·  KILLS " + run.Kills +
                          "/" + run.Total + "  ·  HEAD " + run.Headshots +
                          "  ·  CLOSE " + run.CloseKills, center);
                GUI.Label(new Rect(Screen.width / 2f - 215f,
                                   Screen.height / 2f + 12f, 430f, 23f),
                          "MAX COMBO ×" + run.MaxCombo +
                          "    DAMAGE TAKEN " + run.DamageTaken.ToString("F0"), center);
                GUI.Label(new Rect(Screen.width / 2f - 215f,
                                   Screen.height / 2f + 62f, 430f, 30f),
                          "R NEW SEED    T SAME SEED    F7/F8/F9 MODE", center);
            }
            else if (!isDead())
            {
                GUIStyle crosshair = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontSize = 19 };
                crosshair.normal.textColor = Color.white;
                GUI.Label(new Rect(Screen.width / 2f - 16, Screen.height / 2f - 16, 32, 32), "+", crosshair);
                if (hitMarkerTime > 0f)
                {
                    // Four short strokes outside the original + crosshair.
                    // Pure GUI overlay: no change to raycast or recoil.
                    float x = Screen.width * .5f;
                    float y = Screen.height * .5f;
                    GUI.color = hitMarkerHeadshot
                        ? new Color(1f, .84f, .42f, Mathf.Clamp01(hitMarkerTime * 7f))
                        : new Color(1f, .96f, .91f, Mathf.Clamp01(hitMarkerTime * 8f));
                    GUI.DrawTexture(new Rect(x - 15f, y - 1f, 6f, 2f),
                                    Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x + 9f, y - 1f, 6f, 2f),
                                    Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x - 1f, y - 15f, 2f, 6f),
                                    Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(x - 1f, y + 9f, 2f, 6f),
                                    Texture2D.whiteTexture);
                    GUI.color = before;
                }
            }
            else
            {
                GUI.color = new Color(.05f, .01f, .02f, .93f);
                GUI.Box(new Rect(Screen.width / 2f - 200, Screen.height / 2f - 60, 400, 120),
                        GUIContent.none);
                GUI.color = before;
                GUIStyle center = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
                center.normal.textColor = new Color32(181, 53, 62, 255);
                GUI.Label(new Rect(Screen.width / 2f - 180, Screen.height / 2f - 45, 360, 35),
                          "CONSUMED", center);
                center.fontSize = 13;
                GUI.Label(new Rect(Screen.width / 2f - 180, Screen.height / 2f + 9, 360, 25),
                          "R = NEW SCHOOL    T = SAME SEED", center);
            }
        }

        private void OnDestroy()
        {
            if (health != null) health.Damaged -= OnDamage;
            if (weapon != null) weapon.ShotFired -= OnWeaponShot;
        }
    }
}
