using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    public static class HellSchoolArchitectureExporter
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly uint[] FocusSeeds = {672368043u,3235421126u,1150508477u,317089695u,840118659u,607727843u};
        private static string Output => Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolArchitecture"));

        [MenuItem("Tools/Haunted School/Validate phase 2 architecture (30 seeds)")]
        public static void ExportBatch()
        {
            RequireEditMode();
            var shader=Resources.Load<Shader>("HellSchoolArchitecture");
            if (shader==null || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("SchoolArchitecture shader missing or has compiler errors.");
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output,"environment.txt"),
                "Unity " + Application.unityVersion + "\nOS " + SystemInfo.operatingSystem +
                "\nCPU " + SystemInfo.processorType + "\nGPU " + SystemInfo.graphicsDeviceName +
                "\nDraw calls and gameplay FPS require a rendered PlayMode capture.\n");
            var csv = new StringBuilder("size,seed,training,surfaces,windows,lamps,corridorLamps,doors,meshes,vertices,materials,textures,legacyObjects,newObjects,legacyColliders,newColliders,legacyVisibleRenderers,newVisibleRenderers,legacyMaterials,newMaterials,planMedianMs,legacyBuildMedianMs,newBuildMedianMs\n");
            foreach (var map in HellSchoolAnalysisExporter.BuildTestMaps())
            {
                string original = MapSnapshot(map);
                var watch = Stopwatch.StartNew();
                var plan = HellSchoolArchitecturePlan.Build(map);
                watch.Stop();
                var times = new List<double> { watch.Elapsed.TotalMilliseconds };
                Validate(map,plan);
                string expected = PlanSnapshot(plan);
                for (int i=0; i<2; i++)
                {
                    watch.Restart();
                    var replay = HellSchoolArchitecturePlan.Build(map);
                    watch.Stop();
                    times.Add(watch.Elapsed.TotalMilliseconds);
                    Check(PlanSnapshot(replay)==expected,"Plan replay",map);
                }
                Check(MapSnapshot(map)==original,"Topology, spawn or DDA changed",map);
                string collisions=null;
                int oldObjects=0,newObjects=0,oldColliders=0,newColliders=0,meshes=0,vertices=0;
                int oldVisible=0,newVisible=0,oldMaterials=0,newMaterials=0;
                var oldTimes = new List<double>();
                var newTimes = new List<double>();
                // Warm both paths once, then compare three builds in the same process.
                foreach (bool enabled in new[] {false,true})
                    for (int i=0; i<4; i++)
                    {
                        watch.Restart();
                        var geometry = HellSchoolGeometry.Create(map,enabled);
                        watch.Stop();
                        try
                        {
                            var colliders = geometry.Root.GetComponentsInChildren<Collider>();
                            Check(colliders.All(c=>c.enabled),"Pending decorative collider",map);
                            string snapshot = ColliderSnapshot(colliders);
                            if (collisions==null) collisions=snapshot;
                            Check(collisions==snapshot,"Collision boxes differ between views",map);
                            int objects=geometry.Root.GetComponentsInChildren<Transform>().Length;
                            var renderers=geometry.Root.GetComponentsInChildren<MeshRenderer>();
                            int visible=renderers.Count(r=>r.enabled);
                            int materialCount=renderers.Select(r=>r.sharedMaterial).Distinct().Count();
                            if (enabled)
                            {
                                var art=geometry.Architecture;
                                Check(art.Root.GetComponentsInChildren<Collider>().Length==0,"Visual collider",map);
                                Check(art.MaterialCount==3 && art.TextureCount==3,"Shared resource budget",map);
                                meshes=art.MeshCount; vertices=art.VertexCount;
                                newObjects=objects; newColliders=colliders.Length;
                                newVisible=visible; newMaterials=materialCount;
                                if (i>0) newTimes.Add(watch.Elapsed.TotalMilliseconds);
                            }
                            else
                            {
                                oldObjects=objects; oldColliders=colliders.Length;
                                oldVisible=visible; oldMaterials=materialCount;
                                if (i>0) oldTimes.Add(watch.Elapsed.TotalMilliseconds);
                            }
                        }
                        finally { geometry.Release(); geometry.Release(); }
                    }
                csv.AppendFormat(Invariant,"{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},3,3,{10},{11},{12},{13},{14},{15},{16},{17},{18:F3},{19:F3},{20:F3}\n",
                    map.Size,map.Seed,map.IsTraining?1:0,plan.Surfaces.Count,plan.WindowCount,plan.Lamps.Count,
                    plan.Lamps.Count(l=>l.IsCorridor),plan.Doors.Count,meshes,vertices,oldObjects,newObjects,
                    oldColliders,newColliders,oldVisible,newVisible,oldMaterials,newMaterials,Median(times),Median(oldTimes),Median(newTimes));
                if (FocusSeeds.Contains(map.Seed)) ExportPlan(map,plan);
            }
            File.WriteAllText(Path.Combine(Output,"summary.csv"),csv.ToString());
            CheckRepeatedRelease();
            UnityEngine.Debug.Log("Phase 2 validated 30 seeds + training; resource rebuild stress completed. " + Output);
        }

        private static double Median(List<double> values)
        {
            values.Sort();
            return values[values.Count/2];
        }

        private static void CheckRepeatedRelease()
        {
            // Only runtime-owned resources; exclude Unity's lazily cached primitive meshes/shaders.
            int before=OwnedResourceCount();
            for (int i=0; i<24; i++)
            {
                var geometry=HellSchoolGeometry.Create(HellMapGenerator.Build(72,840118659u),i%2==0);
                geometry.Release();
            }
            if (OwnedResourceCount()!=before) throw new InvalidDataException("Runtime view resources accumulated after 24 releases.");
        }

        private static int OwnedResourceCount()
        {
            return Resources.FindObjectsOfTypeAll<Mesh>().Count(m=>m.name.StartsWith("SchoolChunk_")) +
                Resources.FindObjectsOfTypeAll<Material>().Count(m=>m.name.StartsWith("School_") || m.name.StartsWith("Runtime_")) +
                Resources.FindObjectsOfTypeAll<Texture2D>().Count(t=>t.name.StartsWith("School"));
        }

        private static string ColliderSnapshot(Collider[] colliders)
        {
            return string.Join("|",colliders.Select(c=>
                c.GetType().Name+":"+c.transform.position.ToString("R")+":"+c.transform.localScale.ToString("R")).OrderBy(s=>s));
        }

        private static void Validate(HellMapGenerator map,HellSchoolArchitecturePlan plan)
        {
            var analysis=HellSchoolSpatialAnalyzer.Analyze(map);
            var expected=analysis.Regions.SelectMany(r=>r.DoorSites).ToList();
            Check(plan.Doors.Count==expected.Count,"Door count",map);
            for (int i=0; i<expected.Count; i++)
            {
                var a=expected[i]; var b=plan.Doors[i];
                Check(a.Cell.Equals(b.Cell) && a.Normal.Equals(b.Normal) && a.Width==b.Width &&
                    a.RoomRegionId==b.RoomRegionId,"Only authoritative DoorSites",map);
            }
            int floorArea=0,ceilingArea=0;
            var floors=new bool[map.Size*map.Size];
            var ceilings=new bool[map.Size*map.Size];
            foreach (var q in plan.Surfaces)
            {
                Check(!map.IsWall(q.AnchorX,q.AnchorY),"Patch anchor",map);
                Check(q.MaterialIndex>=0 && q.MaterialIndex<3,"Material slot",map);
                var normal=Vector3.Cross(q.B-q.A,q.D-q.A);
                Check(normal.sqrMagnitude>.00000001f,"Degenerate surface",map);
                foreach (var p in new[] {q.A,q.B,q.C,q.D})
                    Check(!float.IsNaN(p.x) && !float.IsNaN(p.y) && !float.IsNaN(p.z) &&
                        p.y>=0 && p.y<=HellWorldScale.WallHeight,"Height/finite geometry",map);
                if (q.Kind==HellSchoolSurfaceKind.Floor || q.Kind==HellSchoolSurfaceKind.Ceiling)
                {
                    int area=(int)Math.Round(normal.magnitude);
                    if (q.Kind==HellSchoolSurfaceKind.Floor) { floorArea+=area; Check(normal.y>0,"Floor winding",map); }
                    else { ceilingArea+=area; Check(normal.y<0,"Ceiling winding",map); }
                    var covered=q.Kind==HellSchoolSurfaceKind.Floor?floors:ceilings;
                    int minX=Mathf.FloorToInt(Math.Min(q.A.x,q.C.x)+.01f);
                    int maxX=Mathf.FloorToInt(Math.Max(q.A.x,q.C.x)-.01f);
                    int minY=Mathf.FloorToInt(Math.Min(-q.A.z,-q.C.z)+.01f);
                    int maxY=Mathf.FloorToInt(Math.Max(-q.A.z,-q.C.z)-.01f);
                    for (int y=minY; y<=maxY; y++)
                        for (int x=minX; x<=maxX; x++)
                        {
                            Check(!map.IsWall(x,y) && !covered[y*map.Size+x],"Overlapping/invalid horizontal strip",map);
                            covered[y*map.Size+x]=true;
                        }
                    foreach (var p in new[] {q.A,q.B,q.C,q.D})
                    {
                        float scale=q.MaterialIndex==1?2:1;
                        var uv = p.Equals(q.A)?q.UvA:p.Equals(q.B)?q.UvB:p.Equals(q.C)?q.UvC:q.UvD;
                        Check(Math.Abs(uv.x-p.x*scale)<.00001 && Math.Abs(uv.y+p.z*scale)<.00001,"World UV origin",map);
                    }
                }
                if (q.NormalX!=0 || q.NormalY!=0)
                {
                    var inward=new Vector3(-q.NormalX,0,q.NormalY);
                    Check(Vector3.Dot(normal,inward)>0,"Wall winding",map);
                    // Every half-cell sample behind a decorated strip must be a real solid cell.
                    Vector3 step=(q.B-q.A);
                    int samples=(int)Math.Ceiling(step.magnitude*4);
                    for (int i=0; i<=samples; i++)
                    {
                        var p=q.A+step*((i+.5f)/(samples+1))+new Vector3(q.NormalX,0,-q.NormalY)*.03f;
                        Check(map.IsWall(Mathf.FloorToInt(p.x),Mathf.FloorToInt(-p.z)),"Backed wall surface",map);
                    }
                }
            }
            Check(floorArea==map.WalkableCells.Count() && ceilingArea==floorArea,"Floor/ceiling coverage",map);
            foreach (var c in map.WalkableCells)
                Check(floors[c.y*map.Size+c.x] && ceilings[c.y*map.Size+c.x],"Uncovered cell",map);
            if (map.Seed==317089695u || map.Seed==840118659u)
            {
                int excluded=map.Seed==317089695u?12:95;
                Check(plan.Doors.All(d=>d.RoomRegionId!=excluded),"Reviewed complex/traffic room has a door",map);
            }
            foreach (var q in plan.Surfaces.Where(s=>s.Kind==HellSchoolSurfaceKind.DoorFrame))
            {
                if (q.A.y>.9f)
                    Check(q.A.y>HellWorldScale.PlayerColliderHeight,"Door lintel clearance",map);
                else
                    foreach (var p in new[] {q.A,q.B,q.C,q.D})
                        Check(map.IsWall(Mathf.FloorToInt(p.x),Mathf.FloorToInt(-p.z)),"Door post outside solid jamb",map);
            }
            foreach (var lamp in plan.Lamps)
            {
                Check(!map.IsWall(lamp.Cell.x,lamp.Cell.y),"Lamp position",map);
                if (lamp.IsCorridor)
                {
                    int h=Span(map,lamp.Cell.x,lamp.Cell.y,1,0),v=Span(map,lamp.Cell.x,lamp.Cell.y,0,1);
                    Check(analysis.Regions[analysis.RegionIdAt(lamp.Cell.x,lamp.Cell.y)-1].IsTraffic &&
                        (lamp.AlongX?v<=2 && h>=5:h<=2 && v>=5),"Local corridor scale",map);
                }
            }
            Check(plan.WindowCount>0 && plan.Lamps.Count>0,"School features without doors",map);
            if (map.Seed==672368043u || map.Seed==3235421126u)
                Check(plan.Doors.Count==0,"No invented doors",map);
        }

        private static int Span(HellMapGenerator map,int x,int y,int dx,int dy)
        {
            int n=1;
            for (int i=1; !map.IsWall(x+i*dx,y+i*dy); i++) n++;
            for (int i=1; !map.IsWall(x-i*dx,y-i*dy); i++) n++;
            return n;
        }

        private static string MapSnapshot(HellMapGenerator map)
        {
            var s=new StringBuilder(map.PlayerSpawn.ToString("R")).Append(map.PlayerYaw.ToString("R",Invariant));
            for (int y=0; y<map.Size; y++)
                for (int x=0; x<map.Size; x++) s.Append(map.IsWall(x,y)?'#':'.');
            foreach (var c in map.WalkableCells)
                for (int y=-1; y<=1; y++)
                    for (int x=-1; x<=1; x++)
                        if (x!=0 || y!=0) s.Append('|').Append(map.WallRayDistance(
                            HellMapGenerator.CellCenter(c.x,c.y),new Vector3(x,0,y)).ToString("R",Invariant));
            return s.ToString();
        }

        private static string PlanSnapshot(HellSchoolArchitecturePlan plan)
        {
            var s=new StringBuilder();
            foreach (var color in plan.PaintColors) s.Append(color.r).Append(',').Append(color.g).Append(',').Append(color.b).Append('|');
            foreach (var q in plan.Surfaces)
                s.Append(q.Kind).Append(q.MaterialIndex).Append(q.A.ToString("R")).Append(q.B.ToString("R"))
                    .Append(q.C.ToString("R")).Append(q.D.ToString("R")).Append(q.UvA.ToString("R"))
                    .Append(q.UvB.ToString("R")).Append(q.UvC.ToString("R")).Append(q.UvD.ToString("R"));
            foreach (var l in plan.Lamps) s.Append(l.Center.ToString("R")).Append(l.AlongX).Append(l.IsCorridor);
            return s.ToString();
        }

        private static void Check(bool passed,string message,HellMapGenerator map)
        {
            if (!passed) throw new InvalidDataException(map.Size+"/"+map.Seed+" "+message);
        }

        private static void ExportPlan(HellMapGenerator map,HellSchoolArchitecturePlan plan)
        {
            var csv=new StringBuilder("kind,material,paint,ax,ay,az,bx,by,bz,cx,cy,cz,dx,dy,dz\n");
            foreach (var q in plan.Surfaces)
                csv.AppendFormat(Invariant,"{0},{1},{2},{3:R},{4:R},{5:R},{6:R},{7:R},{8:R},{9:R},{10:R},{11:R},{12:R},{13:R},{14:R}\n",
                    q.Kind,q.MaterialIndex,(int)(q.UvA.x*16),q.A.x,q.A.y,q.A.z,q.B.x,q.B.y,q.B.z,
                    q.C.x,q.C.y,q.C.z,q.D.x,q.D.y,q.D.z);
            File.WriteAllText(Path.Combine(Output,map.Size+"-"+map.Seed+"-surfaces.csv"),csv.ToString());
            File.WriteAllText(Path.Combine(Output,map.Size+"-"+map.Seed+"-spawn.csv"),
                string.Format(Invariant,"x,y,z,yaw\n{0:R},{1:R},{2:R},{3:R}\n",
                    map.PlayerSpawn.x,HellWorldScale.CameraEyeHeight,map.PlayerSpawn.z,map.PlayerYaw));
            File.WriteAllText(Path.Combine(Output,map.Size+"-"+map.Seed+"-palette.csv"),
                "r,g,b\n"+string.Join("\n",plan.PaintColors.Select(c=>c.r+","+c.g+","+c.b)));
        }

        [MenuItem("Tools/Haunted School/Capture phase 2 six FPS views")]
        public static void CaptureSixViews()
        {
            RequireEditMode();
            if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                throw new InvalidOperationException("FPS captures require Unity with a graphics device; omit -nographics.");
            Directory.CreateDirectory(Output);
            foreach (var map in HellSchoolAnalysisExporter.BuildTestMaps())
            {
                if (!FocusSeeds.Contains(map.Seed)) continue;
                foreach (bool enabled in new[] {false,true})
                    Capture(map,enabled);
            }
            UnityEngine.Debug.Log("Six old/new Unity eye-height image pairs exported to " + Output);
        }

        private static void Capture(HellMapGenerator map,bool enabled)
        {
            var preview=new PreviewRenderUtility();
            HellSchoolGeometry geometry=null;
            Texture2D image=null;
            try
            {
                geometry=HellSchoolGeometry.Create(map,enabled);
                preview.AddSingleGO(geometry.Root);
                var camera=preview.camera;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color32(10,11,13,255);
                camera.nearClipPlane=.03f;
                camera.farClipPlane=70;
                camera.aspect=16f/9f;
                camera.fieldOfView=Camera.HorizontalToVerticalFieldOfView(HellWorldScale.HorizontalFovDegrees,camera.aspect);
                camera.transform.SetPositionAndRotation(map.PlayerSpawn+Vector3.up*HellWorldScale.CameraEyeHeight,
                    Quaternion.Euler(0,map.PlayerYaw,0));
                preview.BeginStaticPreview(new Rect(0,0,960,540));
                preview.Render(true,false);
                image=preview.EndStaticPreview();
                string name=map.Size+"-"+map.Seed+(enabled?"-architecture":"-legacy");
                File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
                File.WriteAllText(Path.Combine(Output,name+"-camera.txt"),
                    "Unity eye-height geometry capture; spawn pose; no gameplay simulation.\nPosition="+
                    camera.transform.position.ToString("R")+"\nYaw="+map.PlayerYaw.ToString("R",Invariant)+
                    "\nHorizontalFOV="+HellWorldScale.HorizontalFovDegrees+"\nGPU="+SystemInfo.graphicsDeviceName);
            }
            finally
            {
                if (image!=null) UnityEngine.Object.DestroyImmediate(image);
                if (geometry!=null) geometry.Release();
                preview.Cleanup();
            }
        }

        private static int sampledFrame=-1, sampleCount;
        private static double sampleSeconds, drawCallSum;
        private static bool sampling;

        [MenuItem("Tools/Haunted School/Measure active PlayMode view (5 seconds)")]
        public static void MeasurePlayMode()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Start the FPS game in PlayMode first.");
            if (sampling) return;
            sampling=true;
            sampledFrame=-1;
            sampleCount=0;
            sampleSeconds=drawCallSum=0;
            EditorApplication.update+=SamplePlayMode;
        }

        private static void SamplePlayMode()
        {
            if (!Application.isPlaying)
            {
                sampling=false;
                EditorApplication.update-=SamplePlayMode;
                return;
            }
            if (Time.frameCount==sampledFrame || Time.unscaledDeltaTime<=0) return;
            sampledFrame=Time.frameCount;
            sampleCount++;
            sampleSeconds+=Time.unscaledDeltaTime;
            drawCallSum+=UnityStats.drawCalls;
            if (sampleSeconds<5) return;
            sampling=false;
            EditorApplication.update-=SamplePlayMode;
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output,"playmode-performance.txt"),string.Format(Invariant,
                "Observed active Editor Game view, including gameplay and HUD.\nUnity={0}\nGPU={1}\nframes={2}\nseconds={3:F3}\nFPS={4:F2}\naverageDrawCalls={5:F2}\n",
                Application.unityVersion,SystemInfo.graphicsDeviceName,sampleCount,sampleSeconds,
                sampleCount/sampleSeconds,drawCallSum/sampleCount));
            UnityEngine.Debug.Log("Recorded five seconds of active PlayMode performance in " + Output);
        }

        private static void RequireEditMode()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run school export outside PlayMode.");
        }
    }
}
