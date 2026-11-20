using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Unity-only view/collision adapter for the logical school grid.
    /// Navigation, LOS, spawning and seed logic must use HellMapGenerator,
    /// never Renderer or Collider GameObjects as a source of map topology.
    /// </summary>
    public sealed class HellSchoolGeometry
    {
        private readonly HellMapGenerator map;
        private readonly List<Material> materials = new List<Material>();
        private HellEnvironmentArt environment;
        private HellSchoolArchitecture architecture;
        public HellSchoolShadowPilot ShadowPilot { get; private set; }
        public HellSchoolRealtimeShadowController RealtimeShadows { get; private set; }
        private bool realtimeUnavailable;
        private static string lastRealtimeWarning;

        public void TickRealtimeShadows(Vector3 position, float dt, HellSchoolShadowMode mode, Vector3 viewForward = default(Vector3))
        {
            if (ShadowPilot != null || realtimeUnavailable || map.IsTraining || previewOnly ||
                Root == null || architecture == null || Lighting == null) return;
            if (mode == HellSchoolShadowMode.Off && RealtimeShadows == null) return;
            try
            {
                if (RealtimeShadows == null)
                    RealtimeShadows = new HellSchoolRealtimeShadowController(map, architecture, Root.transform);
                RealtimeShadows.Tick(position, dt, mode, Dynamic, viewForward);
            }
            catch (System.Exception error)
            {
                StopRealtimeShadows();
                realtimeUnavailable = true;
                if (lastRealtimeWarning != error.Message)
                    Debug.LogWarning("School realtime shadows unavailable. Using the school light field. " + error.Message);
                lastRealtimeWarning = error.Message;
            }
        }

        public void StopRealtimeShadows()
        {
            RealtimeShadows?.Dispose();
            RealtimeShadows = null;
        }

        public HellSchoolShadowPilot StartShadowPilot()
        {
            if (architecture == null || Lighting == null || previewOnly || Root == null)
                throw new System.InvalidOperationException("The shadow pilot needs a live school using the lighting field.");
            if (ShadowPilot == null)
            {
                RealtimeShadows?.Suspend();
                ShadowPilot = HellSchoolShadowPilot.Create(map, architecture, Root.transform);
            }
            return ShadowPilot;
        }

        public void StopShadowPilot()
        {
            ShadowPilot?.Dispose();
            ShadowPilot = null;
        }

        public HellSchoolLighting Lighting {get;private set;}
        public HellSchoolDynamicAnomalyView Dynamic {get;private set;}
        public double DecorationBuildMilliseconds {get;private set;}
        public HellSchoolPropPlacementView Decorations {get;private set;}
        private readonly bool architectureEnabled;
        private readonly HellSchoolScaleProfile previewProfile;
        private readonly bool previewOnly;
        public HellSchoolArchitecture Architecture => architecture;
        public GameObject Root { get; private set; }

        private HellSchoolGeometry(HellMapGenerator map, bool architectureEnabled,
            HellSchoolScaleProfile previewProfile = null, bool previewOnly = false)
        {
            this.map = map;
            this.architectureEnabled = architectureEnabled;
            this.previewProfile = previewProfile;
            this.previewOnly = previewOnly;
        }

        public static HellSchoolGeometry Create(HellMapGenerator map, bool architectureEnabled = true)
        {
            var geometry = new HellSchoolGeometry(map, architectureEnabled);
            try { geometry.Build(); }
            catch { geometry.Release(); throw; }
            return geometry;
        }

        /// <summary>Isolated art preview with all primitive colliders immediately disabled.</summary>
        public static HellSchoolGeometry CreateProportionPreview(HellMapGenerator map,HellSchoolScaleProfile profile)
        {
            var geometry=new HellSchoolGeometry(map,true,profile,true);
            try { geometry.Build(); }
            catch { geometry.Release(); throw; }
            return geometry;
        }

        public void Release()
        {
            StopRealtimeShadows();
            StopShadowPilot();
            if(Lighting!=null){Lighting.Dispose();Lighting=null;}
            if(Dynamic!=null){Dynamic.Dispose();Dynamic=null;}
            if(Decorations!=null){Decorations.Dispose();Decorations=null;}
            if (architecture != null)
            {
                architecture.Release();
                architecture = null;
            }

            if (environment != null)
            {
                environment.Release();
                environment = null;
            }

            if (Root != null)
            {
                // Disable immediately to prevent old colliders interfering with
                // the new map while Unity defers Destroy() until frame end.
                Root.SetActive(false);
                Dispose(Root);
                Root = null;
            }

            foreach (Material material in materials)
                if (material != null) Dispose(material);
            materials.Clear();
        }

        private void Build()
        {
            Root = new GameObject("GeneratedSchool_Seed_" + map.Seed);

            float wallHeight=previewOnly ? HellWorldScale.WallHeight : HellRuntimeProportions.Profile.WallHeight;
            HellEnvironmentArt.Palette palette = HellEnvironmentArt.PaletteFor(map.Seed);
            Material floor = NewMaterial("Floor_" + palette.Name, palette.Floor);
            Material ceiling = NewMaterial("Ceiling_" + palette.Name, palette.Ceiling);
            Color32[] colors = palette.Walls;
            Material[] walls = new Material[colors.Length];
            for (int i = 0; i < walls.Length; i++)
                walls[i] = NewMaterial("Wall_" + i, colors[i]);

            // Coalesce contiguous horizontal runs; this affects only scene
            // object counts, not the width or topology of individual cells.
            for (int y = 0; y < map.Size; y++)
            {
                int x = 0;
                while (x < map.Size)
                {
                    bool isWall = map.IsWall(x, y);
                    int start = x;
                    while (x < map.Size && map.IsWall(x, y) == isWall) x++;

                    int length = x - start;
                    Vector3 center = new Vector3(
                        (start + length * .5f) * HellWorldScale.Cell,
                        0f,
                        -(y + .5f) * HellWorldScale.Cell);

                    if (isWall)
                    {
                        int index = (int)(Hash(start, y, map.Seed) % (uint)walls.Length);
                        Box("Wall",
                            center + Vector3.up * (wallHeight * .5f),
                            new Vector3(length * HellWorldScale.Cell,
                                wallHeight, HellWorldScale.Cell),
                            walls[index], true);
                    }
                    else
                    {
                        Box("Floor",
                            center + Vector3.down * (HellWorldScale.FloorThickness * .5f),
                            new Vector3(length * HellWorldScale.Cell,
                                HellWorldScale.FloorThickness, HellWorldScale.Cell),
                            floor, true);

                        // HTML draws a flat dark upper half. A plain, unlit
                        // ceiling maintains that impression without introducing
                        // a 3x taller corridor and wall projection.
                        Box("Ceiling",
                            center + Vector3.up * (wallHeight +
                                HellWorldScale.CeilingThickness * .5f),
                            new Vector3(length * HellWorldScale.Cell,
                                HellWorldScale.CeilingThickness, HellWorldScale.Cell),
                            ceiling, false);
                    }
                }
            }

            // Decorative environment is generated only after authoritative
            // collision geometry exists. It is a child visual layer with no
            // colliders and an RNG stream derived solely from the map seed.
            if (architectureEnabled)
                architecture = HellSchoolArchitecture.Create(HellSchoolArchitecturePlan.Build(map, previewOnly ? previewProfile : HellRuntimeProportions.Profile), Root.transform);
            if(architecture!=null && !previewOnly)
            {
                try {Lighting=new HellSchoolLighting(map,architecture.Plan);}
                catch(System.Exception error){Debug.LogError("School lighting retained Baseline: "+error.Message);}
            }
            if(architecture!=null && !previewOnly && HellSchoolDecorations.Mode!=HellSchoolDecorationMode.Off)
            {
                try { var timer=System.Diagnostics.Stopwatch.StartNew();Decorations=HellSchoolPropPlacementView.Create(HellSchoolPropPlacementPlanner.Build(map,HellSchoolSpatialAnalyzer.Analyze(map),architecture.Plan,new HellSchoolPlacementSettings{UseLegacy=HellSchoolDecorations.Mode==HellSchoolDecorationMode.LegacyWallOnly}),Root.transform);DecorationBuildMilliseconds=timer.Elapsed.TotalMilliseconds; }
                catch(System.Exception error){Debug.LogError("School decorations disabled after failure: "+error);}
            }
            if(Decorations?.Institution!=null && !map.IsTraining)
            {
                try {Dynamic=new HellSchoolDynamicAnomalyView(HellSchoolDynamicAnomalyPlan.Build(map,architecture.Plan,Decorations.Plan),Root.transform,architecture.Plan.ScaleProfile.WallHeight);Dynamic.Lighting=Lighting;}
                catch(System.Exception error){Debug.LogError("Dynamic school layer unavailable: "+error.Message);}
            }
            if(!architectureEnabled)
                environment = HellEnvironmentArt.Create(map, Root.transform, palette);
        }

        private void Box(string name, Vector3 position, Vector3 scale,
                         Material material, bool collision)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(Root.transform, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.enabled = !architectureEnabled;
            if (!collision || previewOnly)
            {
                var collider = go.GetComponent<BoxCollider>();
                collider.enabled = false;
                Dispose(collider);
            }
        }

        private static void Dispose(Object resource)
        {
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }

        private Material NewMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader) { name = "Runtime_" + name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            materials.Add(material);
            return material;
        }

        private static uint Hash(int x, int y, uint seed)
        {
            unchecked
            {
                uint h = ((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ seed);
                return h ^ (h >> 13);
            }
        }
    }
}

