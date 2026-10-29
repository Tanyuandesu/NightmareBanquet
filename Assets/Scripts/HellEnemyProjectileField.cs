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
            // Amber/Warden bullets only: visually exist at their launch
            // positions, but do not advance or damage until HoldRemaining=0.
            public float HoldRemaining;
            // Boss purple fan only. Degrees rotate around Unity world-up
            // every physics substep while RemainingTurnDegrees > 0.
            public float TurnDegreesPerSecond, RemainingTurnDegrees;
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
        public int DelayedAmberCount
        {
            get
            {
                int count = 0;
                foreach (Shot shot in shots)
                    if (shot.Kind == HellShotKind.Warden &&
                        shot.HoldRemaining > 0f) count++;
                return count;
            }
        }
        public int ActiveBossArcCount
        {
            get
            {
                int count = 0;
                foreach (Shot shot in shots)
                    if (shot.Kind == HellShotKind.Boss &&
                        shot.TurnDegreesPerSecond != 0f) count++;
                return count;
            }
        }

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
            FireInternal(from, flatDirection, speed, damage, kind, 0f, 0f, 0f);
        }

        /// <summary>
        /// Touhou-style amber bullet: spawn immediately, wait visibly
        /// between .2 and .6s, then travel along the ORIGINAL fired vector.
        /// No reacquiring the player, speed-up or collision while suspended.
        /// </summary>
        public void FireDelayedAmber(Vector3 from, Vector3 flatDirection,
                                     float speed, float damage, float delaySeconds)
        {
            FireInternal(from, flatDirection, speed, damage, HellShotKind.Warden,
                         0f, 0f, Mathf.Clamp(delaySeconds, .2f, .6f));
        }

        /// <summary>
        /// Physically curved Boss purple fan. Side is encoded by the sign of
        /// totalTurnRadians (+right / -left using world Y rotation).
        /// The turn is completed over curveSeconds and then velocity remains
        /// tangent to the arc; no player tracking, teleport or extra damage.
        /// Other projectile types cannot accidentally inherit curvature.
        /// </summary>
        public void FireBossArc(Vector3 from, Vector3 flatDirection, float speed,
                                float damage, float totalTurnRadians,
                                float curveSeconds)
        {
            if (Mathf.Abs(totalTurnRadians) < .0001f)
            {
                Fire(from, flatDirection, speed, damage, HellShotKind.Boss);
                return;
            }
            float degrees = Mathf.Abs(totalTurnRadians) * Mathf.Rad2Deg;
            float degreesPerSecond = Mathf.Sign(totalTurnRadians) *
                                      degrees / Mathf.Max(.1f, curveSeconds);
            FireInternal(from, flatDirection, speed, damage,
                         HellShotKind.Boss, degreesPerSecond, degrees, 0f);
        }

        private void FireInternal(Vector3 from, Vector3 flatDirection, float speed,
                                  float damage, HellShotKind kind,
                                  float degreesPerSecond, float degreesToTurn,
                                  float holdSeconds)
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
                Kind = kind,
                HoldRemaining = kind == HellShotKind.Warden ? holdSeconds : 0f,
                TurnDegreesPerSecond = kind == HellShotKind.Boss ? degreesPerSecond : 0f,
                RemainingTurnDegrees = kind == HellShotKind.Boss ? degreesToTurn : 0f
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
                float activeDt = dt;
                if (shot.HoldRemaining > 0f)
                {
                    // Paused bullets remain rendered but inert. The last
                    // frame of the delay uses only its remaining time for
                    // flight, making behaviour frame-rate independent.
                    float waiting = Mathf.Min(shot.HoldRemaining, activeDt);
                    shot.HoldRemaining -= waiting;
                    activeDt -= waiting;
                }
                shot.Life -= activeDt;
                bool remove = shot.Life <= 0;
                if (!remove && activeDt > 0f)
                {
                    float distance = shot.Velocity.magnitude * activeDt;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .07f));
                    float substepTime = activeDt / steps;
                    for (int j = 0; j < steps; j++)
                    {
                        // Rotate the ACTUAL velocity, not only the sprite,
                        // before every <=.07-unit move. Wall/player checks
                        // therefore follow the same curved path shown on
                        // screen; no collision tunneling through corners.
                        if (shot.RemainingTurnDegrees > 0f)
                        {
                            float turn = Mathf.Min(shot.RemainingTurnDegrees,
                                Mathf.Abs(shot.TurnDegreesPerSecond) * substepTime);
                            shot.Velocity = Quaternion.AngleAxis(
                                Mathf.Sign(shot.TurnDegreesPerSecond) * turn,
                                Vector3.up) * shot.Velocity;
                            shot.RemainingTurnDegrees -= turn;
                        }
                        Vector3 candidate = shot.Position +
                                            shot.Velocity * substepTime;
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
