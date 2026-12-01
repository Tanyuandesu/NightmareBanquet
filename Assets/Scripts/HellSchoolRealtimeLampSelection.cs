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

        public int Find(Vector3 position, int current, int other, int excluded = -1, Vector3 viewForward = default(Vector3))
        {
            int best = -1;
            float nearest = float.PositiveInfinity;
            for (int index = 0; index < lamps.Count; index++)
            {
                if (index == excluded) continue;
                float score = Score(index, position, viewForward);
                if (index == current || index == other) score -= SwitchMargin;
                if (score >= nearest) continue;
                nearest = score;
                best = index;
            }
            return best;
        }

        private float Score(int index, Vector3 position, Vector3 viewForward)
        {
            Vector3 offset = lamps[index].Center - position;
            offset.y = 0;
            if (offset.sqrMagnitude > SearchRadius * SearchRadius ||
                !HellSchoolShadowPilotPlan.Clear(map, position, lamps[index].Center))
                return float.PositiveInfinity;
            // Prefer lamps that contribute to what the player is actually looking at.
            // Keep the world-space fixture positions fixed; this only changes selection order.
            float distance = offset.magnitude;
            viewForward.y = 0f;
            if (distance > .001f && viewForward.sqrMagnitude > .001f)
            {
                float alignment = Vector3.Dot(offset * (1f / distance), viewForward.normalized);
                distance -= 1.5f * (alignment > 0f ? alignment : 0f);
                distance += .75f * (alignment < 0f ? -alignment : 0f);
            }
            return distance;
        }
    }
}
