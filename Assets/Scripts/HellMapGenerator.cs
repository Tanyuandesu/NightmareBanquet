using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Port of generate() in tanin_fps_work_v7_4_revolver_restart_crashfix.html.
    /// Logical grid and seed are independent from scene meshes and colliders.
    /// HTML (x,y) -> Unity (x,0,-y). One cell remains one horizontal unit.
    /// Do not replace this with a generic maze generator.
    /// </summary>
    public sealed class HellMapGenerator
    {
        private readonly int size;
        private readonly int[,] cells; // [y,x]: 0 = open, 1 = wall
        private readonly List<Vector2Int> hubs = new List<Vector2Int>();
        private Mulberry32 random;

        public uint Seed { get; }
        public bool IsTraining { get; }
        public int Size => size;
        public Vector3 PlayerSpawn { get; private set; }
        public float PlayerYaw { get; private set; }

        private HellMapGenerator(int requestedSize, uint seed, bool training = false)
        {
            Seed = seed;
            IsTraining = training;
            size = training ? 36 : Mathf.Clamp(requestedSize, 36, 72);
            cells = new int[size, size];
            random = new Mulberry32(seed);
            if (training) GenerateTrainingGrid();
            else GenerateGrid();
        }

        public static HellMapGenerator Build(int requestedSize, uint seed)
        {
            return new HellMapGenerator(requestedSize, seed);
        }

        public static HellMapGenerator BuildTraining(uint seed)
        {
            return new HellMapGenerator(36, seed, true);
        }

        private void GenerateTrainingGrid()
        {
            // Fixed four-room loop. Every run has precisely these four 14x14
            // chambers and four 4-cell-wide connections, regardless of seed.
            // 0 is floor; 1 is wall. Same path feeds geometry, LOS, NavMesh.
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) cells[y, x] = 1;
            Rect(2, 2, 15, 15);     // NW
            Rect(19, 2, 15, 15);    // NE
            Rect(2, 19, 15, 15);    // SW
            Rect(19, 19, 15, 15);   // SE
            Rect(16, 8, 4, 4);     // north connector
            Rect(16, 24, 4, 4);    // south connector
            Rect(8, 16, 4, 4);     // west connector
            Rect(24, 16, 4, 4);    // east connector
            PlayerSpawn = CellCenter(9, 9);
            PlayerYaw = 90f; // Face NE connector from the first room.
        }

        public bool IsWall(int x, int y)
        {
            return x < 0 || y < 0 || x >= size || y >= size || cells[y, x] != 0;
        }

        /// <summary>
        /// HTML ray() DDA, translated into the Unity X/-Z coordinate system.
        /// Important: the revolver's spread uses the distance to the wall
        /// straight ahead (not the current target's distance).
        /// </summary>
        public float WallRayDistance(Vector3 origin, Vector3 flatForward, float maxDistance = 48f)
        {
            Vector2 direction = new Vector2(flatForward.x, -flatForward.z).normalized;
            if (direction.sqrMagnitude < .5f) return maxDistance;

            double px = origin.x / HellWorldScale.Cell;
            double py = -origin.z / HellWorldScale.Cell;
            double dx = direction.x;
            double dy = direction.y;
            int mx = (int)Math.Floor(px);
            int my = (int)Math.Floor(py);
            double deltaX = Math.Abs(dx) < 1e-10 ? 1e30 : Math.Abs(1d / dx);
            double deltaY = Math.Abs(dy) < 1e-10 ? 1e30 : Math.Abs(1d / dy);
            int stepX = dx < 0 ? -1 : 1;
            int stepY = dy < 0 ? -1 : 1;
            double sideX = (dx < 0 ? px - mx : mx + 1 - px) * deltaX;
            double sideY = (dy < 0 ? py - my : my + 1 - py) * deltaY;

            for (int step = 0; step < 180; step++)
            {
                bool xSide = sideX < sideY;
                if (xSide) { sideX += deltaX; mx += stepX; }
                else { sideY += deltaY; my += stepY; }

                if (mx < 0 || my < 0 || mx >= size || my >= size) break;
                if (IsWall(mx, my))
                {
                    double hit = xSide
                        ? (mx - px + (1 - stepX) / 2d) / (Math.Abs(dx) < 1e-10 ? 1e-9 : dx)
                        : (my - py + (1 - stepY) / 2d) / (Math.Abs(dy) < 1e-10 ? 1e-9 : dy);
                    return (float)Math.Max(0, Math.Min(maxDistance, hit * HellWorldScale.Cell));
                }

                if (Math.Min(sideX, sideY) > maxDistance / HellWorldScale.Cell) break;
            }

            return maxDistance;
        }

        public IEnumerable<Vector2Int> WalkableCells
        {
            get
            {
                for (int y = 1; y < size - 1; y++)
                    for (int x = 1; x < size - 1; x++)
                        if (!IsWall(x, y)) yield return new Vector2Int(x, y);
            }
        }

        public static Vector3 CellCenter(int x, int y)
        {
            return new Vector3((x + .5f) * HellWorldScale.Cell,
                               0f, -(y + .5f) * HellWorldScale.Cell);
        }

        private double Next() => random.NextDouble();
        private int Ri(int min, int max) => min + (int)Math.Floor(Next() * (max - min + 1));
        private bool Coin(double probability) => Next() < probability;

        private void Rect(int x, int y, int width, int height)
        {
            for (int yy = y; yy < y + height; yy++)
                for (int xx = x; xx < x + width; xx++)
                    if (xx > 0 && yy > 0 && xx < size - 1 && yy < size - 1)
                        cells[yy, xx] = 0;
        }

        private void HallH(int from, int to, int y, int width)
        {
            for (int x = Math.Min(from, to); x <= Math.Max(from, to); x++)
                for (int offset = 0; offset < width; offset++)
                    if (y + offset > 0 && y + offset < size - 1 && x > 0 && x < size - 1)
                        cells[y + offset, x] = 0;
        }

        private void HallV(int from, int to, int x, int width)
        {
            for (int y = Math.Min(from, to); y <= Math.Max(from, to); y++)
                for (int offset = 0; offset < width; offset++)
                    if (x + offset > 0 && x + offset < size - 1 && y > 0 && y < size - 1)
                        cells[y, x + offset] = 0;
        }

        private void Link(Vector2Int a, Vector2Int b, int width)
        {
            if (Coin(.5))
            {
                HallH(a.x, b.x, a.y, width);
                HallV(a.y, b.y, b.x, width);
            }
            else
            {
                HallV(a.y, b.y, a.x, width);
                HallH(a.x, b.x, b.y, width);
            }
        }

        private void GenerateGrid()
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    cells[y, x] = 1;

            int hubCount = Mathf.Clamp((int)Math.Floor(size / 4.7 + .5), 9, 15);
            for (int i = 0; i < hubCount; i++)
            {
                int x, y, tries = 0;
                bool tooClose;
                do
                {
                    x = Ri(5, size - 6);
                    y = Ri(5, size - 6);
                    tries++;
                    tooClose = false;
                    foreach (Vector2Int hub in hubs)
                        if (Math.Sqrt((hub.x - x) * (hub.x - x) + (hub.y - y) * (hub.y - y)) < 6)
                        {
                            tooClose = true;
                            break;
                        }
                } while (tooClose && tries < 110);

                int roomWidth = Ri(3, 5);
                int roomHeight = Ri(3, 5);
                // The HTML prototype uses (x - width / 2) | 0, i.e. integer truncation.
                Rect((int)(x - roomWidth / 2.0), (int)(y - roomHeight / 2.0), roomWidth, roomHeight);
                hubs.Add(new Vector2Int(x, y));
            }

            List<int> joined = new List<int> { 0 };
            HashSet<int> left = new HashSet<int>();
            for (int i = 1; i < hubs.Count; i++) left.Add(i);
            while (left.Count > 0)
            {
                int from = 0, to = -1, best = int.MaxValue;
                // JS Set preserves insertion order. Scan ascending indexes for equal-distance ties.
                foreach (int a in joined)
                    for (int b = 1; b < hubs.Count; b++)
                    {
                        if (!left.Contains(b)) continue;
                        int d = Math.Abs(hubs[a].x - hubs[b].x) + Math.Abs(hubs[a].y - hubs[b].y);
                        if (d < best) { best = d; from = a; to = b; }
                    }
                Link(hubs[from], hubs[to], Coin(.22) ? 2 : 1);
                joined.Add(to);
                left.Remove(to);
            }

            // The JS for-loop evaluates ri(4,7) EACH iteration.
            // Keep the same RNG consumption so the same seed yields the same map.
            for (int i = 0; i < Ri(4, 7); i++)
            {
                int a = Ri(0, hubs.Count - 1), b = Ri(0, hubs.Count - 1);
                if (a == b) b = (b + 1) % hubs.Count;
                Link(hubs[a], hubs[b], Coin(.2) ? 2 : 1);
            }

            // Likewise ri(17,27) runs on each loop condition in the HTML.
            for (int i = 0; i < Ri(17, 27); i++)
            {
                Vector2Int hub = hubs[Ri(0, hubs.Count - 1)];
                int w = Ri(4, 8), h = Ri(4, 7), direction = Ri(0, 3);
                int rx, ry;
                Vector2Int door;

                if (direction == 0)
                {
                    rx = Mathf.Clamp(hub.x - Ri(1, w - 2), 2, size - w - 2);
                    ry = Mathf.Clamp(hub.y - h - Ri(2, 6), 2, size - h - 2);
                    door = new Vector2Int(Mathf.Clamp(hub.x, rx + 1, rx + w - 2), ry + h);
                }
                else if (direction == 1)
                {
                    rx = Mathf.Clamp(hub.x + Ri(3, 7), 2, size - w - 2);
                    ry = Mathf.Clamp(hub.y - Ri(1, h - 2), 2, size - h - 2);
                    door = new Vector2Int(rx - 1, Mathf.Clamp(hub.y, ry + 1, ry + h - 2));
                }
                else if (direction == 2)
                {
                    rx = Mathf.Clamp(hub.x - Ri(1, w - 2), 2, size - w - 2);
                    ry = Mathf.Clamp(hub.y + Ri(3, 7), 2, size - h - 2);
                    door = new Vector2Int(Mathf.Clamp(hub.x, rx + 1, rx + w - 2), ry - 1);
                }
                else
                {
                    rx = Mathf.Clamp(hub.x - w - Ri(3, 7), 2, size - w - 2);
                    ry = Mathf.Clamp(hub.y - Ri(1, h - 2), 2, size - h - 2);
                    door = new Vector2Int(rx + w, Mathf.Clamp(hub.y, ry + 1, ry + h - 2));
                }

                int solid = 0;
                for (int yy = ry; yy < ry + h; yy++)
                    for (int xx = rx; xx < rx + w; xx++)
                        if (cells[yy, xx] != 0) solid++;
                if ((double)solid / (w * h) < .6) continue;

                Rect(rx, ry, w, h);
                Link(hub, door, 1);
            }

            for (int i = 0; i < size; i++)
            {
                cells[0, i] = cells[size - 1, i] = 1;
                cells[i, 0] = cells[i, size - 1] = 1;
            }

            Vector2Int spawn = hubs[0];
            int minEdge = int.MaxValue;
            foreach (Vector2Int hub in hubs)
            {
                int d = Math.Min(Math.Min(hub.x, hub.y),
                                 Math.Min(size - 1 - hub.x, size - 1 - hub.y));
                if (d < minEdge) { minEdge = d; spawn = hub; }
            }

            double px = spawn.x + .5, py = spawn.y + .5;
            double angle = Math.Atan2(size / 2.0 - py, size / 2.0 - px);
            // Invert the HTML Y axis on Unity Z, preserving W/A/S/D and mouse turn.
            PlayerSpawn = new Vector3((float)px, 0f, -(float)py);
            PlayerYaw = 90f + (float)(angle * (180.0 / Math.PI));
            Rect((int)Math.Floor(px) - 1, (int)Math.Floor(py) - 1, 3, 3);
        }

        private struct Mulberry32
        {
            private uint state;
            public Mulberry32(uint seed) { state = seed; }

            public double NextDouble()
            {
                unchecked
                {
                    state += 0x6D2B79F5u;
                    uint t = (state ^ (state >> 15)) * (1u | state);
                    uint old = t;
                    t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ old;
                    return (double)(t ^ (t >> 14)) / 4294967296.0;
                }
            }
        }
    }

}
