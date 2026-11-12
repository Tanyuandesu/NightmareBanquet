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
        [MenuItem("Tools/Haunted School/Phase 4 audit 30 seeds")]
        public static void Audit()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Run the isolated audit in EditMode.");
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolPlacement"));Directory.CreateDirectory(folder);
            var csv=new StringBuilder("size,seed,training,profile,props,blackboards,plates,budget,planMs,vertices\n");
            foreach(var map in HellSchoolAnalysisExporter.BuildTestMaps())
            foreach(var profile in new[]{HellSchoolScaleProfile.C,HellSchoolScaleProfile.Reference,HellSchoolScaleProfile.A}){
                var analysis=HellSchoolSpatialAnalyzer.Analyze(map);var architecture=HellSchoolArchitecturePlan.Build(map,profile);
                var timer=System.Diagnostics.Stopwatch.StartNew();var plan=HellSchoolPropPlacementPlanner.Build(map,analysis,architecture);timer.Stop();
                var again=HellSchoolPropPlacementPlanner.Build(map,analysis,architecture);
                if(!Fingerprint(plan).SequenceEqual(Fingerprint(again)))throw new Exception("Non deterministic layout");
                int vertices=0;
                foreach(var p in plan.Items){
                    foreach(var q in architecture.Surfaces){
                        if(q.Kind!=HellSchoolSurfaceKind.WindowFrame&&q.Kind!=HellSchoolSurfaceKind.FrostedPane&&q.Kind!=HellSchoolSurfaceKind.DoorFrame&&q.Kind!=HellSchoolSurfaceKind.LampHousing&&q.Kind!=HellSchoolSurfaceKind.LampTube)continue;
                        var lo=Vector3.Min(Vector3.Min(q.A,q.B),Vector3.Min(q.C,q.D));var hi=Vector3.Max(Vector3.Max(q.A,q.B),Vector3.Max(q.C,q.D));
                        if(HellSchoolPropPlacementPlanner.Overlap(p.Min,p.Max,lo,hi,.10f))throw new Exception("Architecture overlap");
                    }
                    if(map.IsWall(p.Cell.x,p.Cell.y)||!map.IsWall(p.Cell.x+p.Normal.x,p.Cell.y+p.Normal.y))throw new Exception("Backing");
                    if(p.Min.y<0||p.Max.y>profile.WallHeight)throw new Exception("Vertical bounds");
                    if(p.Kind==HellSchoolPropKind.Blackboard&&!analysis.Regions[p.RegionId-1].IsClassroomCandidate)throw new Exception("Classroom evidence");
                    vertices+=HellSchoolPropFactory.Build(p.Parameters).Vertices.Count;
                }
                for(int i=0;i<plan.Items.Count;i++)for(int j=0;j<i;j++)if(HellSchoolPropPlacementPlanner.Overlap(plan.Items[i].Min,plan.Items[i].Max,plan.Items[j].Min,plan.Items[j].Max,.10f))throw new Exception("Overlap");
                for(int i=0;i<20;i++)using(var view=HellSchoolPropPlacementView.Create(plan,null)){
                    if(UnityEngine.Resources.FindObjectsOfTypeAll<Collider>().Any(c=>c.gameObject.name.StartsWith("SchoolProp_",StringComparison.Ordinal)))throw new Exception("Decorative collider");
                    if(view.Count!=plan.Items.Count)throw new Exception("View count");
                }
                if(HellSchoolPropInstance.LiveInstances!=0||HellSchoolPropInstance.LiveMaterials!=0)throw new Exception("Resource ownership leak");
                csv.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6},{7},{8:F3},{9}\n",map.Size,map.Seed,map.IsTraining,profile.Name,plan.Items.Count,plan.Items.Count(p=>p.Kind==HellSchoolPropKind.Blackboard),plan.Items.Count(p=>p.Kind==HellSchoolPropKind.RoomPlate),plan.Budget,timer.Elapsed.TotalMilliseconds,vertices);
                if(profile==HellSchoolScaleProfile.C)Export(folder,map,plan);
            }
            File.WriteAllText(Path.Combine(folder,"audit.csv"),csv.ToString());Debug.Log("Phase 4: 30 seeds + training x 3 profiles; determinism, bounds, 20 releases passed.");
        }
        public static string Fingerprint(HellSchoolPropPlacementPlan plan)
        {return string.Join("\n",plan.Items.Select(p=>string.Format(CultureInfo.InvariantCulture,"{0}/{1}/{2}/{3}/{4}/{5}/{6}/{7}",p.Kind,p.Variant,p.Seed,p.RegionId,p.Position.x,p.Position.y,p.Position.z,p.Yaw)).ToArray());}
        private static void Export(string folder,HellMapGenerator map,HellSchoolPropPlacementPlan plan)
        {
            string name=map.Size+"-"+map.Seed+(map.IsTraining?"-training":"");
            var svg=new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='900' height='940' viewBox='0 -2 "+map.Size+" "+(map.Size+2)+"'><rect x='0' y='-2' width='100%' height='100%' fill='#202829'/><text x='0' y='-0.6' font-size='0.6' fill='white'>CPU PLAN "+name+" / C / NOT UNITY</text>");
            for(int y=0;y<map.Size;y++)for(int x=0;x<map.Size;x++)if(!map.IsWall(x,y))svg.AppendFormat(CultureInfo.InvariantCulture,"<rect x='{0}' y='{1}' width='1' height='1' fill='#c4c8b4'/>",x,y);
            var cameras=new StringBuilder("x,y,z,yaw,pitch,targetKind\n");int cameraCount=0;
            foreach(var p in plan.Items){
                var toward=new Vector3(p.Normal.x,0,-p.Normal.y);var eye=p.Position-toward*2.2f;eye.y=p.Profile.EyeHeight;
                if(map.IsWall((int)Math.Floor(eye.x),(int)Math.Floor(-eye.z))||map.WallRayDistance(eye,toward,2.3f)<2.1f)continue;
                cameras.AppendFormat(CultureInfo.InvariantCulture,"{0:R},{1:R},{2:R},{3},0,{4}\n",eye.x,eye.y,eye.z,p.Yaw,p.Kind);if(++cameraCount==6)break;
            }
            File.WriteAllText(Path.Combine(folder,name+"-cameras.csv"),cameras.ToString());
            var positions=new StringBuilder("kind,variant,region,x,y,z,yaw,reason\n");
            foreach(var p in plan.Items){svg.AppendFormat(CultureInfo.InvariantCulture,"<circle cx='{0}' cy='{1}' r='.20' fill='{2}'><title>{3}</title></circle>",p.Position.x,-p.Position.z,p.Kind==HellSchoolPropKind.Blackboard?"#195b35":"#b04e32",p.Kind+" "+p.Reason);positions.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3:R},{4:R},{5:R},{6},{7}\n",p.Kind,p.Variant,p.RegionId,p.Position.x,p.Position.y,p.Position.z,p.Yaw,p.Reason);}
            File.WriteAllText(Path.Combine(folder,name+".svg"),svg+"</svg>");File.WriteAllText(Path.Combine(folder,name+".csv"),positions.ToString());
            File.WriteAllText(Path.Combine(folder,name+"-rejections.txt"),string.Join("\n",plan.Rejections.Select(p=>p.Key+": "+p.Value).ToArray()));
        }
    }
}
