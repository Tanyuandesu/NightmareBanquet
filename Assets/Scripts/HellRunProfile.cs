using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Verified v7.4 Easy, Normal and Hard profiles, including two Hard Bosses.
    /// </summary>
    public enum HellRunDifficulty { Easy, Normal, Hard }

    public struct HellRunProfile
    {
        public HellRunDifficulty Difficulty;
        public float PlayerHp, EnemyHp, Speed, Damage, AttackCadence;
        public float ProjectileScale, RailSpeed, PrefectWindup, RusherWindup, WardenWindup;
        public float Memory, WakeRadius, RegenDelay, RegenRate;
        public float ShellTime, DashTime, Heal;
        public int Count, WakeMin, WakeMax, HunterCap;

        public bool PressureEnabled => Difficulty != HellRunDifficulty.Easy;
        // Preserve HasBosses as the HARD combat-scaling flag: Normal has
        // one final Boss but retains its own (less aggressive) modifiers.
        public bool HasBosses => Difficulty == HellRunDifficulty.Hard;
        public int BossQuota => Difficulty == HellRunDifficulty.Hard ? 2 :
                                Difficulty == HellRunDifficulty.Normal ? 1 : 0;
        public string Name => Difficulty == HellRunDifficulty.Hard ? "HARD" :
            Difficulty == HellRunDifficulty.Normal ? "NORMAL" : "EASY";
        public float PressureCadence(float pressure) =>
            AttackCadence * (PressureEnabled ? 1f - pressure * (HasBosses ? .0034f : .0028f) : 1f);
        public float ProjectileFactor(float pressure) =>
            ProjectileScale * (PressureEnabled ? 1f + pressure * (HasBosses ? .00135f : .001f) : 1f);
        public float MovementFactor(float pressure) =>
            Speed * (PressureEnabled ? 1f + pressure * (HasBosses ? .0016f : .0012f) : 1f);
        public float VisionBonus(float pressure) =>
            PressureEnabled ? pressure * .03f : 0f;

        public static HellRunProfile Easy => new HellRunProfile
        {
            Difficulty = HellRunDifficulty.Easy, PlayerHp=440, EnemyHp=1.28f,
            Speed=1.18f, Damage=1.35f, AttackCadence=1f,
            ProjectileScale=1f, RailSpeed=14f,
            PrefectWindup=.75f, RusherWindup=.38f, WardenWindup=.58f,
            Memory=6.25f, WakeRadius=11f, RegenDelay=18f, RegenRate=.04f,
            ShellTime=2.2f, DashTime=1.1f, Heal=6f, Count=30,
            WakeMin=1, WakeMax=2, HunterCap=6
        };
        public static HellRunProfile Normal => new HellRunProfile
        {
            Difficulty = HellRunDifficulty.Normal, PlayerHp=400, EnemyHp=1.45f,
            Speed=1.3f, Damage=1.65f, AttackCadence=.86f,
            ProjectileScale=1.28f, RailSpeed=16.5f,
            PrefectWindup=.55f, RusherWindup=.30f, WardenWindup=.46f,
            Memory=10f, WakeRadius=15f, RegenDelay=10f, RegenRate=.06f,
            ShellTime=2.8f, DashTime=1.45f, Heal=6f, Count=36,
            WakeMin=3, WakeMax=3, HunterCap=7
        };
        public static HellRunProfile Hard => new HellRunProfile
        {
            Difficulty = HellRunDifficulty.Hard, PlayerHp=300, EnemyHp=1.595f,
            Speed=1.43f, Damage=1.815f, AttackCadence=.70f,
            ProjectileScale=1.45f, RailSpeed=18.5f,
            PrefectWindup=.44f, RusherWindup=.24f, WardenWindup=.36f,
            Memory=13f, WakeRadius=15f, RegenDelay=6f, RegenRate=.08f,
            ShellTime=2.8f, DashTime=1.45f, Heal=6f, Count=36,
            WakeMin=3, WakeMax=3, HunterCap=8
        };

    }
}
