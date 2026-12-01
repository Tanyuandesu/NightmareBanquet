using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TaninSokuJigoku
{
    public static class HellSchoolPropPlacementPlanner
    {
        public static bool Overlap(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float gap)
        {return HellSchoolLegacyPlacementPlanner.Overlap(a,b,c,d,gap);}
        public static HellSchoolPropPlacementPlan Build(HellMapGenerator map,HellSchoolSpatialAnalysis analysis,HellSchoolArchitecturePlan architecture,HellSchoolPlacementSettings settings=null)
        {
            settings=settings??new HellSchoolPlacementSettings();
            if(settings.UseLegacy)return HellSchoolLegacyPlacementPlanner.Build(map,analysis,architecture,settings);
            if(float.IsNaN(settings.Density)||float.IsInfinity(settings.Density)||settings.Density<0||settings.Density>2||settings.MaximumProps<0||settings.MaximumPerRegion<1||settings.MaximumPerKind<1||settings.MaximumVertices<0)throw new ArgumentOutOfRangeException(nameof(settings));
            var zones=HellSchoolZoneAnalyzer.Build(map,analysis);var anchors=SelectAnchors(map,zones,analysis);
            var result=new List<HellSchoolPlacedProp>();var rejected=new Dictionary<string,int>();
            HellSchoolAnchor currentAnchor=null;
            Action<string> reject=s=>{if(!rejected.ContainsKey(s))rejected[s]=0;rejected[s]++;
                if(currentAnchor!=null){if(!currentAnchor.Failures.ContainsKey(s))currentAnchor.Failures[s]=0;currentAnchor.Failures[s]++;}};
            int budget=Math.Min(settings.MaximumProps,(int)((map.Size<=36?36:map.Size<=50?48:64)*settings.Density));
            var obstacles=architecture.Surfaces.Where(q=>q.Kind==HellSchoolSurfaceKind.WindowFrame||q.Kind==HellSchoolSurfaceKind.FrostedPane||q.Kind==HellSchoolSurfaceKind.DoorFrame||q.Kind==HellSchoolSurfaceKind.LampHousing||q.Kind==HellSchoolSurfaceKind.LampTube).Select(q=>Tuple.Create(Vector3.Min(Vector3.Min(q.A,q.B),Vector3.Min(q.C,q.D)),Vector3.Max(Vector3.Max(q.A,q.B),Vector3.Max(q.C,q.D)))).ToList();
            var cache=new Dictionary<int,HellSchoolPropMesh>();int vertices=0;
            foreach(var anchor in anchors){
                currentAnchor=anchor;
                var zone=zones.First(z=>z.Id==anchor.ZoneId);
                if(result.Count>=budget){anchor.Outcome="Global budget";reject(anchor.Outcome);continue;}
                if(result.Count(p=>p.Kind==anchor.Kind)>=settings.MaximumPerKind||result.Count(p=>p.ZoneId==zone.Id)>=settings.MaximumPerRegion){anchor.Outcome="Safety cap";reject(anchor.Outcome);continue;}
                uint appearance=HellSchoolArchitecturePlan.Hash(zone.Id,anchor.Id,map.Seed,1301);int variant=(int)(appearance%3),key=(int)anchor.Kind*3+variant;
                if(!cache.TryGetValue(key,out var mesh)){mesh=HellSchoolPropFactory.Build(new HellSchoolPropParameters{Kind=anchor.Kind,Variant=variant,Profile=architecture.ScaleProfile});cache.Add(key,mesh);}
                var d=mesh.Description;
                if(vertices+mesh.Vertices.Count>settings.MaximumVertices){anchor.Outcome="Vertex budget";reject(anchor.Outcome);continue;}
                // The anchor already has one purpose. Geometry chooses only its location.
                var faces=zone.WallFaces.OrderBy(f=>WallScore(map,zone,anchor,f,analysis)).ThenBy(f=>HellSchoolArchitecturePlan.Hash(f.Cell.x,f.Cell.y,map.Seed^(uint)anchor.Id,997)).ThenBy(f=>f.Cell.y*map.Size+f.Cell.x);
                anchor.Outcome="No compatible wall";
                foreach(var f in faces){
                    int region=analysis.RegionIdAt(f.Cell.x,f.Cell.y);
                    if(anchor.Role==HellSchoolAnchorRole.DoorIdentity&&!analysis.Regions[region-1].DoorSites.Any(door=>door.Normal.x==f.Normal.x&&door.Normal.y==f.Normal.y&&Math.Abs(door.Cell.x-f.Cell.x)+Math.Abs(door.Cell.y-f.Cell.y)<=3)){reject("Door adjacency");continue;}
                    int tx=Math.Abs(f.Normal.y),ty=Math.Abs(f.Normal.x),span=(int)Math.Ceiling(d.Width*.5f+d.DoorWindowGap+.06f-.5f);bool solid=true;
                    for(int i=-span;i<=span;i++){int x=f.Cell.x+i*tx,y=f.Cell.y+i*ty;solid &= !map.IsWall(x,y)&&map.IsWall(x+f.Normal.x,y+f.Normal.y)&&zone.Contains(x,y,map.Size);}
                    if(!solid){reject("Continuous wall/corner clearance");continue;}
                    float mount=Math.Max(d.MountMin,architecture.ScaleProfile.EyeHeight-.12f);if(mount>d.MountMax){reject("Vertical range");continue;}
                    var toward=new Vector3(f.Normal.x,0,-f.Normal.y);var pos=HellMapGenerator.CellCenter(f.Cell.x,f.Cell.y)+toward*.493f+Vector3.up*mount;
                    var tangent=new Vector3(tx,0,-ty);var front=pos-toward*d.Depth;
                    var min=Vector3.Min(pos-tangent*(d.Width*.5f),front+tangent*(d.Width*.5f));var max=Vector3.Max(pos-tangent*(d.Width*.5f),front+tangent*(d.Width*.5f))+Vector3.up*d.Height;
                    if(obstacles.Any(b=>Overlap(min,max,b.Item1,b.Item2,d.DoorWindowGap))){reject("Architecture occupied");continue;}
                    if(result.Any(p=>Overlap(min,max,p.Min,p.Max,.12f)||(p.Position-pos).sqrMagnitude<5.76f)){reject("Prop spacing");continue;}
                    int gap=anchor.Kind==HellSchoolPropKind.Clock?20:anchor.Kind==HellSchoolPropKind.Speaker?18:anchor.Kind==HellSchoolPropKind.FireCabinet?24:0;
                    if(gap>0&&result.Any(p=>p.Kind==anchor.Kind&&HellSchoolZoneAnalyzer.Distance(map,new[]{p.Cell},new[]{f.Cell},gap-1)<gap)){reject("Walking-network service coverage");continue;}
                    result.Add(new HellSchoolPlacedProp{Kind=anchor.Kind,Variant=variant,Seed=appearance,RegionId=region,Cell=f.Cell,Normal=f.Normal,Position=pos,Yaw=f.Normal.x==1?90:f.Normal.x==-1?-90:f.Normal.y==1?180:0,Min=min,Max=max,Profile=architecture.ScaleProfile,ZoneId=zone.Id,ZoneRole=zone.Role,AnchorId=anchor.Id,AnchorRole=anchor.Role,SelectionReason=anchor.SelectionReason,Reason=anchor.Role+": "+anchor.SelectionReason});
                    vertices+=mesh.Vertices.Count;anchor.Outcome="Placed";break;
                }
                if(anchor.Outcome!="Placed")reject(anchor.Outcome);
            }
            return new HellSchoolPropPlacementPlan{IsOrdered=true,Zones=zones,Anchors=anchors.AsReadOnly(),Items=result.AsReadOnly(),Rejections=new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(rejected),Seed=map.Seed,Budget=budget};
        }
        private static List<HellSchoolAnchor> SelectAnchors(HellMapGenerator map,IReadOnlyList<HellSchoolZone> zones,HellSchoolSpatialAnalysis analysis)
        {
            var list=new List<HellSchoolAnchor>();
            Action<HellSchoolZone,HellSchoolAnchorRole,HellSchoolPropKind,string> add=(z,role,kind,reason)=>list.Add(new HellSchoolAnchor{Id=list.Count+1,ZoneId=z.Id,Role=role,Kind=kind,Target=z.Center,SelectionReason=reason});
            foreach(var z in zones.Where(z=>z.Role==HellSchoolZoneRole.Classroom)){
                add(z,HellSchoolAnchorRole.TeachingBoard,HellSchoolPropKind.Blackboard,"One teaching front per reliable classroom");
                var doors=z.RegionIds.SelectMany(id=>analysis.Regions[id-1].DoorSites).ToList();
                if(doors.Count>0){add(z,HellSchoolAnchorRole.DoorIdentity,HellSchoolPropKind.RoomPlate,"One identity beside a verified classroom door");list.Last().Target=doors[0].Cell;}
            }
            foreach(var z in zones.Where(z=>z.Role==HellSchoolZoneRole.Common).OrderByDescending(z=>z.Cells.Count).ThenBy(z=>z.Id)){
                bool clock=list.Where(a=>a.Kind==HellSchoolPropKind.Clock).All(a=>HellSchoolZoneAnalyzer.Distance(map,new[]{a.Target},new[]{z.Center},19)>19);
                add(z,HellSchoolAnchorRole.PublicLandmark,clock?HellSchoolPropKind.Clock:HellSchoolPropKind.Noticeboard,clock?"Shared public time landmark":"Public information at a separate merged node");
            }
            foreach(var z in zones.Where(z=>z.Role==HellSchoolZoneRole.CorridorSegment&&z.Length>=5).OrderByDescending(z=>z.Length).ThenBy(z=>z.Id)){
                add(z,HellSchoolAnchorRole.CorridorInformation,HellSchoolPropKind.Noticeboard,"Single information station for a continuous directional passage");
                list.Last().Target=TargetAt(z,.35f);
                if(z.Length>=12){add(z,HellSchoolAnchorRole.Broadcast,HellSchoolPropKind.Speaker,"Long-passage broadcast support with network coverage spacing");list.Last().Target=TargetAt(z,.7f);}
            }
            if(!list.Any(a=>a.Role==HellSchoolAnchorRole.Broadcast)){
                var primaryPassage=zones.Where(z=>z.Role==HellSchoolZoneRole.CorridorSegment&&z.Length>=5).OrderByDescending(z=>z.Length).ThenBy(z=>z.Id).FirstOrDefault();
                if(primaryPassage!=null){add(primaryPassage,HellSchoolAnchorRole.Broadcast,HellSchoolPropKind.Speaker,"One shared school broadcast point on the primary short passage");list.Last().Target=TargetAt(primaryPassage,.85f);}
            }
            var service=zones.Where(z=>z.Role==HellSchoolZoneRole.CorridorSegment&&z.Length>=18||z.Role==HellSchoolZoneRole.Common).OrderByDescending(z=>z.Length).ThenByDescending(z=>z.Cells.Count).ThenBy(z=>z.Id).FirstOrDefault();
            if(service!=null)add(service,HellSchoolAnchorRole.FireService,HellSchoolPropKind.FireCabinet,"One shared fire-service station for this school network");
            // Quiet is not a new room type. Only the largest unclassified space gets one optional sign.
            var quiet=zones.Where(z=>z.Role==HellSchoolZoneRole.Quiet&&z.Cells.Count>=16&&z.WallFaces.Count>=3).OrderByDescending(z=>z.Cells.Count).ThenBy(z=>z.Id).FirstOrDefault();
            if(quiet!=null)add(quiet,HellSchoolAnchorRole.QuietInformation,HellSchoolPropKind.Noticeboard,"Single neutral information marker; remainder stays unassigned");
            return list;
        }
        private static Vector2Int TargetAt(HellSchoolZone z,float fraction)
        {var ordered=z.Cells.OrderBy(c=>z.Axis==1?c.x:c.y).ThenBy(c=>c.y).ThenBy(c=>c.x).ToList();return ordered[(int)((ordered.Count-1)*fraction)];}
        private static double WallScore(HellMapGenerator map,HellSchoolZone zone,HellSchoolAnchor anchor,HellSchoolWallFace face,HellSchoolSpatialAnalysis analysis)
        {
            int tx=Math.Abs(face.Normal.y),ty=Math.Abs(face.Normal.x),run=1;
            for(int sign=-1;sign<=1;sign+=2)for(int i=1;i<map.Size;i++){
                int x=face.Cell.x+sign*i*tx,y=face.Cell.y+sign*i*ty;
                if(map.IsWall(x,y)||!map.IsWall(x+face.Normal.x,y+face.Normal.y)||!zone.Contains(x,y,map.Size))break;run++;
            }
            double distance=Math.Abs(face.Cell.x-anchor.Target.x)+Math.Abs(face.Cell.y-anchor.Target.y);
            // Whole wall span first for a teaching front; central functional station for other anchors.
            return anchor.Role==HellSchoolAnchorRole.TeachingBoard?-run*100+distance:distance*100-run;
        }
    }
}
