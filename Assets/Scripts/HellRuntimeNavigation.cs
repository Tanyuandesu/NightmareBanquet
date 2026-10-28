using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Runtime NavMesh built directly from the HTML walkable grid.
    /// No NavMeshSurface asset, scene wiring, or manual baking needed.
    /// The project default radius .5 cannot traverse 1-cell hallways; build
    /// with a copy of the settings reduced to the Rusher's .23 radius.
    /// </summary>
    public sealed class HellRuntimeNavigation
    {
        private NavMeshData data;
        private NavMeshDataInstance instance;
        public bool IsReady { get; private set; }

        public static HellRuntimeNavigation Build(HellMapGenerator map)
        {
            var nav = new HellRuntimeNavigation();
            var sources = new List<NavMeshBuildSource>();
            for (int y = 0; y < map.Size; y++)
            {
                int x = 0;
                while (x < map.Size)
                {
                    if (map.IsWall(x, y)) { x++; continue; }
                    int start = x;
                    while (x < map.Size && !map.IsWall(x, y)) x++;
                    int length = x - start;

                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Box,
                        area = 0,
                        transform = Matrix4x4.TRS(
                            new Vector3((start + length * .5f) * HellWorldScale.Cell,
                                -HellWorldScale.FloorThickness * .5f,
                                -(y + .5f) * HellWorldScale.Cell),
                            Quaternion.identity, Vector3.one),
                        size = new Vector3(length * HellWorldScale.Cell,
                            HellWorldScale.FloorThickness, HellWorldScale.Cell)
                    });
                }
            }

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = HellEnemyTuning.RusherRadius;
            settings.agentHeight = .72f;
            settings.agentClimb = .08f;
            settings.agentSlope = 40f;
            settings.minRegionArea = 0f;
            settings.overrideVoxelSize = true;
            // ~4 voxels per .23-radius agent: good corridor accuracy without
            // excessively expensive rebuilds on every R/T restart.
            settings.voxelSize = .055f;

            var bounds = new Bounds(
                new Vector3(map.Size * .5f, 0f, -map.Size * .5f),
                new Vector3(map.Size + 4, 4, map.Size + 4));
            nav.data = NavMeshBuilder.BuildNavMeshData(
                settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (nav.data == null)
            {
                Debug.LogError("HELL NavMesh: BuildNavMeshData returned null.");
                return nav;
            }

            nav.instance = NavMesh.AddNavMeshData(nav.data);
            nav.IsReady = nav.instance.valid;
            if (!nav.IsReady)
                Debug.LogError("HELL NavMesh: the generated data could not be registered.");
            return nav;
        }

        public bool TryProject(Vector3 point, out Vector3 position)
        {
            position = point;
            if (!IsReady) return false;
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, .55f, NavMesh.AllAreas))
                return false;
            position = hit.position;
            return true;
        }

        public bool HasCompletePath(Vector3 from, Vector3 to)
        {
            if (!TryProject(from, out Vector3 start) ||
                !TryProject(to, out Vector3 end)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(start, end, NavMesh.AllAreas, path)
                   && path.status == NavMeshPathStatus.PathComplete;
        }

        public void Release()
        {
            if (instance.valid) instance.Remove();
            if (data != null) Object.Destroy(data);
            data = null;
            IsReady = false;
        }
    }
}
