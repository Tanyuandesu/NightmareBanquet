using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TaninSokuJigoku
{
    public enum HellSchoolZoneRole {Classroom,CorridorSegment,Common,Quiet}
    public enum HellSchoolAnchorRole {TeachingBoard,DoorIdentity,PublicLandmark,CorridorInformation,Broadcast,FireService,QuietInformation}
    public sealed class HellSchoolZone
    {
        internal HashSet<int> CellKeys;
        internal bool Contains(int x,int y,int size){return CellKeys.Contains(y*size+x);}
        public int Id {get;internal set;}
        public HellSchoolZoneRole Role {get;internal set;}
        public IReadOnlyList<Vector2Int> Cells {get;internal set;}
        public IReadOnlyList<int> RegionIds {get;internal set;}
        public IReadOnlyList<HellSchoolWallFace> WallFaces {get;internal set;}
        public Vector2Int Center {get;internal set;}
        public int Axis {get;internal set;}
        public int Length {get;internal set;}
    }
    public sealed class HellSchoolAnchor
    {
        internal readonly Dictionary<string,int> Failures=new Dictionary<string,int>();
        public IReadOnlyDictionary<string,int> Rejections => new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(Failures);
        public int Id {get;internal set;}
        public int ZoneId {get;internal set;}
        public HellSchoolAnchorRole Role {get;internal set;}
        public HellSchoolPropKind Kind {get;internal set;}
        public Vector2Int Target {get;internal set;}
        public string SelectionReason {get;internal set;}
        public string Outcome {get;internal set;}="Pending";
    }
    public static class HellSchoolZoneAnalyzer
    {
        private static readonly int[] Dx={1,0,-1,0},Dy={0,1,0,-1};
        public static IReadOnlyList<HellSchoolZone> Build(HellMapGenerator map,HellSchoolSpatialAnalysis analysis)
        {
            int n=map.Size;var mask=new int[n*n];
            foreach(var r in analysis.Regions)foreach(var c in r.Cells){
                int x=Span(map,c,1,0),y=Span(map,c,0,1);
                mask[c.y*n+c.x]=r.IsClassroomCandidate&&!r.IsComplex?1000+r.Id:
                    x>=5&&y<=2?1:y>=5&&x<=2?2:
                    (!r.IsComplex&&(r.Role==HellSchoolRole.Junction||r.Role==HellSchoolRole.Connector||r.IsCrossing&&r.Cells.Count<=25))?3:4;
            }
            var visited=new bool[n*n];var zones=new List<HellSchoolZone>();
            for(int start=0;start<n*n;start++){
                if(mask[start]==0||visited[start])continue;
                var cells=new List<Vector2Int>();var queue=new Queue<int>();queue.Enqueue(start);visited[start]=true;
                while(queue.Count>0){int p=queue.Dequeue();cells.Add(new Vector2Int(p%n,p/n));
                    for(int d=0;d<4;d++){int x=p%n+Dx[d],y=p/n+Dy[d],q=y*n+x;if(x<0||y<0||x>=n||y>=n||visited[q]||mask[q]!=mask[start])continue;visited[q]=true;queue.Enqueue(q);}}
                int type=mask[start];zones.Add(NewZone(cells,type>=1000?HellSchoolZoneRole.Classroom:type<=2?HellSchoolZoneRole.CorridorSegment:type==3?HellSchoolZoneRole.Common:HellSchoolZoneRole.Quiet,type<=2?type:0));
            }
            // Nearby public fragments share one node when connected by <=6 walking steps.
            var common=zones.Where(z=>z.Role==HellSchoolZoneRole.Common).ToList();
            for(int i=0;i<common.Count;i++)for(int j=i+1;j<common.Count;j++){
                if(common[j].Cells.Count==0)continue;
                if(Distance(map,common[i].Cells,common[j].Cells,6)<=6){
                    common[i].Cells=common[i].Cells.Concat(common[j].Cells).ToList().AsReadOnly();common[j].Cells=new List<Vector2Int>().AsReadOnly();j=i;
                }
            }
            zones=zones.Where(z=>z.Cells.Count>0).OrderBy(z=>z.Cells.Min(c=>c.y*n+c.x)).ToList();
            var owners=new int[n*n];
            for(int i=0;i<zones.Count;i++){
                var z=zones[i];z.Id=i+1;z.CellKeys=new HashSet<int>(z.Cells.Select(c=>c.y*n+c.x));foreach(var c in z.Cells)owners[c.y*n+c.x]=z.Id;
                float cx=(float)z.Cells.Average(c=>c.x),cy=(float)z.Cells.Average(c=>c.y);
                z.Center=z.Cells.OrderBy(c=>(c.x-cx)*(c.x-cx)+(c.y-cy)*(c.y-cy)).ThenBy(c=>c.y*n+c.x).First();
                z.RegionIds=z.Cells.Select(c=>analysis.RegionIdAt(c.x,c.y)).Distinct().OrderBy(v=>v).ToList().AsReadOnly();
                z.Length=z.Axis==1?z.Cells.Max(c=>c.x)-z.Cells.Min(c=>c.x)+1:z.Axis==2?z.Cells.Max(c=>c.y)-z.Cells.Min(c=>c.y)+1:0;
            }
            var faces=zones.Select(z=>new List<HellSchoolWallFace>()).ToArray();
            foreach(var r in analysis.Regions)foreach(var f in r.WallFaces)faces[owners[f.Cell.y*n+f.Cell.x]-1].Add(f);
            for(int i=0;i<zones.Count;i++)zones[i].WallFaces=faces[i].AsReadOnly();
            return zones.AsReadOnly();
        }
        private static HellSchoolZone NewZone(List<Vector2Int> cells,HellSchoolZoneRole role,int axis)
        {return new HellSchoolZone{Cells=cells.AsReadOnly(),Role=role,Axis=axis};}
        private static int Span(HellMapGenerator map,Vector2Int c,int dx,int dy)
        {int count=1;for(int i=1;!map.IsWall(c.x+i*dx,c.y+i*dy);i++)count++;for(int i=1;!map.IsWall(c.x-i*dx,c.y-i*dy);i++)count++;return count;}
        public static int Distance(HellMapGenerator map,IEnumerable<Vector2Int> from,IEnumerable<Vector2Int> to,int limit)
        {
            int n=map.Size;var targets=new HashSet<int>(to.Select(c=>c.y*n+c.x));var distances=new int[n*n];for(int i=0;i<distances.Length;i++)distances[i]=-1;
            var queue=new Queue<int>();foreach(var c in from){int p=c.y*n+c.x;distances[p]=0;queue.Enqueue(p);}
            while(queue.Count>0){int p=queue.Dequeue();if(targets.Contains(p))return distances[p];if(distances[p]>=limit)continue;
                for(int d=0;d<4;d++){int x=p%n+Dx[d],y=p/n+Dy[d];if(map.IsWall(x,y))continue;int q=y*n+x;if(distances[q]>=0)continue;distances[q]=distances[p]+1;queue.Enqueue(q);}}
            return int.MaxValue;
        }
    }
}
