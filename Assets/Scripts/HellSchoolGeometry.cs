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
        public GameObject Root { get; private set; }

        private HellSchoolGeometry(HellMapGenerator map)
        {
            this.map = map;
        }

        public static HellSchoolGeometry Create(HellMapGenerator map)
        {
            var geometry = new HellSchoolGeometry(map);
            geometry.Build();
            return geometry;
        }

        public void Release()
        {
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
                Object.Destroy(Root);
                Root = null;
            }

            foreach (Material material in materials)
                if (material != null) Object.Destroy(material);
            materials.Clear();
        }

        private void Build()
        {
            Root = new GameObject("GeneratedSchool_Seed_" + map.Seed);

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
                            center + Vector3.up * (HellWorldScale.WallHeight * .5f),
                            new Vector3(length * HellWorldScale.Cell,
                                HellWorldScale.WallHeight, HellWorldScale.Cell),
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
                            center + Vector3.up * (HellWorldScale.WallHeight +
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
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!collision)
                Object.Destroy(go.GetComponent<BoxCollider>());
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
