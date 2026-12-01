using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TaninSokuJigoku
{
    public static class HellSchoolAnomalyCapture
    {
        static bool capturing;

        [MenuItem("Tools/Haunted School/Phase 5 capture normal and anomalous GameViews")]
        public static void Capture()
        {
            var boot=UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            var player=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
            if(!Application.isPlaying || boot==null || player==null || HellGameFlow.IsTitle ||
                HellTunePanel.IsOpen || boot.CurrentGeometry?.Decorations?.Institution==null)
                throw new InvalidOperationException("Start an ordered FPS run, close F3 and face an information point.");
            if(capturing) return;
            boot.StartCoroutine(Pair(boot,player.View));
        }

        static IEnumerator Pair(HellGameBootstrap boot,Camera camera)
        {
            capturing=true;
            var view=boot.CurrentGeometry.Decorations;
            bool initial=view.IsAnomalous;
            float rate=Time.timeScale;
            var position=camera.transform.position;
            var rotation=camera.transform.rotation;
            float fov=camera.fieldOfView;
            var endOfFrame=new WaitForEndOfFrame();
            string folder=Path.Combine(Application.dataPath,"../Artifacts/SchoolAnomalies/PlayMode",
                boot.CurrentSeed+"-"+HellRuntimeProportions.Mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
            try
            {
                Time.timeScale=0;
                Directory.CreateDirectory(folder);
                foreach(bool changed in new[]{false,true})
                {
                    if(!view.SetAnomalous(changed))throw new InvalidOperationException("Mode switch failed.");
                    yield return null;
                    yield return endOfFrame;
                    if(camera.transform.position!=position || Quaternion.Angle(camera.transform.rotation,rotation)>.01f ||
                        camera.fieldOfView!=fov || boot.CurrentGeometry.Decorations!=view)
                        throw new InvalidOperationException("Camera or map changed during capture.");
                    var shot=ScreenCapture.CaptureScreenshotAsTexture();
                    try {File.WriteAllBytes(Path.Combine(folder,changed?"anomalous.png":"normal.png"),shot.EncodeToPNG());}
                    finally {UnityEngine.Object.Destroy(shot);}
                }
                File.WriteAllText(Path.Combine(folder,"pose.txt"),"size="+boot.CurrentMap.Size+" position="+position.ToString("F5")+
                    " rotation="+rotation.eulerAngles.ToString("F4")+" verticalFov="+fov+" Unity="+Application.unityVersion);
                Debug.Log("Captured paired GameViews at "+folder);
            }
            finally
            {
                Time.timeScale=rate;capturing=false;
                if(view.Institution!=null)view.SetAnomalous(initial);
            }
        }
    }
}
