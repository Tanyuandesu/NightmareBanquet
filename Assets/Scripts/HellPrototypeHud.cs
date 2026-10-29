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

        public void Bind(HellPlayerHealth playerHealth, Func<uint> seedGetter,
                         Func<int> sizeGetter, Func<bool> deathGetter,
                         HellWeaponController revolver, HellPracticeRange debugRange,
                         HellRusherTrial rusherTrial, HellRangedEnemyTrial rangedTrial,
                         HellEnemyProjectileField projectileField)
        {
            health = playerHealth;
            currentSeed = seedGetter;
            mapSize = sizeGetter;
            isDead = deathGetter;
            weapon = revolver;
            practice = debugRange;
            rushers = rusherTrial;
            ranged = rangedTrial;
            bullets = projectileField;
        }

        private void OnGUI()
        {
            if (health == null || currentSeed == null || mapSize == null || isDead == null) return;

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
            GUI.Box(new Rect(11, 11, 330, 210), GUIContent.none);
            GUI.color = before;
            GUI.Label(new Rect(20, 17, 310, 22), "EASY    HP " +
                      Mathf.CeilToInt(health.CurrentHp) + " / " + Mathf.CeilToInt(health.MaxHp), text);

            float ratio = Mathf.Clamp01(health.CurrentHp / health.MaxHp);
            GUI.color = new Color(.18f, .10f, .11f);
            GUI.DrawTexture(new Rect(20, 44, 300, 11), Texture2D.whiteTexture);
            GUI.color = new Color(.73f, .17f, .21f);
            GUI.DrawTexture(new Rect(20, 44, 300 * ratio, 11), Texture2D.whiteTexture);
            GUI.color = before;

            GUI.Label(new Rect(20, 61, 313, 18), "SEED " + currentSeed() +
                      "    MAP " + mapSize() + " x " + mapSize(), small);
            GUI.Label(new Rect(20, 80, 310, 18), "PHASE 5  /  FOUR ENEMY TYPES", small);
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
            if (weapon != null)
            {
                GUIStyle right = new GUIStyle(text)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontSize = 15
                };
                right.normal.textColor = new Color32(224, 216, 196, 255);
                GUI.Label(new Rect(Screen.width - 340, Screen.height - 94, 322, 23),
                          "01 · REVOLVER", right);
                right.fontSize = 11;
                GUI.Label(new Rect(Screen.width - 340, Screen.height - 71, 322, 20),
                          "INFINITE · 44 DMG · HITS " + weapon.HitCount + "/" + weapon.ShotCount, right);
                if (practice != null && practice.LiveTargetCount > 0)
                {
                    GUI.Label(new Rect(Screen.width - 340, Screen.height - 117, 322, 20),
                              "F4 DEBUG TARGETS ACTIVE: " + practice.LiveTargetCount, right);
                }
            }

            const string help = "CLICK Lock Mouse  ·  LMB Fire  ·  F4 Targets  ·  F5 Rushers  ·  F6 Ranged Types  ·  ESC Unlock  ·  WASD Move  ·  R New  ·  T Same";
            GUI.Label(new Rect(16, Screen.height - 30, Screen.width - 32, 24), help, small);

            if (!isDead())
            {
                GUIStyle crosshair = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontSize = 19 };
                crosshair.normal.textColor = Color.white;
                GUI.Label(new Rect(Screen.width / 2f - 16, Screen.height / 2f - 16, 32, 32), "+", crosshair);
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

    }
}
