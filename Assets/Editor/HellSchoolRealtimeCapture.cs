using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    public static class HellSchoolRealtimeCapture
    {
        private static readonly Vector2Int[] Steps =
        {
            Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down
        };
        private static bool running;

        [MenuItem("Tools/Haunted School/Phase 5.3C Capture realtime roam")]
        private static void StartRoam() => StartJob(true);

        [MenuItem("Tools/Haunted School/Phase 5.3C Sample live performance (300 frames)")]
        private static void StartPerformance() => StartJob(false);

        private static void StartJob(bool roam)
        {
            if (running) return;
            var boot = UnityEngine.Object.FindFirstObjectByType<HellGameBootstrap>();
            var motor = UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
            if (!Application.isPlaying || EditorApplication.isPaused || motor?.View == null ||
                boot == null || !boot.HasRealtimeShadowRun || !HellGameFlow.IsPlaying ||
                HellTunePanel.IsOpen || boot.CurrentGeometry.ShadowPilot != null)
            {
                EditorUtility.DisplayDialog("School realtime shadows",
                    "Start a regular battle with BEGIN, close F3, end the shadow Pilot and resume PlayMode.", "OK");
                return;
            }
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Artifacts/SchoolRealtimeShadows",
                $"{boot.CurrentMap.Size}-{boot.CurrentSeed}-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}"));
            Directory.CreateDirectory(folder);
            boot.StartCoroutine(Run(boot, motor, folder, roam));
        }

        private static IEnumerator Run(HellGameBootstrap boot, HellPlayerMotor motor, string folder, bool roam)
        {
            var log = new StringBuilder();
            Application.LogCallback handler = (message, stackTrace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    log.AppendLine(message).AppendLine(stackTrace);
            };
            running = true;
            Application.logMessageReceived += handler;
            try
            {
                File.WriteAllText(Path.Combine(folder, "session.txt"),
                    $"Unity {Application.unityVersion} / {SystemInfo.operatingSystem} / {SystemInfo.graphicsDeviceType}\n" +
                    $"CPU {SystemInfo.processorType} / GPU {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsMemorySize} MB VRAM\n" +
                    $"Pipeline {GraphicsSettings.currentRenderPipeline?.name} / vSync {QualitySettings.vSyncCount} / target FPS {Application.targetFrameRate}\n" +
                    $"Seed {boot.CurrentSeed} / Size {boot.CurrentMap.Size} / Proportion {HellRuntimeProportions.Mode} / " +
                    $"Lighting {boot.CurrentGeometry.Lighting?.Profile} / Realtime {boot.RealtimeShadowMode}\n" +
                    $"GameView {Screen.width}×{Screen.height} / FOV {motor.View.fieldOfView:F3}\n");
                yield return roam ? Roam(boot, motor, folder) : Sample(boot, folder);
                if (log.Length > 0)
                    throw new InvalidOperationException("Unity logged errors during the test. See console.txt.");
                Debug.Log("School realtime evidence saved to " + folder);
            }
            finally
            {
                Application.logMessageReceived -= handler;
                if (log.Length > 0) File.WriteAllText(Path.Combine(folder, "console.txt"), log.ToString());
                running = false;
            }
        }

        private static IEnumerator Roam(HellGameBootstrap boot, HellPlayerMotor motor, string folder)
        {
            var geometry = boot.CurrentGeometry;
            var camera = motor.View;
            var oldPosition = motor.transform.position;
            var oldAngles = camera.transform.eulerAngles;
            var oldMode = boot.RealtimeShadowMode;
            float oldTimeScale = Time.timeScale;
            var route = FindRoute(boot.CurrentMap, geometry.Architecture.Plan.Lamps, oldPosition);
            if (route.Count < 5)
                throw new InvalidOperationException("No connected lamp-to-lamp route. Try size 50, seed 3256626108.");

            File.WriteAllLines(Path.Combine(folder, "route.txt"), route.Select((cell, index) => $"{index} {cell}"));
            var frames = new StringBuilder();
            float fov = camera.fieldOfView;
            int width = Screen.width, height = Screen.height;
            var wait = new WaitForEndOfFrame();
            try
            {
                Time.timeScale = 0;
                boot.SelectRealtimeShadows(HellSchoolShadowMode.Soft);
                for (int i = 0; i < route.Count; i++)
                {
                    RequireRun(boot, geometry);
                    var here = route[i];
                    var next = route[Math.Min(i + 1, route.Count - 1)];
                    var before = route[Math.Max(0, i - 1)];
                    Vector3 position = HellMapGenerator.CellCenter(here.x, here.y);
                    position.y = oldPosition.y;
                    Vector3 facing = i < route.Count - 1 ? new Vector3(next.x - here.x, 0, here.y - next.y) :
                        new Vector3(here.x - before.x, 0, before.y - here.y);
                    float yaw = Quaternion.LookRotation(facing).eulerAngles.y;
                    motor.RestoreProportionTestPose(position, yaw, -10);
                    bool compare = i == 0 || i == route.Count / 2 || i == route.Count - 1;
                    // Advance the production scheduler while keeping combat and the anomaly clock frozen.
                    int settleFrames = compare ? 43 : 8;
                    for (int frame = 0; frame < settleFrames; frame++)
                    {
                        RequireRun(boot, geometry);
                        geometry.TickRealtimeShadows(position, .1f, HellSchoolShadowMode.Soft, camera.transform.forward);
                        yield return null;
                    }
                    if (!compare)
                    {
                        yield return wait;
                        SaveFrame(folder, $"route-{i:D2}-SOFT");
                        frames.AppendLine($"route-{i:D2}-SOFT {cellPose()} {LampState(geometry.RealtimeShadows)}");
                        continue;
                    }

                    var eye = camera.transform.position;
                    var rotation = camera.transform.rotation;
                    foreach (var mode in new[] { HellSchoolShadowMode.Soft, HellSchoolShadowMode.Hard, HellSchoolShadowMode.Off })
                    {
                        boot.SelectRealtimeShadows(mode);
                        yield return null;
                        yield return wait;
                        RequireRun(boot, geometry);
                        if (camera.transform.position != eye || Quaternion.Angle(camera.transform.rotation, rotation) > .01f ||
                            camera.fieldOfView != fov || Screen.width != width || Screen.height != height)
                            throw new InvalidOperationException("GameView camera or resolution changed during comparison.");
                        VerifyShaders();
                        if (mode != HellSchoolShadowMode.Off && (geometry.RealtimeShadows?.ActiveCount ?? 0) == 0)
                            frames.AppendLine("No active fixture at this anchor; inspect the route and Console.");
                        string name = $"route-{i:D2}-{mode.ToString().ToUpperInvariant()}";
                        SaveFrame(folder, name);
                        frames.AppendLine($"{name} {cellPose()} {LampState(geometry.RealtimeShadows)}");
                    }
                    boot.SelectRealtimeShadows(HellSchoolShadowMode.Soft);

                    string cellPose() => $"cell {here} / eye {camera.transform.position:F4} / aim {camera.transform.eulerAngles:F3}";
                }
            }
            finally
            {
                Time.timeScale = oldTimeScale;
                if (boot != null && boot.CurrentGeometry == geometry)
                {
                    motor.RestoreProportionTestPose(oldPosition, oldAngles.y, -Mathf.DeltaAngle(0, oldAngles.x));
                    geometry.StopRealtimeShadows();
                    boot.SelectRealtimeShadows(oldMode);
                }
                File.WriteAllText(Path.Combine(folder, "frames.txt"), frames.ToString());
            }
        }

        private static List<Vector2Int> FindRoute(HellMapGenerator map, IReadOnlyList<HellSchoolLampSite> lamps, Vector3 position)
        {
            var route = new List<Vector2Int>();
            if (lamps.Count < 2) return route;
            var start = lamps.OrderBy(lamp => (lamp.Center - position).sqrMagnitude).First().Cell;
            var distance = new Dictionary<Vector2Int, int> { [start] = 0 };
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                int nextDistance = distance[cell] + 1;
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (map.IsWall(next.x, next.y) || distance.ContainsKey(next)) continue;
                    distance.Add(next, nextDistance);
                    previous.Add(next, cell);
                    queue.Enqueue(next);
                }
            }
            var finish = lamps.Where(lamp => distance.TryGetValue(lamp.Cell, out int steps) && steps >= 4)
                .OrderBy(lamp => Math.Abs(distance[lamp.Cell] - 14))
                .ThenBy(lamp => lamp.Cell.y).ThenBy(lamp => lamp.Cell.x)
                .Select(lamp => (Vector2Int?)lamp.Cell).FirstOrDefault();
            if (!finish.HasValue) return route;
            var end = finish.Value;
            while (end != start)
            {
                route.Add(end);
                end = previous[end];
            }
            route.Add(start);
            route.Reverse();
            return route;
        }

        private struct PerformanceFrame
        {
            public double Frame, Cpu, Gpu;
            public long Draws, Passes, Gc, Memory;
            public int Lights, Proxies, Enemies, Bosses, Projectiles, Beams;
        }

        private static IEnumerator Sample(HellGameBootstrap boot, string folder)
        {
            const int sampleCount = 300;
            var geometry = boot.CurrentGeometry;
            var mode = boot.RealtimeShadowMode;
            var wait = new WaitForEndOfFrame();
            var timing = new FrameTiming[1];
            var frames = new PerformanceFrame[sampleCount];
            var csv = new StringBuilder("frame,frame_ms,cpu_ms,gpu_ms,draws,set_pass,gc_bytes,memory_bytes,lights,proxies,enemies,bosses,projectiles,boss_beams\n");
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 1);
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            using var memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 1);
            for (int i = 0; i < 60; i++) yield return wait;

            for (int i = 0; i < sampleCount; i++)
            {
                FrameTimingManager.CaptureFrameTimings();
                yield return wait;
                RequireRun(boot, geometry);
                if (boot.RealtimeShadowMode != mode) throw new InvalidOperationException("Keep the realtime mode fixed while sampling.");
                bool valid = FrameTimingManager.GetLatestTimings(1, timing) > 0;
                var realtime = geometry.RealtimeShadows;
                frames[i] = new PerformanceFrame
                {
                    Frame = Time.unscaledDeltaTime * 1000,
                    Cpu = valid ? timing[0].cpuFrameTime : 0,
                    Gpu = valid ? timing[0].gpuFrameTime : 0,
                    Draws = ReadCounter(draws), Passes = ReadCounter(passes),
                    Gc = ReadCounter(gc), Memory = ReadCounter(memory),
                    Lights = realtime?.ActiveCount ?? 0, Proxies = realtime?.ActorProxyCount ?? 0,
                    Enemies = boot.CurrentEnemies, Bosses = boot.CurrentBosses,
                    Projectiles = boot.CurrentEnemyProjectiles, Beams = boot.CurrentBossBeams
                };
            }
            for (int i = 0; i < frames.Length; i++)
            {
                var frame = frames[i];
                csv.AppendFormat(CultureInfo.InvariantCulture, "{0},{1:F4},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13}\n",
                    i, frame.Frame, Timing(frame.Cpu), Timing(frame.Gpu),
                    Counter(frame.Draws), Counter(frame.Passes), Counter(frame.Gc), Counter(frame.Memory),
                    frame.Lights, frame.Proxies, frame.Enemies, frame.Bosses, frame.Projectiles, frame.Beams);
            }
            File.WriteAllText(Path.Combine(folder, "frames.csv"), csv.ToString());
            double avg = frames.Average(frame => frame.Frame);
            double low = frames.Select(frame => frame.Frame).OrderByDescending(ms => ms)
                .Take(Math.Max(1, sampleCount / 100)).Average();
            File.WriteAllText(Path.Combine(folder, "performance.txt"),
                FormattableString.Invariant($"Mean {avg:F3} ms / {1000 / avg:F2} FPS\n1% low {1000 / low:F2} FPS (mean of slowest 3 frames)\n") +
                "CPU/GPU timings are the latest readings supplied by Unity and can lag frame counters. NA means unavailable.\n" +
                "Rendering counters are for the whole frame. Use Frame Debugger and CPU/GPU Profiler for the Additional Lights Shadow atlas.");
        }

        private static string Timing(double ms) => ms > 0 ? ms.ToString("F4", CultureInfo.InvariantCulture) : "NA";
        private static long ReadCounter(ProfilerRecorder recorder) =>
            recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1;

        private static string Counter(long value) => value < 0 ? "NA" : value.ToString(CultureInfo.InvariantCulture);

        private static void RequireRun(HellGameBootstrap boot, HellSchoolGeometry geometry)
        {
            if (boot.CurrentGeometry != geometry || !boot.HasRealtimeShadowRun || !HellGameFlow.IsPlaying ||
                HellTunePanel.IsOpen || geometry.ShadowPilot != null)
                throw new InvalidOperationException("The run changed. Keep the GameView active and F3 closed until capture completes.");
        }

        private static void VerifyShaders()
        {
            foreach (string path in new[] { HellSchoolRealtimeShadowController.ReceiverResource,
                HellSchoolShadowPilot.CasterResource, "HellSchoolActorShadowCaster" })
            {
                var shader = Resources.Load<Shader>(path);
                if (shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader)) continue;
                string message = $"Missing or failed shader {path}";
                if (shader != null)
                    message += "\n" + string.Join("\n", ShaderUtil.GetShaderMessages(shader).Select(error => error.message));
                Debug.LogError(message);
                throw new InvalidOperationException(message);
            }
        }

        private static string LampState(HellSchoolRealtimeShadowController realtime)
        {
            var result = new StringBuilder();
            for (int slot = 0; slot < HellSchoolRealtimeShadowController.Budget; slot++)
                if (realtime != null && realtime.TryReadLamp(slot, out var cell, out float intensity))
                    result.Append($" slot {slot} cell {cell} power {intensity:F3};");
            return $"lights {realtime?.ActiveCount ?? 0}, proxies {realtime?.ActorProxyCount ?? 0}{result}";
        }

        private static void SaveFrame(string folder, string name)
        {
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG()); }
            finally { UnityEngine.Object.Destroy(image); }
        }
    }
}
