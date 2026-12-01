using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using UnityEngine;
using UnityEditor;
namespace TaninSokuJigoku
{
    public static class HellSchoolPlacementDiagnostics
    {
        [MenuItem("Tools/Haunted School/Phase 4.1 ordered vs legacy audit 30 seeds")]
        public static void Audit()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Run the isolated audit in EditMode.");
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolPlacementOrder"));Directory.CreateDirectory(folder);
            var csv=new StringBuilder("size,seed,training,profile,algorithm,props,blackboards,plates,budget,planMs,vertices,Classroom,CorridorSegment,Common,Quiet,blankZones,blankCells,purposeViolations,anchors,rejectedAnchors,"+string.Join(",",Enum.GetNames(typeof(HellSchoolPropKind)))+"\n");
            var zoneCsv=new StringBuilder("size,seed,training,algorithm,zone,role,regions,cells,axis,length,props,blank,purposeViolation,"+string.Join(",",Enum.GetNames(typeof(HellSchoolPropKind)))+"\n");
            var anchorCsv=new StringBuilder("size,seed,training,algorithm,anchor,zone,role,kind,targetX,targetY,outcome,selectionReason,rejections\n");
            foreach(var map in HellSchoolAnalysisExporter.BuildTestMaps())
            foreach(var profile in new[]{HellSchoolScaleProfile.C,HellSchoolScaleProfile.Reference,HellSchoolScaleProfile.A})
            foreach(bool legacy in new[]{true,false}){
                string algorithm=legacy?"Legacy":"Ordered";var settings=new HellSchoolPlacementSettings{UseLegacy=legacy};
                uint rng=MapRandomState(map);
                var analysis=HellSchoolSpatialAnalyzer.Analyze(map);var architecture=HellSchoolArchitecturePlan.Build(map,profile);
                var timer=System.Diagnostics.Stopwatch.StartNew();var plan=HellSchoolPropPlacementPlanner.Build(map,analysis,architecture,settings);timer.Stop();
                var again=HellSchoolPropPlacementPlanner.Build(map,analysis,architecture,settings);
                if(MapRandomState(map)!=rng)throw new Exception("Map RNG changed");
                if(!Fingerprint(plan).SequenceEqual(Fingerprint(again)))throw new Exception("Non deterministic layout");
                var covered=plan.Zones.SelectMany(z=>z.Cells).Select(c=>c.y*map.Size+c.x).ToList();
                if(covered.Count!=map.WalkableCells.Count()||covered.Distinct().Count()!=covered.Count)throw new Exception("Zone partition");
                if(!legacy&&plan.Zones.Any(z=>PurposeViolation(z,plan)))throw new Exception("Contradictory zone purpose");
                if(!legacy)foreach(var kind in new[]{HellSchoolPropKind.Clock,HellSchoolPropKind.Speaker,HellSchoolPropKind.FireCabinet}){
                    var networkItems=plan.Items.Where(p=>p.Kind==kind).ToList();int gap=kind==HellSchoolPropKind.Clock?20:kind==HellSchoolPropKind.Speaker?18:24;
                    for(int i=0;i<networkItems.Count;i++)for(int j=0;j<i;j++)if(HellSchoolZoneAnalyzer.Distance(map,new[]{networkItems[i].Cell},new[]{networkItems[j].Cell},gap-1)<gap)throw new Exception("Network coverage spacing");
                }
                if(!legacy){
                    var zero=HellSchoolPropPlacementPlanner.Build(map,analysis,architecture,new HellSchoolPlacementSettings{MaximumProps=0});
                    if(zero.Items.Count!=0||IntentFingerprint(zero)!=IntentFingerprint(plan))throw new Exception("Budget changed zone/anchor intent");
                }
                int vertices=0;
                foreach(var p in plan.Items){
                    var zone=plan.Zones.Single(z=>z.Id==p.ZoneId);
                    if(!zone.Cells.Any(c=>c.x==p.Cell.x&&c.y==p.Cell.y)||p.ZoneRole!=zone.Role||string.IsNullOrEmpty(p.SelectionReason)||!plan.Anchors.Any(a=>a.Id==p.AnchorId&&a.ZoneId==p.ZoneId&&a.Outcome=="Placed"))throw new Exception("Semantic trace");
                    foreach(var q in architecture.Surfaces){
                        if(q.Kind!=HellSchoolSurfaceKind.WindowFrame&&q.Kind!=HellSchoolSurfaceKind.FrostedPane&&q.Kind!=HellSchoolSurfaceKind.DoorFrame&&q.Kind!=HellSchoolSurfaceKind.LampHousing&&q.Kind!=HellSchoolSurfaceKind.LampTube)continue;
                        var lo=Vector3.Min(Vector3.Min(q.A,q.B),Vector3.Min(q.C,q.D));var hi=Vector3.Max(Vector3.Max(q.A,q.B),Vector3.Max(q.C,q.D));
                        if(HellSchoolPropPlacementPlanner.Overlap(p.Min,p.Max,lo,hi,.10f))throw new Exception("Architecture overlap");
                    }
                    if(map.IsWall(p.Cell.x,p.Cell.y)||!map.IsWall(p.Cell.x+p.Normal.x,p.Cell.y+p.Normal.y))throw new Exception("Backing");
                    if(p.Min.y<0||p.Max.y>profile.WallHeight)throw new Exception("Vertical bounds");
                    if(p.Kind==HellSchoolPropKind.Blackboard&&(!analysis.Regions[p.RegionId-1].IsClassroomCandidate||analysis.Regions[p.RegionId-1].IsComplex))throw new Exception("Classroom evidence");
                    vertices+=HellSchoolPropFactory.Build(p.Parameters).Vertices.Count;
                }
                for(int i=0;i<plan.Items.Count;i++)for(int j=0;j<i;j++)if(HellSchoolPropPlacementPlanner.Overlap(plan.Items[i].Min,plan.Items[i].Max,plan.Items[j].Min,plan.Items[j].Max,.10f))throw new Exception("Overlap");
                for(int i=0;i<20;i++)using(var view=HellSchoolPropPlacementView.Create(plan,null)){
                    if(UnityEngine.Resources.FindObjectsOfTypeAll<Collider>().Any(c=>c.gameObject.name.StartsWith("SchoolProp_",StringComparison.Ordinal)))throw new Exception("Decorative collider");
                    if(view.Count!=plan.Items.Count)throw new Exception("View count");
                }
                if(HellSchoolPropInstance.LiveInstances!=0||HellSchoolPropInstance.LiveMaterials!=0)throw new Exception("Resource ownership leak");
                var blank=plan.Zones.Where(z=>!plan.Items.Any(p=>p.ZoneId==z.Id)).ToList();
                csv.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6},{7},{8},{9:F3},{10},",map.Size,map.Seed,map.IsTraining,profile.Name,algorithm,plan.Items.Count,plan.Items.Count(p=>p.Kind==HellSchoolPropKind.Blackboard),plan.Items.Count(p=>p.Kind==HellSchoolPropKind.RoomPlate),plan.Budget,timer.Elapsed.TotalMilliseconds,vertices);
                csv.Append(string.Join(",",Enum.GetValues(typeof(HellSchoolZoneRole)).Cast<HellSchoolZoneRole>().Select(role=>plan.Zones.Count(z=>z.Role==role).ToString()).ToArray()));
                csv.AppendFormat(CultureInfo.InvariantCulture,",{0},{1},{2},{3},{4},{5}\n",blank.Count,blank.Sum(z=>z.Cells.Count),plan.Zones.Count(z=>PurposeViolation(z,plan)),plan.Anchors.Count,plan.Anchors.Count(a=>a.Outcome!="Placed"),Kinds(plan.Items));
                if(profile==HellSchoolScaleProfile.C){
                    foreach(var z in plan.Zones)zoneCsv.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13}\n",map.Size,map.Seed,map.IsTraining,algorithm,z.Id,z.Role,string.Join(";",z.RegionIds.Select(v=>v.ToString()).ToArray()),z.Cells.Count,z.Axis,z.Length,plan.Items.Count(p=>p.ZoneId==z.Id),blank.Contains(z),PurposeViolation(z,plan),Kinds(plan.Items.Where(p=>p.ZoneId==z.Id)));
                    foreach(var a in plan.Anchors)anchorCsv.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12}\n",map.Size,map.Seed,map.IsTraining,algorithm,a.Id,a.ZoneId,a.Role,a.Kind,a.Target.x,a.Target.y,a.Outcome,a.SelectionReason,string.Join(";",a.Rejections.OrderBy(pair=>pair.Key).Select(pair=>pair.Key+"="+pair.Value).ToArray()));
                    Export(folder,map,plan,algorithm);
                }
            }
            var trainingA=HellMapGenerator.BuildTraining(0);var trainingB=HellMapGenerator.BuildTraining(1);
            var intentA=HellSchoolPropPlacementPlanner.Build(trainingA,HellSchoolSpatialAnalyzer.Analyze(trainingA),HellSchoolArchitecturePlan.Build(trainingA,HellSchoolScaleProfile.C));
            var intentB=HellSchoolPropPlacementPlanner.Build(trainingB,HellSchoolSpatialAnalyzer.Analyze(trainingB),HellSchoolArchitecturePlan.Build(trainingB,HellSchoolScaleProfile.C));
            if(IntentFingerprint(intentA)!=IntentFingerprint(intentB))throw new Exception("Seed selected core purposes on identical topology");
            File.WriteAllText(Path.Combine(folder,"audit.csv"),csv.ToString());File.WriteAllText(Path.Combine(folder,"zones.csv"),zoneCsv.ToString());File.WriteAllText(Path.Combine(folder,"anchors.csv"),anchorCsv.ToString());
            Debug.Log("Phase 4.1: 30 seeds + training x 3 profiles x legacy/ordered; fingerprints, zone purpose, geometry and 20 releases passed.");
        }
        private static uint MapRandomState(HellMapGenerator map)
        {
            var random=typeof(HellMapGenerator).GetField("random",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(map);
            return (uint)random.GetType().GetField("state",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(random);
        }
        private static string Kinds(System.Collections.Generic.IEnumerable<HellSchoolPlacedProp> items)
        {return string.Join(",",HellSchoolPropCatalog.Kinds.Select(k=>items.Count(p=>p.Kind==k).ToString()).ToArray());}
        public static bool PurposeViolation(HellSchoolZone z,HellSchoolPropPlacementPlan plan)
        {
            var items=plan.Items.Where(p=>p.ZoneId==z.Id).ToList();
            if(z.Role==HellSchoolZoneRole.Classroom)return items.Any(p=>p.Kind!=HellSchoolPropKind.Blackboard&&p.Kind!=HellSchoolPropKind.RoomPlate)||items.Count(p=>p.Kind==HellSchoolPropKind.Blackboard)>1||items.Count(p=>p.Kind==HellSchoolPropKind.RoomPlate)>1;
            if(z.Role==HellSchoolZoneRole.Quiet)return items.Count>1||items.Any(p=>p.Kind!=HellSchoolPropKind.Noticeboard);
            if(z.Role==HellSchoolZoneRole.CorridorSegment)return items.Any(p=>p.Kind!=HellSchoolPropKind.Noticeboard&&p.Kind!=HellSchoolPropKind.Speaker&&p.Kind!=HellSchoolPropKind.FireCabinet)||items.Count(p=>p.Kind==HellSchoolPropKind.Noticeboard)>1||items.Count(p=>p.Kind==HellSchoolPropKind.Speaker)>1;
            return items.Any(p=>p.Kind!=HellSchoolPropKind.Clock&&p.Kind!=HellSchoolPropKind.Noticeboard&&p.Kind!=HellSchoolPropKind.FireCabinet)||items.Count(p=>p.Kind==HellSchoolPropKind.Clock||p.Kind==HellSchoolPropKind.Noticeboard)>1;
        }
        public static string IntentFingerprint(HellSchoolPropPlacementPlan plan)
        {return string.Join("\n",plan.Zones.Select(z=>z.Id+"/"+z.Role+"/"+z.Axis+"/"+string.Join(";",z.Cells.Select(c=>c.x+":"+c.y).ToArray())).Concat(plan.Anchors.Select(a=>a.Id+"/"+a.ZoneId+"/"+a.Role+"/"+a.Kind+"/"+a.Target.x+":"+a.Target.y)).ToArray());}
        public static string Fingerprint(HellSchoolPropPlacementPlan plan)
        {
            return string.Join("\n",plan.Zones.Select(z=>z.Id+"/"+z.Role+"/"+z.Axis+"/"+string.Join(";",z.Cells.Select(c=>c.x+":"+c.y).ToArray())).Concat(plan.Anchors.Select(a=>a.Id+"/"+a.ZoneId+"/"+a.Role+"/"+a.Kind+"/"+a.Target.x+":"+a.Target.y+"/"+a.Outcome+"/"+a.SelectionReason+"/"+string.Join(";",a.Rejections.OrderBy(pair=>pair.Key).Select(pair=>pair.Key+"="+pair.Value).ToArray()))).Concat(plan.Items.Select(p=>string.Format(CultureInfo.InvariantCulture,"{0}/{1}/{2}/{3}/{4}/{5}/{6}/{7}/{8}/{9}/{10}",p.Kind,p.Variant,p.Seed,p.RegionId,p.Position.x,p.Position.y,p.Position.z,p.Yaw,p.ZoneId,p.AnchorId,p.AnchorRole))).ToArray());
        }
        private static void Export(string folder,HellMapGenerator map,HellSchoolPropPlacementPlan plan,string algorithm)
        {
            string name=map.Size+"-"+map.Seed+(map.IsTraining?"-training":"")+"-"+algorithm;
            var svg=new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='900' height='940' viewBox='0 -2 "+map.Size+" "+(map.Size+2)+"'><rect x='0' y='-2' width='100%' height='100%' fill='#202829'/><text x='0' y='-0.6' font-size='0.6' fill='white'>CPU PLAN "+name+" / C / NOT UNITY</text>");
            for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)if(!map.IsWall(x,y))svg.AppendFormat(CultureInfo.InvariantCulture,"<rect x='{0}' y='{1}' width='1' height='1' fill='#c4c8b4'/>",x,y);
            foreach(var z in plan.Zones){
                string color=z.Role==HellSchoolZoneRole.Classroom?"#9dc7a4":z.Role==HellSchoolZoneRole.CorridorSegment?"#a2bdd2":z.Role==HellSchoolZoneRole.Common?"#d4b77c":"#bcc0b5";
                foreach(var c in z.Cells)svg.AppendFormat(CultureInfo.InvariantCulture,"<rect x='{0}' y='{1}' width='1' height='1' fill='{2}'/>",c.x,c.y,color);
                svg.AppendFormat(CultureInfo.InvariantCulture,"<text x='{0}' y='{1}' font-size='.65' fill='#172328'>Z{2}</text>",z.Center.x+.2f,z.Center.y+.7f,z.Id);
            }
            var cameras=new StringBuilder("x,y,z,yaw,pitch,targetKind\n");int cameraCount=0;
            foreach(var p in plan.Items){
                var toward=new Vector3(p.Normal.x,0,-p.Normal.y);var eye=p.Position-toward*2.2f;eye.y=p.Profile.EyeHeight;
                if(map.IsWall((int)Math.Floor(eye.x),(int)Math.Floor(-eye.z))||map.WallRayDistance(eye,toward,2.3f)<2.1f)continue;
                cameras.AppendFormat(CultureInfo.InvariantCulture,"{0:R},{1:R},{2:R},{3},0,{4}\n",eye.x,eye.y,eye.z,p.Yaw,p.Kind);if(++cameraCount==6)break;
            }
            File.WriteAllText(Path.Combine(folder,name+"-cameras.csv"),cameras.ToString());
            var positions=new StringBuilder("kind,variant,region,x,y,z,yaw,reason,zone,zoneRole,anchor,anchorRole\n");
            foreach(var p in plan.Items){svg.AppendFormat(CultureInfo.InvariantCulture,"<circle cx='{0}' cy='{1}' r='.20' fill='{2}'><title>{3}</title></circle>",p.Position.x,-p.Position.z,p.Kind==HellSchoolPropKind.Blackboard?"#195b35":"#b04e32",p.Kind+" "+p.Reason);positions.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3:R},{4:R},{5:R},{6},{7},{8},{9},{10},{11}\n",p.Kind,p.Variant,p.RegionId,p.Position.x,p.Position.y,p.Position.z,p.Yaw,p.Reason,p.ZoneId,p.ZoneRole,p.AnchorId,p.AnchorRole);}
            File.WriteAllText(Path.Combine(folder,name+".svg"),svg+"</svg>");File.WriteAllText(Path.Combine(folder,name+".csv"),positions.ToString());
            File.WriteAllText(Path.Combine(folder,name+"-rejections.txt"),string.Join("\n",plan.Rejections.Select(p=>p.Key+": "+p.Value).ToArray()));
        }
    }
}
