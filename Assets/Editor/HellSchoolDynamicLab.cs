using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TaninSokuJigoku
{
    public sealed class HellSchoolDynamicLab : EditorWindow
    {
        int siteIndex;
        float progress=.5f;
        float warmup=30,interval=90;
        static bool capturing;
        [MenuItem("Tools/Haunted School/Phase 5.1 dynamic lab")]
        public static void Open(){GetWindow<HellSchoolDynamicLab>("School dynamic lab");}
        void OnGUI()
        {
            var boot=UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            var view=boot?.CurrentGeometry?.Dynamic;
            if(!Application.isPlaying || view==null){GUILayout.Label("Start an Ordered, non-training FPS run.");return;}
            GUILayout.Label("Preview overrides natural safety gates. Freeze combat with F3 before inspecting.");
            warmup=EditorGUILayout.Slider("Initial warmup",warmup,20,35);
            interval=EditorGUILayout.Slider("Minimum interval",interval,75,120);
            if(GUILayout.Button("Apply preview timing / restart clock"))
                view.Configure(new HellSchoolDynamicSettings{Warmup=warmup,MinimumInterval=interval});
            siteIndex=EditorGUILayout.IntSlider("Site of each kind",siteIndex,0,2);
            foreach(HellSchoolDynamicKind kind in Enum.GetValues(typeof(HellSchoolDynamicKind)))
                if(GUILayout.Button("Force / Freeze "+kind)){
                    if(!view.Force(kind,siteIndex))Debug.LogWarning("No qualifying "+kind+" site at index "+siteIndex);
                }
            progress=EditorGUILayout.Slider("Event progress",progress,0,1);
            if(GUILayout.Button("Step / Freeze"))view.Preview(progress);
            if(GUILayout.Button("Restore baseline"))view.Reset();
            if(GUILayout.Button("Resume natural clock"))view.Resume();
            if(GUILayout.Button("Aim at selected site (moves player)"))Aim(view,boot);
            GUILayout.Label("Close F3 and keep Game view active during capture.");
            if(GUILayout.Button("Capture baseline / sequence / restored (same FPS pose)") && !capturing)
                boot.StartCoroutine(Capture(boot));
        }
        static void Aim(HellSchoolDynamicAnomalyView view,HellGameBootstrap boot)
        {
            var site=view.Clock.Current;if(site==null)return;
            var player=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
            if(player==null)return;
            Vector3 back=site.Kind==HellSchoolDynamicKind.Shadow?
                new Vector3(site.Right.z,0,-site.Right.x):Vector3.back;
            var position=site.Center+back*.95f;position.y=player.transform.position.y;
            int x=(int)Math.Floor(position.x),y=(int)Math.Floor(-position.z);
            if(boot.CurrentMap.IsWall(x,y)){Debug.LogWarning("Camera site obstructed. Position the player manually.");return;}
            var eye=position+Vector3.up*HellRuntimeProportions.Profile.EyeHeight;
            var direction=site.Center-eye;var angles=Quaternion.LookRotation(direction).eulerAngles;
            player.RestoreProportionTestPose(position,angles.y,-Mathf.DeltaAngle(0,angles.x));
        }
        static IEnumerator Capture(HellGameBootstrap boot)
        {
            if(HellTunePanel.IsOpen || HellGameFlow.IsTitle)throw new InvalidOperationException("Close F3 and enter Game view.");
            var view=boot.CurrentGeometry.Dynamic;var site=view.Clock.Current;
            if(site==null)throw new InvalidOperationException("Force and aim at a site first.");
            var camera=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>().View;
            var position=camera.transform.position;var rotation=camera.transform.rotation;float fov=camera.fieldOfView;
            float time=Time.timeScale;capturing=true;
            string folder=Path.Combine(Application.dataPath,"../Artifacts/SchoolDynamic/PlayMode",
                boot.CurrentSeed+"-"+site.Kind+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
            try{
                Time.timeScale=0;Directory.CreateDirectory(folder);
                for(int i=0;i<=10;i++){
                    float t=i/10f;view.Preview(t);
                    yield return null;yield return new WaitForEndOfFrame();
                    if(camera.transform.position!=position || Quaternion.Angle(camera.transform.rotation,rotation)>.01f ||
                        camera.fieldOfView!=fov || boot.CurrentGeometry.Dynamic!=view)throw new InvalidOperationException("Pose or map changed.");
                    var texture=ScreenCapture.CaptureScreenshotAsTexture();
                    try{File.WriteAllBytes(Path.Combine(folder,i.ToString("00")+".png"),texture.EncodeToPNG());}
                    finally{UnityEngine.Object.Destroy(texture);}
                }
                File.WriteAllText(Path.Combine(folder,"capture.txt"),"Unity="+Application.unityVersion+" Seed="+boot.CurrentSeed+
                    " size="+boot.CurrentMap.Size+" profile="+HellRuntimeProportions.Mode+" kind="+site.Kind+" zone="+site.ZoneId+
                    " cell="+site.Cell+" camera="+position+" rotation="+rotation.eulerAngles+" FOV="+fov+
                    "\n00=baseline 05=active 10=restored. Sequence samples 3.2 seconds at 0.32-second intervals.");
                Debug.Log("Captured actual FPS sequence at "+folder);
            }finally{Time.timeScale=time;view.Reset();capturing=false;}
        }
    }
}
