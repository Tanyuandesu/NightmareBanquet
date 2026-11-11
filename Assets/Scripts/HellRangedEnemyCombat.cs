using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// HTML v7.4 Easy aiShooter, aiPrefect, aiWarden attack rules.
    /// Movement policy lives in HellRangedEnemyBrain; shared projectile motion
    /// lives in HellEnemyProjectileField. This class owns only attack timing.
    /// </summary>
    public sealed class HellRangedEnemyCombat : MonoBehaviour
    {
        public bool SingleAttackOnly { get; set; }
        public int ResolvedAttacks { get; private set; }
        private HellEnemyKind kind;
        private HellEnemyPerception perception;
        private HellEnemyMovement movement;
        private HellEnemyProjectileField projectiles;
        private HellPlayerHealth playerHealth;
        private Transform player;
        private HellMapGenerator map;
        private System.Random rng;
        private float cooldown;
        private HellRunProfile profile = HellRunProfile.Easy;
        private System.Func<float> pressure;
        private float Pressure => pressure != null ? pressure() : 0f;
        private float Cadence => profile.PressureCadence(Pressure);

        public void Configure(HellRunProfile run, System.Func<float> pressureGetter)
        {
            cooldown *= run.AttackCadence / profile.AttackCadence;
            profile = run;
            pressure = pressureGetter;
        }
        private float aimRemaining;
        private float meleeRemaining;
        private float meleeMax;
        private float swingRemaining;
        private Vector3 previousPlayerPosition;
        private Vector3 smoothedPlayerVelocity;
        private Vector3 lockedTarget;
        private Vector3 lockedDirection;

        public bool IsAiming => aimRemaining > 0;
        public bool IsMeleeWarning => meleeRemaining > 0;
        public bool IsSwinging => swingRemaining > 0;
        public float SwingOpacity => Mathf.Clamp01(swingRemaining / .24f);
        public float AimProgress => IsAiming
            ? 1f - aimRemaining / profile.PrefectWindup : 0;
        public float MeleeProgress => IsMeleeWarning
            ? 1f - meleeRemaining / meleeMax : 0;
        public float ShotFlash { get; private set; }
        // Cosmetic-only release window. Does not gate AI, shots or damage.
        public const float WardenCastRecovery = .28f;
        public static float WardenCastDuration =>
            HellEnemyArchetypes.AmberMaxDelay + WardenCastRecovery;
        public float WardenCastRemaining { get; private set; }
        public bool BlocksMovement => IsAiming || IsMeleeWarning;
        public Vector3 LockedDirection => lockedDirection;

        public void Initialize(HellEnemyKind enemyKind, HellEnemyPerception senses,
                               HellEnemyMovement mover, HellEnemyProjectileField bullets,
                               HellPlayerHealth targetHp, Transform target,
                               HellMapGenerator school, int seed)
        {
            kind = enemyKind;
            perception = senses;
            movement = mover;
            projectiles = bullets;
            playerHealth = targetHp;
            player = target;
            map = school;
            rng = new System.Random(seed);
            ResolvedAttacks = 0;
            previousPlayerPosition = player.position;
            smoothedPlayerVelocity = Vector3.zero;
            cooldown = (.4f + (float)rng.NextDouble() * 1.2f);
            aimRemaining = meleeRemaining = swingRemaining = ShotFlash = 0f;
            WardenCastRemaining = 0f;
        }

        public void SetDecoyCooldown(float seconds)
        {
            cooldown = Mathf.Max(0f, seconds);
        }

        public void Cancel()
        {
            aimRemaining = meleeRemaining = swingRemaining = ShotFlash = 0f;
            WardenCastRemaining = 0f;
        }

        public void Tick(float dt, float distance)
        {
            // HTML updatePlayer(): velocity = velocity*.55 + raw*.45.
            // Track this independently so the Normal Shooter can lead targets.
            if (player != null && dt > .0001f)
            {
                Vector3 raw = (player.position - previousPlayerPosition) / dt;
                raw.y = 0f;
                smoothedPlayerVelocity = smoothedPlayerVelocity * .55f + raw * .45f;
                previousPlayerPosition = player.position;
            }
            cooldown -= dt;
            ShotFlash = Mathf.Max(0, ShotFlash - dt);
            WardenCastRemaining = Mathf.Max(0f, WardenCastRemaining - dt);
            swingRemaining = Mathf.Max(0, swingRemaining - dt);

            // Windups continue even if the player steps behind a wall, matching
            // HTML aimPrefect() and updateMelee(). Death cancels them.
            if (meleeRemaining > 0)
            {
                meleeRemaining = Mathf.Max(0f, meleeRemaining - dt);
                if (meleeRemaining <= 0) ResolveMelee();
                return;
            }
            if (aimRemaining > 0)
            {
                aimRemaining = Mathf.Max(0f, aimRemaining - dt);
                if (aimRemaining <= 0) ShootRail();
                return;
            }
            if (SingleAttackOnly && ResolvedAttacks > 0) return;
            if (playerHealth == null || playerHealth.IsDead || player == null ||
                projectiles == null || !perception.Pursuing)
                return;

            bool visible = perception.PlayerVisible;
            if (kind == HellEnemyKind.Shooter)
            {
                if (visible && cooldown <= 0 && distance < 13f)
                {
                    float speed = 2.55f * profile.ProjectileFactor(Pressure);
                    float lead = profile.PressureEnabled
                        ? Mathf.Min(.75f, distance / speed) * .45f : 0f;
                    Vector3 target = player.position + smoothedPlayerVelocity * lead;
                    Vector3 aim = HorizontalDirection(transform.position, target);
                    float spread = ((float)rng.NextDouble() - .5f) *
                        (profile.HasBosses ? .022f : profile.PressureEnabled ? .03f : .05f);
                    projectiles.Fire(transform.position, RotateYaw(aim, spread),
                                     speed,
                                     13f * profile.Damage,
                                     HellEnemyProjectileField.HellShotKind.Orb);
                    cooldown = (1.65f + (float)rng.NextDouble() * .55f) *
                               Cadence * HellEnemyArchetypes.BlueOrbCooldownMultiplier;
                    ShotFlash = .12f;
                    ResolvedAttacks++;
                }
            }
            else if (kind == HellEnemyKind.Prefect)
            {
                if (visible && cooldown <= 0 && distance > 3f && distance < 17f &&
                    CanStartPrefectLock())
                {
                    aimRemaining = profile.PrefectWindup;
                    HellCombatAudio.Play(HellSfx.Warn);
                    lockedDirection = HorizontalDirection(transform.position, player.position);
                    lockedTarget = player.position;
                    cooldown = (2.4f + (float)rng.NextDouble() * .55f) * Cadence;
                    movement.Stop();
                }
            }
            else if (kind == HellEnemyKind.Warden)
            {
                if (visible && cooldown <= 0 && distance < 1.12f)
                {
                    StartMelee();
                }
                else if (visible && cooldown <= 0 && distance > 3f)
                {
                    Vector3 angle = HorizontalDirection(transform.position, player.position);
                    float? castHeight=null;
                    var art=GetComponent<HellStudentSpriteVisual>();
                    if (HellRuntimeProportions.AdjustActors && art!=null && art.TryGetBookOrigin(out var cast))
                        castHeight=cast.y;
                    float damage = 27f * profile.Damage * (profile.PressureEnabled ? .42f : .58f);
                    // Give every lane a distinct launch beat; independent
                    // random delays previously clustered and looked instant.
                    bool reverseRelease = rng.Next(2) == 0;
                    if (profile.PressureEnabled)
                    {
                        // HTML Normal: five amber shots at [-.18,-.09,0,.09,.18].
                        float[] spread = { -.18f, -.09f, 0f, .09f, .18f };
                        for (int i = 0; i < spread.Length; i++)
                            projectiles.FireDelayedAmber(
                                transform.position, RotateYaw(angle, spread[i]),
                                (i == 2 ? 2.18f : 2.05f) *
                                profile.ProjectileFactor(Pressure), damage,
                                StaggeredAmberDelay(i, spread.Length, reverseRelease),
                                angle, i, spread.Length,visualHeight:castHeight);
                    }
                    else
                    {
                        float[] spread = { -.12f, 0f, .12f };
                        for (int i = 0; i < spread.Length; i++)
                            projectiles.FireDelayedAmber(
                                transform.position, RotateYaw(angle, spread[i]),
                                (i == 1 ? 2.18f : 2.05f) *
                                profile.ProjectileFactor(Pressure), damage,
                                StaggeredAmberDelay(i, spread.Length, reverseRelease),
                                angle, i, spread.Length,visualHeight:castHeight);
                    }
                    cooldown = (3.1f + (float)rng.NextDouble() * .65f) *
                               Cadence * HellEnemyArchetypes.AmberCooldownMultiplier;
                    WardenCastRemaining = WardenCastDuration;
                    ShotFlash = .12f;
                    ResolvedAttacks++;
                }
            }
        }

        private static float StaggeredAmberDelay(int lane, int count,
                                                 bool reverse)
        {
            if (count <= 1) return HellEnemyArchetypes.AmberMinDelay;
            int order = reverse ? count - 1 - lane : lane;
            return Mathf.Lerp(HellEnemyArchetypes.AmberMinDelay,
                              HellEnemyArchetypes.AmberMaxDelay,
                              order / (float)(count - 1));
        }

        private bool CanStartPrefectLock()
        {
            if (!profile.PressureEnabled) return true;
            int active = 0;
            foreach (HellRangedEnemyCombat other in
                     FindObjectsByType<HellRangedEnemyCombat>(FindObjectsSortMode.None))
            {
                if (other != null && other.kind == HellEnemyKind.Prefect &&
                    other.IsAiming && other.gameObject.activeInHierarchy)
                    active++;
            }
            // HTML Normal limits two simultaneous locks, Hard allows three.
            return active < (profile.HasBosses ? 3 : 2);
        }

        private void StartMelee()
        {
            meleeMax = profile.WardenWindup;
            meleeRemaining = meleeMax;
            HellCombatAudio.Play(HellSfx.Melee);
            lockedTarget = player.position;
            cooldown = 1.05f * Cadence;
            movement.Stop();
        }

        private void ResolveMelee()
        {
            if (playerHealth == null || playerHealth.IsDead || player == null) return;
            movement.Lunge(lockedTarget, .18f);
            swingRemaining = .24f;
            ResolvedAttacks++;
            HellCombatAudio.Play(HellSfx.Slash);
            Vector3 delta = player.position - transform.position;
            delta.y = 0;
            if (delta.magnitude <= 1.22f &&
                perception.HasLineOfSight(transform.position, player.position))
                playerHealth.TakeDamage(27f * profile.Damage);
        }

        private void ShootRail()
        {
            if (playerHealth == null || playerHealth.IsDead || projectiles == null) return;
            Vector3? source=null;
            var art=GetComponent<HellStudentSpriteVisual>();
            if (HellRuntimeProportions.Mode!=HellProportionMode.Original && art!=null &&
                art.TryGetPrefectFingertip(out var tip)) source=tip;
            projectiles.Fire(transform.position, lockedDirection, profile.RailSpeed,
                             30f * profile.Damage,
                             HellEnemyProjectileField.HellShotKind.Rail,visualOrigin:source);
            ShotFlash = .12f;
            ResolvedAttacks++;
        }

        private static Vector3 HorizontalDirection(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            d.y = 0;
            return d.sqrMagnitude > .00001f ? d.normalized : Vector3.forward;
        }

        private static Vector3 RotateYaw(Vector3 flatDirection, float angleRadians)
        {
            // HTML +angle rotates +X toward +Y; Unity maps HTML +Y to
            // -Z, which is positive Quaternion yaw around world up from +X.
            float degrees = angleRadians * Mathf.Rad2Deg;
            return Quaternion.AngleAxis(degrees, Vector3.up) * flatDirection;
        }
    }
}



