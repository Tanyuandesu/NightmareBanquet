using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TaninSokuJigoku
{
    public static class HellSchoolAnalysisExporter
    {
        // Fixed independent draws, recorded rather than sampled during analysis.
        static readonly uint[,] Seeds = {
            {1908776287u,3796174271u,4159992305u,1150508477u,1483504453u,672368043u,1968272180u,1348277520u,3441081158u,2796210413u},
            {3785358400u,2502877390u,474753180u,779709637u,3235421126u,317089695u,184078831u,2037198181u,2051476960u,1076344095u},
            {607727843u,3704617479u,1235008246u,1556150079u,502563981u,2921199537u,2630916504u,1169011962u,2385038841u,840118659u}
        };
        static readonly int[] Sizes = {36, 50, 72};
        static readonly Color32[] Colors = {
            new Color32(28,35,47,255), new Color32(70,174,227,255), new Color32(250,189,70,255),
            new Color32(91,197,146,255), new Color32(250,120,64,255), new Color32(219,88,137,255),
            new Color32(161,150,188,255)
        };
        static readonly Vector2Int[] Steps = {
            new Vector2Int(1,0), new Vector2Int(0,1), new Vector2Int(-1,0), new Vector2Int(0,-1)
        };
        static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        [MenuItem("Tools/Haunted School/Export and validate phase 1 maps")]
        public static void ExportBatch()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Artifacts/SchoolAnalysis"));
            Directory.CreateDirectory(output);
            var summary = new StringBuilder("size,seed,training,walkable,corridors,rooms,junctions,connectors,deadEnds,ambiguousCells,ambiguousPercent,roomAreas\n");
            for (int group = 0; group < Sizes.Length; group++)
                for (int i = 0; i < Seeds.GetLength(1); i++)
                    Export(output, HellMapGenerator.Build(Sizes[group], Seeds[group,i]), summary);
            Export(output, HellMapGenerator.BuildTraining(0), summary);
            File.WriteAllText(Path.Combine(output, "summary.csv"), summary.ToString());
            Debug.Log("Validated and exported 30 procedural maps and the training map to " + output);
        }

        static void Export(string output, HellMapGenerator map, StringBuilder summary)
        {
            string prefix = Path.Combine(output, map.IsTraining ? "training" : map.Size + "-" + map.Seed);
            string before = MapSnapshot(map);
            var analysis = HellSchoolSpatialAnalyzer.Analyze(map);
            Verify(before == MapSnapshot(map), "Map changed during analysis", prefix);
            Validate(map, analysis, prefix);
            if (map.IsTraining)
            {
                Verify(analysis.Regions.Count == 8 &&
                    analysis.Regions.Count(r => r.Role == HellSchoolRole.RoomCandidate && r.Cells.Count == 225) == 4 &&
                    analysis.Regions.Count(r => r.Role == HellSchoolRole.Connector && r.Cells.Count == 8) == 4,
                    "Four-room training fixture", prefix);
            }

            var rebuilt = map.IsTraining ? HellMapGenerator.BuildTraining(map.Seed) : HellMapGenerator.Build(map.Size, map.Seed);
            Verify(before == MapSnapshot(rebuilt), "Generator replay differs", prefix);
            var replay = HellSchoolSpatialAnalyzer.Analyze(rebuilt);
            Validate(rebuilt, replay, prefix);
            string regions = RegionTable(analysis);
            string grid = IdGrid(analysis);
            Verify(regions == RegionTable(replay) && grid == IdGrid(replay), "Semantic replay differs", prefix);

            File.WriteAllText(prefix + "-regions.csv", regions);
            File.WriteAllText(prefix + "-ids.csv", grid);
            WritePng(prefix + ".png", analysis);
            var counts = analysis.Regions.GroupBy(r => r.Role).ToDictionary(g => g.Key, g => g.Count());
            var areas = analysis.Regions.Where(r => r.Role == HellSchoolRole.RoomCandidate).Select(r => r.Cells.Count).OrderBy(n => n);
            int open = analysis.Regions.Sum(r => r.Cells.Count);
            int ambiguous = analysis.Regions.Where(r => r.Role == HellSchoolRole.Ambiguous).Sum(r => r.Cells.Count);
            summary.AppendFormat(Invariant, "{0},{1},{2},{3}", map.Size, map.Seed, map.IsTraining ? 1 : 0, open);
            foreach (var role in new[] { HellSchoolRole.Corridor, HellSchoolRole.RoomCandidate, HellSchoolRole.Junction,
                                         HellSchoolRole.Connector, HellSchoolRole.DeadEnd })
                summary.Append(",").Append(counts.TryGetValue(role, out int n) ? n : 0);
            summary.AppendFormat(Invariant, ",{0},{1:F2},{2}\n", ambiguous, 100d * ambiguous / open, string.Join(" ", areas));
        }

        static string RegionTable(HellSchoolSpatialAnalysis a)
        {
            var csv = new StringBuilder("id,role,area,confidence,reason,adjacent,wallFaces_x_y_dx_dy\n");
            foreach (var r in a.Regions)
            {
                csv.AppendFormat(Invariant, "{0},{1},{2},{3:R},\"{4}\",{5},", r.Id, r.Role, r.Cells.Count,
                    r.Confidence, r.Reason.Replace("\"", "\"\""), string.Join(" ", r.AdjacentRegionIds));
                csv.AppendLine(string.Join(" ", r.WallFaces.Select(f =>
                    f.Cell.x + ":" + f.Cell.y + ":" + f.Normal.x + ":" + f.Normal.y)));
            }
            return csv.ToString();
        }

        static string IdGrid(HellSchoolSpatialAnalysis a)
        {
            var csv = new StringBuilder();
            for (int y = 0; y < a.Size; y++)
            {
                for (int x = 0; x < a.Size; x++)
                {
                    if (x > 0) csv.Append(',');
                    csv.Append(a.RegionIdAt(x,y));
                }
                csv.AppendLine();
            }
            return csv.ToString();
        }

        static string MapSnapshot(HellMapGenerator map)
        {
            var data = new StringBuilder();
            var p = map.PlayerSpawn;
            data.AppendFormat(Invariant, "{0:R},{1:R},{2:R},{3:R}|", p.x, p.y, p.z, map.PlayerYaw);
            for (int y = 0; y < map.Size; y++)
                for (int x = 0; x < map.Size; x++)
                    data.Append(map.IsWall(x,y) ? '#' : '.');
            // Eight DDA probes, including both diagonal tie directions, at every open cell.
            foreach (var cell in map.WalkableCells)
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (dx != 0 || dz != 0)
                            data.Append('|').Append(map.WallRayDistance(HellMapGenerator.CellCenter(cell.x,cell.y),
                                new Vector3(dx,0,dz)).ToString("R", Invariant));
            return data.ToString();
        }

        static void Validate(HellMapGenerator map, HellSchoolSpatialAnalysis a, string prefix)
        {
            Verify(a.Size == map.Size && a.Seed == map.Seed && a.IsTraining == map.IsTraining, "Map identity", prefix);
            var occupied = new bool[a.Size,a.Size];
            int next = 1;
            foreach (var r in a.Regions)
            {
                Verify(r.Id == next++ && r.Cells.Count > 0 && r.Role != HellSchoolRole.Wall, "Region identity", prefix);
                var neighbors = new HashSet<int>();
                var faces = new HashSet<string>();
                foreach (var c in r.Cells)
                {
                    Verify(!map.IsWall(c.x,c.y) && !occupied[c.x,c.y] && a.RegionIdAt(c.x,c.y) == r.Id &&
                        a.RoleAt(c.x,c.y) == r.Role, "Overlapping, invalid or mislabeled cell", prefix);
                    occupied[c.x,c.y] = true;
                    foreach (var step in Steps)
                    {
                        var n = c + step;
                        if (map.IsWall(n.x,n.y)) faces.Add(FaceKey(c,step));
                        else if (a.RegionIdAt(n.x,n.y) != r.Id) neighbors.Add(a.RegionIdAt(n.x,n.y));
                    }
                }
                Verify(neighbors.Count == r.AdjacentRegionIds.Count && neighbors.SetEquals(r.AdjacentRegionIds), "Adjacency", prefix);
                Verify(faces.Count == r.WallFaces.Count && faces.SetEquals(r.WallFaces.Select(f => FaceKey(f.Cell,f.Normal))), "Wall faces", prefix);
            }
            for (int y = 0; y < a.Size; y++)
                for (int x = 0; x < a.Size; x++)
                    Verify(occupied[x,y] == !map.IsWall(x,y) &&
                        (occupied[x,y] || (a.RoleAt(x,y) == HellSchoolRole.Wall && a.RegionIdAt(x,y) == 0)), "Coverage", prefix);
        }

        static string FaceKey(Vector2Int cell, Vector2Int normal)
        {
            return cell.x + "," + cell.y + "," + normal.x + "," + normal.y;
        }

        static void Verify(bool passed, string message, string prefix)
        {
            if (!passed) throw new InvalidDataException(prefix + " — " + message);
        }

        static void WritePng(string path, HellSchoolSpatialAnalysis a)
        {
            const int scale = 6;
            int width = a.Size * scale;
            var texture = new Texture2D(width,width,TextureFormat.RGB24,false);
            try
            {
                var pixels = new Color32[width*width];
                for (int py = 0; py < width; py++)
                    for (int px = 0; px < width; px++)
                        pixels[py*width+px] = Colors[(int)a.RoleAt(px/scale,a.Size-1-py/scale)];
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
