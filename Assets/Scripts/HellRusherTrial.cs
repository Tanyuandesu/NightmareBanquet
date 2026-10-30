using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// F5-only Phase 4 Rusher test wave. The real staged queue, compositions,
    /// pressure and victory condition belong to Phase 7. This is intentionally
    /// not a replacement for the HTML's production enemy spawner.
    /// </summary>
    public sealed class HellRusherTrial : MonoBehaviour
    {
        private const int TargetCount = 3;
        private readonly List<HellRusherBrain> spawned = new List<HellRusherBrain>();
        private HellMapGenerator map;
        private HellRuntimeNavigation nav;
        private HellPlayerMotor player;
        private HellPlayerHealth playerHealth;
        private System.Random random;
        private int wave;
        public int Kills { get; private set; }
        public int AliveCount
        {
            get
            {
                int n = 0;
                foreach (var brain in spawned) if (brain != null && brain.Alive) n++;
                return n;
            }
        }

        public void Initialize(HellMapGenerator school, HellRuntimeNavigation navigation,
                               HellPlayerMotor motor, HellPlayerHealth health)
        {
            map = school;
            nav = navigation;
            player = motor;
            playerHealth = health;
            random = new System.Random(unchecked((int)(school.Seed ^ 0x298F343Du)));
            wave = 0;
            Kills = 0;
        }

        public void ResetForRun(HellMapGenerator school, HellRuntimeNavigation navigation)
        {
            Clear();
            map = school;
            nav = navigation;
            random = new System.Random(unchecked((int)(school.Seed ^ 0x298F343Du)));
            Kills = 0;
            wave = 0;
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.f5Key.wasPressedThisFrame)
                return;
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen || playerHealth == null || playerHealth.IsDead) return;
            HellRunDirector run = GetComponent<HellRunDirector>();
            if ((run != null && run.HasStarted) || HellTrainingArena.IsActive) return;
            if (AliveCount > 0) Clear();
            else SpawnWave();
        }

        private void SpawnWave()
        {
            Clear();
            if (nav == null || !nav.IsReady || map == null || player == null)
            {
                Debug.LogWarning("HELL F5: NavMesh unavailable; no Rusher trial spawned.");
                return;
            }
            wave++;
            var candidates = new List<Vector3>();
            var origin = player.transform.position;
            foreach (Vector2Int cell in map.WalkableCells)
            {
                Vector3 candidate = HellMapGenerator.CellCenter(cell.x, cell.y);
                float distance = Vector3.Distance(origin, candidate);
                if (distance < 2.6f || distance > 17f) continue;
                // Path checks run only on shortlisted candidates. Checking
                // every floor cell would cause avoidable F5 hitches.
                candidates.Add(candidate);
            }

            // Make at least one Rusher immediately visible if the current
            // room/corridor permits it. Other candidates remain randomized.
            // This changes only F5 diagnostics, never real enemy spawn rules.
            Vector3 bestVisible = Vector3.zero;
            float bestScore = float.NegativeInfinity;
            Vector3 facing = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
            foreach (Vector3 position in candidates)
            {
                Vector3 delta = position - origin;
                float distance = delta.magnitude;
                if (distance < 3f || distance > 9f) continue;
                Vector3 direction = delta / distance;
                float alignment = Vector3.Dot(facing, direction);
                if (alignment < .5f) continue;
                if (map.WallRayDistance(origin, direction, distance + .1f) < distance - .1f)
                    continue;
                float score = alignment * 10f - Mathf.Abs(distance - 5f);
                if (score > bestScore) { bestScore = score; bestVisible = position; }
            }
            if (bestScore > float.NegativeInfinity &&
                nav.TryProject(bestVisible, out Vector3 firstOnMesh) &&
                nav.HasCompletePath(origin, firstOnMesh))
                CreateRusher(firstOnMesh);

            // Test positions use a separate local PRNG. They do not consume the
            // seed generation stream or alter any layout cell.
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                Vector3 tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
            }

            foreach (Vector3 position in candidates)
            {
                if (spawned.Count >= TargetCount) break;
                bool tooClose = false;
                foreach (HellRusherBrain existing in spawned)
                    if (existing != null && Vector3.Distance(existing.transform.position, position) < 1.6f)
                    { tooClose = true; break; }
                if (tooClose) continue;
                if (!nav.TryProject(position, out Vector3 onMesh) ||
                    !nav.HasCompletePath(origin, onMesh)) continue;

                CreateRusher(onMesh);
            }

            Debug.Log("HELL F5 Rusher test wave: " + spawned.Count +
                      " / " + TargetCount + " agents; seed " + map.Seed);
        }

        private void CreateRusher(Vector3 position)
        {
            var root = new GameObject("F5 Rusher (test-only)");
            root.transform.position = position;
            // Agent is added after placement. All agents use the same
            // .23-radius geometry contract as the navigation bake.
            var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = HellEnemyTuning.RusherRadius;
            agent.height = .72f;
            if (!agent.isOnNavMesh)
            {
                // Unity can reject an agent created in a narrow passage using
                // its initial default dimensions; sample and warp after resize.
                if (!nav.TryProject(position, out Vector3 projected) ||
                    !agent.Warp(projected))
                {
                    Debug.LogWarning("HELL F5: could not place Rusher on NavMesh.");
                    root.SetActive(false);
                    Destroy(root);
                    return;
                }
            }
            root.AddComponent<HellEnemyHealth>();
            root.AddComponent<HellEnemyPerception>();
            root.AddComponent<HellEnemyMovement>();
            root.AddComponent<HellRusherCombat>();
            var brain = root.AddComponent<HellRusherBrain>();
            int seed = random.Next(1, int.MaxValue);
            brain.Initialize(map, nav, player, playerHealth, seed);
            brain.FirstDamaged += OnFirstHit;
            brain.Died += OnRusherDied;
            spawned.Add(brain);
        }

        private void OnFirstHit(HellRusherBrain source)
        {
            // HTML wake(): Easy calls 1 or 2 closest sleepers within 11 cells,
            // subject to a 6-active soft cap. Three test Rushers cannot hit cap.
            var sleepers = new List<HellRusherBrain>();
            foreach (var r in spawned)
                if (r != null && r != source && r.Alive && !r.Awake &&
                    Vector3.Distance(r.transform.position, source.transform.position) <=
                        HellEnemyTuning.EasyWakeRadius)
                    sleepers.Add(r);
            sleepers.Sort((a, b) => Vector3.Distance(a.transform.position, source.transform.position)
                .CompareTo(Vector3.Distance(b.transform.position, source.transform.position)));

            int wanted = random.NextDouble() < .58 ? 2 : 1;
            for (int i = 0; i < Mathf.Min(wanted, sleepers.Count); i++)
            {
                // HTML wake() perturbs the remembered player location +/- .75.
                Vector3 location = player.transform.position +
                    new Vector3(((float)random.NextDouble() - .5f) * 1.5f, 0,
                                ((float)random.NextDouble() - .5f) * 1.5f);
                sleepers[i].Alert(location);
            }
        }

        private void OnRusherDied(HellRusherBrain brain)
        {
            Kills++;
            // HTML kill(): on an Easy close-range kill (<=2.7 units) grant 6 HP.
            // This temporary trial handles the reward until the Phase 9
            // cross-archetype kill/score service takes ownership.
            if (brain != null && player != null && playerHealth != null &&
                Vector3.Distance(brain.transform.position, player.transform.position) <= 2.7f)
                playerHealth.Heal(6f);
        }

        public void Clear()
        {
            foreach (HellRusherBrain brain in spawned)
            {
                if (brain == null) continue;
                brain.FirstDamaged -= OnFirstHit;
                brain.Died -= OnRusherDied;
                brain.gameObject.SetActive(false);
                Destroy(brain.gameObject);
            }
            spawned.Clear();
        }

        private void OnDestroy() { Clear(); }
    }
}
