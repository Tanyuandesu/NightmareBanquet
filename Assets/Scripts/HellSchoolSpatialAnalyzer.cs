using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>Read-only interpretation of the generator's published occupancy grid.</summary>
    public static class HellSchoolSpatialAnalyzer
    {
        public static HellSchoolSpatialAnalysis Analyze(HellMapGenerator map)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            return new Grid(map).Analyze(map);
        }

        private sealed class Grid
        {
            // HellMapGenerator guarantees a rim of solid cells. All neighbour offsets
            // below originate at an open cell, including each step of a straight ray.
            private readonly int size;
            private readonly int[] directions;
            private readonly bool[] open, broad;
            private readonly int[] horizontal, vertical;
            private readonly HellSchoolRole[] roles;

            public Grid(HellMapGenerator map)
            {
                size = map.Size;
                directions = new[] { -size, 1, size, -1 };
                open = new bool[size * size];
                broad = new bool[open.Length];
                horizontal = new int[open.Length];
                vertical = new int[open.Length];
                roles = new HellSchoolRole[open.Length];
                for (int p = 0; p < open.Length; p++)
                    open[p] = !map.IsWall(p % size, p / size);
            }

            public HellSchoolSpatialAnalysis Analyze(HellMapGenerator map)
            {
                for (int p = 0; p < open.Length; p++)
                {
                    if (!open[p]) continue;
                    if (!open[p - 1]) FillSpan(p, 1, horizontal);
                    if (!open[p - size]) FillSpan(p, size, vertical);
                }

                // The union of complete 3x3 patches includes room edges and corners
                // without promoting an unsupported 1/2-wide crossing to a room.
                for (int p = 0; p < open.Length; p++)
                {
                    if (!open[p] || !HasSolidFloorPatch(p)) continue;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            broad[p + dy * size + dx] = true;
                }

                for (int p = 0; p < open.Length; p++)
                {
                    if (!broad[p]) continue;
                    if (WideThroat(p, 1, vertical) || WideThroat(p, size, horizontal))
                    {
                        broad[p] = false;
                        roles[p] = HellSchoolRole.Connector;
                    }
                }

                var visited = new bool[open.Length];
                for (int p = 0; p < open.Length; p++)
                {
                    if (!broad[p] || visited[p]) continue;
                    List<int> cells = Collect(p, visited, q => broad[q]);
                    HellSchoolRole role = BroadRole(cells);
                    foreach (int cell in cells) roles[cell] = role;
                }
                for (int p = 0; p < open.Length; p++)
                    if (open[p] && !broad[p] && roles[p] != HellSchoolRole.Connector)
                        roles[p] = TrafficRole(p);
                return BuildRegions(map);
            }

            private void FillSpan(int start, int stride, int[] spans)
            {
                int end = start;
                while (open[end]) end += stride;
                int length = (end - start) / stride;
                for (int p = start; p != end; p += stride) spans[p] = length;
            }

            private bool HasSolidFloorPatch(int p)
            {
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (!open[p + dy * size + dx]) return false;
                return true;
            }

            // A short 3/4-wide pinch between much wider blocks can survive the
            // opening. Recognise both flanks from grid measurements alone.
            private bool WideThroat(int p, int step, int[] crossWidths)
            {
                int width = crossWidths[p];
                return width >= 3 && width <= 4
                    && ReachesWideFlank(p, step, crossWidths, width)
                    && ReachesWideFlank(p, -step, crossWidths, width);
            }

            private bool ReachesWideFlank(int p, int step, int[] widths, int width)
            {
                for (int i = 0; i < 3; i++)
                {
                    p += step;
                    if (!open[p]) return false;
                    if (widths[p] >= 2 * width) return true;
                    if (widths[p] != width) return false;
                }
                return false;
            }

            private HellSchoolRole BroadRole(List<int> cells)
            {
                int minX = size, maxX = 0, minY = size, maxY = 0;
                int perimeter = 0, wallEdges = 0;
                foreach (int p in cells)
                {
                    int x = p % size, y = p / size;
                    minX = Math.Min(minX, x);
                    minY = Math.Min(minY, y);
                    maxX = Math.Max(maxX, x);
                    maxY = Math.Max(maxY, y);
                    foreach (int d in directions)
                    {
                        if (!broad[p + d]) perimeter++;
                        if (!open[p + d]) wallEdges++;
                    }
                }
                int w = maxX - minX + 1, h = maxY - minY + 1;
                // Reject thin, irregular or very exposed unions of hub/room patches.
                // Multiplication keeps comparisons exact and independent of culture.
                bool plausible = cells.Count >= 12 && 100 * cells.Count >= 65 * w * h
                    && Math.Max(w, h) <= 3 * Math.Min(w, h)
                    && 100 * wallEdges >= 50 * perimeter;
                return plausible ? HellSchoolRole.RoomCandidate : HellSchoolRole.Ambiguous;
            }

            private HellSchoolRole TrafficRole(int p)
            {
                int degree = 0, arms = 0;
                bool entrance = false;
                foreach (int d in directions)
                {
                    int q = p + d;
                    if (!open[q]) continue;
                    degree++;
                    int[] crossWidths = Math.Abs(d) == size ? horizontal : vertical;
                    // Two successive open steps and a narrow cross section beyond
                    // the centre suppress the spurious branches inside a 2-wide hall.
                    if (!broad[q] && open[q + d] && !broad[q + d] && crossWidths[q + d] <= 2)
                        arms++;
                    if (broad[q] && roles[q] == HellSchoolRole.RoomCandidate
                        && open[p - d] && crossWidths[p] <= 2) entrance = true;
                }
                if (degree == 1 || IsTwoWideCap(p)) return HellSchoolRole.DeadEnd;
                if (arms >= 3) return HellSchoolRole.Junction;
                if (entrance) return HellSchoolRole.Connector;
                if ((Math.Min(horizontal[p], vertical[p]) <= 2 && Math.Max(horizontal[p], vertical[p]) >= 3)
                    || (arms >= 1 && degree == 2)) return HellSchoolRole.Corridor;
                return HellSchoolRole.Ambiguous;
            }

            // A two-wide blind end has no degree-one cell. Both lanes must stop
            // flush against walls and retain width two for two steps inward.
            private bool IsTwoWideCap(int p)
            {
                foreach (int d in directions)
                {
                    if (open[p - d] || !open[p + d]) continue;
                    bool alongY = Math.Abs(d) == size;
                    int[] widths = alongY ? horizontal : vertical;
                    if (widths[p] != 2 || widths[p + d] != 2) continue;
                    int lateral = alongY ? 1 : size;
                    int mate = open[p + lateral] ? p + lateral : p - lateral;
                    if (!open[mate - d] && open[mate + d] && open[mate + 2 * d]
                        && open[p + 2 * d] && widths[p + 2 * d] == 2) return true;
                }
                return false;
            }

            private List<int> Collect(int first, bool[] visited, Predicate<int> include)
            {
                var cells = new List<int> { first };
                visited[first] = true;
                for (int i = 0; i < cells.Count; i++)
                    foreach (int d in directions)
                    {
                        int q = cells[i] + d;
                        if (!open[q] || visited[q] || !include(q)) continue;
                        visited[q] = true;
                        cells.Add(q);
                    }
                return cells;
            }

            private HellSchoolSpatialAnalysis BuildRegions(HellMapGenerator map)
            {
                var groups = new List<List<int>>();
                var visited = new bool[open.Length];
                var ids = new int[open.Length];
                for (int p = 0; p < open.Length; p++)
                {
                    if (!open[p] || visited[p]) continue;
                    HellSchoolRole role = roles[p];
                    var cells = Collect(p, visited, q => roles[q] == role);
                    groups.Add(cells);
                    foreach (int q in cells) ids[q] = groups.Count;
                }

                var regions = new List<HellSchoolRegion>(groups.Count);
                foreach (List<int> group in groups)
                {
                    int first = group[0], id = ids[first];
                    var cells = new List<Vector2Int>(group.Count);
                    var walls = new List<HellSchoolWallFace>();
                    var neighbours = new SortedSet<int>();
                    foreach (int p in group)
                    {
                        var cell = new Vector2Int(p % size, p / size);
                        cells.Add(cell);
                        foreach (int d in directions)
                        {
                            int q = p + d;
                            if (!open[q])
                            {
                                var normal = new Vector2Int(q % size - cell.x, q / size - cell.y);
                                walls.Add(new HellSchoolWallFace(cell, normal));
                            }
                            else if (ids[q] != id) neighbours.Add(ids[q]);
                        }
                    }
                    float confidence;
                    string reason = Evidence(roles[first], out confidence);
                    regions.Add(new HellSchoolRegion(id, roles[first], cells,
                        new List<int>(neighbours), walls, confidence, reason));
                }
                return new HellSchoolSpatialAnalysis(map, ids, regions);
            }

            // Confidence is an ordinal heuristic, not a calibrated probability.
            private static string Evidence(HellSchoolRole role, out float confidence)
            {
                switch (role)
                {
                    case HellSchoolRole.Corridor: confidence = .8f; return "Narrow straight run or connected bend.";
                    case HellSchoolRole.Junction: confidence = .85f; return "At least three narrow traffic arms.";
                    case HellSchoolRole.RoomCandidate: confidence = .75f; return "Connected 3x3 support, compact footprint and enclosed perimeter.";
                    case HellSchoolRole.Connector: confidence = .7f; return "Narrow room approach or short throat between wide flanks.";
                    case HellSchoolRole.DeadEnd: confidence = .95f; return "Single open neighbour or a two-lane blind cap.";
                    default: confidence = .3f; return "Conflicting or insufficient shape and traffic evidence.";
                }
            }
        }
    }
}
