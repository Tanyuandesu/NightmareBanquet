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
        // Step 3 experiment. Independent of cowardice and corridor yielding.
        // Switching this off restores the exact old movement distance bands.
        public static bool EnableRandomCombatRange = true;

        private const float ShooterDefaultNear = 4f;
        private const float ShooterDefaultFar = 7.5f;
        private const float PrefectDefaultNear = 5f;
        private const float PrefectDefaultFar = 10f;
        private const float WardenMinimumRangedDistance = 3.2f;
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
        private float nextCoverScan;
        private HellEnemyMovement coverAlly;
        private float coverClaimUntil;

        private bool AlreadyCovered(HellEnemyMovement candidate)
        {
            foreach (var mover in HellEnemyMovement.ActiveMovers)
                if (mover != movement && mover != null && mover.Ready &&
                    mover.TryGetComponent<HellRangedEnemyBrain>(out var other) &&
                    other.coverAlly == candidate && other.Alive && !other.Fleeing &&
                    other.coverClaimUntil > Time.time) return true;
            return false;
        }
        private float cornerPatience;
        private float cornerHold;
        private float strafe;
        // One independent seeded roll per enemy. Do not consume combat, movement
        // or cowardice random streams: old seeds must retain old attack timings.
        private float personalNear;
        private float personalFar;
        private bool prefersWardenStandoff;
        private float personalWardenHold;
        private bool holdingWardenPosition;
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
        public float PreferredNear => !EnableRandomCombatRange
            ? (kind == HellEnemyKind.Shooter ? ShooterDefaultNear :
               kind == HellEnemyKind.Prefect ? PrefectDefaultNear : 1.12f)
            : personalNear;
        public float PreferredFar => !EnableRandomCombatRange
            ? (kind == HellEnemyKind.Shooter ? ShooterDefaultFar :
               kind == HellEnemyKind.Prefect ? PrefectDefaultFar : 1.12f)
            : personalFar;
        public bool WardenStandoff => EnableRandomCombatRange &&
            kind == HellEnemyKind.Warden && prefersWardenStandoff;
        public float WardenHoldRange => WardenStandoff ? personalWardenHold : 0f;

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
            ConfigurePersonalRange(seed);
            cornerPatience = .45f + (float)new System.Random(seed ^ 0x26AAC).NextDouble() * .8f;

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
            // Training 2/3/4: Shooter, unarmed Prefect and grimoire Warden.
            // These adapters read combat timers; formal runs keep legacy art.
            if ((HellTrainingArena.IsActive ||
                 GetComponent<HellStudentSkinTag>() != null) &&
                (kind == HellEnemyKind.Shooter || kind == HellEnemyKind.Prefect ||
                 kind == HellEnemyKind.Warden))
            {
                var art = gameObject.AddComponent<HellStudentSpriteVisual>();
                HellStudentSpriteVisual.HeldWeapon weapon =
                    kind == HellEnemyKind.Prefect
                    ? HellStudentSpriteVisual.HeldWeapon.RedPen
                    : kind == HellEnemyKind.Warden
                    ? HellStudentSpriteVisual.HeldWeapon.Grimoire
                    : HellStudentSpriteVisual.HeldWeapon.Megaphone;
                if (art.Initialize(health, player, weapon, null, combat))
                {
                    string oldRendererName = "drawEnemy(" + kind + ") rectangles";
                    foreach (MeshRenderer mr in GetComponentsInChildren<MeshRenderer>(true))
                        if (mr != null && mr.gameObject.name == oldRendererName)
                            mr.enabled = false;
                }
                else Destroy(art);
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
            if (movement.TickBurst(dt, player)) return;
            if (cowardice != null && cowardice.Fleeing && !combat.SingleAttackOnly &&
                !combat.BlocksMovement && movement.BeginBurst(player.position, true, true)) return;
            float distance = perception.DistanceToPlayer;
            if (kind == HellEnemyKind.Prefect)
            {
                if (perception.PlayerVisible)
                    cornerHold = distance > 3.5f && distance < 16.5f ? cornerPatience : 0f;
                else cornerHold = Mathf.Max(0f, cornerHold - dt);
            }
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
            if (cowardice != null && cowardice.Tick(speed))
            {
                movement.CancelLocalCrowdResponse();
                return;
            }
            if (kind == HellEnemyKind.Warden && !cowardice.FearfulPersonality &&
                !combat.SingleAttackOnly && TryCoverAlly(speed, distance)) return;
            if (!perception.Pursuing)
            {
                movement.CancelLocalCrowdResponse();
                strafe = 0;
                movement.Wander(speed * .28f);
                return;
            }

            // Holding still remains dangerous: Combat.Tick already ran.
            // Avoid hold decisions when the current weapon cannot fire.
            bool canHoldAndFire = perception.PlayerVisible &&
                (kind == HellEnemyKind.Shooter && distance < 12.5f ||
                 kind == HellEnemyKind.Prefect && distance > 3.5f && distance < 16.5f ||
                 kind == HellEnemyKind.Warden && distance > 3.2f && distance < 12f);
            if (movement.TryLocalCrowdResponse(player.position, speed,
                                               canHoldAndFire, distance > 3f))
                return;

            if (perception.PlayerVisible && !combat.SingleAttackOnly && combat.ShotFlash <= 0f && !combat.IsSwinging &&
                movement.BeginBurst(player.position, true)) return;

            // Cover a nearby Rusher from the current firing lane.
            if (canHoldAndFire && distance >= PreferredNear &&
                (kind == HellEnemyKind.Prefect || kind == HellEnemyKind.Warden) &&
                HellRusherBrain.Pressuring(player, transform.position))
            {
                movement.Stop();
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
                    // Individual seeded distance bands, original .62 strafe /
                    // 1.0 retreat speed. Attack range and cadence unchanged.
                    if (visible && distance < PreferredNear)
                        Retreat(speed, 1f);
                    else if (visible && distance <= PreferredFar)
                        movement.Strafe(player.position, speed * .62f, side);
                    else movement.Pursue(target, speed);
                    break;

                case HellEnemyKind.Prefect:
                    if (!visible && cornerHold > 0f)
                    {
                        movement.Stop();
                        break;
                    }
                    // Stay inside existing valid rail-lock distance (3..17).
                    if (visible && distance < PreferredNear)
                        Retreat(speed, .8f);
                    else if (visible && distance <= PreferredFar)
                        movement.Strafe(player.position, speed * .48f, side);
                    else movement.Pursue(target, speed * .75f);
                    break;

                case HellEnemyKind.Warden:
                    // Only a minority choose to hold at safe ranged-volley
                    // distance. Once the player closes below 3.2, chase back
                    // into ordinary melee instead of getting stuck in a dead zone.
                    if (visible && distance < 1.12f)
                    {
                        holdingWardenPosition = false;
                        movement.Stop();
                    }
                    else if (WardenStandoff && visible &&
                             distance > WardenMinimumRangedDistance &&
                             distance <= personalWardenHold +
                                 (holdingWardenPosition ? .5f : 0f))
                    {
                        holdingWardenPosition = true;
                        movement.Stop();
                    }
                    else
                    {
                        holdingWardenPosition = false;
                        movement.Pursue(target, speed);
                    }
                    break;
            }
        }

        private bool TryCoverAlly(float speed, float distance)
        {
            if (Time.time >= nextCoverScan)
            {
                nextCoverScan = Time.time + .15f;
                coverAlly = null;
                float nearest = 10f * 10f;
                foreach (var ally in HellEnemyMovement.ActiveMovers)
                {
                    if (ally == null || ally == movement || !ally.Ready ||
                        ally.gameObject.scene != gameObject.scene) continue;
                    float separation = (ally.transform.position - transform.position).sqrMagnitude;
                    if (separation >= nearest) continue;
                    bool needsCover;
                    if (ally.TryGetComponent<HellRangedEnemyBrain>(out var ranged))
                        needsCover = ranged.Alive && (ranged.Fleeing ||
                            (ranged.Kind == HellEnemyKind.Prefect &&
                             (ranged.combat.IsAiming || ranged.combat.ShotFlash > 0f)));
                    else if (ally.TryGetComponent<HellRusherBrain>(out var rusher))
                        needsCover = rusher.Alive && rusher.Fleeing;
                    else
                        needsCover = ally.TryGetComponent<HellBossBrain>(out var boss) &&
                                     boss.Alive && boss.Retreating;
                    if (!needsCover || AlreadyCovered(ally)) continue;
                    coverClaimUntil = Time.time + .3f;
                    nearest = separation;
                    coverAlly = ally;
                }
            }
            if (coverAlly == null || !coverAlly.Ready) return false;

            // Existing combat owns volleys, line of sight, and close melee.
            if (!perception.PlayerVisible)
                movement.Pursue(coverAlly.transform.position, speed, 1.6f);
            else if (distance < 1.12f)
                movement.Stop();
            else if (distance < 3.8f)
            {
                if (!movement.BeginBurst(player.position, true)) Retreat(speed, 1f);
            }
            else if (distance <= 12f)
                movement.Stop();
            else
                movement.Pursue(player.position, speed);
            return true;
        }

        private void ConfigurePersonalRange(int seed)
        {
            // Distinct stream keeps hit reactions and shots reproducible.
            var individual = new System.Random(seed ^ 0x2F6A1B4D);
            float preference = (float)individual.NextDouble();
            holdingWardenPosition = false;
            prefersWardenStandoff = false;
            personalWardenHold = 0f;
            switch (kind)
            {
                case HellEnemyKind.Shooter:
                    // Aggressive: 3.3..6.2; cautious: 4.9..9.1.
                    // These are movement bands, not firing restrictions.
                    personalNear = Mathf.Lerp(3.3f, 4.9f, preference);
                    personalFar = Mathf.Lerp(6.2f, 9.1f, preference);
                    break;
                case HellEnemyKind.Prefect:
                    // Prefect rail attack still strictly requires 3 < d < 17.
                    personalNear = Mathf.Lerp(4.3f, 6f, preference);
                    personalFar = Mathf.Lerp(8.4f, 11.6f, preference);
                    break;
                case HellEnemyKind.Warden:
                    // Most still charge, some linger at volley distance.
                    personalNear = personalFar = 1.12f;
                    prefersWardenStandoff = preference < .35f;
                    if (prefersWardenStandoff)
                        personalWardenHold = Mathf.Lerp(
                            3.7f, 5f, (float)individual.NextDouble());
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

