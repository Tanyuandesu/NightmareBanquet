using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    // An isolated art bench, not a runtime camera/actor scale override.
    public sealed class HellSchoolScaleLab : EditorWindow
    {
        private int profileIndex=1, mapSize=50;
        private string seedText="317089695";
        private bool hitboxReference=true;
        private Texture2D image;
        private string message="Select a profile and rebuild.";
        private static readonly string[] ProfileNames={"Reference","A — building","B — character","C — combined"};

        [MenuItem("Tools/Haunted School/Proportion lab A B C")]
        public static void Open()
        {
            GetWindow<HellSchoolScaleLab>("School proportions");
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            profileIndex=GUILayout.Toolbar(profileIndex,ProfileNames);
            mapSize=EditorGUILayout.IntPopup("Map size",mapSize,new[] {"36","50","72"},new[] {36,50,72});
            seedText=EditorGUILayout.TextField("Seed",seedText);
            hitboxReference=EditorGUILayout.Toggle("Original damage-box reference",hitboxReference);
            bool changed=EditorGUI.EndChangeCheck();
            bool rebuild=GUILayout.Button("Rebuild / capture current test");
            if (changed || rebuild) Rebuild();
            EditorGUILayout.HelpBox(message,MessageType.Info);
            if (image!=null)
                GUI.DrawTexture(GUILayoutUtility.GetAspectRect(16f/9f),image,ScaleMode.ScaleToFit);
            if (GUILayout.Button("Export all six seeds / A B C"))
                HellSchoolScaleTestExporter.CaptureComparisons();
        }

        private void Rebuild()
        {
            if (!uint.TryParse(seedText,NumberStyles.Integer,CultureInfo.InvariantCulture,out uint seed))
            {
                message="Seed must be a uint.";
                return;
            }
            try
            {
                if (image!=null) UnityEngine.Object.DestroyImmediate(image);
                image=HellSchoolScalePreview.Render(HellMapGenerator.Build(mapSize,seed),
                    HellSchoolScaleProfile.At(profileIndex),hitboxReference);
                var p=HellSchoolScaleProfile.At(profileIndex);
                message=p.Name+"  ceiling="+p.WallHeight+"  sprite×"+p.CharacterScale+"  eye="+p.EyeHeight+
                    "\nSame XZ / yaw / FOV. Red = original damage boxes; cyan = source-pixel emission anchor."+
                    "\nIsolated art preview. C raises the rendering camera only here; it is not installed in gameplay.";
            }
            catch (Exception e) { message=e.Message; }
        }

        private void OnDisable()
        {
            if (image!=null) UnityEngine.Object.DestroyImmediate(image);
        }
    }

    public struct HellSchoolScalePose
    {
        public Vector3 Camera, Forward, Target;
        public float Yaw;

        public static HellSchoolScalePose Find(HellMapGenerator map)
        {
            // A deterministic unobstructed lane fits an actual-size comparison actor.
            Vector3[] directions={Vector3.forward,Vector3.right,Vector3.back,Vector3.left};
            float best=-1;
            var pose=new HellSchoolScalePose();
            foreach (var cell in map.WalkableCells)
                foreach (var direction in directions)
                {
                    var origin=HellMapGenerator.CellCenter(cell.x,cell.y);
                    float distance=map.WallRayDistance(origin,direction,12f);
                    if (distance<=best) continue;
                    best=distance;
                    pose.Camera=origin;
                    pose.Forward=direction;
                }
            float depth=Math.Min(3f,Math.Max(.5f,best-.75f));
            pose.Target=pose.Camera+pose.Forward*depth;
            pose.Yaw=(float)(Math.Atan2(pose.Forward.x,pose.Forward.z)*180/Math.PI);
            return pose;
        }
    }

    public static class HellSchoolScalePreview
    {
        private static string BodyPath => Path.Combine(Application.dataPath,"Resources/HellStudent/StudentA.png");

        public static Texture2D Render(HellMapGenerator map,HellSchoolScaleProfile profile,bool hitboxes)
        {
            if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                throw new InvalidOperationException("Unity graphics device required for proportion captures.");
            var preview=new PreviewRenderUtility();
            HellSchoolGeometry geometry=null;
            Figure figure=null;
            try
            {
                geometry=HellSchoolGeometry.CreateProportionPreview(map,profile);
                var pose=HellSchoolScalePose.Find(map);
                figure=new Figure(geometry.Root.transform,pose,profile,hitboxes);
                preview.AddSingleGO(geometry.Root);
                var camera=preview.camera;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color32(10,11,13,255);
                camera.nearClipPlane=.03f;
                camera.farClipPlane=70f;
                camera.aspect=16f/9f;
                camera.fieldOfView=Camera.HorizontalToVerticalFieldOfView(HellWorldScale.HorizontalFovDegrees,camera.aspect);
                camera.transform.SetPositionAndRotation(pose.Camera+Vector3.up*profile.EyeHeight,
                    Quaternion.Euler(0,pose.Yaw,0));
                preview.BeginStaticPreview(new Rect(0,0,960,540));
                preview.Render(true,false);
                return preview.EndStaticPreview();
            }
            finally
            {
                if (figure!=null) figure.Dispose();
                if (geometry!=null) geometry.Release();
                preview.Cleanup();
            }
        }

        private sealed class Figure : IDisposable
        {
            private readonly Transform parent;
            private readonly Vector3 facing;
            private readonly List<Mesh> meshes=new List<Mesh>();
            private readonly List<Material> materials=new List<Material>();
            private Texture2D frame;

            public Figure(Transform parent,HellSchoolScalePose pose,HellSchoolScaleProfile profile,bool hitboxes)
            {
                this.parent=parent;
                facing=-pose.Forward;
                try { Build(pose,profile,hitboxes); }
                catch { Dispose(); throw; }
            }

            private void Build(HellSchoolScalePose pose,HellSchoolScaleProfile profile,bool hitboxes)
            {
                // Read a local copy, never mutate the imported asset/readability settings.
                var atlas=new Texture2D(2,2,TextureFormat.RGBA32,false);
                Color[] pixels;
                try
                {
                    if (!ImageConversion.LoadImage(atlas,File.ReadAllBytes(BodyPath)))
                        throw new InvalidDataException("Could not decode StudentA.png");
                    pixels=atlas.GetPixels(0,atlas.height-124,124,124);
                }
                finally { UnityEngine.Object.DestroyImmediate(atlas); }
                frame=new Texture2D(124,124,TextureFormat.RGBA32,false)
                    { name="ScaleLab_Frame",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
                frame.SetPixels(pixels);
                frame.Apply();
                int bottom=124;
                for (int y=0; y<124; y++)
                    for (int x=0; x<124; x++)
                        if (pixels[y*124+x].a>=.5f) bottom=Math.Min(bottom,y);
                if (bottom==124) throw new InvalidDataException("Student idle frame is empty.");
                float footV=bottom/124f;
                float canvas=HellSchoolScaleProfile.StudentCanvas*profile.CharacterScale;
                Vector3 right=Vector3.Cross(Vector3.up,facing);
                var material=NewMaterial("ScaleLab_Sprite",Color.white);
                material.SetTexture("_BaseMap",frame);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex",frame);
                material.SetFloat("_AlphaClip",1);
                material.SetFloat("_Cutoff",.5f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue=(int)RenderQueue.AlphaTest;
                Quad(pose.Target+Vector3.up*profile.StudentCenter(footV),right,Vector3.up,canvas,canvas,material,true);

                if (!hitboxes) return;
                var red=NewMaterial("ScaleLab_OriginalHitboxes",new Color(1,.18f,.12f));
                BoxOutline(pose.Target+Vector3.up*.46f,new Vector3(.47f,.40f,.13f),red);
                BoxOutline(pose.Target+Vector3.up*.78f,new Vector3(.30f,.22f,.15f),red);
                var cyan=NewMaterial("ScaleLab_SourceAnchor",new Color(.2f,.9f,1));
                var source=profile.StudentSourcePoint(pose.Target,right,facing,80,50,footV);
                Ribbon(source,source+facing*.45f,.008f,cyan);
                Ribbon(source-right*.035f,source+right*.035f,.008f,cyan);
                // Fixed gameplay projectile-height reference, not an active projectile.
                var logical=pose.Target+Vector3.up*.5f+facing*.38f;
                Ribbon(logical,logical+facing*.45f,.006f,red);
            }

            private Material NewMaterial(string name,Color color)
            {
                var shader=Shader.Find("Universal Render Pipeline/Unlit");
                if (shader==null) throw new InvalidOperationException("URP Unlit shader required for scale lab.");
                var material=new Material(shader) { name=name };
                materials.Add(material);
                material.SetColor("_BaseColor",color);
                return material;
            }

            private void BoxOutline(Vector3 center,Vector3 size,Material material)
            {
                var points=new Vector3[8];
                for (int i=0; i<8; i++)
                    points[i]=center + Vector3.Cross(Vector3.up,facing)*((i&1)==0?-size.x*.5f:size.x*.5f)
                        + Vector3.up*((i&2)==0?-size.y*.5f:size.y*.5f)
                        + facing*((i&4)==0?-size.z*.5f:size.z*.5f);
                for (int i=0; i<8; i++)
                    foreach (int bit in new[] {1,2,4})
                        if ((i&bit)==0) Ribbon(points[i],points[i|bit],.004f,material);
            }

            private void Ribbon(Vector3 a,Vector3 b,float thickness,Material material)
            {
                var along=b-a;
                var across=Vector3.Cross(facing,along).normalized;
                if (across.sqrMagnitude<.1f) return;
                Quad((a+b)*.5f,along.normalized,across,along.magnitude,thickness,material,false);
            }

            private void Quad(Vector3 center,Vector3 right,Vector3 up,float width,float height,Material material,bool mirror)
            {
                var mesh=new Mesh { name="ScaleLab_Figure" };
                meshes.Add(mesh);
                var r=right*(width*.5f);
                var u=up*(height*.5f);
                mesh.vertices=new[] {center-r-u,center+r-u,center+r+u,center-r+u};
                mesh.uv=mirror?new[] {new Vector2(1,0),new Vector2(0,0),new Vector2(0,1),new Vector2(1,1)}:
                    new[] {new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
                mesh.triangles=new[] {0,1,2,0,2,3};
                mesh.RecalculateNormals();
                var go=new GameObject("ScaleLab_VisualOnly");
                go.transform.SetParent(parent,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }

            public void Dispose()
            {
                foreach (var mesh in meshes) UnityEngine.Object.DestroyImmediate(mesh);
                foreach (var material in materials) UnityEngine.Object.DestroyImmediate(material);
                if (frame!=null) UnityEngine.Object.DestroyImmediate(frame);
                meshes.Clear();
                materials.Clear();
                frame=null;
            }
        }
    }
}
