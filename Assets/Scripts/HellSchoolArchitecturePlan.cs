using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    public enum HellSchoolSurfaceKind
    {
        Floor, Ceiling, UpperWall, Wainscot, WaistRail, Skirting,
        PanelJoint, WindowFrame, FrostedPane, LampHousing, LampTube, DoorFrame
    }

    // One clockwise Unity-facing quad. All dimensions are in the existing Cell/WallHeight scale.
    public struct HellSchoolSurface
    {
        public Vector3 A, B, C, D;
        public Vector2 UvA, UvB, UvC, UvD;
        public HellSchoolSurfaceKind Kind;
        public int AnchorX, AnchorY, NormalX, NormalY;
        public int MaterialIndex; // 0=paint atlas, 1=floor tile, 2=ceiling panel
    }

    public struct HellSchoolLampSite
    {
        public Vector2Int Cell;
        public Vector3 Center;
        public bool AlongX, IsCorridor;
    }

    /// <summary>Deterministic CPU description. Does not create Unity objects or touch any RNG.</summary>
    public sealed class HellSchoolArchitecturePlan
    {
        public const int Version = 1;
        public const int ChunkSize = 12;
        public IReadOnlyList<HellSchoolSurface> Surfaces => surfaces;
        public IReadOnlyList<HellSchoolLampSite> Lamps => lamps;
        public IReadOnlyList<HellSchoolDoorSite> Doors => doors;
        public int WindowCount { get; private set; }
        public int WallRunCount { get; private set; }
        public uint Seed { get; }
        public int Size { get; }
        public HellSchoolScaleProfile ScaleProfile { get; private set; }
        public Color32[] PaintColors { get; }

        private readonly HellMapGenerator map;
        private readonly HellSchoolSpatialAnalysis analysis;
        private readonly List<HellSchoolSurface> surfaces = new List<HellSchoolSurface>();
        private readonly List<HellSchoolLampSite> lamps = new List<HellSchoolLampSite>();
        private readonly List<HellSchoolDoorSite> doors = new List<HellSchoolDoorSite>();
        private readonly HashSet<int> doorwayCells = new HashSet<int>();
        private readonly int[] horizontal, vertical, left, top;
        private readonly bool[] litRegions;
        private readonly int[] dx = { 1, 0, -1, 0 };
        private readonly int[] dy = { 0, 1, 0, -1 };

        private HellSchoolArchitecturePlan(HellMapGenerator map, HellSchoolSpatialAnalysis analysis)
        {
            this.map = map;
            this.analysis = analysis;
            Seed = map.Seed;
            Size = map.Size;
            PaintColors = Palette(Seed);
            horizontal = new int[Size * Size];
            vertical = new int[Size * Size];
            left = new int[Size * Size];
            top = new int[Size * Size];
            litRegions = new bool[analysis.Regions.Count + 1];
        }

        public static HellSchoolArchitecturePlan Build(HellMapGenerator map, HellSchoolScaleProfile profile = null)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            var plan = new HellSchoolArchitecturePlan(map, HellSchoolSpatialAnalyzer.Analyze(map));
            plan.Build();
            plan.ScaleProfile=profile ?? HellSchoolScaleProfile.Reference;
            if (plan.ScaleProfile!=HellSchoolScaleProfile.Reference) plan.ApplyProportionPreview();
            return plan;
        }

        private void ApplyProportionPreview()
        {
            for (int i=0; i<surfaces.Count; i++)
            {
                var q=surfaces[i];
                q.A.y=ScaleProfile.SurfaceHeight(q.A.y,q.Kind);
                q.B.y=ScaleProfile.SurfaceHeight(q.B.y,q.Kind);
                q.C.y=ScaleProfile.SurfaceHeight(q.C.y,q.Kind);
                q.D.y=ScaleProfile.SurfaceHeight(q.D.y,q.Kind);
                surfaces[i]=q;
            }
            for (int i=0; i<lamps.Count; i++)
            {
                var lamp=lamps[i];
                lamp.Center.y+=ScaleProfile.WallHeight-HellWorldScale.WallHeight;
                lamps[i]=lamp;
            }
        }

        private void Build()
        {
            foreach (var r in analysis.Regions)
                foreach (var door in r.DoorSites)
                {
                    doors.Add(door);
                    // Reserve the opening and both adjacent wall cells from window placement.
                    int tx = Math.Abs(door.Normal.y), ty = Math.Abs(door.Normal.x);
                    for (int i = -1; i <= door.Width; i++)
                        doorwayCells.Add((door.Cell.y + i * ty) * Size + door.Cell.x + i * tx);
                }
            MeasureSpans();
            BuildHorizontalSurfaces();
            BuildWalls();
            BuildLamps();
            foreach (var door in doors) BuildDoor(door);
        }

        private void MeasureSpans()
        {
            foreach (var c in map.WalkableCells)
            {
                if (map.IsWall(c.x - 1, c.y))
                {
                    int end = c.x;
                    while (!map.IsWall(end, c.y)) end++;
                    for (int x = c.x; x < end; x++)
                    {
                        horizontal[c.y * Size + x] = end - c.x;
                        left[c.y * Size + x] = c.x;
                    }
                }
                if (map.IsWall(c.x, c.y - 1))
                {
                    int end = c.y;
                    while (!map.IsWall(c.x, end)) end++;
                    for (int y = c.y; y < end; y++)
                    {
                        vertical[y * Size + c.x] = end - c.y;
                        top[y * Size + c.x] = c.y;
                    }
                }
            }
        }

        private void BuildHorizontalSurfaces()
        {
            // Greedy row strips, bounded by spatial chunks for useful renderer culling.
            for (int y = 1; y < Size - 1; y++)
                for (int x = 1; x < Size - 1;)
                {
                    if (map.IsWall(x,y)) { x++; continue; }
                    int start = x;
                    do { x++; } while (!map.IsWall(x,y) && x / ChunkSize == start / ChunkSize);
                    float length = x - start;
                    Vector3 center = new Vector3(start + length * .5f, .001f, -y - .5f);
                    Add(center, Vector3.right, Vector3.back, length, 1, 0,
                        HellSchoolSurfaceKind.Floor, start, y, 0, 0, 1);
                    center.y = HellWorldScale.WallHeight - .001f;
                    Add(center, Vector3.right, Vector3.forward, length, 1, 0,
                        HellSchoolSurfaceKind.Ceiling, start, y, 0, 0, 2);
                }
        }

        private bool WallFace(int x, int y, int direction)
        {
            return !map.IsWall(x,y) && map.IsWall(x + dx[direction], y + dy[direction]);
        }

        private void BuildWalls()
        {
            // Scan each plane in positive lateral order. Chunks also split the long strips.
            for (int direction = 0; direction < 4; direction++)
            {
                int tx = Math.Abs(dy[direction]), ty = Math.Abs(dx[direction]);
                for (int y = 1; y < Size - 1; y++)
                    for (int x = 1; x < Size - 1; x++)
                    {
                        if (!WallFace(x,y,direction)) continue;
                        bool sameChunk = (x - tx) / ChunkSize == x / ChunkSize &&
                            (y - ty) / ChunkSize == y / ChunkSize;
                        if (sameChunk && WallFace(x-tx,y-ty,direction)) continue;
                        int length = 1;
                        while (WallFace(x+length*tx,y+length*ty,direction) &&
                            (x+length*tx)/ChunkSize == x/ChunkSize && (y+length*ty)/ChunkSize == y/ChunkSize) length++;
                        WallRunCount++;
                        var towardWall = new Vector3(dx[direction],0,-dy[direction]);
                        var tangent = new Vector3(tx,0,-ty);
                        var center = HellMapGenerator.CellCenter(x,y) + tangent * ((length-1)*.5f) + towardWall * .5f;
                        Vector3 right = Vector3.Cross(Vector3.up, -towardWall);
                        WallBand(center, right, towardWall, length, .405f, 1f, 0, HellSchoolSurfaceKind.UpperWall,x,y);
                        WallBand(center, right, towardWall, length, .047f, .367f, 1, HellSchoolSurfaceKind.Wainscot,x,y);
                        WallBand(center, right, towardWall, length, .367f, .405f, 2, HellSchoolSurfaceKind.WaistRail,x,y);
                        WallBand(center, right, towardWall, length, .001f, .047f, 3, HellSchoolSurfaceKind.Skirting,x,y);
                        // Lower panel joints line up to map coordinates, independent of region/chunk.
                        for (int i = 1; i < length; i++)
                        {
                            var joint = HellMapGenerator.CellCenter(x,y) + tangent*(i-.5f) + towardWall*.496f;
                            joint.y = .205f;
                            Add(joint,right,Vector3.up,.007f,.28f,4,HellSchoolSurfaceKind.PanelJoint,x,y,dx[direction],dy[direction]);
                        }
                        for (int i = 1; i + 1 < length; i += 4)
                        {
                            // All panes have opaque wall backing. Reserve door jambs and corners.
                            bool reserved = false;
                            for (int k = i - 1; k <= i + 1; k++)
                                reserved |= doorwayCells.Contains((y+k*ty)*Size+x+k*tx);
                            if (reserved || (Hash(x+i*tx,y+i*ty,Seed,77) & 3u) == 0) continue;
                            var window = HellMapGenerator.CellCenter(x+i*tx,y+i*ty) + towardWall*.488f;
                            window.y = .70f;
                            BuildWindow(window,right,x+i*tx,y+i*ty,dx[direction],dy[direction]);
                        }
                    }
            }
        }

        private void WallBand(Vector3 center, Vector3 right, Vector3 towardWall, float length,
            float bottom, float topY, int paint, HellSchoolSurfaceKind kind, int x, int y)
        {
            center -= towardWall * .002f;
            center.y = (bottom+topY)*.5f;
            Add(center,right,Vector3.up,length,topY-bottom,paint,kind,x,y,(int)towardWall.x,-(int)towardWall.z);
        }

        private void BuildWindow(Vector3 center, Vector3 right, int x, int y, int nx, int ny)
        {
            var inward = new Vector3(-nx,0,ny);
            Add(center,right,Vector3.up,1.58f,.31f,5,HellSchoolSurfaceKind.WindowFrame,x,y,nx,ny);
            center += inward * .003f;
            // Three frosted lights separated by their opaque frame. High sill + solid panes.
            for (int i = 0; i < 3; i++)
            {
                var pane = center + right*((i-1)*.495f);
                Add(pane,right,Vector3.up,.462f,.246f,6+(i&1),HellSchoolSurfaceKind.FrostedPane,x,y,nx,ny);
                pane += inward*.001f + Vector3.up*.037f;
                Add(pane,right,Vector3.up,.462f,.009f,8,HellSchoolSurfaceKind.WindowFrame,x,y,nx,ny);
            }
            WindowCount++;
        }

        private bool LocalCorridor(int x, int y, out bool alongX)
        {
            alongX = false;
            if (map.IsWall(x,y)) return false;
            int p = y*Size+x;
            if (!analysis.Regions[analysis.RegionIdAt(x,y)-1].IsTraffic) return false;
            alongX = vertical[p] <= 2 && horizontal[p] >= 5;
            return alongX || (horizontal[p] <= 2 && vertical[p] >= 5);
        }

        private void BuildLamps()
        {
            foreach (var c in map.WalkableCells)
            {
                int p = c.y*Size+c.x;
                bool alongX;
                if (LocalCorridor(c.x,c.y,out alongX))
                {
                    int lane = alongX ? c.y-top[p] : c.x-left[p];
                    int coordinate = alongX ? c.x : c.y;
                    if (lane != 0 || coordinate % 4 != 1) continue;
                    int beforeX = c.x-(alongX?1:0), beforeY = c.y-(alongX?0:1);
                    int afterX = c.x+(alongX?1:0), afterY = c.y+(alongX?0:1);
                    bool a, b;
                    if (!LocalCorridor(beforeX,beforeY,out a) || !LocalCorridor(afterX,afterY,out b) ||
                        a != alongX || b != alongX) continue;
                    Vector3 pos = HellMapGenerator.CellCenter(c.x,c.y);
                    if (alongX) pos.z = -(top[p]+vertical[p]*.5f);
                    else pos.x = left[p]+horizontal[p]*.5f;
                    Lamp(pos,c,alongX,true);
                }
                else if (horizontal[p] >= 3 && vertical[p] >= 3 && c.x%4 == 2 && c.y%4 == 2)
                    Lamp(HellMapGenerator.CellCenter(c.x,c.y),c,horizontal[p]>=vertical[p],false);
            }
            // A small isolated room may miss the global four-cell lattice.
            foreach (var r in analysis.Regions)
            {
                if (litRegions[r.Id] || r.Cells.Count < 9) continue;
                Vector2Int best = r.Cells[0];
                int clearance = 0;
                foreach (var c in r.Cells)
                {
                    int p = c.y*Size+c.x;
                    int d = Math.Min(Math.Min(c.x-left[p]+1,left[p]+horizontal[p]-c.x),
                        Math.Min(c.y-top[p]+1,top[p]+vertical[p]-c.y));
                    if (d > clearance) { clearance=d; best=c; }
                }
                if (clearance >= 2) Lamp(HellMapGenerator.CellCenter(best.x,best.y),best,true,false);
            }
        }

        private void Lamp(Vector3 center, Vector2Int cell, bool alongX, bool corridor)
        {
            center.y = .975f;
            lamps.Add(new HellSchoolLampSite { Cell=cell, Center=center, AlongX=alongX, IsCorridor=corridor });
            litRegions[analysis.RegionIdAt(cell.x,cell.y)] = true;
            Vector3 right = alongX ? Vector3.right : Vector3.forward;
            Vector3 across = alongX ? Vector3.forward : Vector3.left;
            Add(center,right,across,.84f,.16f,5,HellSchoolSurfaceKind.LampHousing,cell.x,cell.y);
            center.y -= .004f;
            for (int i = -1; i <= 1; i += 2)
                Add(center+across*(i*.039f),right,across,.71f,.025f,9,HellSchoolSurfaceKind.LampTube,cell.x,cell.y);
        }

        private void BuildDoor(HellSchoolDoorSite site)
        {
            Vector3 along = new Vector3(Math.Abs(site.Normal.y),0,-Math.Abs(site.Normal.x));
            Vector3 normal = new Vector3(site.Normal.x,0,-site.Normal.y);
            Vector3 middle = HellMapGenerator.CellCenter(site.Cell.x,site.Cell.y) + along*((site.Width-1)*.5f);
            // Posts are entirely on the solid side of the jamb. No leaf, threshold or glass.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 post = middle+along*(side*(site.Width*.5f+.029f));
                post.y = .49f;
                Add(post-normal*.004f,along,Vector3.up,.056f,.96f,5,HellSchoolSurfaceKind.DoorFrame,site.Cell.x,site.Cell.y);
                Add(post+normal*.004f,-along,Vector3.up,.056f,.96f,5,HellSchoolSurfaceKind.DoorFrame,site.Cell.x,site.Cell.y);
            }
            middle.y = .975f;
            Add(middle-normal*.004f,along,Vector3.up,site.Width+.112f,.045f,5,HellSchoolSurfaceKind.DoorFrame,site.Cell.x,site.Cell.y);
            Add(middle+normal*.004f,-along,Vector3.up,site.Width+.112f,.045f,5,HellSchoolSurfaceKind.DoorFrame,site.Cell.x,site.Cell.y);
        }

        private void Add(Vector3 center, Vector3 right, Vector3 up, float width, float height,
            int paint, HellSchoolSurfaceKind kind, int x, int y, int nx=0, int ny=0, int material=0)
        {
            var r = right*(width*.5f);
            var u = up*(height*.5f);
            var patch = new HellSchoolSurface { A=center-r-u, B=center+r-u, C=center+r+u, D=center-r+u,
                Kind=kind, AnchorX=x, AnchorY=y, NormalX=nx, NormalY=ny, MaterialIndex=material };
            if (material == 0)
            {
                var uv = new Vector2((paint+.5f)/16f,.5f);
                patch.UvA=patch.UvB=patch.UvC=patch.UvD=uv;
            }
            else
            {
                float scale = material == 1 ? 2f : 1f;
                patch.UvA = new Vector2(patch.A.x*scale,-patch.A.z*scale);
                patch.UvB = new Vector2(patch.B.x*scale,-patch.B.z*scale);
                patch.UvC = new Vector2(patch.C.x*scale,-patch.C.z*scale);
                patch.UvD = new Vector2(patch.D.x*scale,-patch.D.z*scale);
            }
            surfaces.Add(patch);
        }

        public static uint Hash(int x, int y, uint seed, uint salt)
        {
            unchecked
            {
                uint h = seed ^ salt ^ ((uint)x*0x9E3779B1u) ^ ((uint)y*0x85EBCA77u);
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu;
                return h ^ (h >> 16);
            }
        }

        private static Color32[] Palette(uint seed)
        {
            // Whole-building gentle paint drift, never per-wall contrasting colors.
            int shift = (int)(Hash(0,0,seed,11)%9)-4;
            return new[] {
                new Color32((byte)(173+shift), (byte)(178+shift), (byte)(160+shift),255),
                new Color32((byte)(92+shift), (byte)(117+shift), (byte)(108+shift),255),
                new Color32(69,87,80,255), new Color32(45,54,50,255),
                new Color32(76,96,88,255), new Color32(66,68,56,255),
                new Color32(140,162,157,255), new Color32(148,165,155,255),
                new Color32(120,139,132,255), new Color32(213,222,200,255),
                new Color32(150,153,137,255), new Color32(96,105,95,255),
                new Color32(173,178,160,255), new Color32(173,178,160,255),
                new Color32(173,178,160,255), new Color32(173,178,160,255)
            };
        }
    }
}
