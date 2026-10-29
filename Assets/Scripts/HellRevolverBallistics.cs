using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>Verified HTML v7.4 revolver constants and pure firing formulas.</summary>
    public static class HellRevolverBallistics
    {
        public const float Damage = 44f;
        public const float HeadMultiplier = 1.8f;
        public const float TapRate = 4f;
        public const float HoldRatio = .7f;
        public const float Range = 48f;
        public const float AccurateUntil = 8f;
        public const float SpreadPerUnitDegrees = .10f;
        public const float MaxSpreadDegrees = 2.4f;

        public static float ShotsPerSecond(bool manual)
        {
            return TapRate * (manual ? 1f : HoldRatio);
        }

        /// <summary>
        /// EXACT v7.4 formula: (rng() + rng() - 1) * spreadRad.
        /// Random values MUST be independent uniform [0, 1).
        /// This is triangular, not a uniform spread.
        /// </summary>
        public static float SpreadOffsetDegrees(float wallDistance, float uniformA, float uniformB)
        {
            float excess = Mathf.Max(0f, wallDistance - HellTuning.Current.RevolverSpreadStart);
            float maxAngle = Mathf.Min(HellTuning.Current.RevolverMaxSpreadDeg,
                                       excess * HellTuning.Current.RevolverSpreadPerUnit);
            return (uniformA + uniformB - 1f) * maxAngle;
        }
    }

    /// <summary>
    /// Reproducible per-run random stream. It deliberately does not touch the map
    /// generator's seed stream. When staged enemy generation is ported, align the
    /// order of draws to the shared HTML random stream if exact cross-engine
    /// shot-by-shot reproduction becomes necessary.
    /// </summary>
    public struct HellShotRandom
    {
        private uint state;

        public HellShotRandom(uint seed) { state = seed; }

        public float Next()
        {
            unchecked
            {
                state += 0x6D2B79F5u;
                uint t = (state ^ (state >> 15)) * (1u | state);
                t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
                return (float)((double)(t ^ (t >> 14)) / 4294967296.0);
            }
        }
    }
}
