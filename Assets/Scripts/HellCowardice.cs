using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Optional B experiment: panic is a temporary repositioning choice, not
    /// despawning, pacifying, or altering HP / cadence / pressure. Regular
    /// enemies only; Boss already has a separate retreat/blink state machine.
    /// This helper is owned by each enemy brain and does not need a GameObject.
    /// </summary>
    public sealed class HellCowardice
    {
        // Flip to false for the exact pre-B combat and movement behavior.
        public static bool Enabled = true;

        // Calibrated for the arithmetic mean of four ordinary enemy types:
        // Hard at Pressure=0 and default F3 speed: ~2.60 cells/second.
        // Preserve all original per-type movement-speed ratios.
        public const float RetreatSpeedMultiplier = 1.85f;

        private const float AttackPanicChance = .03f;
        private const float DamagePanicChance = .08f;
        private const float CriticalPanicChance = .35f;
        private const float CriticalHpRatio = .35f;
        private const float DamageEventWindow = .09f;
        private const float RecoverySeconds = 8f;

        private readonly Transform enemy;
        private readonly Transform player;
        private readonly HellEnemyHealth health;
        private readonly HellEnemyPerception perception;
        private readonly HellEnemyMovement movement;
        private readonly HellRuntimeNavigation navigation;
        private readonly System.Random random;
        private readonly float fearMultiplier;

        private bool criticalChecked;
        private float lastDamageRoll = float.NegativeInfinity;
        private float fleeUntil;
        private float nextPanicAllowed;
        private Vector3 fleeDestination;

        public bool FearfulPersonality => fearMultiplier > 1f;

        public bool Fleeing => Enabled && health != null && health.Alive &&
                               Time.time < fleeUntil;

        public HellCowardice(Transform self, Transform target, HellEnemyHealth hp,
                            HellEnemyPerception senses, HellEnemyMovement mover,
                            HellRuntimeNavigation nav, int seed)
        {
            enemy = self;
            player = target;
            health = hp;
            perception = senses;
            movement = mover;
            navigation = nav;
            random = new System.Random(seed ^ 0x41C0A2D);
            // Each enemy gets an independent personality without consuming
            // the movement/attack RNG streams. 15/55/25/5 percent weights.
            double personality = random.NextDouble();
            fearMultiplier = personality < .15 ? .5f :
                             personality < .70 ? 1f :
                             personality < .95 ? 1.5f : 2f;
        }

        /// <summary>
        /// Called from the brain's damage callback. A shotgun's multiple
        /// same-frame pellets get just one normal damage roll. The first
        /// critical-HP crossing is a separate one-time trigger.
        /// </summary>
        public void OnDamaged()
        {
            if (health == null) return;
            bool critical = !criticalChecked && health.Hp <= health.MaxHp * CriticalHpRatio;
            if (critical) criticalChecked = true;
            if (!Enabled || !health.Alive) return;

            bool newHit = Time.time - lastDamageRoll >= DamageEventWindow;
            if (newHit) lastDamageRoll = Time.time;
            if (!newHit && !critical) return;

            float hitChance = newHit ? Mathf.Clamp01(DamagePanicChance * fearMultiplier) : 0f;
            float lowChance = critical ? Mathf.Clamp01(CriticalPanicChance * fearMultiplier) : 0f;
            // Both events can occur on the same hit without two independent
            // flee rolls. Treat the chances as a combined event.
            TryPanic(1f - (1f - hitChance) * (1f - lowChance), critical);
        }

        // One attack means one melee resolution or one launched volley;
        // never one roll per pellet/projectile in a spread.
        public void OnAttacked()
        {
            TryPanic(AttackPanicChance * fearMultiplier, false);
        }

        public bool Tick(float baseSpeed)
        {
            if (movement == null) return false;
            if (!Fleeing || !movement.Ready)
            {
                movement.EndRetreat();
                return false;
            }
            Vector3 toGoal = fleeDestination - enemy.position;
            toGoal.y = 0f;
            if (toGoal.sqrMagnitude <= .6f * .6f)
            {
                movement.EndRetreat();
                movement.Stop();
                return true;
            }
            if (!movement.Retreat(fleeDestination, baseSpeed * RetreatSpeedMultiplier))
            {
                // No viable sidestep in a one-cell bottleneck: stay in the
                // fight instead of getting stuck in a retreat-only state.
                fleeUntil = Time.time;
                movement.EndRetreat();
                return false;
            }
            return true;
        }

        private void TryPanic(float probability, bool critical)
        {
            if (!Enabled || health == null || !health.Alive ||
                player == null || enemy == null || movement == null ||
                !movement.Ready || Fleeing || Time.time < nextPanicAllowed)
                return;
            if (random.NextDouble() >= Mathf.Clamp01(probability)) return;
            if (!FindRetreatDestination(out Vector3 destination)) return;

            movement.CancelBurst();
            fleeDestination = destination;
            float duration = critical
                ? 5f + (float)random.NextDouble() * 3f
                : 2.5f + (float)random.NextDouble() * 2f;
            fleeUntil = Time.time + duration;
            nextPanicAllowed = fleeUntil + RecoverySeconds;
            Debug.Log("HELL COWARD: " + enemy.name + " retreats for " +
                      duration.ToString("F1") + "s (critical=" + critical + ")");
        }

        private bool FindRetreatDestination(out Vector3 chosen)
        {
            chosen = enemy.position;
            if (navigation == null || !navigation.IsReady || perception == null)
                return false;

            Vector3 away = enemy.position - player.position;
            away.y = 0f;
            if (away.sqrMagnitude < .01f)
                away = enemy.forward;
            away.y = 0f;
            if (away.sqrMagnitude < .01f)
                away = Vector3.forward;
            away.Normalize();

            float playerDistance = Vector3.Distance(enemy.position, player.position);
            float[] angles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f };
            float[] lengths = { 4f, 6f, 8f };
            // Shuffle the left/right preference per retreat, avoiding a
            // hardcoded route that always favors one side of the corridor.
            float side = random.Next(2) == 0 ? 1f : -1f;
            float bestScore = float.NegativeInfinity;

            foreach (float length in lengths)
                foreach (float angle in angles)
                {
                    Vector3 direction = Quaternion.AngleAxis(angle * side, Vector3.up) * away;
                    Vector3 proposed = enemy.position + direction * length;
                    if (!navigation.TryProject(proposed, out Vector3 projected))
                        continue;
                    Vector3 planar = projected - enemy.position;
                    planar.y = 0f;
                    if (planar.sqrMagnitude < 2.5f * 2.5f) continue;

                    float nextDistance = Vector3.Distance(projected, player.position);
                    if (nextDistance < playerDistance + 1.5f) continue;
                    // A reachable destination is required. If there is no
                    // escape route, reject panic rather than run into a wall.
                    if (!navigation.HasCompletePath(enemy.position, projected))
                        continue;

                    float score = nextDistance - playerDistance;
                    if (!perception.HasLineOfSight(projected, player.position))
                        score += 2f;
                    score -= planar.magnitude * .06f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    chosen = projected;
                }
            return bestScore > float.NegativeInfinity;
        }
    }
}
