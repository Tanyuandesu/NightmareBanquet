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

        public static IEnumerable<HellMapGenerator> BuildTestMaps()
        {
            for (int group = 0; group < Sizes.Length; group++)
                for (int i = 0; i < Seeds.GetLength(1); i++)
                    yield return HellMapGenerator.Build(Sizes[group], Seeds[group,i]);
            yield return HellMapGenerator.BuildTraining(0);
        }

        [MenuItem("Tools/Haunted School/Export and validate phase 1 maps")]
        public static void ExportBatch()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Artifacts/SchoolAnalysis"));
            Directory.CreateDirectory(output);
            var summary = new StringBuilder("size,seed,training,walkable,corridors,rooms,junctions,connectors,deadEnds,ambiguousCells,ambiguousPercent,roomAreas\n");
            var semanticSummary = new StringBuilder("size,seed,training,roomCandidates,classroomCandidates,reviewRooms,complexRegions,trafficRegions,crossingRegions,entranceRegions,doorSites,roomsWithDoors\n");
            foreach (var map in BuildTestMaps()) Export(output, map, summary, semanticSummary);
            File.WriteAllText(Path.Combine(output, "summary.csv"), summary.ToString());
            File.WriteAllText(Path.Combine(output, "semantics-summary.csv"), semanticSummary.ToString());
            Debug.Log("Validated and exported 30 procedural maps and the training map to " + output);
        }

        static void Export(string output, HellMapGenerator map, StringBuilder summary, StringBuilder semanticSummary)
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

            ValidateReviewCases(map, analysis, prefix);
            var rebuilt = map.IsTraining ? HellMapGenerator.BuildTraining(map.Seed) : HellMapGenerator.Build(map.Size, map.Seed);
            Verify(before == MapSnapshot(rebuilt), "Generator replay differs", prefix);
            var replay = HellSchoolSpatialAnalyzer.Analyze(rebuilt);
            Validate(rebuilt, replay, prefix);
            string regions = RegionTable(analysis);
            string grid = IdGrid(analysis);
            Verify(regions == RegionTable(replay) && grid == IdGrid(replay), "Semantic replay differs", prefix);

            var evidence = EvidenceTable(analysis);
            var sites = DoorTable(analysis);
            var cores = CoreTable(analysis);
            Verify(evidence == EvidenceTable(replay) && sites == DoorTable(replay) && cores == CoreTable(replay),
                "Evidence, internal cores or door geometry differs on replay", prefix);
            File.WriteAllText(prefix + "-evidence.csv", evidence);
            File.WriteAllText(prefix + "-doors.csv", sites);
            File.WriteAllText(prefix + "-cores.csv", cores);
            File.WriteAllText(prefix + "-regions.csv", regions);
            File.WriteAllText(prefix + "-ids.csv", grid);
            WritePng(prefix + ".png", analysis);
            WritePng(prefix + "-semantics.png", analysis, true);
            var regionsList = analysis.Regions;
            int rooms = regionsList.Count(r => r.Role == HellSchoolRole.RoomCandidate);
            int classrooms = regionsList.Count(r => r.IsClassroomCandidate);
            semanticSummary.AppendLine(string.Join(",", new object[] { map.Size, map.Seed, map.IsTraining ? 1 : 0,
                rooms, classrooms, rooms - classrooms, regionsList.Count(r => r.IsComplex),
                regionsList.Count(r => r.IsTraffic), regionsList.Count(r => r.IsCrossing),
                regionsList.Count(r => r.IsEntrance), regionsList.Sum(r => r.DoorSites.Count),
                regionsList.Count(r => r.DoorSites.Count > 0) }));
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

        // Regression fixtures from the independent Phase 1 review.
        static void ValidateReviewCases(HellMapGenerator map, HellSchoolSpatialAnalysis a, string prefix)
        {
            if (map.IsTraining)
            {
                Verify(a.Regions.Count(r => r.IsClassroomCandidate) == 4 &&
                    a.Regions.All(r => r.DoorSites.Count == 0), "Training rooms and wide connections", prefix);
                return;
            }
            int id;
            switch (map.Seed)
            {
                case 2796210413u:
                    Verify(a.Regions[34].DoorSites.Any(d => d.Width == 2 && d.Cell.x == 9 && d.Cell.y == 27),
                        "Two-cell jambed door", prefix);
                    return;
                case 1150508477u:
                    var small = a.Regions[27];
                    Verify(small.IsClassroomCandidate && small.Cores.Count == 0 && small.OpeningCount == 1,
                        "Intact narrow rectangular room", prefix);
                    id = 2;
                    break;
                case 317089695u: id = 12; break;
                case 840118659u: id = 95; break;
                default: return;
            }
            var reviewed = a.Regions[id-1];
            Verify(reviewed.IsTraffic && !reviewed.IsClassroomCandidate && reviewed.DoorSites.Count == 0,
                "Reviewed space must remain available to traffic only", prefix);
            if (id == 12)
                Verify(reviewed.Role == HellSchoolRole.RoomCandidate && reviewed.IsCrossing &&
                    reviewed.TrafficOpeningCount >= 3, "Multi-entrance room", prefix);
            else
                Verify(reviewed.IsComplex && reviewed.Cores.Count >= 2, "Multiple internal cores", prefix);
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

        static string EvidenceTable(HellSchoolSpatialAnalysis analysis)
        {
            var csv = new StringBuilder("id,traffic,crossing,entrance,complex,classroom,openings,trafficOpenings,directions,fill,wallFraction,cores,doors\n");
            foreach (var r in analysis.Regions)
                csv.AppendFormat(Invariant, "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9:R},{10:R},{11},{12}\n",
                    r.Id, r.IsTraffic, r.IsCrossing, r.IsEntrance, r.IsComplex, r.IsClassroomCandidate,
                    r.OpeningCount, r.TrafficOpeningCount, r.OpeningDirectionCount, r.FillRatio, r.WallRatio, r.Cores.Count, r.DoorSites.Count);
            return csv.ToString();
        }

        static string DoorTable(HellSchoolSpatialAnalysis analysis)
        {
            var csv = new StringBuilder("room,approach,traffic,x,y,dx,dy,width\n");
            foreach (var r in analysis.Regions)
                foreach (var site in r.DoorSites)
                    csv.AppendFormat(Invariant, "{0},{1},{2},{3},{4},{5},{6},{7}\n", site.RoomRegionId,
                        site.ApproachRegionId, site.TrafficRegionId, site.Cell.x, site.Cell.y,
                        site.Normal.x, site.Normal.y, site.Width);
            return csv.ToString();
        }

        static string CoreTable(HellSchoolSpatialAnalysis analysis)
        {
            var csv = new StringBuilder("region,core,x,y\n");
            foreach (var r in analysis.Regions)
                for (int i = 0; i < r.Cores.Count; i++)
                    foreach (var c in r.Cores[i].Cells)
                        csv.AppendFormat(Invariant, "{0},{1},{2},{3}\n", r.Id, i + 1, c.x, c.y);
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
            var usedDoors = new HashSet<Vector2Int>();
            int next = 1;
            foreach (var r in a.Regions)
            {
                Verify(r.Id == next++ && r.Cells.Count > 0 && r.Role != HellSchoolRole.Wall, "Region identity", prefix);
                Verify(r.Confidence >= 0 && r.Confidence <= 1 && !string.IsNullOrEmpty(r.Reason), "Evidence score", prefix);
                Verify(!r.IsClassroomCandidate || (r.Role == HellSchoolRole.RoomCandidate && !r.IsComplex),
                    "Unsafe classroom candidate", prefix);
                foreach (var site in r.DoorSites)
                {
                    int dx = site.Normal.x, dy = site.Normal.y;
                    int tx = Math.Abs(dy), ty = Math.Abs(dx);
                    int x = site.Cell.x, y = site.Cell.y;
                    Verify(r.IsClassroomCandidate && r.Id == site.RoomRegionId && Math.Abs(dx) + Math.Abs(dy) == 1 &&
                        site.Width >= 1 && site.Width <= 2 && site.TrafficRegionId != r.Id &&
                        map.IsWall(x-tx,y-ty) && map.IsWall(x+site.Width*tx,y+site.Width*ty), "Door jambs / owner", prefix);
                    for (int i = 0; i < site.Width; i++, x += tx, y += ty)
                        Verify(usedDoors.Add(new Vector2Int(x,y)) && a.RegionIdAt(x-dx,y-dy) == r.Id &&
                            a.RegionIdAt(x-2*dx,y-2*dy) == r.Id &&
                            a.RoleAt(x,y) == HellSchoolRole.Connector && a.RegionIdAt(x,y) == site.ApproachRegionId &&
                            a.RegionIdAt(x+dx,y+dy) == site.TrafficRegionId &&
                            a.Regions[site.TrafficRegionId-1].IsTraffic, "Door span / traffic side", prefix);
                }
                var coreCells = new HashSet<Vector2Int>();
                foreach (var core in r.Cores)
                    foreach (var c in core.Cells)
                    {
                        Verify(coreCells.Add(c), "Core overlap", prefix);
                        for (int dy = -2; dy <= 2; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                                Verify(a.RegionIdAt(c.x+dx,c.y+dy) == r.Id, "Core clearance", prefix);
                    }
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

        static void DrawEvidence(HellSchoolSpatialAnalysis a, Color32[] pixels, int width, int scale)
        {
            var complexColor = new Color32(188,113,168,255);
            var reviewColor = new Color32(192,170,109,255);
            var traffic = new Color32(50,115,185,255);
            var coreColor = new Color32(225,207,249,255);
            var doorColor = new Color32(255,255,255,255);
            foreach (var r in a.Regions)
            {
                foreach (var c in r.Cells)
                {
                    int start = ((a.Size-1-c.y)*width+c.x)*scale;
                    bool review = r.Role == HellSchoolRole.RoomCandidate && !r.IsClassroomCandidate;
                    if (r.IsComplex || review)
                        for (int y = 0; y < scale; y++)
                            for (int x = 0; x < scale; x++)
                                pixels[start+y*width+x] = r.IsComplex ? complexColor : reviewColor;
                    if (r.IsTraffic && (r.Role == HellSchoolRole.RoomCandidate || r.Role == HellSchoolRole.Ambiguous))
                        pixels[start] = traffic;
                    if (r.IsCrossing && (r.Role == HellSchoolRole.RoomCandidate || r.Role == HellSchoolRole.Ambiguous))
                        pixels[start+1] = Colors[(int)HellSchoolRole.Junction];
                }
                foreach (var core in r.Cores)
                    foreach (var c in core.Cells)
                    {
                        int center = ((a.Size-1-c.y)*scale+scale/2)*width+c.x*scale+scale/2;
                        pixels[center] = coreColor;
                    }
            }
            // Door cells can belong to another region. Paint after all region fills.
            foreach (var r in a.Regions)
                foreach (var site in r.DoorSites)
                    for (int i = 0; i < site.Width; i++)
                    {
                        int x = site.Cell.x + i * Math.Abs(site.Normal.y);
                        int y = site.Cell.y + i * Math.Abs(site.Normal.x);
                        int center = ((a.Size-1-y)*scale+scale/2)*width+x*scale+scale/2;
                        pixels[center] = pixels[center-1] = pixels[center+1] = doorColor;
                        pixels[center-width] = pixels[center+width] = doorColor;
                    }
        }

        static void WritePng(string path, HellSchoolSpatialAnalysis a, bool semantics = false)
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
                if (semantics) DrawEvidence(a, pixels, width, scale);
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
