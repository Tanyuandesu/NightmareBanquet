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

    public sealed class HellSchoolCore
    {
        // Centres whose entire 5x5 footprint belongs to this region.
        public IReadOnlyList<Vector2Int> Cells { get; }
        internal HellSchoolCore(List<Vector2Int> cells) { Cells = cells.AsReadOnly(); }
    }

    public struct HellSchoolDoorSite
    {
        // First opening cell in ascending lateral coordinate. Normal points out of the room.
        public Vector2Int Cell { get; }
        public Vector2Int Normal { get; }
        public int Width { get; }
        public int RoomRegionId { get; }
        public int ApproachRegionId { get; }
        public int TrafficRegionId { get; }
        internal HellSchoolDoorSite(Vector2Int cell, Vector2Int normal, int width,
            int room, int approach, int traffic)
        {
            Cell = cell;
            Normal = normal;
            Width = width;
            RoomRegionId = room;
            ApproachRegionId = approach;
            TrafficRegionId = traffic;
        }
    }

    public sealed class HellSchoolRegion
    {
        public int Id { get; }
        public HellSchoolRole Role { get; }
        public IReadOnlyList<Vector2Int> Cells { get; }
        public IReadOnlyList<int> AdjacentRegionIds { get; }
        public IReadOnlyList<HellSchoolWallFace> WallFaces { get; }
        public float Confidence { get; internal set; }
        public string Reason { get; internal set; }
        public bool IsTraffic { get; internal set; }
        public bool IsCrossing { get; internal set; }
        public bool IsEntrance { get; internal set; }
        public bool IsComplex { get; internal set; }
        public bool IsClassroomCandidate { get; internal set; }
        public int OpeningCount { get; internal set; }
        public int OpeningDirectionCount { get; internal set; }
        public int TrafficOpeningCount { get; internal set; }
        public float FillRatio { get; internal set; }
        public float WallRatio { get; internal set; }
        public IReadOnlyList<HellSchoolCore> Cores { get; internal set; }
        public IReadOnlyList<HellSchoolDoorSite> DoorSites { get; internal set; }

        internal HellSchoolRegion(int id, HellSchoolRole role, List<Vector2Int> cells,
            List<int> adjacent, List<HellSchoolWallFace> walls)
        {
            Id = id;
            Role = role;
            Cells = cells.AsReadOnly();
            AdjacentRegionIds = adjacent.AsReadOnly();
            WallFaces = walls.AsReadOnly();
        }
    }

    public sealed class HellSchoolSpatialAnalysis
    {
        public const int Version = 2;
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
