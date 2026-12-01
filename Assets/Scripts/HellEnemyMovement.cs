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
        // Step 4: localized individual behavior, not a synchronized squad AI.
        public static bool EnableLocalCrowdResponse = true;

        private const float CrowdRadius = 2.5f;
        private const int CrowdNeighborThreshold = 3;
        private const float CrowdCheckSpacing = .55f;
        private const float CrowdActionSeconds = 1.15f;
        private const float CrowdDecisionCooldown = 2.1f;
        private enum CrowdAction { None, Sidestep, Hold, BackOff }

        private const float TrafficRange = 1.75f;
        private const float TrafficCheckInterval = .22f;
        private const float SideStepDuration = 1.35f;
        private const float SideStepCooldown = 1.6f;
        private const int NormalAvoidancePriority = 50;
        private const int RetreatAvoidancePriority = 80;
        private static readonly List<HellEnemyMovement> Movers = new List<HellEnemyMovement>();

        internal static IReadOnlyList<HellEnemyMovement> ActiveMovers => Movers;

        private NavMeshAgent agent;
        private HellEnemyHealth health;
        private bool isBoss;
        private HellMapGenerator map;
        private HellRuntimeNavigation nav;
        private System.Random random;
        private System.Random crowdRandom;
        private CrowdAction crowdAction;
        private Vector3 crowdTarget;
        private float crowdUntil;
        private float nextCrowdDecision;
        private int crowdSideSteps;
        private int crowdHolds;
        private int crowdBackOffs;
        private int crowdIgnores;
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
        public static int ActiveCrowdResponses => CountCrowdStatistic(0);
        public static int LiveCrowdSidesteps => CountCrowdStatistic(1);
        public static int LiveCrowdHolds => CountCrowdStatistic(2);
        public static int LiveCrowdBackOffs => CountCrowdStatistic(3);
        public static int LiveCrowdIgnores => CountCrowdStatistic(4);

        private static int CountCrowdStatistic(int index)
        {
            int count = 0;
            foreach (HellEnemyMovement mover in Movers)
            {
                if (mover == null || !mover.Ready || mover.health == null ||
                    !mover.health.Alive) continue;
                switch (index)
                {
                    case 0:
                        if (EnableLocalCrowdResponse &&
                            Time.time < mover.crowdUntil &&
                            mover.crowdAction != CrowdAction.None) count++;
                        break;
                    case 1: count += mover.crowdSideSteps; break;
                    case 2: count += mover.crowdHolds; break;
                    case 3: count += mover.crowdBackOffs; break;
                    case 4: count += mover.crowdIgnores; break;
                }
            }
            return count;
        }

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
            burstSide = (randomSeed & 1) == 0 ? 1 : -1;
            nextSlide = nextBurst = Time.time + 1f + (randomSeed & 7) * .2f;
            CancelBurst();
            // Separate RNG preserves earlier wandering and panic sequences.
            crowdRandom = new System.Random(randomSeed ^ 0x35CA81D);
            crowdAction = CrowdAction.None;
            crowdTarget = transform.position;
            crowdUntil = 0f;
            nextCrowdDecision = Time.time + (float)crowdRandom.NextDouble() * .6f;
            crowdSideSteps = crowdHolds = crowdBackOffs = crowdIgnores = 0;
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<HellEnemyHealth>();
            isBoss = GetComponent<HellBossBrain>() != null;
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


        /// <summary>
        /// Called AFTER combat.Tick and AFTER the independent cowardice
        /// retreat handler. This only changes a short movement decision:
        /// it never mutes attacks, creates enemies, or overrides combat windups.
        /// Three OTHER living enemies within 2.5 cells count as local crowding.
        /// </summary>
        public bool TryLocalCrowdResponse(Vector3 playerPosition, float speed,
                                          bool canHoldAndFire, bool canBackOff)
        {
            if (!EnableLocalCrowdResponse || !Ready || health == null ||
                !health.Alive || isBoss || retreating)
            {
                CancelLocalCrowdResponse();
                return false;
            }

            Vector3 fromPlayer = transform.position - playerPosition;
            fromPlayer.y = 0f;
            // Close combat always has priority; never block a melee swing.
            if (fromPlayer.sqrMagnitude < 2.2f * 2.2f)
            {
                CancelLocalCrowdResponse();
                return false;
            }

            if (crowdAction != CrowdAction.None)
            {
                if (Time.time < crowdUntil)
                {
                    if (crowdAction == CrowdAction.Hold)
                    {
                        // If the player has left attack range, resume pursuit.
                        if (!canHoldAndFire)
                        {
                            CancelLocalCrowdResponse();
                            return false;
                        }
                        if (!agent.isStopped || agent.hasPath) Stop();
                        return true;
                    }
                    Vector3 remaining = crowdTarget - transform.position;
                    remaining.y = 0f;
                    if (remaining.sqrMagnitude > .4f * .4f)
                    {
                        Pursue(crowdTarget, speed, .25f);
                        return true;
                    }
                }
                CancelLocalCrowdResponse();
            }

            if (Time.time < nextCrowdDecision) return false;
            nextCrowdDecision = Time.time + CrowdCheckSpacing +
                                (float)crowdRandom.NextDouble() * .25f;
            int crowd = CountNearbyEnemies(transform.position, CrowdRadius);
            if (crowd < CrowdNeighborThreshold) return false;

            // Independent choices per enemy, per encounter with a crowd.
            // 30% sidestep, 25% hold-and-fire, 20% short withdrawal,
            // 25% ignore. Melee units cannot hold out of weapon range.
            float roll = (float)crowdRandom.NextDouble();
            if (roll >= .75f)
            {
                crowdIgnores++;
                nextCrowdDecision = Time.time + CrowdDecisionCooldown;
                return false;
            }

            if (roll < .30f || (roll < .55f && !canHoldAndFire))
            {
                if (!FindCrowdDestination(playerPosition, crowd, false,
                                          out Vector3 sidestep))
                    return DelayFailedCrowdAction();
                crowdTarget = sidestep;
                crowdAction = CrowdAction.Sidestep;
                crowdSideSteps++;
            }
            else if (roll < .55f)
            {
                crowdAction = CrowdAction.Hold;
                crowdHolds++;
            }
            else
            {
                if (!canBackOff ||
                    !FindCrowdDestination(playerPosition, crowd, true,
                                          out Vector3 backOff))
                    return DelayFailedCrowdAction();
                crowdTarget = backOff;
                crowdAction = CrowdAction.BackOff;
                crowdBackOffs++;
            }

            crowdUntil = Time.time + CrowdActionSeconds;
            nextCrowdDecision = crowdUntil + CrowdDecisionCooldown +
                                (float)crowdRandom.NextDouble() * .6f;
            if (crowdAction == CrowdAction.Hold)
            {
                Stop();
                return true;
            }
            Pursue(crowdTarget, speed, .25f);
            return true;
        }

        public void CancelLocalCrowdResponse()
        {
            crowdAction = CrowdAction.None;
            crowdUntil = 0f;
        }

        private bool DelayFailedCrowdAction()
        {
            // Invalid side routes never replace the original chase.
            nextCrowdDecision = Time.time + CrowdDecisionCooldown;
            return false;
        }

        private int CountNearbyEnemies(Vector3 position, float radius)
        {
            int count = 0;
            float sqrRadius = radius * radius;
            foreach (HellEnemyMovement other in Movers)
            {
                if (other == null || other == this || other.map != map ||
                    !other.Ready || other.health == null || !other.health.Alive ||
                    !other.gameObject.activeInHierarchy) continue;
                Vector3 difference = other.transform.position - position;
                difference.y = 0f;
                if (difference.sqrMagnitude <= sqrRadius) count++;
            }
            return count;
        }

        private bool FindCrowdDestination(Vector3 playerPosition, int currentNeighbors,
                                          bool backOff, out Vector3 destination)
        {
            destination = transform.position;
            if (nav == null || !nav.IsReady) return false;
            Vector3 away = transform.position - playerPosition;
            away.y = 0f;
            if (away.sqrMagnitude < .0001f) return false;
            away.Normalize();
            Vector3 lateral = Vector3.Cross(Vector3.up, away).normalized;
            float signOrder = crowdRandom.Next(2) == 0 ? 1f : -1f;
            float[] shifts = backOff
                ? new float[] { 1.4f, 2.1f, 2.6f }
                : new float[] { 1.4f, 1.9f, 2.5f };
            // Explore both sides only when valid floor space exists.
            for (int direction = 0; direction < 2; direction++)
            {
                float side = direction == 0 ? signOrder : -signOrder;
                foreach (float shift in shifts)
                {
                    Vector3 desired = transform.position + (backOff
                        ? away * shift + lateral * (side * .55f)
                        : lateral * (side * shift) + away * .3f);
                    if (!nav.TryProject(desired, out Vector3 projected)) continue;
                    Vector3 offset = projected - transform.position;
                    offset.y = 0f;
                    // Reject walls that NavMesh.SamplePosition snapped back
                    // onto the original corridor, and reject tiny "escapes".
                    if (offset.sqrMagnitude < 1.0f) continue;
                    Vector3 required = backOff ? away : lateral * side;
                    if (Vector3.Dot(offset, required) < (backOff ? .95f : .85f))
                        continue;
                    if (offset.sqrMagnitude > 3.2f * 3.2f) continue;
                    if (Occupied(projected)) continue;
                    if (CountNearbyEnemies(projected, CrowdRadius) >= currentNeighbors)
                        continue;
                    if (!nav.HasCompletePath(transform.position, projected))
                        continue;
                    destination = projected;
                    return true;
                }
            }
            return false;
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
            if (map == null) return false;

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
            if (EnableCorridorYielding && !isBoss && IsNarrowCell(transform.position))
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

        private float nextBurst, nextSlide, burstWindup, burstLeft;
        private Vector3 burstDirection;
        private int burstSide;

        public void CancelBurst()
        {
            burstLeft = burstWindup = 0f;
        }

        public bool BurstActive => burstLeft > 0f;

        public bool BeginBurst(Vector3 playerPosition, bool sideways, bool escaping = false, bool longApproach = false)
        {
            if (!Ready || BurstActive || Time.time < (sideways ? nextSlide : nextBurst)) return false;
            Vector3 forward = playerPosition - transform.position;
            forward.y = 0f;
            float distance = forward.magnitude;
            if (distance < .001f || (!escaping && (distance < (sideways ? 1.3f : 2.1f) ||
                distance > (longApproach ? 26f : sideways ? 4.5f : 5.2f)))) return false;
            forward /= distance;
            Vector3 direction = sideways
                ? (Vector3.Cross(Vector3.up, forward) * burstSide - forward * .35f).normalized
                : (escaping ? -forward : forward);
            float length = sideways ? 1.65f : (escaping ? 2.7f : Mathf.Min(2.7f, distance - .85f));
            if (sideways) nextSlide = Time.time + .45f;
            else nextBurst = Time.time + .45f;
            if (!BurstLaneClear(direction, length))
            {
                if (!sideways) return false;
                direction = (-Vector3.Cross(Vector3.up, forward) * burstSide - forward * .35f).normalized;
                if (!BurstLaneClear(direction, length)) return false;
            }
            burstDirection = direction;
            burstLeft = length;
            burstWindup = sideways ? .18f : .30f;
            if (sideways) nextSlide = Time.time + 5.5f;
            else nextBurst = Time.time + 6f;
            burstSide = -burstSide;
            Stop();
            HellCombatAudio.Play(HellSfx.Melee);
            return true;
        }

        private bool BurstLaneClear(Vector3 direction, float length)
        {
            Vector3 start = agent.nextPosition;
            if (agent.Raycast(start + direction * length, out _)) return false;
            foreach (var ally in Movers)
            {
                if (ally == this || ally == null || !ally.Ready) continue;
                Vector3 delta = ally.transform.position - start;
                delta.y = 0f;
                float along = Vector3.Dot(delta, direction);
                if (along <= 0f) continue;
                float gap = agent.radius + ally.agent.radius;
                if ((delta - direction * Mathf.Min(length, along)).sqrMagnitude < gap * gap)
                    return false;
            }
            return true;
        }

        public bool TickBurst(float dt, Transform target)
        {
            if (burstLeft <= 0f) return false;
            if (!Ready) { CancelBurst(); return false; }
            float wait = Mathf.Min(dt, burstWindup);
            burstWindup -= wait;
            float step = Mathf.Min(burstLeft, (dt - wait) * 9f);
            if (step <= 0f) return true;
            Vector3 delta = target.position - transform.position;
            delta.y = 0f;
            float nearest = Mathf.Clamp(Vector3.Dot(delta, burstDirection), 0f, step);
            if ((nearest > 0f && (delta - burstDirection * nearest).sqrMagnitude < .55f * .55f)
                || !BurstLaneClear(burstDirection, step))
            {
                CancelBurst();
                return true;
            }
            Lunge(transform.position + burstDirection, step);
            burstLeft -= step;
            return true;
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
            CancelBurst();
            CancelLocalCrowdResponse();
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
