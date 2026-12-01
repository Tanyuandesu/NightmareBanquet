using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TaninSokuJigoku
{
    public static class HellSchoolScaleTestExporter
    {
        private static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
        private static readonly uint[] FocusSeeds={672368043u,3235421126u,1150508477u,317089695u,840118659u,607727843u};
        private static string Output => Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolProportions"));

        [MenuItem("Tools/Haunted School/Validate proportions A B C (30 seeds)")]
        public static void ExportBatch()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run the proportion validator outside PlayMode.");
            Directory.CreateDirectory(Output);
            var csv=new StringBuilder("size,seed,training,profile,wallHeight,characterScale,eyeHeight,doorHeight,footY,opaqueTopY,headBoxAboveArt,renderEyeVsShotOrigin,surfaces,vertices,cameraX,cameraZ,yaw,targetX,targetZ\n");
            foreach (var map in HellSchoolAnalysisExporter.BuildTestMaps())
            {
                var original=HellSchoolArchitecturePlan.Build(map);
                var pose=HellSchoolScalePose.Find(map);
                foreach (var profile in new[] {HellSchoolScaleProfile.A,HellSchoolScaleProfile.B,HellSchoolScaleProfile.C})
                {
                    var plan=HellSchoolArchitecturePlan.Build(map,profile);
                    Check(plan.Surfaces.Count==original.Surfaces.Count && plan.Doors.Count==original.Doors.Count,"Topology count");
                    for (int i=0; i<plan.Surfaces.Count; i++)
                    {
                        var a=original.Surfaces[i];
                        var b=plan.Surfaces[i];
                        Check(a.Kind==b.Kind && a.MaterialIndex==b.MaterialIndex,"Surface identity");
                        var aa=new[] {a.A,a.B,a.C,a.D};
                        var bb=new[] {b.A,b.B,b.C,b.D};
                        for (int j=0; j<4; j++)
                        {
                            Check(aa[j].x==bb[j].x && aa[j].z==bb[j].z,"XZ changed");
                            Check(bb[j].y>=0 && bb[j].y<=profile.WallHeight,"Height bounds");
                            if (a.Kind==HellSchoolSurfaceKind.Floor || profile==HellSchoolScaleProfile.B)
                                Check(aa[j].y==bb[j].y,"Non-building profile or floor changed");
                        }
                        Check(a.UvA.Equals(b.UvA) && a.UvB.Equals(b.UvB) &&
                            a.UvC.Equals(b.UvC) && a.UvD.Equals(b.UvD),"UV origin/scale changed");
                    }
                    Check(Math.Abs(plan.Surfaces.Where(q=>q.Kind==HellSchoolSurfaceKind.Ceiling)
                        .Max(q=>q.A.y)-(profile.WallHeight-.001f))<.00001,"Ceiling level");

                    var geometry=HellSchoolGeometry.CreateProportionPreview(map,profile);
                    try
                    {
                        Check(geometry.Root.GetComponentsInChildren<Collider>().Length==0,"Test preview has a collider");
                    }
                    finally { geometry.Release(); }
                    var replay=HellSchoolArchitecturePlan.Build(map.IsTraining?HellMapGenerator.BuildTraining(map.Seed):HellMapGenerator.Build(map.Size,map.Seed),profile);
                    if (!map.IsTraining) Check(GeometryKey(plan)==GeometryKey(replay),"Profile replay");

                    // Measured opaque idle bounds of the actual StudentA 124px source cell.
                    const float footV=18f/124f, topV=106f/124f;
                    float canvas=HellSchoolScaleProfile.StudentCanvas*profile.CharacterScale;
                    float center=profile.StudentCenter(footV);
                    float foot=center+(footV-.5f)*canvas;
                    float top=center+(topV-.5f)*canvas;
                    Check(Math.Abs(foot-HellSchoolScaleProfile.FootHeight)<.00001,"Floating feet");
                    Vector3 facing=-pose.Forward;
                    Vector3 right=Vector3.Cross(Vector3.up,facing);
                    var anchor=profile.StudentSourcePoint(pose.Target,right,facing,80,50,footV);
                    var meshPoint=pose.Target+right*((.5f-80f/124f)*canvas)+
                        Vector3.up*(center+(.5f-50f/124f)*canvas)+facing*.012f;
                    Check((anchor-meshPoint).sqrMagnitude<.00000001,"Source anchor disconnected");
                    csv.AppendFormat(Invariant,"{0},{1},{2},{3},{4:R},{5:R},{6:R},{7:R},{8:R},{9:R},{10:R},{11:R},{12},{13},{14:R},{15:R},{16:R},{17:R},{18:R}\n",
                        map.Size,map.Seed,map.IsTraining?1:0,profile.Name,profile.WallHeight,profile.CharacterScale,
                        profile.EyeHeight,profile.DoorHeight,foot,top,.89f-top,profile.EyeHeight-HellWorldScale.CameraEyeHeight,
                        plan.Surfaces.Count,plan.Surfaces.Count*4,pose.Camera.x,pose.Camera.z,pose.Yaw,pose.Target.x,pose.Target.z);
                    if (FocusSeeds.Contains(map.Seed)) ExportGeometry(map,plan,pose);
                }
            }
            File.WriteAllText(Path.Combine(Output,"profiles.csv"),csv.ToString());
            UnityEngine.Debug.Log("Proportion plans validated for 30 seeds + training. No live gameplay profile selected. " + Output);
        }

        private static string GeometryKey(HellSchoolArchitecturePlan plan)
        {
            var s=new StringBuilder();
            foreach (var q in plan.Surfaces)
                s.Append(q.A.ToString("R")).Append(q.B.ToString("R")).Append(q.C.ToString("R")).Append(q.D.ToString("R"));
            return s.ToString();
        }

        private static void ExportGeometry(HellMapGenerator map,HellSchoolArchitecturePlan plan,HellSchoolScalePose pose)
        {
            var s=new StringBuilder("kind,material,paint,ax,ay,az,bx,by,bz,cx,cy,cz,dx,dy,dz\n");
            foreach (var q in plan.Surfaces)
                s.AppendFormat(Invariant,"{0},{1},{2},{3:R},{4:R},{5:R},{6:R},{7:R},{8:R},{9:R},{10:R},{11:R},{12:R},{13:R},{14:R}\n",
                    q.Kind,q.MaterialIndex,(int)(q.UvA.x*16),q.A.x,q.A.y,q.A.z,q.B.x,q.B.y,q.B.z,q.C.x,q.C.y,q.C.z,q.D.x,q.D.y,q.D.z);
            string stem=map.Size+"-"+map.Seed+"-"+plan.ScaleProfile.Name;
            File.WriteAllText(Path.Combine(Output,stem+"-surfaces.csv"),s.ToString());
            File.WriteAllText(Path.Combine(Output,stem+"-pose.csv"),string.Format(Invariant,
                "x,y,z,yaw,targetX,targetZ,characterScale\n{0:R},{1:R},{2:R},{3:R},{4:R},{5:R},{6:R}\n",
                pose.Camera.x,plan.ScaleProfile.EyeHeight,pose.Camera.z,pose.Yaw,pose.Target.x,pose.Target.z,plan.ScaleProfile.CharacterScale));
            File.WriteAllText(Path.Combine(Output,stem+"-palette.csv"),"r,g,b\n"+
                string.Join("\n",plan.PaintColors.Select(c=>c.r+","+c.g+","+c.b)));
        }

        [MenuItem("Tools/Haunted School/Capture proportions A B C (six seeds)")]
        public static void CaptureComparisons()
        {
            Directory.CreateDirectory(Output);
            foreach (var map in HellSchoolAnalysisExporter.BuildTestMaps())
            {
                if (!FocusSeeds.Contains(map.Seed)) continue;
                foreach (var profile in new[] {HellSchoolScaleProfile.A,HellSchoolScaleProfile.B,HellSchoolScaleProfile.C})
                    foreach (bool hitboxes in new[] {false,true})
                    {
                        var image=HellSchoolScalePreview.Render(map,profile,hitboxes);
                        try
                        {
                            string stem=map.Size+"-"+map.Seed+"-"+profile.Name+(hitboxes?"-references":"-art");
                            File.WriteAllBytes(Path.Combine(Output,stem+".png"),image.EncodeToPNG());
                        }
                        finally { UnityEngine.Object.DestroyImmediate(image); }
                    }
            }
        }

        private static void Check(bool passed,string message)
        {
            if (!passed) throw new InvalidDataException(message);
        }
    }
}
