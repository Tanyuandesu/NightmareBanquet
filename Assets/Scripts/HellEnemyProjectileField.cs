using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Port of HTML projectile()/updateShots(): planar bullets in the same
    /// logical X/-Z school grid; each substep <= .07 units prevents tunneling.
    /// No physics Rigidbody, no bullet collection mutation during enemy death.
    /// One service shared by Shooter, Prefect, Warden and future Boss.
    /// </summary>
    public sealed class HellEnemyProjectileField : MonoBehaviour
    {
        private sealed class Shot
        {
            public Vector3 Position, Velocity;
            public float Radius, Damage, Life;
            public HellProjectileVisualFactory.Visual View;
            public HellShotKind Kind;
        }
        public enum HellShotKind { Orb, Rail, Warden, Boss, BossRail }
        private readonly List<Shot> shots = new List<Shot>();
        private HellMapGenerator map;
        private HellPlayerHealth player;
        private Transform playerTransform;
        private HellProjectileVisualFactory visuals;
        private Camera playerCamera;
        public int ActiveCount => shots.Count;

        public void Initialize(HellMapGenerator world, HellPlayerHealth hp)
        {
            map = world;
            player = hp;
            playerTransform = hp.transform;
            var motor = hp.GetComponent<HellPlayerMotor>();
            playerCamera = motor != null ? motor.View : Camera.main;
            if (visuals == null) visuals = new HellProjectileVisualFactory();
        }

        public void Fire(Vector3 from, Vector3 flatDirection, float speed, float damage,
                         HellShotKind kind)
        {
            if (map == null || player == null || player.IsDead) return;
            flatDirection.y = 0;
            if (flatDirection.sqrMagnitude < .00001f) return;
            Vector3 direction = flatDirection.normalized;
            bool rail = kind == HellShotKind.Rail || kind == HellShotKind.BossRail;
            float radius = rail ? .075f : kind == HellShotKind.Warden ? .14f :
                           kind == HellShotKind.Boss ? .12f : .11f;
            Vector3 position = from + direction * .38f;
            position.y = 0;

            var shot = new Shot
            {
                Position = position, Velocity = direction * speed,
                Damage = damage, Radius = radius, Life = rail ? 1.65f : 6f,
                Kind = kind
            };
            // No collider/mesh/light is used for projectile gameplay.
            // Visual size/shape changes cannot modify collision radius.
            shot.View = visuals.Create(kind, transform);
            visuals.Place(shot.View, shot.Position, shot.Velocity, playerCamera);
            shots.Add(shot);
            // One audio pulse per volley (rate-limited in the sound bank).
            HellCombatAudio.Play(rail ? HellSfx.Rail : HellSfx.Orb);
        }

        private void Update()
        {
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen) return;
            if (map == null || player == null || playerTransform == null) return;
            if (player.IsDead) { Clear(); return; }
            float dt = Time.deltaTime;
            // Never mutate this collection from an enemy/game-death callback.
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                shot.Life -= dt;
                bool remove = shot.Life <= 0;
                if (!remove)
                {
                    float distance = shot.Velocity.magnitude * dt;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .07f));
                    Vector3 step = shot.Velocity * (dt / steps);
                    for (int j = 0; j < steps; j++)
                    {
                        Vector3 candidate = shot.Position + step;
                        if (map.IsWall(Mathf.FloorToInt(candidate.x),
                                       Mathf.FloorToInt(-candidate.z)))
                        { remove = true; break; }

                        shot.Position = candidate;
                        Vector3 playerOffset = playerTransform.position - candidate;
                        playerOffset.y = 0;
                        if (playerOffset.magnitude < HellWorldScale.PlayerColliderRadius + shot.Radius)
                        {
                            player.TakeDamage(shot.Damage);
                            remove = true;
                            break;
                        }
                    }
                }
                if (remove)
                {
                    DestroyVisual(shot);
                    shots.RemoveAt(i);
                }
                else if (shot.View != null)
                {
                    visuals.Place(shot.View, shot.Position, shot.Velocity, playerCamera);
                }
            }
        }

        private static void DestroyVisual(Shot shot)
        {
            if (shot.View != null)
            {
                shot.View.Release();
                shot.View = null;
            }
        }

        public void Clear()
        {
            foreach (Shot shot in shots) DestroyVisual(shot);
            shots.Clear();
        }

        public void ResetForRun(HellMapGenerator world)
        {
            Clear();
            map = world;
        }

        private void OnDestroy()
        {
            Clear();
            if (visuals != null)
            {
                visuals.Dispose();
                visuals = null;
            }
        }
    }
}
