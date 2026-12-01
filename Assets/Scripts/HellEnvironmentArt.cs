using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Seed-driven visual dressing for the procedural school.
    ///
    /// Important contract:
    /// - Never changes HellMapGenerator topology.
    /// - Never adds gameplay colliders.
    /// - Never consumes the combat/director RNG stream.
    ///
    /// The same map seed therefore always yields the same environment art,
    /// while enemies, spawning, LOS and NavMesh remain governed by their
    /// existing systems.
    /// </summary>
    public sealed class HellEnvironmentArt
    {
        public sealed class Palette
        {
            public readonly string Name;
            public readonly Color32 Floor;
            public readonly Color32 Ceiling;
            public readonly Color32[] Walls;
            public readonly Color32 Accent;
            public readonly Color32 Panel;
            public readonly Color32 Light;
            public readonly Color32 Dirt;

            public Palette(string name, Color32 floor, Color32 ceiling,
                           Color32[] walls, Color32 accent, Color32 panel,
                           Color32 light, Color32 dirt)
            {
                Name = name;
                Floor = floor;
                Ceiling = ceiling;
                Walls = walls;
                Accent = accent;
                Panel = panel;
                Light = light;
                Dirt = dirt;
            }
        }

        private readonly HellMapGenerator map;
        private readonly Palette palette;
        private readonly List<Material> materials = new List<Material>();
        public GameObject Root { get; private set; }
        public int PropCount { get; private set; }

        private HellEnvironmentArt(HellMapGenerator map, Transform parent, Palette palette)
        {
            this.map = map;
            this.palette = palette;
            Build(parent);
        }

        public static HellEnvironmentArt Create(HellMapGenerator map, Transform parent,
                                                Palette palette)
        {
            return new HellEnvironmentArt(map, parent, palette);
        }

        public static Palette PaletteFor(uint seed)
        {
            int theme = (int)(Hash(0, 0, seed, 0xA17E39B5u) % 4u);
            switch (theme)
            {
                case 1:
                    return new Palette(
                        "RustWard",
                        new Color32(43, 35, 29, 255),
                        new Color32(24, 21, 20, 255),
                        new[]
                        {
                            new Color32(105, 88, 70, 255),
                            new Color32(89, 72, 62, 255),
                            new Color32(96, 79, 68, 255),
                            new Color32(80, 69, 61, 255),
                            new Color32(101, 81, 72, 255)
                        },
                        new Color32(138, 72, 48, 255),
                        new Color32(70, 55, 45, 255),
                        new Color32(205, 178, 132, 255),
                        new Color32(53, 37, 31, 255));

                case 2:
                    return new Palette(
                        "SickFluorescent",
                        new Color32(31, 36, 29, 255),
                        new Color32(18, 22, 18, 255),
                        new[]
                        {
                            new Color32(91, 101, 83, 255),
                            new Color32(77, 88, 75, 255),
                            new Color32(86, 93, 77, 255),
                            new Color32(69, 82, 72, 255),
                            new Color32(88, 86, 72, 255)
                        },
                        new Color32(125, 139, 87, 255),
                        new Color32(55, 67, 54, 255),
                        new Color32(190, 209, 166, 255),
                        new Color32(38, 48, 35, 255));

                case 3:
                    return new Palette(
                        "BruisedNight",
                        new Color32(33, 29, 38, 255),
                        new Color32(18, 17, 23, 255),
                        new[]
                        {
                            new Color32(87, 82, 101, 255),
                            new Color32(73, 75, 91, 255),
                            new Color32(89, 74, 88, 255),
                            new Color32(67, 72, 86, 255),
                            new Color32(79, 70, 82, 255)
                        },
                        new Color32(119, 82, 112, 255),
                        new Color32(55, 50, 67, 255),
                        new Color32(177, 181, 207, 255),
                        new Color32(43, 34, 46, 255));

                default:
                    return new Palette(
                        "ColdInstitution",
                        new Color32(37, 34, 33, 255),
                        new Color32(20, 24, 28, 255),
                        new[]
                        {
                            new Color32(94, 96, 90, 255),
                            new Color32(76, 85, 83, 255),
                            new Color32(91, 78, 72, 255),
                            new Color32(68, 77, 87, 255),
                            new Color32(84, 72, 76, 255)
                        },
                        new Color32(112, 61, 57, 255),
                        new Color32(57, 62, 62, 255),
                        new Color32(190, 201, 197, 255),
                        new Color32(45, 37, 35, 255));
            }
        }

        public void Release()
        {
            if (Root != null)
            {
                Root.SetActive(false);
                Dispose(Root);
                Root = null;
            }

            foreach (Material material in materials)
                if (material != null) Dispose(material);
            materials.Clear();
            PropCount = 0;
        }

        private void Build(Transform parent)
        {
            Root = new GameObject("Environment_" + palette.Name + "_Seed_" + map.Seed);
            Root.transform.SetParent(parent, false);

            Material accent = NewMaterial("EnvAccent", palette.Accent);
            Material panel = NewMaterial("EnvPanel", palette.Panel);
            Material light = NewMaterial("EnvLight", palette.Light);
            Material dirt = NewMaterial("EnvDirt", palette.Dirt);

            foreach (Vector2Int cell in map.WalkableCells)
            {
                uint h = Hash(cell.x, cell.y, map.Seed, 0xC01DF00Du);
                int openNeighbours = CountOpenNeighbours(cell.x, cell.y);

                // Bright panels are fake emissive geometry, not Light components.
                // Readability therefore remains stable between seeds.
                int lightChance = map.IsTraining ? 5 : (openNeighbours >= 3 ? 15 : 9);
                if ((h % 100u) < lightChance)
                    AddCeilingPanel(cell.x, cell.y, ((h >> 7) & 1u) == 0u, light);

                // Low-profile grime/paint marks add floor variation without
                // changing CharacterController, NavMesh or projectile collision.
                if (((h >> 8) % 100u) < (map.IsTraining ? 3u : 6u))
                    AddFloorMark(cell.x, cell.y, ((h >> 14) & 1u) == 0u,
                                 ((h >> 15) & 1u) == 0u ? dirt : panel);

                // One wall-mounted prop at most per cell. This keeps object count
                // controlled on 50-72 cell maps while still giving corridors a
                // recognisable institutional rhythm.
                if (((h >> 16) % 100u) < (map.IsTraining ? 6u : 12u))
                    TryAddWallPanel(cell.x, cell.y, (int)((h >> 24) & 3u),
                                    (h & 0x20u) == 0u ? panel : accent);

                // Very rare vertical warning bars break repetition and act as
                // memorable landmarks without becoming authored rooms.
                if (!map.IsTraining && (h & 0x7FFu) == 0u)
                    TryAddWarningBar(cell.x, cell.y, (int)((h >> 21) & 3u), accent);
            }

            Debug.Log("HELL ENVIRONMENT: " + palette.Name +
                      " seed=" + map.Seed + " props=" + PropCount +
                      " (visual-only, topology untouched)");
        }

        private int CountOpenNeighbours(int x, int y)
        {
            int open = 0;
            if (!map.IsWall(x + 1, y)) open++;
            if (!map.IsWall(x - 1, y)) open++;
            if (!map.IsWall(x, y + 1)) open++;
            if (!map.IsWall(x, y - 1)) open++;
            return open;
        }

        private void AddCeilingPanel(int x, int y, bool alongX, Material material)
        {
            Vector3 center = HellMapGenerator.CellCenter(x, y);
            center.y = HellWorldScale.WallHeight - .018f;
            Vector3 scale = alongX
                ? new Vector3(.54f, .018f, .10f)
                : new Vector3(.10f, .018f, .54f);
            Box("CeilingLight", center, scale, material);
        }

        private void AddFloorMark(int x, int y, bool alongX, Material material)
        {
            Vector3 center = HellMapGenerator.CellCenter(x, y);
            center.y = .004f;
            Vector3 scale = alongX
                ? new Vector3(.38f, .008f, .15f)
                : new Vector3(.15f, .008f, .38f);
            Box("FloorMark", center, scale, material);
        }

        private bool TryAddWallPanel(int x, int y, int firstDirection, Material material)
        {
            for (int offset = 0; offset < 4; offset++)
            {
                int direction = (firstDirection + offset) & 3;
                GridDirection(direction, out int dx, out int dy);
                if (!map.IsWall(x + dx, y + dy)) continue;

                Vector3 normal = new Vector3(dx, 0f, -dy);
                Vector3 center = HellMapGenerator.CellCenter(x, y) + normal * .485f;
                center.y = .56f;

                Vector3 scale = dx != 0
                    ? new Vector3(.018f, .28f, .38f)
                    : new Vector3(.38f, .28f, .018f);
                Box("WallPanel", center, scale, material);
                return true;
            }
            return false;
        }

        private bool TryAddWarningBar(int x, int y, int firstDirection, Material material)
        {
            for (int offset = 0; offset < 4; offset++)
            {
                int direction = (firstDirection + offset) & 3;
                GridDirection(direction, out int dx, out int dy);
                if (!map.IsWall(x + dx, y + dy)) continue;

                Vector3 normal = new Vector3(dx, 0f, -dy);
                Vector3 center = HellMapGenerator.CellCenter(x, y) + normal * .487f;
                center.y = .48f;

                Vector3 scale = dx != 0
                    ? new Vector3(.014f, .62f, .045f)
                    : new Vector3(.045f, .62f, .014f);
                Box("WarningBar", center, scale, material);
                return true;
            }
            return false;
        }

        private static void GridDirection(int direction, out int dx, out int dy)
        {
            switch (direction & 3)
            {
                case 0: dx = 1; dy = 0; break;
                case 1: dx = 0; dy = 1; break;
                case 2: dx = -1; dy = 0; break;
                default: dx = 0; dy = -1; break;
            }
        }

        private void Box(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(Root.transform, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Dispose(collider);
            }
            PropCount++;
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
            Material material = new Material(shader)
            {
                name = "Runtime_" + palette.Name + "_" + name
            };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            materials.Add(material);
            return material;
        }

        private static uint Hash(int x, int y, uint seed, uint salt)
        {
            unchecked
            {
                uint h = seed ^ salt;
                h ^= (uint)x * 0x9E3779B1u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0x85EBCA77u;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                return h ^ (h >> 16);
            }
        }
    }
}
