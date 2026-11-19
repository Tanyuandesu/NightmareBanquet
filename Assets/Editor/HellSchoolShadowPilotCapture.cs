using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    public static class HellSchoolShadowPilotCapture
    {
        static bool running;

        [MenuItem("Tools/Haunted School/Phase 5.3 Capture wall shadow pilot")]
        public static void Capture()
        {
            if (running) return;
            var boot = UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            if (!Application.isPlaying || boot == null || HellGameFlow.IsTitle || HellTunePanel.IsOpen)
                throw new InvalidOperationException("Enter a non-training game and close F3 before capturing.");
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
                throw new InvalidOperationException("The pilot acceptance capture requires the Windows Editor using Direct3D11.");
            var player = UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
            if (player == null) throw new InvalidOperationException("No live FPS camera.");
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            boot.StartCoroutine(Capture(boot, player));
        }

        static IEnumerator Capture(HellGameBootstrap boot, HellPlayerMotor player)
        {
            var geometry = boot.CurrentGeometry;
            var camera = player.View;
            var originalPosition = player.transform.position;
            var originalRotation = camera.transform.eulerAngles;
            var originalPilot = geometry.ShadowPilot;
            var originalMode = originalPilot?.Mode ?? HellSchoolShadowMode.Off;
            var lighting = geometry.Lighting;
            if (lighting == null) throw new InvalidOperationException("The school lighting field is unavailable.");
            var originalProfile = lighting.Profile;
            var effects = geometry.Dynamic;
            float timeScale = Time.timeScale;
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Artifacts/SchoolShadowPilot",
                $"{boot.CurrentMap.Size}-{boot.CurrentSeed}-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}"));
            var errors = new StringBuilder();
            Application.LogCallback callback = (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors.AppendLine(message).AppendLine(stack);
            };

            running = true;
            Application.logMessageReceived += callback;
            try
            {
                Time.timeScale = 0;
                Directory.CreateDirectory(folder);
                lighting.Select(HellSchoolLightingProfile.C);
                var pilot = geometry.StartShadowPilot();
                var plan = pilot.Plan;
                var aim = Quaternion.LookRotation(plan.Target - plan.Eye).eulerAngles;
                player.RestoreProportionTestPose(plan.Eye - Vector3.up * HellRuntimeProportions.Profile.EyeHeight,
                    aim.y, -Mathf.DeltaAngle(0, aim.x));

                yield return null;
                yield return new WaitForEndOfFrame();
                var position = camera.transform.position;
                var rotation = camera.transform.rotation;
                float fov = camera.fieldOfView;
                int width = Screen.width, height = Screen.height;
                var report = new StringBuilder()
                    .AppendLine($"Unity {Application.unityVersion} / {SystemInfo.graphicsDeviceType}")
                    .AppendLine($"Pipeline {GraphicsSettings.currentRenderPipeline?.name}")
                    .AppendLine($"Seed {boot.CurrentSeed} / {boot.CurrentMap.Size} / {HellRuntimeProportions.Mode} / Lighting C")
                    .AppendLine($"Pose {position:F5} / {rotation.eulerAngles:F4} / FOV {fov:F3} / {width}×{height}")
                    .AppendLine($"Lamp {plan.Lamp.Cell} at {plan.LightPosition:F3} / {pilot.ProxyQuads} proxy quads")
                    .AppendLine($"Floor probes {plan.LitFloor:F3} and {plan.ShadedFloor:F3}");
                float anomalyProgress = effects?.Clock.Progress ?? 0;
                foreach (var mode in new[] { HellSchoolShadowMode.Off, HellSchoolShadowMode.Hard, HellSchoolShadowMode.Soft })
                {
                    pilot.Select(mode);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    if (boot.CurrentGeometry != geometry || camera.transform.position != position ||
                        Quaternion.Angle(camera.transform.rotation, rotation) > .01f || camera.fieldOfView != fov ||
                        Screen.width != width || Screen.height != height ||
                        (effects?.Clock.Progress ?? 0) != anomalyProgress)
                        throw new InvalidOperationException("GameView pose, map, display size or anomaly state changed.");

                    foreach (string resource in new[] { HellSchoolShadowPilot.ReceiverResource, HellSchoolShadowPilot.CasterResource })
                    {
                        var shader = Resources.Load<Shader>(resource);
                        if (shader == null || ShaderUtil.ShaderHasError(shader))
                        {
                            if (shader != null)
                                foreach (var message in ShaderUtil.GetShaderMessages(shader))
                                    errors.AppendLine($"{resource}: {message.message}");
                            throw new InvalidOperationException("Shadow pilot shader error. Inspect the captured console log.");
                        }
                    }
                    if (errors.Length > 0)
                        throw new InvalidOperationException("Console error during capture. Inspect the captured console log.");

                    var image = ScreenCapture.CaptureScreenshotAsTexture();
                    try
                    {
                        File.WriteAllBytes(Path.Combine(folder, mode.ToString().ToUpperInvariant() + ".png"), image.EncodeToPNG());
                        report.AppendLine($"{mode} floor sample, lit {Luminance(image, camera, plan.LitFloor):F3}, shaded {Luminance(image, camera, plan.ShadedFloor):F3}");
                    }
                    finally { UnityEngine.Object.Destroy(image); }
                }
                File.WriteAllText(Path.Combine(folder, "pose.txt"), report.ToString());
                Debug.Log("Shadow pilot frames saved to " + folder + ". Inspect the wall shadow and soft edge before accepting Milestone A.");
            }
            finally
            {
                Application.logMessageReceived -= callback;
                Time.timeScale = timeScale;
                running = false;
                if (boot != null && boot.CurrentGeometry == geometry)
                {
                    if (originalPilot == null) geometry.StopShadowPilot();
                    else originalPilot.Select(originalMode);
                    lighting.Select(originalProfile);
                    if (player != null)
                        player.RestoreProportionTestPose(originalPosition, originalRotation.y,
                            -Mathf.DeltaAngle(0, originalRotation.x));
                }
                if (errors.Length > 0 && Directory.Exists(folder))
                    File.WriteAllText(Path.Combine(folder, "console.txt"), errors.ToString());
            }
        }
        static float Luminance(Texture2D image, Camera camera, Vector3 worldPosition)
        {
            var screen = camera.WorldToViewportPoint(worldPosition);
            int x = Mathf.RoundToInt(screen.x * (image.width - 1));
            int y = Mathf.RoundToInt(screen.y * (image.height - 1));
            if(screen.z <= 0 || x < 0 || y < 0 || x >= image.width || y >= image.height) return float.NaN;
            var color = image.GetPixel(x,y);
            return .2126f * color.r + .7152f * color.g + .0722f * color.b;
        }
    }
}
