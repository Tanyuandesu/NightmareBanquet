using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace TaninSokuJigoku
{
    // Interprets the completed Phase 1 partition. No reads from generator internals.
    internal sealed class HellSchoolRegionSemantics
    {
        private struct Mouth
        {
            public int First, Outward, Lateral, Width;
        }

        private readonly int size;
        private readonly int[] ids, offsets;
        private readonly bool[] core;
        private readonly List<HellSchoolRegion> regions;

        internal HellSchoolRegionSemantics(int size, int[] ids, List<HellSchoolRegion> regions)
        {
            this.size = size;
            this.ids = ids;
            this.regions = regions;
            offsets = new[] { -size, 1, size, -1 };
            core = new bool[ids.Length];
        }

        internal void Measure()
        {
            foreach (var region in regions) region.Cores = FindCores(region).AsReadOnly();
            foreach (var region in regions) Interpret(region);
        }

        private Vector2Int Position(int p) { return new Vector2Int(p % size, p / size); }

        private List<HellSchoolCore> FindCores(HellSchoolRegion region)
        {
            var cores = new List<HellSchoolCore>();
            foreach (var c in region.Cells)
            {
                if (c.x < 2 || c.y < 2 || c.x + 2 >= size || c.y + 2 >= size) continue;
                bool supported = true;
                for (int y = c.y - 2; y <= c.y + 2 && supported; y++)
                    for (int x = c.x - 2; x <= c.x + 2; x++)
                        if (ids[y * size + x] != region.Id) { supported = false; break; }
                core[c.y * size + c.x] = supported;
            }
            foreach (var c in region.Cells)
            {
                int first = c.y * size + c.x;
                if (!core[first]) continue;
                var component = new List<int> { first };
                var cells = new List<Vector2Int>();
                core[first] = false;
                for (int i = 0; i < component.Count; i++)
                {
                    cells.Add(Position(component[i]));
                    foreach (int d in offsets)
                    {
                        int q = component[i] + d;
                        if (!core[q]) continue;
                        core[q] = false;
                        component.Add(q);
                    }
                }
                cores.Add(new HellSchoolCore(cells));
            }
            return cores;
        }

        private bool IsBoundary(int p, int d, int id)
        {
            return ids[p] == id && ids[p + d] != 0 && ids[p + d] != id;
        }

        // A physical mouth is one contiguous coplanar strip, even when labels on
        // its far side change. Two disjoint strips into the same region stay separate.
        private List<Mouth> FindMouths(HellSchoolRegion region)
        {
            var mouths = new List<Mouth>();
            foreach (var c in region.Cells)
            {
                int p = c.y * size + c.x;
                foreach (int d in offsets)
                {
                    int lateral = Math.Abs(d) == size ? 1 : size;
                    if (!IsBoundary(p, d, region.Id) || IsBoundary(p - lateral, d, region.Id)) continue;
                    int width = 1;
                    while (IsBoundary(p + width * lateral, d, region.Id)) width++;
                    mouths.Add(new Mouth { First = p, Outward = d, Lateral = lateral, Width = width });
                }
            }
            return mouths;
        }

        private static bool IsHall(HellSchoolRole role)
        {
            return role == HellSchoolRole.Corridor || role == HellSchoolRole.Junction;
        }

        private static bool IsBroad(HellSchoolRegion region)
        {
            return region.Role == HellSchoolRole.RoomCandidate || region.Cores.Count > 0;
        }

        private bool FeedsTraffic(Mouth m)
        {
            if (m.Width > 2) return false;
            for (int i = 0; i < m.Width; i++)
            {
                int outside = m.First + i * m.Lateral + m.Outward;
                var role = regions[ids[outside] - 1].Role;
                if (IsHall(role)) return true;
                // A connector counts only with an actual onward narrow traffic lane.
                if (role != HellSchoolRole.Connector) continue;
                int onward = outside + m.Outward;
                while (ids[onward] == ids[outside]) onward += m.Outward;
                if (ids[onward] > 0 && IsHall(regions[ids[onward] - 1].Role)) return true;
            }
            return false;
        }

        private bool LinksBroadSpace(Mouth m, int connectorId)
        {
            for (int i = 0; i < m.Width; i++)
            {
                int p = m.First + i * m.Lateral;
                int outside = ids[p + m.Outward];
                if (!IsBroad(regions[outside - 1])) continue;
                int other = p - m.Outward;
                while (ids[other] == connectorId) other -= m.Outward;
                if (ids[other] != 0 && ids[other] != outside) return true;
            }
            return false;
        }

        private void Interpret(HellSchoolRegion region)
        {
            var mouths = FindMouths(region);
            var directions = new HashSet<int>();
            var trafficDirections = new HashSet<int>();
            int boundaryEdges = region.WallFaces.Count;
            bool validEntrance = false;
            foreach (var m in mouths)
            {
                boundaryEdges += m.Width;
                directions.Add(m.Outward);
                if (FeedsTraffic(m))
                {
                    region.TrafficOpeningCount++;
                    trafficDirections.Add(m.Outward);
                }
                if (region.Role == HellSchoolRole.Connector && LinksBroadSpace(m, region.Id))
                    validEntrance = true;
            }
            int minX = size, minY = size, maxX = 0, maxY = 0;
            foreach (var c in region.Cells)
            {
                minX = Math.Min(minX, c.x);
                minY = Math.Min(minY, c.y);
                maxX = Math.Max(maxX, c.x);
                maxY = Math.Max(maxY, c.y);
            }
            int width = maxX - minX + 1, height = maxY - minY + 1;
            region.FillRatio = (float)region.Cells.Count / (width * height);
            region.WallRatio = (float)region.WallFaces.Count / boundaryEdges;
            region.OpeningCount = mouths.Count;
            region.OpeningDirectionCount = directions.Count;
            bool broad = IsBroad(region);
            region.IsComplex = region.Cores.Count >= 2 || (broad && region.FillRatio < .65f);
            region.IsCrossing = region.Role == HellSchoolRole.Junction ||
                (broad && region.TrafficOpeningCount >= 3 && trafficDirections.Count >= 2);
            region.IsTraffic = IsHall(region.Role) || validEntrance ||
                (broad && region.TrafficOpeningCount >= 2);
            // A narrow, fully rectangular room has no 5x5 core by construction.
            // Accept this alternative only with a single narrow boundary opening.
            bool simpleSmallRoom = Math.Min(width, height) < 5 && Math.Min(width, height) >= 3 &&
                region.Cells.Count == width * height && mouths.Count == 1 && mouths[0].Width <= 2;
            region.IsClassroomCandidate = region.Role == HellSchoolRole.RoomCandidate &&
                (region.Cores.Count == 1 || simpleSmallRoom) && region.FillRatio >= .85f && region.WallRatio >= .75f &&
                Math.Max(width, height) <= 2 * Math.Min(width, height) &&
                mouths.Count >= 1 && mouths.Count <= 2 && !region.IsTraffic;
            var doors = new List<HellSchoolDoorSite>();
            if (region.IsClassroomCandidate)
                foreach (var m in mouths)
                    if (TryDoor(region.Id, m, out var door)) doors.Add(door);
            region.DoorSites = doors.AsReadOnly();
            region.IsEntrance = validEntrance || doors.Count > 0;
            SetEvidence(region);
        }

        private bool TryDoor(int roomId, Mouth m, out HellSchoolDoorSite door)
        {
            door = default(HellSchoolDoorSite);
            if (m.Width > 2) return false;
            int first = m.First + m.Outward;
            int approach = ids[first], traffic = ids[first + m.Outward];
            if (regions[approach - 1].Role != HellSchoolRole.Connector || traffic == 0 ||
                !IsHall(regions[traffic - 1].Role)) return false;
            // Lateral jambs are true solid cells adjacent to the opening. Require
            // one more full row of room inward, and the same traffic ID on every lane.
            if (ids[first - m.Lateral] != 0 || ids[first + m.Width * m.Lateral] != 0) return false;
            for (int i = 0; i < m.Width; i++)
            {
                int p = first + i * m.Lateral;
                if (ids[p] != approach || ids[p + m.Outward] != traffic ||
                    ids[p - 2 * m.Outward] != roomId) return false;
            }
            var normal = Math.Abs(m.Outward) == size ? new Vector2Int(0, Math.Sign(m.Outward))
                : new Vector2Int(Math.Sign(m.Outward), 0);
            door = new HellSchoolDoorSite(Position(first), normal, m.Width, roomId, approach, traffic);
            return true;
        }

        // Ordinal support for the original primary role, independent of classification thresholds.
        private static void SetEvidence(HellSchoolRegion r)
        {
            float score;
            switch (r.Role)
            {
                case HellSchoolRole.RoomCandidate:
                    score = .20f + .30f * r.FillRatio + .30f * r.WallRatio +
                        (r.Cores.Count == 1 ? .15f : 0f) -
                        .04f * Math.Min(4, Math.Max(0, r.OpeningCount - 2));
                    break;
                case HellSchoolRole.Connector:
                    score = .30f + (r.IsEntrance ? .35f : 0f) +
                        .15f * r.WallRatio + .10f * r.FillRatio;
                    break;
                case HellSchoolRole.Corridor:
                    score = .40f + .35f * r.WallRatio + .15f * r.FillRatio;
                    break;
                case HellSchoolRole.Junction:
                    score = .45f + .10f * Math.Min(4, r.OpeningDirectionCount) + .05f * r.FillRatio;
                    break;
                case HellSchoolRole.DeadEnd:
                    score = .55f + .35f * r.WallRatio + (r.OpeningCount == 1 ? .10f : 0f);
                    break;
                default:
                    score = .15f + .15f * r.FillRatio + .10f * r.WallRatio;
                    break;
            }
            r.Confidence = score;
            r.Reason = string.Format(CultureInfo.InvariantCulture,
                "{0}: fill={1:F2}, wall={2:F2}, cores5={3}, openings={4}, directions={5}, trafficMouths={6}, throughEntrance={7}.",
                r.Role, r.FillRatio, r.WallRatio, r.Cores.Count, r.OpeningCount,
                r.OpeningDirectionCount, r.TrafficOpeningCount, r.IsEntrance);
        }
    }
}
