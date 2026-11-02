using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaninSokuJigoku
{
    /// <summary>
    /// NavMesh movement adapter. Enemy brains own combat decisions; this
    /// adapter handles pathing and an optional narrow-corridor traffic guard.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class HellEnemyMovement : MonoBehaviour
    {
        // Step 2 experiment. Turn off to restore original strafe / retreat routing.
        public static bool EnableCorridorYielding = true;

        private const float TrafficRange = 1.75f;
        private const float TrafficCheckInterval = .22f;
        private const float SideStepDuration = 1.35f;
        private const float SideStepCooldown = 1.6f;
        private const int NormalAvoidancePriority = 50;
        private const int RetreatAvoidancePriority = 80;
        private static readonly List<HellEnemyMovement> Movers = new List<HellEnemyMovement>();

        private NavMeshAgent agent;
        private HellEnemyHealth health;
        private HellMapGenerator map;
        private HellRuntimeNavigation nav;
        private System.Random random;
        private float nextRepath;
        private Vector3 lastTarget;
        private Vector3 wanderTarget;
        private float wanderTime;
        private Vector3 intendedDirection;
        private float lastIntentTime;
        private bool retreating;
        private float nextTrafficCheck;
        private Vector3 sideStepTarget;
        private float sideStepUntil;
        private float nextSideStepAllowed;
        private int sideSteps;
        private int retreatAborts;

        public bool Ready => agent != null && agent.enabled && agent.isOnNavMesh;
        public float RemainingDistance => Ready ? agent.remainingDistance : float.PositiveInfinity;
        public static int ActiveSideSteps
        {
            get
            {
                int count = 0;
                foreach (HellEnemyMovement mover in Movers)
                    if (mover != null && mover.Ready && mover.retreating &&
                        Time.time < mover.sideStepUntil)
                        count++;
                return count;
            }
        }
        public static int LiveSideStepEvents
        {
            get
            {
                int count = 0;
                foreach (HellEnemyMovement mover in Movers)
                    if (mover != null && mover.Ready) count += mover.sideSteps;
                return count;
            }
        }
        public static int LiveRetreatAborts
        {
            get
            {
                int count = 0;
                foreach (HellEnemyMovement mover in Movers)
                    if (mover != null && mover.Ready) count += mover.retreatAborts;
                return count;
            }
        }

        public void Initialize(HellMapGenerator school, HellRuntimeNavigation navigation, int randomSeed,
                               float agentRadius = HellEnemyTuning.RusherRadius)
        {
            map = school;
            nav = navigation;
            random = new System.Random(randomSeed);
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<HellEnemyHealth>();
            agent.radius = agentRadius;
            agent.height = .72f;
            agent.speed = HellEnemyTuning.RusherSpeed;
            agent.acceleration = 13f;
            agent.angularSpeed = 900f;
            agent.stoppingDistance = .2f;
            agent.autoBraking = true;
            agent.updateRotation = false;
            agent.updateUpAxis = false;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.avoidancePriority = NormalAvoidancePriority;
            lastTarget = transform.position;
            wanderTarget = transform.position;
            wanderTime = nextRepath = nextTrafficCheck = 0f;
            lastIntentTime = float.NegativeInfinity;
            intendedDirection = Vector3.zero;
            retreating = false;
            sideStepUntil = nextSideStepAllowed = 0f;
            sideSteps = retreatAborts = 0;
            if (!Movers.Contains(this)) Movers.Add(this);
        }

        private void OnEnable()
        {
            if (map != null && !Movers.Contains(this)) Movers.Add(this);
        }

        private void OnDisable()
        {
            Movers.Remove(this);
        }

        private void OnDestroy()
        {
            Movers.Remove(this);
        }

        public void Pursue(Vector3 target, float speed, float stopDistance = .15f)
        {
            if (!Ready) return;
            agent.speed = Mathf.Max(.01f, speed);
            agent.stoppingDistance = stopDistance;
            RecordIntent(target - transform.position);
            // Stop() resets the path. Even inside the usual repath window,
            // restart a pursuit when there is no valid current path.
            if (Time.time < nextRepath && (target - lastTarget).sqrMagnitude < .4f &&
                !agent.isStopped && agent.hasPath)
                return;
            if (nav.TryProject(target, out Vector3 end))
            {
                agent.isStopped = false;
                agent.SetDestination(end);
                lastTarget = target;
                nextRepath = Time.time + .22f;
            }
        }

        /// <summary>
        /// Called only for ordinary enemies in HellCowardice. When a retreat
        /// conflicts with an oncoming pursuer at a one-cell bottleneck, seek
        /// a genuine reachable side pocket. If none exists, end the retreat
        /// instead of permanently pushing both agents into one another.
        /// Returns false to let the brain resume its ordinary combat AI.
        /// </summary>
        public bool Retreat(Vector3 destination, float speed)
        {
            if (!Ready) return false;
            if (!EnableCorridorYielding)
            {
                EndRetreat();
                Pursue(destination, speed, .35f);
                return true;
            }

            retreating = true;
            agent.avoidancePriority = RetreatAvoidancePriority;
            if (Time.time < sideStepUntil)
            {
                Vector3 remaining = sideStepTarget - transform.position;
                remaining.y = 0f;
                if (remaining.sqrMagnitude > .35f * .35f)
                {
                    Pursue(sideStepTarget, speed, .25f);
                    return true;
                }
                sideStepUntil = 0f;
            }

            if (Time.time >= nextTrafficCheck)
            {
                nextTrafficCheck = Time.time + TrafficCheckInterval;
                if (HasOncomingTraffic(destination) &&
                    Time.time >= nextSideStepAllowed)
                {
                    if (FindSidePocket(destination, out Vector3 pocket))
                    {
                        sideStepTarget = pocket;
                        sideStepUntil = Time.time + SideStepDuration;
                        nextSideStepAllowed = Time.time + SideStepCooldown;
                        sideSteps++;
                        Pursue(sideStepTarget, speed, .25f);
                        return true;
                    }
                    retreatAborts++;
                    EndRetreat();
                    return false;
                }
            }

            Pursue(destination, speed, .35f);
            return true;
        }

        public void EndRetreat()
        {
            if (agent != null && agent.enabled)
                agent.avoidancePriority = NormalAvoidancePriority;
            retreating = false;
            sideStepUntil = 0f;
        }

        private bool HasOncomingTraffic(Vector3 destination)
        {
            if (map == null || (!IsNarrowCell(transform.position) &&
                                !IsNarrowCell(destination)))
                return false;

            Vector3 direction = destination - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < .01f) return false;
            direction.Normalize();

            foreach (HellEnemyMovement other in Movers)
            {
                if (other == null || other == this || other.map != map ||
                    !other.Ready || other.health == null || !other.health.Alive ||
                    !other.gameObject.activeInHierarchy || other.retreating)
                    continue;

                Vector3 towardsOther = other.transform.position - transform.position;
                towardsOther.y = 0f;
                float sqrDistance = towardsOther.sqrMagnitude;
                if (sqrDistance > TrafficRange * TrafficRange || sqrDistance < .0001f)
                    continue;
                if (Vector3.Dot(towardsOther.normalized, direction) < .3f)
                    continue;
                if (!IsNarrowCell(transform.position) &&
                    !IsNarrowCell(other.transform.position))
                    continue;

                Vector3 intention = other.IntendedTravel();
                // Oncoming means the pursuer wants to come toward us;
                // very close stationary attackers are also physical blockers.
                if ((intention.sqrMagnitude > .01f &&
                     Vector3.Dot(intention, direction) < -.25f) ||
                    sqrDistance < .8f * .8f)
                    return true;
            }
            return false;
        }

        private Vector3 IntendedTravel()
        {
            if (Ready && !agent.isStopped)
            {
                Vector3 velocity = agent.desiredVelocity;
                velocity.y = 0f;
                if (velocity.sqrMagnitude > .01f) return velocity.normalized;
            }
            if (Time.time - lastIntentTime < .45f && intendedDirection.sqrMagnitude > .01f)
                return intendedDirection;
            return Vector3.zero;
        }

        private bool FindSidePocket(Vector3 retreatDestination, out Vector3 pocket)
        {
            pocket = transform.position;
            if (nav == null || !nav.IsReady) return false;
            Vector3 forward = retreatDestination - transform.position;
            forward.y = 0f;
            if (forward.sqrMagnitude < .01f) return false;
            forward.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            float directionOrder = random.Next(2) == 0 ? 1f : -1f;
            float[] distances = { 1.25f, 1.8f, 2.4f };
            float basePlayerDistance = Vector3.Distance(transform.position, retreatDestination);
            for (int signIndex = 0; signIndex < 2; signIndex++)
            {
                float sign = signIndex == 0 ? directionOrder : -directionOrder;
                foreach (float distance in distances)
                {
                    Vector3 candidate = transform.position + side * (sign * distance);
                    if (!nav.TryProject(candidate, out Vector3 projected)) continue;
                    Vector3 offset = projected - transform.position;
                    offset.y = 0f;
                    // SamplePosition may snap a blocked candidate straight
                    // back into the same corridor. That is not a side pocket.
                    if (Vector3.Dot(offset, side * sign) < .85f) continue;
                    if (!nav.HasCompletePath(transform.position, projected)) continue;
                    // Avoid unnecessary lengthy detours to reach a side pocket.
                    if (offset.sqrMagnitude > 3.2f * 3.2f) continue;
                    if (Occupied(projected)) continue;
                    // The primary retreat is still resumed after the sidestep.
                    // No change to HP, attacks, Pressure or spawn counts.
                    pocket = projected;
                    return true;
                }
            }
            return false;
        }

        private bool Occupied(Vector3 candidate)
        {
            foreach (HellEnemyMovement other in Movers)
            {
                if (other == null || other == this || !other.Ready ||
                    other.map != map || other.health == null || !other.health.Alive)
                    continue;
                Vector3 delta = other.transform.position - candidate;
                delta.y = 0f;
                if (delta.sqrMagnitude < 1f) return true;
            }
            return false;
        }

        private bool IsNarrowCell(Vector3 position)
        {
            if (map == null) return false;
            int x = Mathf.FloorToInt(position.x / HellWorldScale.Cell);
            int y = Mathf.FloorToInt(-position.z / HellWorldScale.Cell);
            if (map.IsWall(x, y)) return false;
            int adjacent = 0;
            if (!map.IsWall(x - 1, y)) adjacent++;
            if (!map.IsWall(x + 1, y)) adjacent++;
            if (!map.IsWall(x, y - 1)) adjacent++;
            if (!map.IsWall(x, y + 1)) adjacent++;
            return adjacent <= 2;
        }

        private void RecordIntent(Vector3 direction)
        {
            direction.y = 0f;
            intendedDirection = direction.sqrMagnitude > .0001f ?
                direction.normalized : Vector3.zero;
            lastIntentTime = Time.time;
        }

        public void Strafe(Vector3 playerPosition, float speed, int side)
        {
            if (!Ready) return;
            Vector3 toPlayer = playerPosition - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < .001f) return;
            Vector3 tangent = Vector3.Cross(Vector3.up, toPlayer.normalized) *
                              (side * speed * Time.deltaTime);
            if (EnableCorridorYielding && IsNarrowCell(transform.position))
            {
                Vector3 facing = tangent.normalized;
                if (!ValidLateral(facing))
                {
                    if (ValidLateral(-facing)) tangent = -tangent;
                    else
                    {
                        // Do not reset and push a NavMeshAgent into the same
                        // wall every frame. Combat.Tick() still runs normally.
                        Stop();
                        return;
                    }
                }
            }
            RecordIntent(tangent);
            agent.isStopped = false;
            agent.ResetPath();
            agent.Move(tangent);
        }

        private bool ValidLateral(Vector3 direction)
        {
            if (nav == null || !nav.IsReady || direction.sqrMagnitude < .01f)
                return false;
            const float probe = .7f;
            Vector3 proposed = transform.position + direction * probe;
            if (!nav.TryProject(proposed, out Vector3 projected)) return false;
            Vector3 offset = projected - transform.position;
            offset.y = 0f;
            return Vector3.Dot(offset, direction) > .44f &&
                   nav.HasCompletePath(transform.position, projected);
        }

        public void Wander(float patrolSpeed)
        {
            if (!Ready || map == null) return;
            float dist = Vector3.Distance(transform.position, wanderTarget);
            if (Time.time >= wanderTime || dist < .3f)
            {
                bool selected = false;
                for (int i = 0; i < 80; i++)
                {
                    double angle = random.NextDouble() * Math.PI * 2;
                    float radius = 2f + (float)random.NextDouble() * 5f;
                    Vector3 dest = transform.position +
                        new Vector3(Mathf.Cos((float)angle), 0, Mathf.Sin((float)angle)) * radius;
                    int x = Mathf.FloorToInt(dest.x);
                    int y = Mathf.FloorToInt(-dest.z);
                    if (map.IsWall(x, y)) continue;
                    if (!nav.TryProject(dest, out Vector3 projected) ||
                        !nav.HasCompletePath(transform.position, projected)) continue;
                    wanderTarget = projected;
                    selected = true;
                    break;
                }
                if (!selected) wanderTarget = transform.position;
                wanderTime = Time.time + 2f + (float)random.NextDouble() * 4f;
            }
            Pursue(wanderTarget, patrolSpeed, .25f);
        }

        public void Stop()
        {
            if (!Ready) return;
            agent.isStopped = true;
            agent.ResetPath();
            intendedDirection = Vector3.zero;
            lastIntentTime = float.NegativeInfinity;
        }

        public void Lunge(Vector3 towards, float distance)
        {
            if (!Ready) return;
            Vector3 planar = towards - transform.position;
            planar.y = 0f;
            if (planar.sqrMagnitude < 1e-5f) return;
            bool wasStopped = agent.isStopped;
            agent.isStopped = false;
            agent.Move(planar.normalized * distance);
            agent.isStopped = wasStopped;
        }

        public void Disable()
        {
            if (agent == null) return;
            if (agent.enabled)
            {
                Stop();
                EndRetreat();
                agent.enabled = false;
            }
            Movers.Remove(this);
        }
    }
}
