using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TaninSokuJigoku
{
    /// <summary>Owns the formal run's realtime fixtures and the shared school receiver.</summary>
    public sealed class HellSchoolRealtimeShadowController : IDisposable
    {
        public const string ReceiverResource = "HellSchoolRealtimeShadowReceiver";
        public const int Budget = 2;
        private const uint DirectLightLayer = 2u;
        private const float SelectionInterval = .25f;
        private const float Dwell = .65f;
        private const float FadeTime = .42f;
        // Stronger than the prior C mode (1.35), approaching the visibly validated single-lamp pilot (2.4).
        // Receiver clamps overlapping lights to preserve C Dramatic without clipping.
        private const float LampPower = 2.0f;

        internal static HellSchoolRealtimeShadowController Active { get; private set; }
        public int ActiveCount { get; private set; }
        public int ActorProxyCount
        {
            get
            {
                int count = 0;
                foreach (var slot in slots) if (slot != null && slot.Casters != null) count += slot.Casters.ProxyCount;
                return count;
            }
        }

        private readonly HellMapGenerator map;
        private readonly HellSchoolArchitecture architecture;
        private readonly HellSchoolRealtimeLampSelection selection;
        private readonly Slot[] slots = new Slot[Budget];
        private readonly List<Vector3> vertices = new List<Vector3>(1024);
        private readonly List<int> indices = new List<int>(1536);
        private readonly List<HellSchoolSurface> frames = new List<HellSchoolSurface>();
        private Shader receiver;
        private GameObject root;
        private Material wallMaterial;
        private bool receiverInstalled;
        private float countdown;

        private sealed class Slot
        {
            public Light Lamp;
            public Mesh Walls;
            public HellSchoolActorShadowCaster Casters;
            public int Current = -1, Desired = -1;
            public float Weight, Resident;
        }

        private static readonly Vector2Int[] WallSides =
        {
            new Vector2Int(1,0), new Vector2Int(-1,0), new Vector2Int(0,1), new Vector2Int(0,-1)
        };

        internal HellSchoolRealtimeShadowController(HellMapGenerator map, HellSchoolArchitecture architecture, Transform parent)
        {
            this.map = map;
            this.architecture = architecture;
            selection = new HellSchoolRealtimeLampSelection(map, architecture.Plan.Lamps);

            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null || pipeline.additionalLightsRenderingMode != LightRenderingMode.PerPixel ||
                !pipeline.supportsAdditionalLightShadows || !pipeline.supportsSoftShadows || !pipeline.useRenderingLayers)
                throw new InvalidOperationException("Realtime school shadows require PC URP per-pixel lights, soft shadows and Rendering Layers.");

            receiver = Load(ReceiverResource);
            var wallShader = Load(HellSchoolShadowPilot.CasterResource);
            var actorShader = Load(HellSchoolActorShadowCaster.ShaderResource);
            try
            {
                root = new GameObject("School realtime shadows");
                root.SetActive(false);
                root.transform.SetParent(parent, false);
                wallMaterial = new Material(wallShader) { name = "School realtime wall shadow" };
                if (wallMaterial.FindPass("ShadowCaster") < 0)
                    throw new InvalidOperationException("Realtime school wall ShadowCaster pass is missing.");
                foreach (var surface in architecture.Plan.Surfaces)
                    if (surface.Kind == HellSchoolSurfaceKind.DoorFrame) frames.Add(surface);
                for (int index = 0; index < slots.Length; index++)
                    BuildSlot(index, actorShader);
            }
            catch { Dispose(); throw; }
        }

        private static Shader Load(string name)
        {
            var shader = Resources.Load<Shader>(name);
            if (shader == null || !shader.isSupported)
                throw new InvalidOperationException("Missing or unsupported shader " + name + ".");
            return shader;
        }

        private void BuildSlot(int index, Shader actorShader)
        {
            uint shadowLayer = 1u << (index + 2);
            var obj = new GameObject("Realtime school lamp " + (index + 1));
            obj.transform.SetParent(root.transform, false);
            var slot = new Slot();
            slots[index] = slot;
            slot.Lamp = obj.AddComponent<Light>();
            slot.Lamp.enabled = false;
            slot.Lamp.type = LightType.Point;
#if UNITY_EDITOR
            slot.Lamp.lightmapBakeType = LightmapBakeType.Realtime;
#endif
            slot.Lamp.range = HellSchoolShadowPilotPlan.Range;
            slot.Lamp.color = new Color(.98f, 1, .94f);
            slot.Lamp.shadowStrength = .92f;
            slot.Lamp.shadowNearPlane = .07f;
            slot.Lamp.shadowBias = .025f;
            slot.Lamp.shadowNormalBias = .12f;
            var data = slot.Lamp.GetUniversalAdditionalLightData();
            data.usePipelineSettings = false;
            data.renderingLayers = DirectLightLayer;
            data.customShadowLayers = true;
            data.shadowRenderingLayers = shadowLayer;

            // Casters stay in world space even when a dark lamp slot is reassigned.
            var casters = new GameObject("Realtime shadow casters " + (index + 1));
            casters.transform.SetParent(root.transform, false);
            slot.Casters = casters.AddComponent<HellSchoolActorShadowCaster>();
            slot.Casters.Initialize(slot.Lamp, actorShader, shadowLayer);
            var walls = new GameObject("Realtime wall shadow " + (index + 1));
            walls.transform.SetParent(casters.transform, false);
            slot.Walls = new Mesh { name = "Pooled local school wall casters" };
            walls.AddComponent<MeshFilter>().sharedMesh = slot.Walls;
            var wallRenderer = walls.AddComponent<MeshRenderer>();
            wallRenderer.sharedMaterial = wallMaterial;
            wallRenderer.renderingLayerMask = shadowLayer;
            wallRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            wallRenderer.receiveShadows = false;
        }

        internal void Tick(Vector3 position, float dt, HellSchoolShadowMode mode, HellSchoolDynamicAnomalyView anomaly, Vector3 viewForward = default(Vector3))
        {
            if (mode == HellSchoolShadowMode.Off)
            {
                Suspend();
                return;
            }
            if (!receiverInstalled)
            {
                architecture.SetPilotReceiver(receiver, DirectLightLayer);
                receiverInstalled = true;
                root.SetActive(true);
                Active = this;
                countdown = 0;
            }

            countdown -= dt;
            if (countdown <= 0)
            {
                SelectFixtures(position, viewForward);
                countdown = SelectionInterval;
            }

            var clock = anomaly?.Clock;
            ActiveCount = 0;
            foreach (var slot in slots)
            {
                slot.Resident += dt;
                if (slot.Current != slot.Desired)
                {
                    slot.Weight = Math.Max(0, slot.Weight - dt / FadeTime);
                    if (slot.Weight == 0)
                    {
                        slot.Lamp.enabled = false;
                        slot.Casters.Clear();
                        slot.Current = slot.Desired;
                        slot.Resident = 0;
                        if (slot.Current >= 0)
                        {
                            var fixture = architecture.Plan.Lamps[slot.Current];
                            slot.Lamp.transform.position = fixture.Center - Vector3.up * .065f;
                            BuildWalls(slot.Walls, fixture.Cell);
                        }
                    }
                }
                else if (slot.Current >= 0)
                {
                    slot.Weight = Math.Min(1, slot.Weight + dt / FadeTime);
                }

                if (slot.Current < 0 || slot.Weight <= 0)
                {
                    slot.Lamp.enabled = false;
                    continue;
                }
                slot.Lamp.shadows = mode == HellSchoolShadowMode.Hard ? LightShadows.Hard : LightShadows.Soft;
                float factor = 1f;
                if (clock?.Current != null && clock.Current.Kind == HellSchoolDynamicKind.Hesitation &&
                    clock.Current.Cell.Equals(architecture.Plan.Lamps[slot.Current].Cell))
                    factor -= HellSchoolLighting.HesitationDim * clock.Strength;
                slot.Lamp.intensity = LampPower * slot.Weight * factor;
                slot.Lamp.enabled = true;
                ActiveCount++;
            }
        }

        private void SelectFixtures(Vector3 position, Vector3 viewForward)
        {
            // Preserve another lit fixture while an occupied slot fades out and reassigns.
            foreach (var slot in slots)
                if (slot.Current >= 0 && (slot.Resident < Dwell || slot.Current != slot.Desired)) return;

            int first = selection.Find(position, slots[0].Current, slots[1].Current, viewForward: viewForward);
            int second = selection.Find(position, slots[0].Current, slots[1].Current, first, viewForward);
            foreach (var slot in slots)
            {
                if (slot.Current >= 0 && (slot.Current == first || slot.Current == second)) continue;
                slot.Desired = IsReserved(first) ? (IsReserved(second) ? -1 : second) : first;
                if (slot.Current >= 0 && slot.Current != slot.Desired) break;
            }
        }

        private bool IsReserved(int index)
        {
            if (index < 0) return true;
            foreach (var slot in slots)
                if (slot.Current == index || slot.Desired == index) return true;
            return false;
        }

        private void BuildWalls(Mesh mesh, Vector2Int center)
        {
            float cell = HellWorldScale.Cell;
            int radius = (int)Math.Ceiling(HellSchoolShadowPilotPlan.Range / cell) + 1;
            Vector3 top = Vector3.up * architecture.Plan.ScaleProfile.WallHeight;
            vertices.Clear();
            indices.Clear();
            for (int y = Math.Max(0, center.y - radius); y <= Math.Min(map.Size - 1, center.y + radius); y++)
            for (int x = Math.Max(0, center.x - radius); x <= Math.Min(map.Size - 1, center.x + radius); x++)
            {
                if (!map.IsWall(x,y)) continue;
                foreach (var side in WallSides)
                {
                    if (map.IsWall(x + side.x, y + side.y)) continue;
                    var normal = new Vector3(side.x,0,-side.y);
                    var along = Vector3.Cross(Vector3.up, normal) * (cell * .5f);
                    var edge = HellMapGenerator.CellCenter(x,y) + normal * (cell * .5f);
                    Quad(edge-along, edge+along, edge+along+top, edge-along+top);
                }
            }
            foreach (var face in frames)
                if (Math.Abs(face.AnchorX-center.x) <= radius && Math.Abs(face.AnchorY-center.y) <= radius)
                    Quad(face.A, face.B, face.C, face.D);

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            indices.Add(n); indices.Add(n+1); indices.Add(n+2);
            indices.Add(n); indices.Add(n+2); indices.Add(n+3);
        }

        public bool TryReadLamp(int index, out Vector2Int cell, out float intensity)
        {
            cell = default;
            intensity = 0;
            if (!receiverInstalled || index < 0 || index >= slots.Length) return false;
            var slot = slots[index];
            if (!slot.Lamp.enabled) return false;
            cell = architecture.Plan.Lamps[slot.Current].Cell;
            intensity = slot.Lamp.intensity;
            return true;
        }

        internal HellSchoolActorShadowCaster CasterAt(int index) => slots[index].Casters;

        internal void Suspend()
        {
            if (Active == this) Active = null;
            if (!receiverInstalled) return;
            root.SetActive(false);
            foreach (var slot in slots)
            {
                slot.Lamp.enabled = false;
                slot.Casters.Clear();
            }
            ActiveCount = 0;
            architecture.SetPilotReceiver(null);
            receiverInstalled = false;
        }

        public void Dispose()
        {
            Suspend();
            foreach (var slot in slots)
            {
                if (slot == null) continue;
                slot.Casters?.Release();
                if (slot.Walls != null) UnityEngine.Object.Destroy(slot.Walls);
            }
            if (wallMaterial != null) UnityEngine.Object.Destroy(wallMaterial);
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null;
        }
    }
}
