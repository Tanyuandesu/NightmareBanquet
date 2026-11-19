using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>One fixed school lamp and a view of the light boundary at an existing wall corner.</summary>
    public sealed class HellSchoolShadowPilotPlan
    {
        public const float Range = 4.5f;
        public HellSchoolLampSite Lamp { get; private set; }
        public Vector3 LightPosition { get; private set; }
        public Vector3 Eye { get; private set; }
        public Vector3 LitFloor { get; private set; }
        public Vector3 ShadedFloor { get; private set; }
        public Vector3 Target => (LitFloor + ShadedFloor) * .5f;

        // Only invoked by the pilot. Refuse a map without a readable same-view
        // pair instead of putting a light or a test wall in an invented position.
        public static HellSchoolShadowPilotPlan Find(HellMapGenerator map, HellSchoolArchitecturePlan architecture)
        {
            HellSchoolShadowPilotPlan best = null;
            float bestScore = float.MaxValue;
            var steps = new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            float eyeHeight = architecture.ScaleProfile.EyeHeight;
            foreach (var lamp in architecture.Lamps)
            {
                var lightPosition = lamp.Center - Vector3.up * .065f;
                for (int dz = -6; dz <= 6; dz++)
                for (int dx = -6; dx <= 6; dx++)
                {
                    var floor = new Vector3(lightPosition.x + dx * .5f, .012f, lightPosition.z + dz * .5f);
                    // Quarter-cell probes do not lie exactly on a wall plane.
                    floor += new Vector3(.19f, 0, .19f);
                    if ((floor - lightPosition).sqrMagnitude > 12 || !Walkable(map, floor) ||
                        !Clear(map, lightPosition, floor)) continue;

                    foreach (var step in steps)
                    {
                        var shaded = floor + step * .5f;
                        if ((shaded - lightPosition).sqrMagnitude > 13 ||
                            !Walkable(map, shaded) || Clear(map, lightPosition, shaded, -.17f) ||
                            !Clear(map, floor, shaded)) continue;

                        var middle = (floor + shaded) * .5f;
                        float score = (middle - lightPosition).sqrMagnitude + (lamp.IsCorridor ? 0 : 1);
                        if (score >= bestScore) continue;
                        foreach (var view in steps)
                        {
                            var eye = middle + view * 1.85f;
                            eye.y = eyeHeight;
                            if (!CameraClearance(map, eye) || !Clear(map, eye, floor) || !Clear(map, eye, shaded))
                                continue;
                            bestScore = score;
                            best = new HellSchoolShadowPilotPlan
                            {
                                Lamp = lamp, LightPosition = lightPosition, Eye = eye,
                                LitFloor = floor, ShadedFloor = shaded
                            };
                            break;
                        }
                    }
                }
            }

            return best;
        }

        public static bool Walkable(HellMapGenerator map, Vector3 world)
        {
            float spacing = HellWorldScale.Cell;
            return !map.IsWall((int)Math.Floor(world.x / spacing), (int)Math.Floor(-world.z / spacing));
        }

        public static bool Clear(HellMapGenerator map, Vector3 from, Vector3 to, float tolerance = -.002f)
        {
            var delta = to - from;
            delta.y = 0;
            float distance = delta.magnitude;
            if (distance < .001f) return true;
            return map.WallRayDistance(from, delta, distance) >= distance + tolerance;
        }

        static bool CameraClearance(HellMapGenerator map, Vector3 eye)
        {
            const float clearance = .23f;
            return Walkable(map, eye + new Vector3(clearance, 0, clearance))
                && Walkable(map, eye + new Vector3(clearance, 0, -clearance))
                && Walkable(map, eye + new Vector3(-clearance, 0, clearance))
                && Walkable(map, eye + new Vector3(-clearance, 0, -clearance));
        }
    }
}
