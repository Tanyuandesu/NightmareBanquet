using UnityEngine;

namespace TaninSokuJigoku
{
    public enum HellEnemyKind { Shooter, Prefect, Warden }

    /// <summary>Verified HTML v7.4 K[type] and Easy prof() values.</summary>
    public static class HellEnemyArchetypes
    {
        public const float SpeedMultiplier = 1.18f;
        public const float HpMultiplier = 1.28f;
        public const float DamageMultiplier = 1.35f;
        public const float ProjectileScale = 1f;
        // +60% firing FREQUENCY: cycle duration becomes 1 / 1.6 = .625.
        // Shooter and Boss ordinary blue-orb mode share this adjustment.
        // Projectile velocity, damage, size and appearance are unchanged.
        public const float BlueOrbFrequencyMultiplier = 1.6f;
        public const float BlueOrbCooldownMultiplier = 1f / BlueOrbFrequencyMultiplier;
        // +20% attack rate means original amber volley cooldown * (1/1.2).
        // Both Warden and Boss amber borrowed ability use this one factor.
        public const float AmberFrequencyMultiplier = 1.2f;
        public const float AmberCooldownMultiplier = 1f / AmberFrequencyMultiplier;
        // Distinct, readable stationary formation before the staggered release.
        public const float AmberMinDelay = .45f;
        public const float AmberMaxDelay = .85f;
        public const float AmberFormationForward = .76f;
        public const float AmberFormationSpacing = .46f;
        public const float AmberReleaseFlashSeconds = .14f;
        public const float EasyPrefectWindup = .75f;
        public const float EasyWardenWindup = .58f;

        public static float Hp(HellEnemyKind k)
        {
            float baseHp = k == HellEnemyKind.Shooter ? 92f :
                           k == HellEnemyKind.Prefect ? 126f : 285f;
            return Mathf.RoundToInt(baseHp * HpMultiplier);
        }
        public static float Radius(HellEnemyKind k) =>
            k == HellEnemyKind.Warden ? .31f : .23f;
        public static float Speed(HellEnemyKind k) =>
            (k == HellEnemyKind.Shooter ? .94f :
             k == HellEnemyKind.Prefect ? .82f : .72f) * SpeedMultiplier;
        public static float Damage(HellEnemyKind k) =>
            (k == HellEnemyKind.Shooter ? 13f :
             k == HellEnemyKind.Prefect ? 30f : 27f) * DamageMultiplier;
        public static float Vision(HellEnemyKind k) =>
            k == HellEnemyKind.Shooter ? 15f :
            k == HellEnemyKind.Prefect ? 17f : 18f;
        public static Color32 Body(HellEnemyKind k) =>
            k == HellEnemyKind.Shooter ? new Color32(49, 86, 101, 255) :
            k == HellEnemyKind.Prefect ? new Color32(52, 52, 60, 255) :
            new Color32(111, 82, 49, 255);
        public static Color32 Accent(HellEnemyKind k) =>
            k == HellEnemyKind.Shooter ? new Color32(114, 175, 186, 255) :
            k == HellEnemyKind.Prefect ? new Color32(217, 209, 189, 255) :
            new Color32(208, 164, 90, 255);
    }
}
