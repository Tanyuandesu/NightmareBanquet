using System;
using UnityEngine;
using UnityEngine.AI;

namespace TaninSokuJigoku
{
    /// <summary>
    /// NavMesh movement adapter. Rusher brain selects a destination while this
    /// component handles corridor navigation, path refresh and wandering.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class HellEnemyMovement : MonoBehaviour
    {
        private NavMeshAgent agent;
        private HellMapGenerator map;
        private HellRuntimeNavigation nav;
        private System.Random random;
        private float nextRepath;
        private Vector3 lastTarget;
        private Vector3 wanderTarget;
        private float wanderTime;

        public bool Ready => agent != null && agent.enabled && agent.isOnNavMesh;
        public float RemainingDistance => Ready ? agent.remainingDistance : float.PositiveInfinity;

        public void Initialize(HellMapGenerator school, HellRuntimeNavigation navigation, int randomSeed,
                               float agentRadius = HellEnemyTuning.RusherRadius)
        {
            map = school;
            nav = navigation;
            random = new System.Random(randomSeed);
            agent = GetComponent<NavMeshAgent>();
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
            agent.avoidancePriority = 50;
            lastTarget = transform.position;
            wanderTarget = transform.position;
            wanderTime = 0;
            nextRepath = 0;
        }

        public void Pursue(Vector3 target, float speed, float stopDistance = .15f)
        {
            if (!Ready) return;
            agent.speed = Mathf.Max(.01f, speed);
            agent.stoppingDistance = stopDistance;
            if (Time.time < nextRepath && (target - lastTarget).sqrMagnitude < .4f) return;
            if (nav.TryProject(target, out Vector3 end))
            {
                agent.isStopped = false;
                agent.SetDestination(end);
                lastTarget = target;
                nextRepath = Time.time + .22f;
            }
        }

        public void Strafe(Vector3 playerPosition, float speed, int side)
        {
            if (!Ready) return;
            Vector3 toPlayer = playerPosition - transform.position;
            toPlayer.y = 0;
            if (toPlayer.sqrMagnitude < .001f) return;
            Vector3 tangent = Vector3.Cross(Vector3.up, toPlayer.normalized) *
                              (side * speed * Time.deltaTime);
            agent.isStopped = false;
            agent.ResetPath();
            agent.Move(tangent);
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
        }

        public void Lunge(Vector3 towards, float distance)
        {
            if (!Ready) return;
            Vector3 planar = towards - transform.position;
            planar.y = 0;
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
                agent.enabled = false;
            }
        }
    }
}
