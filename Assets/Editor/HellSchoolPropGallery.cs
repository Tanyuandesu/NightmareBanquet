using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    public sealed class HellSchoolPropGallery : EditorWindow
    {
        private int kind,profile,corner;
        private float distance=3.1f,yaw=8;
        private Texture2D image;
        [MenuItem("Tools/Haunted School/Asset Gallery (Phase 3)")]
        public static void Open(){GetWindow<HellSchoolPropGallery>("School assets");}
        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            kind=EditorGUILayout.Popup("Kind",kind,Enum.GetNames(typeof(HellSchoolPropKind)));
            profile=GUILayout.Toolbar(profile,new[]{"C","Original","A"});
            distance=EditorGUILayout.Slider("Distance",distance,1.2f,5);
            yaw=EditorGUILayout.Slider("Yaw",yaw,-35,35);
            corner=GUILayout.Toolbar(corner,new[]{"Category / 3 variants","Classroom corner","Corridor corner","Utility corner"});
            bool changed=EditorGUI.EndChangeCheck();
            if(GUILayout.Button("Render gallery") || changed){
                if(image!=null)UnityEngine.Object.DestroyImmediate(image);
                image=Render(kind,SelectedProfile(profile),distance,yaw,corner);
            }
            EditorGUILayout.HelpBox("Independent asset gallery. No props are installed in the FPS map. Camera uses selected profile eye height.",MessageType.Info);
            if(image!=null)GUI.DrawTexture(GUILayoutUtility.GetAspectRect(16f/9f),image,ScaleMode.ScaleToFit);
            if(GUILayout.Button("Export 12 category sheets + 3 gallery corners"))ExportImages();
            if(GUILayout.Button("Validate all variants and export specifications"))ValidateAll();
        }
        private void OnDisable(){if(image!=null)UnityEngine.Object.DestroyImmediate(image);}
        private static HellSchoolScaleProfile SelectedProfile(int index)
        {return index==1?HellSchoolScaleProfile.Reference:index==2?HellSchoolScaleProfile.A:HellSchoolScaleProfile.C;}

        public static Texture2D Render(int kind,HellSchoolScaleProfile profile,float distance,float yaw,int corner=0)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new InvalidOperationException("Gallery rendering requires a Unity graphics device.");
            var preview=new PreviewRenderUtility();
            var instances=new List<HellSchoolPropInstance>();
            try{
                var backdrop=HellSchoolPropInstance.Backdrop(profile.WallHeight);instances.Add(backdrop);preview.AddSingleGO(backdrop.Root);
                HellSchoolPropKind[] kinds=corner==1?new[]{HellSchoolPropKind.Blackboard,HellSchoolPropKind.TeacherDesk,HellSchoolPropKind.StudentDesk,HellSchoolPropKind.Chair}:
                    corner==2?new[]{HellSchoolPropKind.Lockers,HellSchoolPropKind.RoomPlate,HellSchoolPropKind.Clock,HellSchoolPropKind.Noticeboard}:
                    corner==3?new[]{HellSchoolPropKind.Washbasin,HellSchoolPropKind.HookRack,HellSchoolPropKind.FireCabinet,HellSchoolPropKind.Speaker}:
                    new[]{(HellSchoolPropKind)kind,(HellSchoolPropKind)kind,(HellSchoolPropKind)kind};
                for(int i=0;i<kinds.Length;i++){
                    var p=new HellSchoolPropParameters {Kind=kinds[i],Variant=i%3,Repeat=2+i%3,Profile=profile};
                    var item=HellSchoolPropInstance.Create(p);instances.Add(item);
                    float x=(i-(kinds.Length-1)*.5f)*(corner==0?1.5f:1.15f);
                    item.Root.transform.position=new Vector3(x,item.Description.AnchorType==HellSchoolPropAnchor.Wall?item.Description.MountMin:.002f,
                        item.Description.AnchorType==HellSchoolPropAnchor.Wall?.985f:0);
                    preview.AddSingleGO(item.Root);
                }
                var camera=preview.camera;camera.nearClipPlane=.03f;camera.farClipPlane=30;
                camera.aspect=16f/9f;camera.fieldOfView=Camera.HorizontalToVerticalFieldOfView(72,camera.aspect);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(25,31,29,255);
                float angle=yaw*Mathf.Deg2Rad;
                camera.transform.SetPositionAndRotation(new Vector3(-Mathf.Sin(angle)*distance,profile.EyeHeight,-Mathf.Cos(angle)*distance),Quaternion.Euler(0,yaw,0));
                preview.BeginStaticPreview(new Rect(0,0,1280,720));preview.Render(true,false);
                return preview.EndStaticPreview();
            }finally{foreach(var item in instances)item.Dispose();preview.Cleanup();}
        }
        [MenuItem("Tools/Haunted School/Export prop gallery images")]
        public static void ExportImages()
        {
            string folder=Output();Directory.CreateDirectory(folder);
            for(int i=0;i<15;i++){
                var image=Render(i<12?i:0,HellSchoolScaleProfile.C,3.1f,8,i<12?0:i-11);
                try{File.WriteAllBytes(Path.Combine(folder,(i<12?((HellSchoolPropKind)i).ToString():"Corner"+(i-11))+".png"),image.EncodeToPNG());}
                finally{UnityEngine.Object.DestroyImmediate(image);}
            }
        }
        private static string Output(){return Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolProps"));}
        [MenuItem("Tools/Haunted School/Validate prop catalog")]
        public static void ValidateAll()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Run catalog validation outside PlayMode for immediate resource release.");
            if(HellSchoolPropInstance.LiveInstances!=0)throw new InvalidOperationException("Dispose existing prop instances before isolated validation.");
            ValidateParameterBounds();
            int meshes=Resources.FindObjectsOfTypeAll<Mesh>().Count(x=>x.name.StartsWith("SchoolProp_",StringComparison.Ordinal));
            int materials=Resources.FindObjectsOfTypeAll<Material>().Count(x=>x.name=="SchoolProps_Shared");
            int objects=Resources.FindObjectsOfTypeAll<GameObject>().Count(x=>x.name.StartsWith("SchoolProp_",StringComparison.Ordinal));
            var shader=Resources.Load<Shader>("HellSchoolProps");
            if(shader==null || ShaderUtil.ShaderHasError(shader))throw new Exception("Prop shader error");
            string folder=Output();Directory.CreateDirectory(folder);
            var csv=new StringBuilder("kind,variant,profile,width,height,depth,anchor,mountMin,mountMax,clearance,doorWindowGap,density,vertices,triangles,buildMs,room,risk\n");
            foreach(var profile in new[]{HellSchoolScaleProfile.C,HellSchoolScaleProfile.Reference,HellSchoolScaleProfile.A})
            foreach(var kind in HellSchoolPropCatalog.Kinds)
            for(int variant=0;variant<3;variant++){
                var p=new HellSchoolPropParameters{Kind=kind,Variant=variant,Profile=profile,Repeat=variant+2};
                var timer=System.Diagnostics.Stopwatch.StartNew();var a=HellSchoolPropFactory.Build(p);timer.Stop();
                var b=HellSchoolPropFactory.Build(p);
                if(!a.Vertices.SequenceEqual(b.Vertices)||!a.Colors.SequenceEqual(b.Colors)||!a.Triangles.SequenceEqual(b.Triangles))throw new Exception("Non deterministic prop");
                var d=a.Description;
                if(d.MountMin<0 || d.MountMax<d.MountMin || a.Vertices.Count>10000)throw new Exception("Mount/budget");
                if(variant>0){
                    var previous=HellSchoolPropFactory.Build(new HellSchoolPropParameters{Kind=kind,Variant=variant-1,Profile=profile,Repeat=variant+2});
                    if(a.Vertices.SequenceEqual(previous.Vertices)&&a.Colors.SequenceEqual(previous.Colors))throw new Exception("Identical variants");
                }
                foreach(var v in a.Vertices)
                    if(Math.Abs(v.x)>d.Width*.5f+.00001 || v.y<-.00001 || v.y>d.Height+.00001 ||
                        v.z < (d.AnchorType==HellSchoolPropAnchor.Wall?-d.Depth:-d.Depth*.5f)-.00001 ||
                        v.z > (d.AnchorType==HellSchoolPropAnchor.Wall?0:d.Depth*.5f)+.00001)throw new Exception("Bounds");
                for(int i=0;i<a.Triangles.Count;i+=3){
                    var normal=Vector3.Cross(a.Vertices[a.Triangles[i+1]]-a.Vertices[a.Triangles[i]],a.Vertices[a.Triangles[i+2]]-a.Vertices[a.Triangles[i]]);
                    if(normal.sqrMagnitude<1e-14f)throw new Exception("Degenerate face");
                }
                using(var instance=HellSchoolPropInstance.Create(p)){
                    if(instance.Root.GetComponentsInChildren<Collider>().Length!=0)throw new Exception("Collider");
                    if(instance.Root.GetComponentsInChildren<MeshRenderer>().Length!=1)throw new Exception("Renderer budget");
                }
                csv.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3:R},{4:R},{5:R},{6},{7:R},{8:R},{9:R},{10:R},{11:R},{12},{13},{14:F3},{15},\"{16}\"\n",
                    kind,variant,profile.Name,d.Width,d.Height,d.Depth,d.AnchorType,d.MountMin,d.MountMax,d.SafeClearance,d.DoorWindowGap,d.MaximumDensityPerSquareUnit,
                    a.Vertices.Count,a.Triangles.Count/3,timer.Elapsed.TotalMilliseconds,d.PreferredRoomType,d.VisualSafetyRisk);
                if(profile==HellSchoolScaleProfile.C)ExportGeometry(folder,kind+"-"+variant,a);
            }
            for(int i=0;i<100;i++){
                var items=new List<HellSchoolPropInstance>();
                try{
                    foreach(var kind in HellSchoolPropCatalog.Kinds)
                    for(int v=0;v<3;v++)items.Add(HellSchoolPropInstance.Create(new HellSchoolPropParameters{Kind=kind,Variant=v}));
                    var material=items[0].Root.GetComponent<MeshRenderer>().sharedMaterial;
                    if(items.Any(x=>x.Root.GetComponent<MeshRenderer>().sharedMaterial!=material))throw new Exception("Material not shared");
                }finally{foreach(var item in items){item.Dispose();item.Dispose();}}
            }
            if(Resources.FindObjectsOfTypeAll<Mesh>().Count(x=>x.name.StartsWith("SchoolProp_",StringComparison.Ordinal))!=meshes ||
                Resources.FindObjectsOfTypeAll<Material>().Count(x=>x.name=="SchoolProps_Shared")!=materials ||
                Resources.FindObjectsOfTypeAll<GameObject>().Count(x=>x.name.StartsWith("SchoolProp_",StringComparison.Ordinal))!=objects)throw new Exception("Owned Unity object count changed");
            if(HellSchoolPropInstance.LiveInstances!=0||HellSchoolPropInstance.LiveMaterials!=0)throw new Exception("Resource leak");
            File.WriteAllText(Path.Combine(folder,"specifications.csv"),csv.ToString());
            Debug.Log("108 profile/variant checks + 48 boundary builds + 8 invalid inputs + 100 full catalog releases (3600 instances) completed. "+folder);
        }
        private static void ValidateParameterBounds()
        {
            foreach(var kind in HellSchoolPropCatalog.Kinds)
            foreach(int repeat in new[]{1,8})
            foreach(uint seed in new uint[]{0,uint.MaxValue})
                HellSchoolPropFactory.Build(new HellSchoolPropParameters{Kind=kind,Variant=repeat==1?0:2,Repeat=repeat,Seed=seed,Spacing=repeat==1?0:.2f,Accent=new Color32(255,255,255,255)});
            var invalid=new[]{
                new HellSchoolPropParameters{Variant=3},new HellSchoolPropParameters{Repeat=0},
                new HellSchoolPropParameters{Spacing=float.NaN},new HellSchoolPropParameters{WidthScale=float.PositiveInfinity},
                new HellSchoolPropParameters{HeightScale=0},new HellSchoolPropParameters{ClockMinutes=720},
                new HellSchoolPropParameters{Profile=null},
                new HellSchoolPropParameters{Kind=HellSchoolPropKind.Lockers,Variant=2,HeightScale=1.5f,Profile=HellSchoolScaleProfile.Reference}};
            foreach(var p in invalid){
                bool rejected=false;
                try{HellSchoolPropFactory.Build(p);}catch(ArgumentException){rejected=true;}
                if(!rejected)throw new Exception("Invalid parameter accepted");
            }
        }
        private static void ExportGeometry(string folder,string name,HellSchoolPropMesh mesh)
        {
            var csv=new StringBuilder("ax,ay,az,bx,by,bz,cx,cy,cz,r,g,b\n");
            for(int i=0;i<mesh.Triangles.Count;i+=3){
                var a=mesh.Vertices[mesh.Triangles[i]];var b=mesh.Vertices[mesh.Triangles[i+1]];var c=mesh.Vertices[mesh.Triangles[i+2]];var color=mesh.Colors[mesh.Triangles[i]];
                csv.AppendFormat(CultureInfo.InvariantCulture,"{0:R},{1:R},{2:R},{3:R},{4:R},{5:R},{6:R},{7:R},{8:R},{9},{10},{11}\n",a.x,a.y,a.z,b.x,b.y,b.z,c.x,c.y,c.z,color.r,color.g,color.b);
            }File.WriteAllText(Path.Combine(folder,name+".csv"),csv.ToString());
        }
    }
}
