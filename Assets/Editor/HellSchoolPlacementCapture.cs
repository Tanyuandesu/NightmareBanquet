using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace TaninSokuJigoku
{
    // Captures the real running GameView, never a CPU or isolated preview camera.
    public static class HellSchoolPlacementCapture
    {
        [MenuItem("Tools/Haunted School/Phase 4 capture current PlayMode GameView")]
        public static void Capture()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Start an actual run first.");
            var boot=UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            var player=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
            if(boot==null||player==null||HellGameFlow.IsTitle)throw new InvalidOperationException("A running FPS session is required.");
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolPlacement/UnityPlayMode"));Directory.CreateDirectory(folder);
            string name=boot.CurrentMap.Size+"-"+boot.CurrentSeed+"-"+HellRuntimeProportions.Mode+"-"+HellSchoolDecorations.Mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
            string path=Path.Combine(folder,name);
            var camera=player.View;
            File.WriteAllText(path+".json",JsonUtility.ToJson(new PoseRecord{seed=boot.CurrentSeed,size=boot.CurrentMap.Size,profile=HellRuntimeProportions.Mode.ToString(),decorations=HellSchoolDecorations.Mode.ToString(),position=player.transform.position,rotation=camera.transform.eulerAngles,verticalFov=camera.fieldOfView,unity=Application.unityVersion},true));
            ScreenCapture.CaptureScreenshot(path+".png");Debug.Log("Queued actual PlayMode GameView capture: "+path);
        }
        private static List<HellSchoolPlacedProp> targets;
        private static HellPlayerMotor actor;
        private static HellGameBootstrap session;
        private static HellSchoolDecorationMode savedMode;
        private static Vector3 savedPosition;
        private static float savedYaw,savedPitch,savedTime;
        private static int index,frame;private static bool positioned;
        [MenuItem("Tools/Haunted School/Phase 4.1 capture paired legacy-ordered GameViews (resets battle)")]
        public static void Batch()
        {
            if(targets!=null)throw new InvalidOperationException("Capture is already running.");
            var boot=UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            actor=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
            if(!Application.isPlaying||boot==null||actor==null||HellGameFlow.IsTitle||boot.CurrentGeometry.Decorations==null)throw new InvalidOperationException("Start a wall-only FPS run before capturing.");
            session=boot;
            var ordered=HellSchoolPropPlacementPlanner.Build(boot.CurrentMap,HellSchoolSpatialAnalyzer.Analyze(boot.CurrentMap),boot.CurrentGeometry.Architecture.Plan);
            var legacy=HellSchoolPropPlacementPlanner.Build(boot.CurrentMap,HellSchoolSpatialAnalyzer.Analyze(boot.CurrentMap),boot.CurrentGeometry.Architecture.Plan,new HellSchoolPlacementSettings{UseLegacy=true});
            var choices=new List<HellSchoolPlacedProp>();
            var candidates=new List<HellSchoolPlacedProp>();candidates.AddRange(ordered.Items);candidates.AddRange(legacy.Items);
            foreach(var p in candidates){
                var direction=new Vector3(p.Normal.x,0,-p.Normal.y);var eye=p.Position-direction*2.2f;
                if(boot.CurrentMap.IsWall((int)Math.Floor(eye.x),(int)Math.Floor(-eye.z))||boot.CurrentMap.WallRayDistance(eye,direction,2.3f)<2.1f)continue;
                if(choices.Exists(q=>q.Cell.x==p.Cell.x&&q.Cell.y==p.Cell.y&&q.Yaw==p.Yaw))continue;
                choices.Add(p);if(choices.Count==6)break;
            }
            if(choices.Count<6)throw new InvalidOperationException("Not enough visible camera sites. Use the individual capture menu.");
            savedPosition=actor.transform.position;savedYaw=actor.transform.eulerAngles.y;savedPitch=-Mathf.DeltaAngle(0,actor.View.transform.localEulerAngles.x);
            savedMode=HellSchoolDecorations.Mode;savedTime=Time.timeScale;Time.timeScale=0;targets=choices;index=0;positioned=false;frame=Time.frameCount;
            EditorApplication.update+=Tick;
        }
        private static void Tick()
        {
            try{
                if(!Application.isPlaying||actor==null){Finish();return;}
                int elapsed=Time.frameCount-frame;
                if(elapsed<2)return;
                if(!positioned){positioned=true;
                    HellSchoolDecorations.Mode=index%2==0?HellSchoolDecorationMode.LegacyWallOnly:HellSchoolDecorationMode.OrderedWallOnly;
                    session.ApplyProportionTest(HellRuntimeProportions.Mode);
                    actor=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();Time.timeScale=0;
                    var p=targets[index/2];var direction=new Vector3(p.Normal.x,0,-p.Normal.y);
                    var position=p.Position-direction*2.2f;position.y=savedPosition.y;
                    actor.RestoreProportionTestPose(position,p.Yaw,0);frame=Time.frameCount;return;
                }
                if(elapsed<6)return;
                Capture();index++;
                if(index==targets.Count*2){EditorApplication.update-=Tick;frame=Time.frameCount;EditorApplication.update+=FinishAfterFrame;return;}
                positioned=false;frame=Time.frameCount;
            }catch(Exception e){Debug.LogError(e);Finish();}
        }
        private static void FinishAfterFrame(){if(Time.frameCount-frame<3&&Application.isPlaying)return;EditorApplication.update-=FinishAfterFrame;Finish();}
        private static void Finish()
        {
            EditorApplication.update-=Tick;
            if(session!=null&&Application.isPlaying){HellSchoolDecorations.Mode=savedMode;session.ApplyProportionTest(HellRuntimeProportions.Mode);actor=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();}
            if(actor!=null&&Application.isPlaying)actor.RestoreProportionTestPose(savedPosition,savedYaw,savedPitch);
            Time.timeScale=savedTime;targets=null;
        }
        [Serializable]private sealed class PoseRecord
        {public uint seed;public int size;public string profile,decorations,unity;public Vector3 position,rotation;public float verticalFov;}
    }
}
