using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// HTML aiShooter/aiPrefect/aiWarden movement decisions, using the exact
    /// same enemy HP, sight and NavMesh components as the Rusher.
    /// </summary>
    [RequireComponent(typeof(HellEnemyHealth))]
    [RequireComponent(typeof(HellEnemyPerception))]
    [RequireComponent(typeof(HellEnemyMovement))]
    [RequireComponent(typeof(HellRangedEnemyCombat))]
    public sealed class HellRangedEnemyBrain : MonoBehaviour
    {
        public event Action<HellRangedEnemyBrain> FirstDamaged;
        public event Action<HellRangedEnemyBrain> Died;

        private HellEnemyKind kind;
        private HellEnemyHealth health;
        private HellEnemyPerception perception;
        private HellEnemyMovement movement;
        private HellRangedEnemyCombat combat;
        private HellCowardice cowardice;
        private HellEnemyPixelVisual visual;
        private HellPlayerHealth playerHp;
        private Transform player;
        private System.Random rng;
        private bool firstHit;
        private int side;
        private float strafe;
        private HellRunProfile profile = HellRunProfile.Easy;
        private System.Func<float> pressure;

        public void Configure(HellRunProfile run, System.Func<float> pressureGetter)
        {
            profile = run;
            pressure = pressureGetter;
            health.Configure(run, kind == HellEnemyKind.Shooter ? 92f :
                          kind == HellEnemyKind.Prefect ? 126f : 285f);
            perception.Configure(run, pressureGetter);
            combat.Configure(run, pressureGetter);
        }

        public HellEnemyKind Kind => kind;
        public bool Alive => health != null && health.Alive;
        public bool Fleeing => cowardice != null && cowardice.Fleeing;
        public bool AwakeToPlayer => perception != null && perception.AwakeToPlayer;
        public float Hp => health == null ? 0 : health.Hp;
        public float MaxHp => health == null ? 1 : health.MaxHp;

        public void Initialize(HellEnemyKind archetype, HellMapGenerator map,
                               HellRuntimeNavigation nav, HellPlayerMotor motor,
                               HellPlayerHealth playerHealth,
                               HellEnemyProjectileField projectiles, int seed)
        {
            kind = archetype;
            player = motor.transform;
            playerHp = playerHealth;
            rng = new System.Random(seed);
            side = rng.Next(2) == 0 ? -1 : 1;
            strafe = 0;
            firstHit = false;

            health = GetComponent<HellEnemyHealth>();
            health.Initialize(HellEnemyArchetypes.Hp(kind));
            perception = GetComponent<HellEnemyPerception>();
            perception.Initialize(map, player, HellEnemyArchetypes.Vision(kind));
            movement = GetComponent<HellEnemyMovement>();
            movement.Initialize(map, nav, seed, HellEnemyArchetypes.Radius(kind));
            combat = GetComponent<HellRangedEnemyCombat>();
            combat.Initialize(kind, perception, movement, projectiles, playerHealth,
                              player, map, seed ^ 0x4531A9B);
            cowardice = new HellCowardice(transform, player, health, perception,
                                          movement, nav, seed);
            visual = gameObject.AddComponent<HellEnemyPixelVisual>();
            visual.Initialize(kind, health, combat, player, map);

            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        public void Alert(Vector3 lastKnown)
        {
            if (Alive) perception.Alert(lastKnown);
        }

        private void OnDamaged(float amount, bool headshot)
        {
            if (!firstHit)
            {
                firstHit = true;
                FirstDamaged?.Invoke(this);
            }
            if (player != null) perception.Alert(player.position);
            side *= -1;
            strafe = .8f + (float)rng.NextDouble() * .4f;

            // Same HTML shot knockback as the existing Phase-4 Rusher.
            if (movement != null && player != null)
            {
                Vector3 delta = transform.position - player.position;
                delta.y = 0;
                float knockback = .13f * (1f - delta.magnitude / 24f);
                if (knockback > 0) movement.Lunge(transform.position + delta, knockback);
            }
            cowardice?.OnDamaged();
        }

        private void OnDied()
        {
            combat.Cancel();
            movement.Disable();
            if (visual != null) visual.DisableHitboxes();
            Died?.Invoke(this);
            Destroy(gameObject, .62f);
        }

        private void Update()
        {
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen) return;
            if (!Alive || player == null || playerHp == null) return;
            if (playerHp.IsDead)
            {
                movement.Stop();
                combat.Cancel();
                return;
            }

            float dt = Time.deltaTime;
            perception.Observe();
            float distance = perception.DistanceToPlayer;
            bool charging = combat.BlocksMovement;
            bool wasAttacking = combat.ShotFlash > 0f || combat.IsSwinging;
            combat.Tick(dt, distance);
            if (!wasAttacking && (combat.ShotFlash > 0f || combat.IsSwinging))
                cowardice?.OnAttacked();
            if (charging || combat.BlocksMovement)
            {
                movement.Stop();
                return;
            }

            float easySpeed = HellEnemyArchetypes.Speed(kind);
            float currentPressure = pressure != null ? pressure() : 0f;
            float speed = easySpeed / 1.18f * profile.MovementFactor(currentPressure);
            if (cowardice != null && cowardice.Tick(speed)) return;
            if (!perception.Pursuing)
            {
                strafe = 0;
                movement.Wander(speed * .28f);
                return;
            }

            if (strafe > 0 && distance > 1.1f)
            {
                strafe -= dt;
                movement.Strafe(player.position, speed * 1.2f, side);
                return;
            }

            bool visible = perception.PlayerVisible;
            Vector3 target = visible ? player.position : perception.LastKnownPosition;
            switch (kind)
            {
                case HellEnemyKind.Shooter:
                    // HTML d<4 retreats, 4..7.5 strafes, otherwise advances.
                    if (visible && distance < 4f)
                        Retreat(speed, 1f);
                    else if (visible && distance <= 7.5f)
                        movement.Strafe(player.position, speed * .62f, side);
                    else movement.Pursue(target, speed);
                    break;

                case HellEnemyKind.Prefect:
                    // HTML d<5 retreats at .8; 5..10 strafes at .48.
                    if (visible && distance < 5f)
                        Retreat(speed, .8f);
                    else if (visible && distance <= 10f)
                        movement.Strafe(player.position, speed * .48f, side);
                    else movement.Pursue(target, speed * .75f);
                    break;

                case HellEnemyKind.Warden:
                    if (visible && distance < 1.12f)
                        movement.Stop();
                    else movement.Pursue(target, speed);
                    break;
            }
        }

        private void Retreat(float speed, float multiplier)
        {
            Vector3 away = transform.position - player.position;
            away.y = 0;
            if (away.sqrMagnitude < .001f) return;
            movement.Pursue(transform.position + away.normalized * 2f, speed * multiplier);
        }

        private void OnDestroy()
        {
            if (health == null) return;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }
    }
}
