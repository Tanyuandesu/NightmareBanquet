using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TaninSokuJigoku
{
    public static class HellSchoolAnomalyAudit
    {
        static void Require(bool condition,string message)
        { if(!condition) throw new InvalidOperationException(message); }

        static string Row(HellSchoolInformation r)
        {
            return string.Join(",",new[]{r.Prop.ZoneId.ToString(),r.Prop.AnchorId.ToString(),r.Prop.Kind.ToString(),
                r.Prop.Cell.x.ToString(),r.Prop.Cell.y.ToString(),r.Normal,r.Changed,r.ReferenceAnchor.ToString(),
                r.Severity.ToString(),r.Decision});
        }

        [MenuItem("Tools/Haunted School/Phase 5 audit institution records")]
        public static void Audit()
        {
            Require(!Application.isPlaying,"Run audit in EditMode.");
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolAnomalies"));
            Directory.CreateDirectory(dir);
            var rows=new StringBuilder("size,seed,profile,zone,anchor,kind,cellX,cellY,normal,anomalous,referenceAnchor,severity,reason\n");
            var metrics=new StringBuilder("size,seed,profile,props,points,light,strong,normalVertices,changedVertices,planMs,toggleMs\n");
            foreach(var map in HellSchoolAnalysisExporter.BuildTestMaps())
            foreach(var profile in new[]{HellSchoolScaleProfile.C,HellSchoolScaleProfile.A,HellSchoolScaleProfile.Reference})
            {
                var arch=HellSchoolArchitecturePlan.Build(map,profile);
                var layout=HellSchoolPropPlacementPlanner.Build(map,HellSchoolSpatialAnalyzer.Analyze(map),arch);
                var random=typeof(HellMapGenerator).GetField("random",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(map);
                var state=random.GetType().GetField("state",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                object rngBefore=state.GetValue(random);
                var timer=System.Diagnostics.Stopwatch.StartNew();
                var info=HellSchoolInstitutionPlan.Build(layout);timer.Stop();
                double planMs=timer.Elapsed.TotalMilliseconds;
                var rebuilt=HellSchoolPropPlacementPlanner.Build(map,HellSchoolSpatialAnalyzer.Analyze(map),arch);
                var again=HellSchoolInstitutionPlan.Build(rebuilt);
                Require(info.Records.Select(Row).SequenceEqual(again.Records.Select(Row)),"Different institution fingerprint");
                var altered=info.Records.Where(r=>r.Severity>0).ToList();
                Require(info.Records.Count==0 || altered.Count*5<info.Records.Count,"Density");
                foreach(var r in info.Records)
                {
                    Require(layout.Anchors.Any(a=>a.Id==r.Prop.AnchorId && a.Outcome=="Placed" && a.ZoneId==r.Prop.ZoneId),"Missing target");
                    if(r.Severity>0) Require(r.Normal!=r.Changed && info.Records.Any(q=>q.Prop.AnchorId==r.ReferenceAnchor &&
                        q.Prop.Kind==r.Prop.Kind && (q.Severity==0 || q==r && r.Prop.Kind==HellSchoolPropKind.Blackboard)),"Missing witness");
                    rows.AppendLine(map.Size+","+map.Seed+","+profile.Name+","+Row(r));
                }
                int normal=0,changed=0;double toggleMs=0;
                int meshes=Resources.FindObjectsOfTypeAll<Mesh>().Length,materials=Resources.FindObjectsOfTypeAll<Material>().Length;
                for(int cycle=0;cycle<20;cycle++)
                {
                    using(var view=HellSchoolPropPlacementView.Create(layout,null))
                    {
                        normal=view.VertexCount;
                        timer.Restart();Require(view.SetAnomalous(true),"Enable failed");timer.Stop();
                        toggleMs+=timer.Elapsed.TotalMilliseconds;changed=view.VertexCount;
                        Require(view.Count==layout.Items.Count && HellSchoolPropInstance.LiveInstances==view.Count,"Extra props");
                        Require(!Resources.FindObjectsOfTypeAll<Collider>().Any(c=>c.gameObject.name.StartsWith("SchoolProp_")),"Prop collider");
                        Require(view.SetAnomalous(false) && view.VertexCount==normal,"Restore failed");
                    }
                    Require(HellSchoolPropInstance.LiveInstances==0 && HellSchoolPropInstance.LiveMaterials==0 &&
                        Resources.FindObjectsOfTypeAll<Mesh>().Length==meshes && Resources.FindObjectsOfTypeAll<Material>().Length==materials,"Release leaked");
                }
                Require(Equals(rngBefore,state.GetValue(random)),"Map RNG changed");
                metrics.AppendLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6},{7},{8},{9:F4},{10:F4}",
                    map.Size,map.Seed,profile.Name,layout.Items.Count,info.Records.Count,altered.Count(r=>r.Severity==1),
                    altered.Count(r=>r.Severity==2),normal,changed,planMs,toggleMs/20));
            }
            File.WriteAllText(Path.Combine(dir,"anomaly-audit.csv"),rows.ToString());
            File.WriteAllText(Path.Combine(dir,"metrics.csv"),metrics.ToString());
            Debug.Log("Phase 5: 93 configurations; 20 build, toggle, restore and release cycles each.");
        }
    }
}
