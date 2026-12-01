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
        public static void Capture() { BeginCapture(); }

        [MenuItem("Tools/Haunted School/Phase 5.3B Capture student / Bat")]
        public static void CaptureBat() { BeginCapture(HellStudentSpriteVisual.HeldWeapon.Bat); }

        [MenuItem("Tools/Haunted School/Phase 5.3B Capture student / Grimoire")]
        public static void CaptureBook() { BeginCapture(HellStudentSpriteVisual.HeldWeapon.Grimoire); }

        [MenuItem("Tools/Haunted School/Phase 5.3B Capture student / Fists")]
        public static void CaptureFists() { BeginCapture(HellStudentSpriteVisual.HeldWeapon.Fists); }

        [MenuItem("Tools/Haunted School/Phase 5.3B Capture student / Megaphone")]
        public static void CaptureMegaphone() { BeginCapture(HellStudentSpriteVisual.HeldWeapon.Megaphone); }

        static void BeginCapture(HellStudentSpriteVisual.HeldWeapon? weapon = null)
        {
            if (running) return;
            if (!Application.isPlaying || EditorApplication.isPaused)
            {
                ShowStatus("Press Play and make sure the Unity Editor Pause button is off.");
                return;
            }

            var boot = UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            if (boot == null || HellGameFlow.IsTitle)
            {
                ShowStatus("In SampleScene, start a battle with BEGIN. Then run this command again.");
                return;
            }
            if (boot.CurrentMap == null || boot.CurrentMap.IsTraining)
            {
                ShowStatus("Return to the title and start a regular battle with BEGIN. The training map has no wall shadow pilot.");
                return;
            }
            if (!HellGameFlow.IsPlaying)
            {
                ShowStatus("Resume the battle, or start a new one from the results screen.");
                return;
            }
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
            {
                ShowStatus("This capture requires the Windows Editor using Direct3D11. The current graphics API is " +
                    SystemInfo.graphicsDeviceType + ".");
                return;
            }
            var player = UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
            if (player == null || player.View == null || boot.CurrentGeometry?.Lighting == null)
            {
                ShowStatus("The current run has no FPS camera or school lighting field. Start a fresh battle in SampleScene.");
                return;
            }
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            boot.StartCoroutine(Capture(boot, player, weapon));
        }

        static void ShowStatus(string message)
        {
            EditorUtility.DisplayDialog("Wall shadow capture", message, "OK");
        }

        static IEnumerator Capture(HellGameBootstrap boot, HellPlayerMotor player, HellStudentSpriteVisual.HeldWeapon? weapon)
        {
            var geometry = boot.CurrentGeometry;
            var camera = player.View;
            var originalPosition = player.transform.position;
            var originalRotation = camera.transform.eulerAngles;
            var originalPilot = geometry.ShadowPilot;
            var originalMode = originalPilot?.Mode ?? HellSchoolShadowMode.Off;
            bool originalActorCasting = originalPilot?.ActorCastingEnabled ?? true;
            var lighting = geometry.Lighting;
            var originalProfile = lighting.Profile;
            var effects = geometry.Dynamic;
            float timeScale = Time.timeScale;
            bool originalPanelSuppression = HellTunePanel.SuppressForGameViewCapture;
            GameObject standIn = null;
            string directory = weapon.HasValue ? "../Artifacts/SchoolActorShadows" : "../Artifacts/SchoolShadowPilot";
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, directory,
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
                // Leave the panel logically open so pending settings and pause state survive.
                HellTunePanel.SuppressForGameViewCapture = true;
                Time.timeScale = 0;
                Directory.CreateDirectory(folder);
                lighting.Select(HellSchoolLightingProfile.C);
                var pilot = geometry.StartShadowPilot();
                pilot.SetActorCastingEnabled(weapon.HasValue);
                var plan = pilot.Plan;
                var eye = plan.Eye;
                var target = plan.Target;
                Vector3 actor = Vector3.zero, next = Vector3.zero, facing = Vector3.forward;
                HellStudentSpriteVisual preview = null;
                if (weapon.HasValue)
                {
                    if (!plan.TryActorView(boot.CurrentMap, out actor, out next, out eye, out target))
                        throw new InvalidOperationException("No clear actor capture view at this lamp. Use map size 50 and seed 3256626108.");
                    standIn = new GameObject("Shadow pilot stand-in");
                    standIn.transform.SetParent(geometry.Root.transform, false);
                    standIn.transform.position = actor;
                    var skin = standIn.AddComponent<HellStudentSkinTag>();
                    skin.Assign(weapon == HellStudentSpriteVisual.HeldWeapon.Fists ? "StudentD" : "StudentA");
                    preview = standIn.AddComponent<HellStudentSpriteVisual>();
                    if (!preview.Initialize(null, player.transform, weapon.Value))
                        throw new InvalidOperationException("This preview needs the imported PixelLab student and weapon textures.");
                    facing = plan.LightPosition - actor;
                    facing.y = 0;
                    preview.SetShadowPreviewPose(facing, 0, -1);
                }
                var playerPosition = eye - Vector3.up * HellRuntimeProportions.Profile.EyeHeight;
                var aim = Quaternion.LookRotation(target - eye).eulerAngles;
                player.RestoreProportionTestPose(playerPosition,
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
                if (preview != null)
                    report.AppendLine($"Stand-in {preview.SkinId} / {weapon} at {actor:F4} → {next:F4}. South attack atlas {preview.HasShadowPreviewAttack}.");
                int expectedLayers = weapon == HellStudentSpriteVisual.HeldWeapon.Fists ? 1 : 2;
                string[] shaders = weapon.HasValue
                    ? new[] { HellSchoolShadowPilot.ReceiverResource, HellSchoolShadowPilot.CasterResource,
                        "HellSchoolActorShadowCaster", "HellNightmareEnemy" }
                    : new[] { HellSchoolShadowPilot.ReceiverResource, HellSchoolShadowPilot.CasterResource };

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

                    CheckShaders(shaders, errors);
                    if (preview != null) report.AppendLine(mode + " " + ActorPose(geometry, mode == HellSchoolShadowMode.Off ? 0 : expectedLayers));

                    var image = ScreenCapture.CaptureScreenshotAsTexture();
                    try
                    {
                        File.WriteAllBytes(Path.Combine(folder, mode.ToString().ToUpperInvariant() + ".png"), image.EncodeToPNG());
                        report.AppendLine($"{mode} floor sample, lit {Luminance(image, camera, plan.LitFloor):F3}, shaded {Luminance(image, camera, plan.ShadedFloor):F3}");
                    }
                    finally { UnityEngine.Object.Destroy(image); }
                }
                if (preview != null)
                {
                    // Verify mode-switch reproducibility within the same PlayMode run.
                    // Capture a second HARD/SOFT pair before changing any actor casting flags.
                    foreach (var repeatMode in new[] { HellSchoolShadowMode.Hard, HellSchoolShadowMode.Soft })
                    {
                        pilot.Select(repeatMode);
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        CheckShaders(shaders, errors);
                        if (boot.CurrentGeometry != geometry || camera.transform.position != position ||
                            Quaternion.Angle(camera.transform.rotation, rotation) > .01f ||
                            camera.fieldOfView != fov || Screen.width != width || Screen.height != height ||
                            (effects?.Clock.Progress ?? 0) != anomalyProgress)
                            throw new InvalidOperationException("Repeat capture changed GameView pose or anomaly state.");
                        report.AppendLine(repeatMode + " repeat " + ActorPose(geometry, expectedLayers));
                        SaveFrame(folder, repeatMode.ToString().ToUpperInvariant() + "-REPEAT");
                    }

                    // Isolate Issue #2: actor occlusion versus the original wall caster.
                    // Keep the same camera, lamp, receiver and wall shadow proxies.
                    // Disable only the alpha actor proxies, then capture HARD and SOFT.
                    pilot.SetActorCastingEnabled(false);
                    foreach (var wallMode in new[] { HellSchoolShadowMode.Hard, HellSchoolShadowMode.Soft })
                    {
                        pilot.Select(wallMode);
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        CheckShaders(shaders, errors);
                        if (boot.CurrentGeometry != geometry || camera.transform.position != position ||
                            Quaternion.Angle(camera.transform.rotation, rotation) > .01f ||
                            camera.fieldOfView != fov || Screen.width != width || Screen.height != height ||
                            (effects?.Clock.Progress ?? 0) != anomalyProgress)
                            throw new InvalidOperationException("Wall-only diagnostic changed the GameView pose or anomaly state.");
                        report.AppendLine(wallMode + " wall-only " + ActorPose(geometry, 0));
                        SaveFrame(folder, wallMode.ToString().ToUpperInvariant() + "-WALL-ONLY");
                    }
                    pilot.SetActorCastingEnabled(true);
                    pilot.Select(HellSchoolShadowMode.Soft);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    ActorPose(geometry, expectedLayers);

                    var idlePose = ActorPose(geometry, expectedLayers);
                    // Keep world positions and animation fixed. Only yaw changes during this diagnostic.
                    foreach (int yaw in new[] { 90, 180 })
                    {
                        player.RestoreProportionTestPose(playerPosition, aim.y + yaw, -Mathf.DeltaAngle(0, aim.x));
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        var turnedPose = ActorPose(geometry, expectedLayers);
                        report.AppendLine($"Yaw +{yaw}° (fixed actor) {turnedPose}");
                        if (turnedPose != idlePose)
                            throw new InvalidOperationException("The live shadow proxy changed when only camera yaw changed.");
                    }
                    player.RestoreProportionTestPose(playerPosition, aim.y, -Mathf.DeltaAngle(0, aim.x));
                    foreach (var pose in new[] { ("WALK-2", 2, -1f), ("WALK-6", 6, -1f),
                        ("ATTACK-2", 0, .16f), ("ATTACK-5", 0, .52f) })
                    {
                        standIn.transform.position = pose.Item2 == 6 ? next : actor;
                        preview.SetShadowPreviewPose(facing, pose.Item2, pose.Item3);
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        CheckShaders(shaders, errors);
                        if (boot.CurrentGeometry != geometry || camera.transform.position != position ||
                            Quaternion.Angle(camera.transform.rotation, rotation) > .01f ||
                            camera.fieldOfView != fov || Screen.width != width || Screen.height != height)
                            throw new InvalidOperationException("GameView pose changed during actor frame capture.");
                        SaveFrame(folder, pose.Item1);
                        report.AppendLine(pose.Item1 + " " + ActorPose(geometry, expectedLayers));
                    }
                }
                File.WriteAllText(Path.Combine(folder, "pose.txt"), report.ToString());
                Debug.Log("Shadow pilot frames saved to " + folder);
            }
            finally
            {
                Application.logMessageReceived -= callback;
                if (standIn != null)
                {
                    standIn.SetActive(false);
                    UnityEngine.Object.Destroy(standIn);
                }
                HellTunePanel.SuppressForGameViewCapture = originalPanelSuppression;
                Time.timeScale = timeScale;
                running = false;
                if (boot != null && boot.CurrentGeometry == geometry)
                {
                    if (originalPilot == null) geometry.StopShadowPilot();
                    else if (geometry.ShadowPilot == originalPilot)
                    {
                        originalPilot.Select(originalMode);
                        originalPilot.SetActorCastingEnabled(originalActorCasting);
                    }
                    lighting.Select(originalProfile);
                    if (player != null)
                        player.RestoreProportionTestPose(originalPosition, originalRotation.y,
                            -Mathf.DeltaAngle(0, originalRotation.x));
                }
                if (errors.Length > 0 && Directory.Exists(folder))
                    File.WriteAllText(Path.Combine(folder, "console.txt"), errors.ToString());
            }
        }
        static void CheckShaders(string[] shaders, StringBuilder errors)
        {
            foreach (string resource in shaders)
            {
                var shader = Resources.Load<Shader>(resource);
                if (shader != null && !ShaderUtil.ShaderHasError(shader)) continue;
                errors.AppendLine($"Missing or failed shader: {resource}");
                if (shader != null)
                    foreach (var message in ShaderUtil.GetShaderMessages(shader)) errors.AppendLine(message.message);
                throw new InvalidOperationException("Shadow pilot shader error. Inspect the captured console log.");
            }
            if (errors.Length > 0)
                throw new InvalidOperationException("Console error during capture. Inspect the captured console log.");
        }

        static void SaveFrame(string folder, string name)
        {
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG()); }
            finally { UnityEngine.Object.Destroy(image); }
        }

        static string ActorPose(HellSchoolGeometry geometry, int expected)
        {
            var lines = new StringBuilder();
            var block = new MaterialPropertyBlock();
            int count = 0;
            foreach (var renderer in geometry.Root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled || !renderer.name.StartsWith("Actor alpha shadow / Shadow pilot stand-in / ", StringComparison.Ordinal))
                    continue;
                count++;
                renderer.GetPropertyBlock(block);
                var atlas = block.GetTexture("_Silhouette");
                lines.Append($" [{renderer.name}: {renderer.transform.position:F4} / {renderer.transform.rotation.eulerAngles:F3} / " +
                    $"{atlas?.name} / {block.GetVector("_SilhouetteUV"):F4}]");
            }
            if (count != expected)
                throw new InvalidOperationException($"Found {count} actor shadow proxies. Expected {expected} for this weapon and shadow mode.");
            return $"{count} proxies{lines}";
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
