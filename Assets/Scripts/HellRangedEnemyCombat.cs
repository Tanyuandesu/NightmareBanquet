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
        private HellEnemyKind kind;
        private HellEnemyPerception perception;
        private HellEnemyMovement movement;
        private HellEnemyProjectileField projectiles;
        private HellPlayerHealth playerHealth;
        private Transform player;
        private HellMapGenerator map;
        private System.Random rng;
        private float cooldown;
        private float aimRemaining;
        private float meleeRemaining;
        private float meleeMax;
        private float swingRemaining;
        private Vector3 lockedTarget;
        private Vector3 lockedDirection;

        public bool IsAiming => aimRemaining > 0;
        public bool IsMeleeWarning => meleeRemaining > 0;
        public bool IsSwinging => swingRemaining > 0;
        public float AimProgress => IsAiming
            ? 1f - aimRemaining / HellEnemyArchetypes.EasyPrefectWindup : 0;
        public float MeleeProgress => IsMeleeWarning
            ? 1f - meleeRemaining / meleeMax : 0;
        public float ShotFlash { get; private set; }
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
            cooldown = (.4f + (float)rng.NextDouble() * 1.2f);
            aimRemaining = meleeRemaining = swingRemaining = ShotFlash = 0f;
        }

        public void Cancel()
        {
            aimRemaining = meleeRemaining = swingRemaining = ShotFlash = 0f;
        }

        public void Tick(float dt, float distance)
        {
            cooldown -= dt;
            ShotFlash = Mathf.Max(0, ShotFlash - dt);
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
            if (playerHealth == null || playerHealth.IsDead || player == null ||
                projectiles == null || !perception.Pursuing)
                return;

            bool visible = perception.PlayerVisible;
            if (kind == HellEnemyKind.Shooter)
            {
                if (visible && cooldown <= 0 && distance < 13f)
                {
                    Vector3 aim = HorizontalDirection(transform.position, player.position);
                    float spread = ((float)rng.NextDouble() - .5f) * .05f; // Easy
                    projectiles.Fire(transform.position, RotateYaw(aim, spread),
                                     2.55f, HellEnemyArchetypes.Damage(kind),
                                     HellEnemyProjectileField.HellShotKind.Orb);
                    cooldown = 1.65f + (float)rng.NextDouble() * .55f;
                    ShotFlash = .12f;
                }
            }
            else if (kind == HellEnemyKind.Prefect)
            {
                if (visible && cooldown <= 0 && distance > 3f && distance < 17f)
                {
                    aimRemaining = HellEnemyArchetypes.EasyPrefectWindup;
                    lockedDirection = HorizontalDirection(transform.position, player.position);
                    lockedTarget = player.position;
                    cooldown = 2.4f + (float)rng.NextDouble() * .55f;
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
                    float damage = HellEnemyArchetypes.Damage(kind) * .58f;
                    projectiles.Fire(transform.position, RotateYaw(angle, -.12f),
                                     2.05f, damage,
                                     HellEnemyProjectileField.HellShotKind.Warden);
                    projectiles.Fire(transform.position, angle, 2.18f, damage,
                                     HellEnemyProjectileField.HellShotKind.Warden);
                    projectiles.Fire(transform.position, RotateYaw(angle, .12f),
                                     2.05f, damage,
                                     HellEnemyProjectileField.HellShotKind.Warden);
                    cooldown = 3.1f + (float)rng.NextDouble() * .65f;
                    ShotFlash = .12f;
                }
            }
        }

        private void StartMelee()
        {
            meleeMax = HellEnemyArchetypes.EasyWardenWindup;
            meleeRemaining = meleeMax;
            lockedTarget = player.position;
            cooldown = 1.05f;
            movement.Stop();
        }

        private void ResolveMelee()
        {
            if (playerHealth == null || playerHealth.IsDead || player == null) return;
            movement.Lunge(lockedTarget, .18f);
            swingRemaining = .24f;
            Vector3 delta = player.position - transform.position;
            delta.y = 0;
            if (delta.magnitude <= 1.22f &&
                perception.HasLineOfSight(transform.position, player.position))
                playerHealth.TakeDamage(HellEnemyArchetypes.Damage(kind));
        }

        private void ShootRail()
        {
            if (playerHealth == null || playerHealth.IsDead || projectiles == null) return;
            projectiles.Fire(transform.position, lockedDirection, 14f,
                             HellEnemyArchetypes.Damage(kind),
                             HellEnemyProjectileField.HellShotKind.Rail);
            ShotFlash = .12f;
        }

        private static Vector3 HorizontalDirection(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            d.y = 0;
            return d.sqrMagnitude > .00001f ? d.normalized : Vector3.forward;
        }

        private static Vector3 RotateYaw(Vector3 flatDirection, float angleRadians)
        {
            // HTML coordinates are X / -Z; clockwise XY angles become minus
            // Unity yaw. Positive HTML spread turns toward negative world Z.
            float degrees = -angleRadians * Mathf.Rad2Deg;
            return Quaternion.AngleAxis(degrees, Vector3.up) * flatDirection;
        }
    }
}
