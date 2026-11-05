using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// First reusable enemy orchestration layer. It doesn't read keyboard
    /// input, manage game state, draw HUD or instantiate the world.
    /// </summary>
    [RequireComponent(typeof(HellEnemyHealth))]
    [RequireComponent(typeof(HellEnemyPerception))]
    [RequireComponent(typeof(HellEnemyMovement))]
    [RequireComponent(typeof(HellRusherCombat))]
    public sealed class HellRusherBrain : MonoBehaviour
    {
        public event Action<HellRusherBrain> FirstDamaged;
        public event Action<HellRusherBrain> Died;

        private HellEnemyHealth health;
        private HellEnemyPerception perception;
        private HellEnemyMovement movement;
        private HellRusherCombat combat;
        private HellCowardice cowardice;
        private HellRusherVisual visual;
        private HellPlayerHealth playerHealth;
        private Transform player;
        private System.Random random;
        private HellWeaponController playerWeapon;
        private bool bold;
        private bool firstHit;
        private static readonly System.Collections.Generic.List<HellRusherBrain> activeRushers =
            new System.Collections.Generic.List<HellRusherBrain>();

        private void OnEnable() => activeRushers.Add(this);
        private void OnDisable() => activeRushers.Remove(this);

        internal static bool Pressuring(Transform target, Vector3 ally)
        {
            foreach (var unit in activeRushers)
                if (unit.Alive && !unit.Fleeing && unit.player == target &&
                    unit.perception.PlayerVisible && unit.perception.DistanceToPlayer < 3f &&
                    (unit.transform.position - ally).sqrMagnitude < 144f)
                    return true;
            return false;
        }
        private int side;
        private float strafeRemaining;
        private HellRunProfile profile = HellRunProfile.Easy;
        private System.Func<float> pressure;

        public void Configure(HellRunProfile run, System.Func<float> pressureGetter)
        {
            profile = run;
            pressure = pressureGetter;
            health.Configure(run, HellEnemyTuning.RusherBaseHp);
            perception.Configure(run, pressureGetter);
            combat.Configure(run, pressureGetter);
        }

        public bool Alive => health != null && health.Alive;
        public bool Fleeing => cowardice != null && cowardice.Fleeing;
        public bool Awake => perception != null && perception.AwakeToPlayer;
        public float Hp => health == null ? 0 : health.Hp;
        public float MaxHp => health == null ? 1 : health.MaxHp;
        public bool WindingUp => combat != null && combat.WindingUp;
        // HTML drawEnemy uses e.side to choose the stroke direction.
        // Exposing this for rendering does not change the AI's strafe logic.
        public int SwingSide => side;

        public void Initialize(HellMapGenerator map, HellRuntimeNavigation navigation,
                               HellPlayerMotor motor, HellPlayerHealth hp, int seed)
        {
            player = motor.transform;
            playerWeapon = motor.GetComponent<HellWeaponController>();
            bold = new System.Random(seed ^ 0x751CC).NextDouble() < .5;
            playerHealth = hp;
            random = new System.Random(seed);
            side = random.Next(2) == 0 ? -1 : 1;
            firstHit = false;
            strafeRemaining = 0;

            health = GetComponent<HellEnemyHealth>();
            health.Initialize(HellEnemyTuning.RusherHp);
            perception = GetComponent<HellEnemyPerception>();
            perception.Initialize(map, player);
            movement = GetComponent<HellEnemyMovement>();
            movement.Initialize(map, navigation, seed);
            combat = GetComponent<HellRusherCombat>();
            combat.Initialize(perception, movement, hp, player, seed ^ 0x6A9E31F);
            cowardice = new HellCowardice(transform, player, health, perception,
                                          movement, navigation, seed);
            visual = gameObject.AddComponent<HellRusherVisual>();
            visual.Initialize(health, combat, player);
            // Reuse the same visual adapter in training and tagged formal runs.
            // Legacy visual still owns the ORIGINAL hitboxes / warnings.
            if (HellTrainingArena.IsActive ||
                GetComponent<HellStudentSkinTag>() != null)
            {
                // Skin decides only the melee PRESENTATION. The existing
                // Rusher attack, speed, windup, hurtbox and damage stay intact.
                var skinTag = GetComponent<HellStudentSkinTag>();
                bool fists = skinTag != null &&
                    HellStudentSkinCatalog.Resolve(skinTag.SkinId).UsesFistMelee;
                var art = gameObject.AddComponent<HellStudentSpriteVisual>();
                var poseWeapon = fists
                    ? HellStudentSpriteVisual.HeldWeapon.Fists
                    : HellStudentSpriteVisual.HeldWeapon.Bat;
                if (art.Initialize(health, player, poseWeapon, combat))
                {
                    foreach (MeshRenderer mr in GetComponentsInChildren<MeshRenderer>(true))
                        if (mr != null && mr.gameObject.name ==
                            "Original drawEnemy(rusher) pixel rectangles")
                            mr.enabled = false;
                }
                else Destroy(art); // No imported PNGs: retain legacy renderer.
            }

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
            strafeRemaining = .8f + (float)random.NextDouble() * .4f;
            // HTML trace() applies a small, distance-scaled hit push.
            if (player != null && movement != null)
            {
                Vector3 delta = transform.position - player.position;
                delta.y = 0;
                float kick = .13f * (1f - delta.magnitude / 24f);
                if (kick > 0) movement.Lunge(transform.position + delta, kick);
            }
            cowardice?.OnDamaged();
        }

        private void OnDied()
        {
            combat.Cancel();
            movement.Disable();
            if (visual != null) visual.DisableHitboxes();
            Died?.Invoke(this);
            Destroy(gameObject, .62f); // HTML deathT fade window.
        }

        private void Update()
        {
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen) return;
            if (!Alive || player == null || playerHealth == null) return;
            if (playerHealth.IsDead)
            {
                movement.Stop();
                combat.Cancel();
                return;
            }

            float dt = Time.deltaTime;
            perception.Observe();
            if (movement.TickBurst(dt, player)) return;
            if (cowardice != null && cowardice.Fleeing && !combat.SingleAttackOnly &&
                !combat.WindingUp && movement.BeginBurst(player.position, false, true)) return;
            float distance = perception.DistanceToPlayer;
            bool wasWinding = combat.WindingUp;
            bool wasSwinging = combat.Swinging;
            combat.Tick(dt, distance);
            if (!wasSwinging && combat.Swinging) cowardice?.OnAttacked();
            if (wasWinding || combat.WindingUp)
            {
                movement.Stop();
                return;
            }

            float speed = HellEnemyTuning.RusherBaseSpeed *
                profile.MovementFactor(pressure != null ? pressure() : 0f);
            if (cowardice != null && cowardice.Tick(speed))
            {
                movement.CancelLocalCrowdResponse();
                return;
            }
            bool rage = profile.PressureEnabled && Hp < MaxHp * .5f;
            if (perception.Pursuing)
            {
                // Rushers never idle in a crowd; they only make a brief
                // navigable lateral/back-off move away from contact range.
                if (movement.TryLocalCrowdResponse(player.position, speed,
                                                  false, distance > 3f))
                    return;
            if (perception.PlayerVisible && !combat.SingleAttackOnly && !combat.Swinging &&
                movement.BeginBurst(player.position, false)) return;

                // A bold pursuer can trade its usual sidestep for a short approach.
                if (bold && playerWeapon != null && playerWeapon.RecentRusherOpening &&
                    perception.PlayerVisible && distance > 1.1f && distance < 4f)
                {
                    movement.Pursue(player.position, speed * HellEnemyTuning.RusherVisibleBurstMultiplier);
                    return;
                }
                if (strafeRemaining > 0 && distance > 1.1f)
                {
                    strafeRemaining -= dt;
                    movement.Strafe(player.position, speed * 1.2f, side);
                    return;
                }

                if (distance < 1f && perception.PlayerVisible)
                {
                    movement.Stop();
                    return;
                }

                Vector3 target = perception.PlayerVisible
                    ? player.position : perception.LastKnownPosition;
                float chaseSpeed = speed *
                    (perception.PlayerVisible &&
                     distance < HellEnemyTuning.RusherVisibleBurstDistance
                        ? HellEnemyTuning.RusherVisibleBurstMultiplier : 1f) *
                    (rage ? 1.18f : 1f);
                movement.Pursue(target, chaseSpeed);
            }
            else
            {
                movement.CancelLocalCrowdResponse();
                strafeRemaining = 0;
                movement.Wander(speed * .28f);
            }
        }

        private void OnDestroy()
        {
            if (health == null) return;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }
    }
}
