using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TaninSokuJigoku
{
    public enum HellSchoolShadowMode { Off, Hard, Soft }

    // Milestone A. One real lamp, fixed in the world. The original school stays active
    // until the complete preview has been built, and is restored on teardown.
    public sealed class HellSchoolShadowPilot : IDisposable
    {
        internal static HellSchoolShadowPilot Active { get; private set; }
        internal HellSchoolActorShadowCaster ActorShadows =>
            Mode == HellSchoolShadowMode.Off || !ActorCastingEnabled ? null : actorShadows;
        public bool ActorCastingEnabled { get; private set; } = true;
        private HellSchoolActorShadowCaster actorShadows;
        private bool triedActorShader;

        public const string ReceiverResource = "HellSchoolShadowPilotReceiver";
        public const string CasterResource = "HellSchoolShadowPilotCaster";
        public HellSchoolShadowPilotPlan Plan { get; }
        public HellSchoolShadowMode Mode { get; private set; }
        public int ProxyQuads { get; private set; }

        private readonly HellSchoolArchitecture architecture;
        private GameObject root;
        private Mesh proxyMesh;
        private Material proxyMaterial;
        private Light lamp;
        private bool receiversInstalled;

        private HellSchoolShadowPilot(HellSchoolArchitecture architecture, HellSchoolShadowPilotPlan plan)
        {
            this.architecture = architecture;
            Plan = plan;
        }

        public static HellSchoolShadowPilot Create(HellMapGenerator map, HellSchoolArchitecture architecture, Transform parent)
        {
            if (!Application.isPlaying || map.IsTraining)
                throw new InvalidOperationException("Start a non-training PlayMode run.");
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null || pipeline.additionalLightsRenderingMode != LightRenderingMode.PerPixel ||
                !pipeline.supportsAdditionalLightShadows || !pipeline.supportsSoftShadows)
                throw new InvalidOperationException("Select the PC URP asset with per-pixel additional lights and soft shadows.");

            var receiver = Resources.Load<Shader>(ReceiverResource);
            var caster = Resources.Load<Shader>(CasterResource);
            if (receiver == null || caster == null || !receiver.isSupported || !caster.isSupported)
                throw new InvalidOperationException("The shadow pilot shaders are missing or unsupported.");

            var plan = HellSchoolShadowPilotPlan.Find(map, architecture.Plan);
            if (plan == null)
                throw new InvalidOperationException("No fixed school lamp has a suitable wall corner on this seed.");

            var pilot = new HellSchoolShadowPilot(architecture, plan);
            try
            {
                pilot.Build(map, parent, caster);
                architecture.SetPilotReceiver(receiver);
                pilot.receiversInstalled = true;
                pilot.Select(HellSchoolShadowMode.Off);
                pilot.root.SetActive(true);
                Active = pilot;
                return pilot;
            }
            catch { pilot.Dispose(); throw; }
        }

        private void Build(HellMapGenerator map, Transform parent, Shader caster)
        {
            root = new GameObject("School shadow pilot");
            root.SetActive(false);
            root.transform.SetParent(parent, false);

            var lightObject = new GameObject("School fixture realtime point light");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.position = Plan.LightPosition;
            lamp = lightObject.AddComponent<Light>();
            lamp.type = LightType.Point;
#if UNITY_EDITOR
            lamp.lightmapBakeType = LightmapBakeType.Realtime;
#endif
            lamp.range = HellSchoolShadowPilotPlan.Range;
            lamp.intensity = 2.4f;
            lamp.color = new Color(.98f, 1, .94f);
            lamp.shadowStrength = .92f;
            lamp.shadowNearPlane = .07f;
            lamp.shadowBias = .025f;
            lamp.shadowNormalBias = .12f;
            var lightData = lamp.GetUniversalAdditionalLightData();
            lightData.usePipelineSettings = false;

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            float cell = HellWorldScale.Cell;
            var center = Plan.Lamp.Cell;
            int radius = (int)Math.Ceiling(lamp.range / cell) + 1;
            float wallHeight = architecture.Plan.ScaleProfile.WallHeight;
            var normals = new[] { new Vector2Int(1,0), new Vector2Int(-1,0), new Vector2Int(0,1), new Vector2Int(0,-1) };
            for (int y = Math.Max(0, center.y - radius); y <= Math.Min(map.Size - 1, center.y + radius); y++)
            for (int x = Math.Max(0, center.x - radius); x <= Math.Min(map.Size - 1, center.x + radius); x++)
            {
                if (!map.IsWall(x,y)) continue;
                foreach (var side in normals)
                {
                    if (map.IsWall(x + side.x, y + side.y)) continue;
                    var normal = new Vector3(side.x,0,-side.y);
                    var along = Vector3.Cross(Vector3.up, normal) * (cell * .5f);
                    var edge = HellMapGenerator.CellCenter(x,y) + normal * (cell * .5f);
                    var top = Vector3.up * wallHeight;
                    Quad(vertices, triangles, edge-along, edge+along, edge+along+top, edge-along+top);
                }
            }
            foreach (var surface in architecture.Plan.Surfaces)
            {
                if (surface.Kind != HellSchoolSurfaceKind.DoorFrame ||
                    Math.Abs(surface.AnchorX - center.x) > radius ||
                    Math.Abs(surface.AnchorY - center.y) > radius) continue;
                Quad(vertices, triangles, surface.A, surface.B, surface.C, surface.D);
            }

            ProxyQuads = vertices.Count / 4;
            proxyMesh = new Mesh { name = "Local grid and doorframe shadow casters" };
            proxyMesh.SetVertices(vertices);
            proxyMesh.SetTriangles(triangles,0);
            proxyMesh.RecalculateNormals();
            proxyMesh.RecalculateBounds();
            proxyMaterial = new Material(caster) { name = "School shadow-only caster" };
            if (proxyMaterial.FindPass("ShadowCaster") < 0)
                throw new InvalidOperationException("The school caster is missing its ShadowCaster pass.");
            var proxy = new GameObject("Local school casters");
            proxy.transform.SetParent(root.transform,false);
            proxy.AddComponent<MeshFilter>().sharedMesh = proxyMesh;
            var renderer = proxy.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = proxyMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            renderer.receiveShadows = false;
        }

        static void Quad(List<Vector3> vertices, List<int> indices, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            indices.Add(n); indices.Add(n+1); indices.Add(n+2);
            indices.Add(n); indices.Add(n+2); indices.Add(n+3);
        }

        public void Select(HellSchoolShadowMode mode)
        {
            if(lamp == null) throw new ObjectDisposedException(nameof(HellSchoolShadowPilot));
            lamp.shadows = mode == HellSchoolShadowMode.Soft ? LightShadows.Soft :
                           mode == HellSchoolShadowMode.Hard ? LightShadows.Hard : LightShadows.None;
            Mode = mode;
            UpdateActorCasters();
        }

        public void SetActorCastingEnabled(bool enabled)
        {
            ActorCastingEnabled = enabled;
            UpdateActorCasters();
        }

        private void UpdateActorCasters()
        {
            if (Mode == HellSchoolShadowMode.Off || !ActorCastingEnabled) actorShadows?.Clear();
            else if (!triedActorShader) AddActorCasters();
        }

        private void AddActorCasters()
        {
            triedActorShader = true;
            var shader = Resources.Load<Shader>(HellSchoolActorShadowCaster.ShaderResource);
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("Actor shadow shader unavailable. The wall shadow pilot is still active.");
                return;
            }
            try
            {
                actorShadows = root.AddComponent<HellSchoolActorShadowCaster>();
                actorShadows.Initialize(lamp, shader);
            }
            catch (Exception error)
            {
                actorShadows?.Release();
                Release(actorShadows);
                actorShadows = null;
                Debug.LogWarning("Actor shadow setup failed: " + error.Message);
            }
        }

        public void Dispose()
        {
            if (Active == this) Active = null;
            actorShadows?.Release();
            actorShadows = null;
            if (root != null) root.SetActive(false);
            if (receiversInstalled)
            {
                architecture.SetPilotReceiver(null);
                receiversInstalled = false;
            }
            Release(root); Release(proxyMesh); Release(proxyMaterial);
            root = null; proxyMesh = null; proxyMaterial = null; lamp = null;
        }

        static void Release(UnityEngine.Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(resource);
            else UnityEngine.Object.DestroyImmediate(resource);
        }
    }
}
