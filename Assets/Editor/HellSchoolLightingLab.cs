using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TaninSokuJigoku
{
    public sealed class HellSchoolLightingLab : EditorWindow
    {
        static GameObject standin;
        static readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        static bool capturing;
        int lampIndex;
        [MenuItem("Tools/Haunted School/Phase 5.2 lighting lab")]
        public static void Open(){GetWindow<HellSchoolLightingLab>("School lighting");}
        void OnGUI()
        {
            var boot=UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            var lighting=boot?.CurrentGeometry?.Lighting;
            if(!Application.isPlaying || lighting==null){GUILayout.Label("Start an FPS run. Lighting shaders must be available.");return;}
            GUILayout.Label("LIGHTING "+lighting.Profile+" / proportions "+HellRuntimeProportions.Mode);
            foreach(HellSchoolLightingProfile p in Enum.GetValues(typeof(HellSchoolLightingProfile)))
                if(GUILayout.Button(p.ToString()))lighting.Select(p);
            lampIndex=EditorGUILayout.IntSlider("Lamp",lampIndex,0,Math.Max(0,boot.CurrentGeometry.Architecture.Plan.Lamps.Count-1));
            if(GUILayout.Button("Stage corridor and one visual-only student"))Stage(boot,lampIndex);
            if(GUILayout.Button("Move staged student 2 cells along corridor"))Move(boot,lampIndex);
            if(GUILayout.Button("Remove staged student"))Clear();
            GUILayout.Label("Capture freezes battle. Keep Game view active and mouse still.");
            if(GUILayout.Button("Capture four profiles at current FPS pose") && !capturing)boot.StartCoroutine(Capture(boot,false));
            if(GUILayout.Button("Capture E1 normal / dim / restored in B and C") && !capturing)boot.StartCoroutine(Capture(boot,true));
        }
        static void Stage(HellGameBootstrap boot,int index)
        {
            Clear();
            var lamp=boot.CurrentGeometry.Architecture.Plan.Lamps[index];
            var source=UnityEngine.Object.FindObjectsByType<HellStudentSpriteVisual>(FindObjectsSortMode.None)
                .FirstOrDefault(s=>s.GetComponentsInChildren<MeshRenderer>().Any(r=>r.name=="Student body" && r.enabled));
            if(source==null)throw new InvalidOperationException("Start a run with a PixelLab student before staging.");
            standin=new GameObject("LightingLab_VisualOnly_NoGameplay");
            standin.transform.SetParent(boot.CurrentGeometry.Root.transform,false);
            standin.transform.position=HellMapGenerator.CellCenter(lamp.Cell.x,lamp.Cell.y);
            var player=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
            var axis=lamp.AlongX?Vector3.right:Vector3.forward;
            var cameraPosition=standin.transform.position-axis*2;
            if((boot.CurrentMap.IsWall((int)Math.Floor(cameraPosition.x),(int)Math.Floor(-cameraPosition.z)) || !boot.CurrentGeometry.Lighting.Field.Visible(lamp.Cell,cameraPosition.x,-cameraPosition.z)))
                cameraPosition=standin.transform.position+axis*2;
            if((boot.CurrentMap.IsWall((int)Math.Floor(cameraPosition.x),(int)Math.Floor(-cameraPosition.z)) || !boot.CurrentGeometry.Lighting.Field.Visible(lamp.Cell,cameraPosition.x,-cameraPosition.z))){
                Clear();throw new InvalidOperationException("This lamp lacks a clear two-cell camera position. Select another lamp.");
            }
            standin.transform.rotation=Quaternion.LookRotation(cameraPosition-standin.transform.position);
            foreach(var renderer in source.GetComponentsInChildren<MeshRenderer>(true)){
                if(renderer.name!="Student body" && renderer.name!="Independent held weapon")continue;
                var filter=renderer.GetComponent<MeshFilter>();
                if(filter==null || filter.sharedMesh==null)continue;
                var clone=new GameObject(renderer.name);clone.transform.SetParent(standin.transform,false);
                var turn=standin.transform.rotation*Quaternion.Inverse(renderer.transform.parent.rotation);
                clone.transform.position=standin.transform.position+turn*(renderer.transform.position-source.transform.position);
                clone.transform.rotation=turn*renderer.transform.rotation;clone.transform.localScale=renderer.transform.lossyScale;
                var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);owned.Add(mesh);
                var material=new Material(renderer.sharedMaterial);owned.Add(material);
                var original=material.HasProperty("_BaseMap")?material.GetTexture("_BaseMap") as Texture2D:material.mainTexture as Texture2D;
                if(original!=null){
                    var atlas=UnityEngine.Object.Instantiate(original);owned.Add(atlas);
                    if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",atlas);
                    if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",atlas);
                }
                clone.AddComponent<MeshFilter>().sharedMesh=mesh;
                var target=clone.AddComponent<MeshRenderer>();target.sharedMaterial=material;target.enabled=renderer.enabled;
                target.sortingOrder=renderer.sortingOrder;
                HellSchoolActorLighting.Bind(target,standin.transform);
            }
            if(owned.Count==0){Clear();throw new InvalidOperationException("No student body mesh found.");}
            var direction=standin.transform.position-cameraPosition;
            float yaw=Quaternion.LookRotation(direction).eulerAngles.y;
            cameraPosition.y=player.transform.position.y;
            player.RestoreProportionTestPose(cameraPosition,yaw,0);
            boot.CurrentGeometry.Dynamic?.Reset();
            Debug.Log("Visual-only student staged beneath actual lamp "+lamp.Cell+". No AI, health, collider or weapon component was created.");
        }
        static void Move(HellGameBootstrap boot,int index)
        {
            if(standin==null)return;
            var lamp=boot.CurrentGeometry.Architecture.Plan.Lamps[index];
            var offset=(lamp.AlongX?Vector3.right:Vector3.forward)*2;
            var p=standin.transform.position+offset;
            if(!boot.CurrentMap.IsWall((int)Math.Floor(p.x),(int)Math.Floor(-p.z)))standin.transform.position=p;
        }
        static void Clear()
        {
            if(standin!=null)UnityEngine.Object.DestroyImmediate(standin);standin=null;
            foreach(var item in owned)if(item!=null)UnityEngine.Object.DestroyImmediate(item);
            owned.Clear();
        }
        void OnEnable(){EditorApplication.playModeStateChanged+=PlayState;EditorApplication.update+=CleanupStage;}
        void OnDisable(){EditorApplication.playModeStateChanged-=PlayState;EditorApplication.update-=CleanupStage;Clear();}
        static void CleanupStage(){if(standin==null && owned.Count>0)Clear();}
        static void PlayState(PlayModeStateChange state){if(state==PlayModeStateChange.ExitingPlayMode)Clear();}
        static IEnumerator Capture(HellGameBootstrap boot,bool dynamic)
        {
            if(HellTunePanel.IsOpen || HellGameFlow.IsTitle)throw new InvalidOperationException("Close F3 and enter the formal Game view.");
            var geometry=boot.CurrentGeometry;var lighting=geometry.Lighting;var effects=geometry.Dynamic;
            var camera=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>().View;
            var position=camera.transform.position;var rotation=camera.transform.rotation;float fov=camera.fieldOfView;
            int eventIndex=0;
            HellSchoolDynamicSite eventSite=null;
            if(dynamic){
                if(effects==null)throw new InvalidOperationException("No dynamic layer.");
                var choices=effects.Plan.Sites.Where(s=>s.Kind==HellSchoolDynamicKind.Hesitation).ToList();
                eventSite=effects.Clock.Current?.Kind==HellSchoolDynamicKind.Hesitation?effects.Clock.Current:
                    choices.OrderBy(s=>(s.Center-position).sqrMagnitude).FirstOrDefault();
                if(eventSite==null || (eventSite.Center-position).sqrMagnitude>144)
                    throw new InvalidOperationException("Aim near an E1 site using the Phase 5.1 lab before capturing.");
                eventIndex=choices.IndexOf(eventSite);
            }
            var saved=lighting.Profile;float time=Time.timeScale;
            bool dynamicEnabled=effects!=null && effects.Enabled;
            string folder=Path.Combine(Application.dataPath,"../Artifacts/SchoolLighting/PlayMode",
                boot.CurrentMap.Size+"-"+boot.CurrentSeed+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
            try{
                capturing=true;Time.timeScale=0;Directory.CreateDirectory(folder);effects?.SetEnabled(false);
                foreach(var p in dynamic?new[]{HellSchoolLightingProfile.B,HellSchoolLightingProfile.C}:
                    new[]{HellSchoolLightingProfile.Baseline,HellSchoolLightingProfile.A,HellSchoolLightingProfile.B,HellSchoolLightingProfile.C}){
                    lighting.Select(p);
                    if(dynamic && (effects==null || !effects.Force(HellSchoolDynamicKind.Hesitation,eventIndex)))
                        throw new InvalidOperationException("No E1 candidate in this map.");
                    int frames=dynamic?3:1;
                    for(int i=0;i<frames;i++){
                        if(dynamic)effects.Preview(i==0?0:i==1?.5f:1);
                        yield return null;yield return new WaitForEndOfFrame();
                        if(boot.CurrentGeometry!=geometry || camera.transform.position!=position ||
                            Quaternion.Angle(camera.transform.rotation,rotation)>.01f || camera.fieldOfView!=fov)
                            throw new InvalidOperationException("Map or FPS pose changed during capture.");
                        var shot=ScreenCapture.CaptureScreenshotAsTexture();
                        try{File.WriteAllBytes(Path.Combine(folder,p+"-"+i+".png"),shot.EncodeToPNG());}
                        finally{UnityEngine.Object.Destroy(shot);}
                    }
                }
                File.WriteAllText(Path.Combine(folder,"pose.txt"),"Unity="+Application.unityVersion+" Seed="+boot.CurrentSeed+
                    " size="+boot.CurrentMap.Size+" proportions="+HellRuntimeProportions.Mode+" position="+position.ToString("F5")+
                    " rotation="+rotation.eulerAngles.ToString("F4")+" verticalFOV="+fov+" pixels="+Screen.width+"x"+Screen.height+" E1="+(eventSite==null?"off":eventSite.Cell.ToString()));
                Debug.Log("Captured actual FPS lighting comparison at "+folder);
            }finally{
                effects?.Reset();effects?.SetEnabled(dynamicEnabled);lighting.Select(saved);
                Time.timeScale=time;capturing=false;
            }
        }
    }
}
