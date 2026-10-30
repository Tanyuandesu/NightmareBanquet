using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// F6 opt-in mixed enemy trial, distinct from F5's original three Rushers.
    /// Phase 7 owns real spawn queue, type deck, pressure and win condition.
    /// </summary>
    public sealed class HellRangedEnemyTrial : MonoBehaviour
    {
        private readonly List<HellRangedEnemyBrain> enemies = new List<HellRangedEnemyBrain>();
        private HellMapGenerator map;
        private HellRuntimeNavigation nav;
        private HellPlayerMotor player;
        private HellPlayerHealth playerHealth;
        private HellEnemyProjectileField projectiles;
        private System.Random random;

        public int Kills { get; private set; }
        public int AliveCount
        {
            get
            {
                int count = 0;
                foreach (var e in enemies) if (e != null && e.Alive) count++;
                return count;
            }
        }

        public void Initialize(HellMapGenerator school, HellRuntimeNavigation navigation,
                               HellPlayerMotor motor, HellPlayerHealth hp,
                               HellEnemyProjectileField bullets)
        {
            player = motor;
            playerHealth = hp;
            projectiles = bullets;
            ResetForRun(school, navigation);
        }

        public void ResetForRun(HellMapGenerator school, HellRuntimeNavigation navigation)
        {
            Clear();
            map = school;
            nav = navigation;
            random = new System.Random(unchecked((int)(school.Seed ^ 0x7211AABEu)));
            Kills = 0;
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.f6Key.wasPressedThisFrame)
                return;
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen || playerHealth == null || playerHealth.IsDead) return;
            HellRunDirector run = GetComponent<HellRunDirector>();
            if ((run != null && run.HasStarted) || HellTrainingArena.IsActive) return;
            if (AliveCount > 0) Clear();
            else SpawnMixedTrial();
        }

        private void SpawnMixedTrial()
        {
            Clear();
            if (map == null || nav == null || !nav.IsReady || player == null ||
                projectiles == null)
            {
                Debug.LogWarning("HELL F6: missing map, NavMesh or projectile service");
                return;
            }

            Vector3 origin = player.transform.position;
            Vector3 facing = player.transform.forward;
            facing.y = 0;
            facing.Normalize();

            List<Vector3> candidates = new List<Vector3>();
            foreach (Vector2Int cell in map.WalkableCells)
            {
                Vector3 pos = HellMapGenerator.CellCenter(cell.x, cell.y);
                float dist = Vector3.Distance(pos, origin);
                if (dist < 3.1f || dist > 17.5f) continue;
                candidates.Add(pos);
            }

            HellEnemyKind[] kinds = {
                HellEnemyKind.Shooter, HellEnemyKind.Prefect, HellEnemyKind.Warden
            };
            foreach (HellEnemyKind kind in kinds)
            {
                float ideal = kind == HellEnemyKind.Shooter ? 7f :
                              kind == HellEnemyKind.Prefect ? 10f : 5.5f;
                // Prefer forward, reachable samples, but permit behind-player
                // locations when the current room has no line to a far cell.
                // Path testing is capped to avoid an F6 stall.
                candidates.Sort((a,b) =>
                {
                    float scoreA = Score(a, origin, facing, ideal);
                    float scoreB = Score(b, origin, facing, ideal);
                    return scoreA.CompareTo(scoreB);
                });

                int inspected = 0;
                foreach (Vector3 position in candidates)
                {
                    if (++inspected > 80) break;
                    bool overlapping = false;
                    foreach (HellRangedEnemyBrain prev in enemies)
                        if (prev != null &&
                            Vector3.Distance(prev.transform.position, position) < 1.8f)
                        { overlapping = true; break; }
                    if (overlapping) continue;
                    if (!nav.TryProject(position, out Vector3 onMesh) ||
                        !nav.HasCompletePath(origin, onMesh)) continue;
                    Create(kind, onMesh);
                    break;
                }
            }

            Debug.Log("HELL F6: spawned " + enemies.Count +
                      " HTML enemy archetypes (Shooter/Prefect/Warden)");
        }

        private static float Score(Vector3 point, Vector3 origin,
                                   Vector3 forward, float preferredDistance)
        {
            Vector3 dir = point - origin;
            float length = dir.magnitude;
            float dot = length > .01f ? Vector3.Dot(dir / length, forward) : -1f;
            return Mathf.Abs(length - preferredDistance) * 1.2f - dot * 5f;
        }

        private void Create(HellEnemyKind kind, Vector3 position)
        {
            var root = new GameObject("F6 " + kind + " (test-only)");
            root.transform.position = position;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = HellEnemyArchetypes.Radius(kind);
            agent.height = .72f;
            if (!agent.isOnNavMesh)
            {
                if (!nav.TryProject(position, out Vector3 projected) ||
                    !agent.Warp(projected))
                {
                    Debug.LogWarning("HELL F6: " + kind + " cannot warp to NavMesh");
                    root.SetActive(false);
                    Destroy(root);
                    return;
                }
            }
            root.AddComponent<HellEnemyHealth>();
            root.AddComponent<HellEnemyPerception>();
            root.AddComponent<HellEnemyMovement>();
            root.AddComponent<HellRangedEnemyCombat>();
            var brain = root.AddComponent<HellRangedEnemyBrain>();
            brain.Initialize(kind, map, nav, player, playerHealth,
                             projectiles, random.Next(1, int.MaxValue));
            brain.FirstDamaged += OnFirstHit;
            brain.Died += OnEnemyDied;
            enemies.Add(brain);
        }

        private void OnFirstHit(HellRangedEnemyBrain source)
        {
            // Easy wake() asks 1 or 2 sleepers within 11 units, using the
            // same rules and separate diagnostic RNG as F5 Rusher trial.
            List<HellRangedEnemyBrain> sleepers = new List<HellRangedEnemyBrain>();
            foreach (var e in enemies)
                if (e != null && e != source && e.Alive && !e.AwakeToPlayer &&
                    Vector3.Distance(e.transform.position, source.transform.position) <= 11f)
                    sleepers.Add(e);
            sleepers.Sort((a,b) =>
                Vector3.Distance(a.transform.position, source.transform.position)
                .CompareTo(Vector3.Distance(b.transform.position, source.transform.position)));
            int amount = random.NextDouble() < .58 ? 2 : 1;
            for (int i=0; i<Mathf.Min(amount, sleepers.Count); i++)
            {
                Vector3 remembered = player.transform.position +
                    new Vector3(((float)random.NextDouble()-.5f)*1.5f,0,
                                ((float)random.NextDouble()-.5f)*1.5f);
                sleepers[i].Alert(remembered);
            }
        }

        private void OnEnemyDied(HellRangedEnemyBrain source)
        {
            Kills++;
            if (source != null && player != null && playerHealth != null &&
                Vector3.Distance(source.transform.position, player.transform.position) <= 2.7f)
                playerHealth.Heal(6f); // HTML Easy close kill
        }

        public void Clear()
        {
            foreach (var e in enemies)
            {
                if (e == null) continue;
                e.FirstDamaged -= OnFirstHit;
                e.Died -= OnEnemyDied;
                e.gameObject.SetActive(false);
                Destroy(e.gameObject);
            }
            enemies.Clear();
            // The test wave should not leave a hidden projectile volley behind.
            if (projectiles != null) projectiles.Clear();
        }

        private void OnDestroy() { Clear(); }
    }
}
