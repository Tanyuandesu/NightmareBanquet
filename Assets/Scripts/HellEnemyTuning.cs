using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Numbers from v7.4: K.rusher and prof().easy. One location for later
    /// difficulty profiles; no arbitrary new enemy balancing.
    /// </summary>
    public static class HellEnemyTuning
    {
        public const float RusherBaseHp = 105f;
        public const float RusherRadius = .23f;
        public const float RusherBaseSpeed = 1.45f;
        public const float RusherBaseDamage = 18f;
        public const float RusherVision = 14f;
        public const float EasyEnemyHpMultiplier = 1.28f;
        public const float EasySpeedMultiplier = 1.18f;
        public const float EasyDamageMultiplier = 1.35f;
        public const float EasyMemorySeconds = 6.25f;
        public const float EasyRegenDelay = 18f;
        public const float EasyRegenPerSecond = .04f;
        public const float EasyAttackCadence = 1f;
        public const float EasyRusherWindup = .38f;
        public const float EasyWakeRadius = 11f;
        public const float MeleeRange = 1.08f;
        public const float MeleeTriggerDistance = 1f;
        public const float MeleeLungeDistance = .28f;
        public const float RusherVisibleBurstDistance = 5.8f;
        public const float RusherVisibleBurstMultiplier = 1.68f;

        public static float RusherHp => Mathf.RoundToInt(RusherBaseHp * EasyEnemyHpMultiplier);
        public static float RusherSpeed => RusherBaseSpeed * EasySpeedMultiplier;
        public static float RusherDamage => RusherBaseDamage * EasyDamageMultiplier;
    }
}
