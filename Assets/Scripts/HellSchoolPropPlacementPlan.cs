using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TaninSokuJigoku
{
    public enum HellSchoolDecorationMode { Off, WallOnly }
    public static class HellSchoolDecorations
    {
        public static HellSchoolDecorationMode Mode=HellSchoolDecorationMode.WallOnly;
    }
    public sealed class HellSchoolPlacementSettings
    {
        public int MaximumProps=64, MaximumPerRegion=6, MaximumPerKind=12, MaximumVertices=24000;
        public float Density=1;
    }
    public sealed class HellSchoolPlacedProp
    {
        public HellSchoolPropKind Kind {get; internal set;}
        public int Variant {get; internal set;}
        public uint Seed {get; internal set;}
        public int RegionId {get; internal set;}
        public Vector2Int Cell {get; internal set;}
        public Vector2Int Normal {get; internal set;}
        public Vector3 Position {get; internal set;}
        public float Yaw {get; internal set;}
        public Vector3 Min {get; internal set;}
        public Vector3 Max {get; internal set;}
        public string Reason {get; internal set;}
        public HellSchoolScaleProfile Profile {get; internal set;}
        public HellSchoolPropParameters Parameters => new HellSchoolPropParameters{Kind=Kind,Variant=Variant,Seed=Seed,Profile=Profile};
    }
    public sealed class HellSchoolPropPlacementPlan
    {
        public IReadOnlyList<HellSchoolPlacedProp> Items {get; internal set;}
        public IReadOnlyDictionary<string,int> Rejections {get; internal set;}
        public uint Seed {get; internal set;}
        public int Budget {get; internal set;}
    }
    public static class HellSchoolPropPlacementPlanner
    {
        private sealed class Candidate
        {public HellSchoolRegion Region; public HellSchoolWallFace Face;public HellSchoolPropKind Kind;public uint Hash;public int Priority;public string Reason;}
        public static bool Overlap(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float gap)
        {return a.x<d.x+gap && b.x>c.x-gap && a.y<d.y+gap && b.y>c.y-gap && a.z<d.z+gap && b.z>c.z-gap;}
        public static HellSchoolPropPlacementPlan Build(HellMapGenerator map,HellSchoolSpatialAnalysis analysis,HellSchoolArchitecturePlan architecture,HellSchoolPlacementSettings settings=null)
        {
            settings=settings??new HellSchoolPlacementSettings();
            if(float.IsNaN(settings.Density)||float.IsInfinity(settings.Density)||settings.Density<0||settings.Density>2||settings.MaximumProps<0||settings.MaximumPerRegion<1||settings.MaximumPerKind<1)throw new ArgumentOutOfRangeException(nameof(settings));
            var profile=architecture.ScaleProfile;
            var placed=new List<HellSchoolPlacedProp>();var rejected=new Dictionary<string,int>();
            Action<string> reject=s=>{if(!rejected.ContainsKey(s))rejected[s]=0;rejected[s]++;};
            int budget=Math.Min(settings.MaximumProps,(int)((map.Size<=36?36:map.Size<=50?48:64)*settings.Density));
            var bounds=new List<Tuple<Vector3,Vector3>>();
            foreach(var q in architecture.Surfaces)
                if(q.Kind==HellSchoolSurfaceKind.WindowFrame||q.Kind==HellSchoolSurfaceKind.FrostedPane||q.Kind==HellSchoolSurfaceKind.DoorFrame||q.Kind==HellSchoolSurfaceKind.LampHousing||q.Kind==HellSchoolSurfaceKind.LampTube)
                    bounds.Add(Tuple.Create(Vector3.Min(Vector3.Min(q.A,q.B),Vector3.Min(q.C,q.D)),Vector3.Max(Vector3.Max(q.A,q.B),Vector3.Max(q.C,q.D))));
            var candidates=new List<Candidate>();
            foreach(var r in analysis.Regions)foreach(var f in r.WallFaces){
                bool door=architecture.Doors.Any(d=>d.RoomRegionId==r.Id && d.Normal.x==f.Normal.x && d.Normal.y==f.Normal.y && Math.Abs(d.Cell.x-f.Cell.x)+Math.Abs(d.Cell.y-f.Cell.y)<=3);
                if(r.IsClassroomCandidate&&!r.IsComplex)Add(candidates,r,f,HellSchoolPropKind.Blackboard,0,"Reliable classroom wall",map.Seed);
                if(door)Add(candidates,r,f,HellSchoolPropKind.RoomPlate,1,"Beside verified doorway",map.Seed);
                bool corridor=LocalCorridor(map,f.Cell);
                var kinds=r.IsCrossing?new[]{HellSchoolPropKind.Clock,HellSchoolPropKind.FireCabinet,HellSchoolPropKind.Speaker}:
                    corridor?new[]{HellSchoolPropKind.Noticeboard,HellSchoolPropKind.Speaker,HellSchoolPropKind.Clock}:
                    new[]{HellSchoolPropKind.Noticeboard,HellSchoolPropKind.Clock,HellSchoolPropKind.Speaker};
                foreach(var k in kinds)Add(candidates,r,f,k,2,(corridor?"Local narrow elongated passage":"Public school landmark"),map.Seed);
            }
            int vertexTotal=0;var vertexCounts=new Dictionary<int,int>();
            var cache=new Dictionary<int,HellSchoolPropDescription>();var regionCounts=new Dictionary<int,int>();var kindCounts=new Dictionary<HellSchoolPropKind,int>();
            foreach(var c in candidates.OrderBy(c=>c.Priority).ThenBy(c=>c.Hash).ThenBy(c=>c.Region.Id).ThenBy(c=>c.Face.Cell.y).ThenBy(c=>c.Face.Cell.x).ThenBy(c=>c.Kind)){
                if(placed.Count>=budget){reject("Global budget");continue;}
                int rc=regionCounts.ContainsKey(c.Region.Id)?regionCounts[c.Region.Id]:0;
                int kc=kindCounts.ContainsKey(c.Kind)?kindCounts[c.Kind]:0;
                if(rc>=settings.MaximumPerRegion||kc>=settings.MaximumPerKind|| (c.Kind==HellSchoolPropKind.Blackboard&&placed.Any(p=>p.RegionId==c.Region.Id&&p.Kind==c.Kind))){reject("Density/category cap");continue;}
                int variant=(int)(c.Hash%3),key=(int)c.Kind*3+variant;
                if(!cache.TryGetValue(key,out var d)){var mesh=HellSchoolPropFactory.Build(new HellSchoolPropParameters{Kind=c.Kind,Variant=variant,Profile=profile});d=mesh.Description;cache.Add(key,d);vertexCounts.Add(key,mesh.Vertices.Count);}
                if(vertexTotal+vertexCounts[key]>settings.MaximumVertices){reject("Vertex budget");continue;}
                var f=c.Face;int tx=Math.Abs(f.Normal.y),ty=Math.Abs(f.Normal.x);
                int span=(int)Math.Ceiling(d.Width*.5f+d.DoorWindowGap+.06f-.5f);
                bool solid=true;
                for(int i=-span;i<=span;i++){
                    int x=f.Cell.x+i*tx,y=f.Cell.y+i*ty;
                    solid &= !map.IsWall(x,y)&&map.IsWall(x+f.Normal.x,y+f.Normal.y)&&analysis.RegionIdAt(x,y)==c.Region.Id;
                }
                if(!solid){reject("Continuous wall/corner clearance");continue;}
                float mount=Math.Max(d.MountMin,profile.EyeHeight-.12f);
                if(mount>d.MountMax){reject("Vertical range");continue;}
                var toward=new Vector3(f.Normal.x,0,-f.Normal.y);
                var pos=HellMapGenerator.CellCenter(f.Cell.x,f.Cell.y)+toward*.493f+Vector3.up*mount;
                float half=d.Width*.5f;
                var tangent=new Vector3(tx,0,-ty);
                var front=pos-toward*d.Depth;
                var min=Vector3.Min(pos-tangent*half,front+tangent*half);
                var max=Vector3.Max(pos-tangent*half,front+tangent*half)+Vector3.up*d.Height;
                if(bounds.Any(b=>Overlap(min,max,b.Item1,b.Item2,d.DoorWindowGap))){reject("Architecture occupied");continue;}
                if(placed.Any(p=>Overlap(min,max,p.Min,p.Max,.12f)||(p.Position-pos).sqrMagnitude<5.76f)){reject("Prop spacing");continue;}
                placed.Add(new HellSchoolPlacedProp{Kind=c.Kind,Variant=variant,Seed=c.Hash,RegionId=c.Region.Id,Cell=f.Cell,Normal=f.Normal,Position=pos,
                    Yaw=f.Normal.x==1?90:f.Normal.x==-1?-90:f.Normal.y==1?180:0,Min=min,Max=max,Profile=profile,Reason=c.Reason});
                vertexTotal+=vertexCounts[key];
                regionCounts[c.Region.Id]=rc+1;kindCounts[c.Kind]=kc+1;
            }
            return new HellSchoolPropPlacementPlan{Items=placed.AsReadOnly(),Rejections=new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(rejected),Seed=map.Seed,Budget=budget};
        }
        private static void Add(List<Candidate> list,HellSchoolRegion r,HellSchoolWallFace f,HellSchoolPropKind kind,int priority,string reason,uint seed)
        {list.Add(new Candidate{Region=r,Face=f,Kind=kind,Priority=priority,Reason=reason,Hash=HellSchoolArchitecturePlan.Hash(f.Cell.x,f.Cell.y,seed^(uint)r.Id,(uint)((int)kind*41+f.Normal.x*7+f.Normal.y*13+811))});}
        private static bool LocalCorridor(HellMapGenerator map,Vector2Int c)
        {int x=1,y=1;for(int i=1;i<=5&&!map.IsWall(c.x+i,c.y);i++)x++;for(int i=1;i<=5&&!map.IsWall(c.x-i,c.y);i++)x++;for(int i=1;i<=5&&!map.IsWall(c.x,c.y+i);i++)y++;for(int i=1;i<=5&&!map.IsWall(c.x,c.y-i);i++)y++;return x>=5&&y<=2||y>=5&&x<=2;}
    }
}
