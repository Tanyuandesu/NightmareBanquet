using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>Ranks existing fixtures in world space. Allocation and rendering stay with the controller.</summary>
    internal sealed class HellSchoolRealtimeLampSelection
    {
        internal const float SearchRadius = 7f;
        internal const float SwitchMargin = .75f;
        private readonly HellMapGenerator map;
        private readonly IReadOnlyList<HellSchoolLampSite> lamps;

        public HellSchoolRealtimeLampSelection(HellMapGenerator map, IReadOnlyList<HellSchoolLampSite> lamps)
        {
            this.map = map;
            this.lamps = lamps;
        }

        public int Find(Vector3 position, int current, int excluded = -1)
        {
            int best = -1;
            float nearest = float.PositiveInfinity;
            for (int index = 0; index < lamps.Count; index++)
            {
                if (index == excluded) continue;
                float score = Score(index, position);
                if (score >= nearest) continue;
                nearest = score;
                best = index;
            }
            if (current >= 0 && current != excluded && Score(current, position) <= nearest + SwitchMargin &&
                !float.IsPositiveInfinity(Score(current, position))) return current;
            return best;
        }

        private float Score(int index, Vector3 position)
        {
            Vector3 offset = lamps[index].Center - position;
            offset.y = 0;
            if (offset.sqrMagnitude > SearchRadius * SearchRadius ||
                !HellSchoolShadowPilotPlan.Clear(map, position, lamps[index].Center))
                return float.PositiveInfinity;
            return offset.magnitude;
        }
    }
}
