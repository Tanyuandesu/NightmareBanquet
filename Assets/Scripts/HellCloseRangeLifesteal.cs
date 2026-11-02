using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Recover 10 player HP for one full enemy HP bar actually damaged from
    /// close range. Enemy regeneration permits repeated real damage and healing.
    /// </summary>
    public static class HellCloseRangeLifesteal
    {
        public const float HealPerFullBar = 10f;
        public const float EasyRadius = 3f;
        public const float NormalHardRadius = 2.7f;

        public static float Calculate(float actualDamage, float enemyMaxHp,
                                      float planarDistance, float radius)
        {
            if (actualDamage <= 0f || enemyMaxHp <= 0f ||
                planarDistance > radius)
                return 0f;
            return HealPerFullBar * Mathf.Min(actualDamage, enemyMaxHp) / enemyMaxHp;
        }
    }
}
