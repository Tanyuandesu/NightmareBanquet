using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    public enum HellSchoolRole
    {
        Wall, Corridor, Junction, RoomCandidate, Connector, DeadEnd, Ambiguous
    }

    public struct HellSchoolWallFace
    {
        public Vector2Int Cell { get; }
        public Vector2Int Normal { get; } // From the open cell toward the solid neighbour in map coordinates.

        internal HellSchoolWallFace(Vector2Int cell, Vector2Int normal)
        {
            Cell = cell;
            Normal = normal;
        }
    }

    public sealed class HellSchoolRegion
    {
        public int Id { get; }
        public HellSchoolRole Role { get; }
        public IReadOnlyList<Vector2Int> Cells { get; }
        public IReadOnlyList<int> AdjacentRegionIds { get; }
        public IReadOnlyList<HellSchoolWallFace> WallFaces { get; }
        public float Confidence { get; }
        public string Reason { get; }

        internal HellSchoolRegion(int id, HellSchoolRole role, List<Vector2Int> cells,
            List<int> adjacent, List<HellSchoolWallFace> walls, float confidence, string reason)
        {
            Id = id;
            Role = role;
            Cells = cells.AsReadOnly();
            AdjacentRegionIds = adjacent.AsReadOnly();
            WallFaces = walls.AsReadOnly();
            Confidence = confidence;
            Reason = reason;
        }
    }

    public sealed class HellSchoolSpatialAnalysis
    {
        public const int Version = 1;
        public int Size { get; }
        public uint Seed { get; }
        public bool IsTraining { get; }
        public IReadOnlyList<HellSchoolRegion> Regions { get; }
        private readonly int[] regionIds;

        internal HellSchoolSpatialAnalysis(HellMapGenerator map, int[] ids, List<HellSchoolRegion> regions)
        {
            Size = map.Size;
            Seed = map.Seed;
            IsTraining = map.IsTraining;
            regionIds = ids;
            Regions = regions.AsReadOnly();
        }

        // IDs are one-based and assigned in ascending (y,x) order of first cell.
        // Zero denotes a wall, including the space outside the grid.
        public int RegionIdAt(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Size && y < Size ? regionIds[y * Size + x] : 0;
        }

        public HellSchoolRole RoleAt(int x, int y)
        {
            int id = RegionIdAt(x, y);
            return id == 0 ? HellSchoolRole.Wall : Regions[id - 1].Role;
        }
    }
}
