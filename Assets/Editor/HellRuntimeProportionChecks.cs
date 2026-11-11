using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TaninSokuJigoku
{
    public static class HellRuntimeProportionChecks
    {
        [MenuItem("Tools/Haunted School/Validate active PlayMode proportions")]
        public static void ValidateActive()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter PlayMode and start a run first.");
            var bootstrap=UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            var motor=UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
            if (bootstrap==null || motor==null || bootstrap.CurrentGeometry==null)
                throw new InvalidOperationException("Live school/player missing.");
            var profile=HellRuntimeProportions.Profile;
            Require(Mathf.Abs(motor.View.transform.localPosition.y-profile.EyeHeight)<.00001,"Camera/shot origin");
            Require(bootstrap.CurrentGeometry.Architecture.Plan.ScaleProfile==profile,"Live architecture profile");
            foreach (var box in bootstrap.CurrentGeometry.Root.GetComponentsInChildren<BoxCollider>())
            {
                if (box.gameObject.name=="Wall")
                    Require(Mathf.Abs(box.transform.localScale.y-profile.WallHeight)<.00001,"Wall collider height");
            }
            Physics.SyncTransforms();
            var anchors=UnityEngine.Object.FindObjectsByType<HellEnemyScaleAnchor>(FindObjectsSortMode.None);
            Require(anchors.Length>0,"No live actors to inspect; wait for spawns or enter training.");
            int boxes=0;
            foreach (var anchor in anchors)
            {
                Require(anchor.transform.localScale==Vector3.one,"Actor root scaled");
                Require(anchor.DamageBoxesMatch(),"Damage-box mapping");
                if (HellRuntimeProportions.AdjustActors)
                    Require(Mathf.Abs(anchor.Height(anchor.Foot)-HellSchoolScaleProfile.FootHeight)<.00001,"Actor ground anchor");
                foreach (var hitbox in anchor.GetComponentsInChildren<HellHitbox>())
                {
                    var collider=hitbox.GetComponent<Collider>();
                    if (collider==null || !collider.enabled) continue;
                    var center=collider.bounds.center;
                    Require(collider.Raycast(new Ray(center+Vector3.forward*2,Vector3.back),out var hit,4),
                        "Direct geometric head/body ray");
                    boxes++;
                }
            }
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolRuntimeProportions"));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,"validation-"+HellRuntimeProportions.Mode+".txt"),
                "Unity "+Application.unityVersion+"\nSeed "+bootstrap.CurrentSeed+
                "\nMode "+HellRuntimeProportions.Mode+"\nEye "+profile.EyeHeight+
                "\nWalls "+profile.WallHeight+"\nActors "+anchors.Length+"\nChecked damage boxes "+boxes+
                "\nCamera, wall heights, actor root, vertical mapping and direct collider rays passed.\n"+
                "This check does not apply damage or advance the simulation.");
            Debug.Log("Live proportion checks passed for "+HellRuntimeProportions.Mode+", damage boxes="+boxes);
        }

        [MenuItem("Tools/Haunted School/Capture active PlayMode proportions")]
        public static void CaptureActive()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter the actual FPS PlayMode first.");
            var bootstrap=UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            if (bootstrap==null) throw new InvalidOperationException("No live school.");
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolRuntimeProportions"));
            Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,bootstrap.CurrentSeed+"-"+HellRuntimeProportions.Mode+".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("Queued actual Game view capture for the next rendered frame: "+path);
        }

        private static void Require(bool passed,string message)
        {
            if (!passed) throw new InvalidOperationException(message);
        }
    }
}
