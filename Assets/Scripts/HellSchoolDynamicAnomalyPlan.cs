using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaninSokuJigoku
{
    public enum HellSchoolDynamicKind { Hesitation, Shadow }
    public sealed class HellSchoolDynamicSite
    {
        public HellSchoolDynamicKind Kind {get;internal set;}
        public int ZoneId {get;internal set;}
        public Vector2Int Cell {get;internal set;}
        public Vector3 Center {get;internal set;}
        public Vector3 Right {get;internal set;}
        public Vector3 Up {get;internal set;}
        public float Width {get;internal set;}
        public float Height {get;internal set;}
        public uint Priority {get;internal set;}
        public IReadOnlyList<HellSchoolSurface> Tubes {get;internal set;}
    }
    public sealed class HellSchoolDynamicAnomalyPlan
    {
        public IReadOnlyList<HellSchoolDynamicSite> Sites {get;private set;}
        public int RejectedLamps {get;private set;}
        public int RejectedWalls {get;private set;}
        public uint Seed {get;private set;}
        public static HellSchoolDynamicAnomalyPlan Build(HellMapGenerator map,HellSchoolArchitecturePlan arch,HellSchoolPropPlacementPlan layout)
        {
            var sites=new List<HellSchoolDynamicSite>();
            var result=new HellSchoolDynamicAnomalyPlan {Seed=map.Seed};
            if(!layout.IsOrdered || map.IsTraining){result.Sites=sites.AsReadOnly();return result;}
            var openings=arch.Surfaces.Where(q=>q.Kind==HellSchoolSurfaceKind.WindowFrame || q.Kind==HellSchoolSurfaceKind.FrostedPane || q.Kind==HellSchoolSurfaceKind.DoorFrame)
                .Select(q=>Tuple.Create(Vector3.Min(Vector3.Min(q.A,q.B),Vector3.Min(q.C,q.D)),
                    Vector3.Max(Vector3.Max(q.A,q.B),Vector3.Max(q.C,q.D)))).ToList();
            foreach(var zone in layout.Zones.Where(z=>z.Role==HellSchoolZoneRole.CorridorSegment || z.Role==HellSchoolZoneRole.Common))
            {
                foreach(var lamp in arch.Lamps)
                {
                    if(!zone.Cells.Contains(lamp.Cell))continue;
                    var tubes=arch.Surfaces.Where(q=>q.Kind==HellSchoolSurfaceKind.LampTube && q.AnchorX==lamp.Cell.x && q.AnchorY==lamp.Cell.y).ToList();
                    if(tubes.Count==0){result.RejectedLamps++;continue;}
                    // A dim ceiling patch accompanies the actual tubes; it remains inside the solid ceiling cell.
                    sites.Add(new HellSchoolDynamicSite{Kind=HellSchoolDynamicKind.Hesitation,ZoneId=zone.Id,Cell=lamp.Cell,
                        Center=lamp.Center,Right=Vector3.right,Up=Vector3.forward,Width=.92f,Height=.82f,Tubes=tubes.AsReadOnly(),
                        Priority=HellSchoolArchitecturePlan.Hash(zone.Id,lamp.Cell.y*map.Size+lamp.Cell.x,map.Seed,5101)});
                }
                foreach(var wall in zone.WallFaces)
                {
                    int tx=Math.Abs(wall.Normal.y),ty=Math.Abs(wall.Normal.x);
                    bool solid=true;
                    for(int i=-1;i<=1;i++)solid &= !map.IsWall(wall.Cell.x+i*tx,wall.Cell.y+i*ty) &&
                        map.IsWall(wall.Cell.x+i*tx+wall.Normal.x,wall.Cell.y+i*ty+wall.Normal.y) &&
                        zone.Cells.Contains(new Vector2Int(wall.Cell.x+i*tx,wall.Cell.y+i*ty));
                    if(!solid){result.RejectedWalls++;continue;}
                    var normal=new Vector3(wall.Normal.x,0,-wall.Normal.y);
                    var right=new Vector3(normal.z,0,-normal.x);
                    float height=arch.ScaleProfile.WallHeight;
                    var center=HellMapGenerator.CellCenter(wall.Cell.x,wall.Cell.y)+normal*.497f+Vector3.up*(height*.68f);
                    var half=right*1.35f+Vector3.up*(height*.14f);
                    var min=Vector3.Min(center-half,center+half)-new Vector3(.01f,.01f,.01f);
                    var max=Vector3.Max(center-half,center+half)+new Vector3(.01f,.01f,.01f);
                    bool occupied=layout.Items.Any(p=>HellSchoolPropPlacementPlanner.Overlap(min,max,p.Min,p.Max,.12f));
                    occupied |= openings.Any(q=>HellSchoolPropPlacementPlanner.Overlap(min,max,q.Item1,q.Item2,.12f));
                    if(occupied){result.RejectedWalls++;continue;}
                    sites.Add(new HellSchoolDynamicSite{Kind=HellSchoolDynamicKind.Shadow,ZoneId=zone.Id,Cell=wall.Cell,
                        Center=center,Right=right,Up=Vector3.up,Width=2.7f,Height=height*.28f,
                        Priority=HellSchoolArchitecturePlan.Hash(zone.Id,wall.Cell.y*map.Size+wall.Cell.x,map.Seed,5107)});
                }
            }
            // A small deterministic reusable library of sites, never a request to populate every wall.
            var selected=new List<HellSchoolDynamicSite>();
            foreach(var group in sites.GroupBy(s=>s.Kind)){
                int accepted=0;
                foreach(var site in group.OrderBy(s=>s.Priority).ThenBy(s=>s.Center.x).ThenBy(s=>s.Center.z)){
                    if(selected.Any(q=>q.Kind==site.Kind && (q.Center-site.Center).sqrMagnitude<16))continue;
                    selected.Add(site);if(++accepted==3)break;
                }
            }
            result.Sites=selected.OrderBy(s=>s.Priority).ThenBy(s=>s.Center.x).ThenBy(s=>s.Center.z).ToList().AsReadOnly();
            return result;
        }
    }

    public sealed class HellSchoolDynamicSettings
    {
        public float Warmup=30, MinimumInterval=90, IntervalVariation=30, MinimumDistance=4, MaximumDistance=12;
        public int MaximumEvents=3;
        public void Validate()
        {
            foreach(float f in new[]{Warmup,MinimumInterval,IntervalVariation,MinimumDistance,MaximumDistance})
                if(float.IsNaN(f)||float.IsInfinity(f)||f<0)throw new ArgumentOutOfRangeException();
            if(MinimumInterval<75 || Warmup<20 || MaximumDistance<=MinimumDistance || MaximumEvents<0 || MaximumEvents>3)
                throw new ArgumentOutOfRangeException();
        }
    }
    public enum HellSchoolDynamicPhase { Warming, Idle, Active, Fade }
    // Pure clock. All simulation time comes from paused gameplay deltaTime.
    public sealed class HellSchoolDynamicClock
    {
        public HellSchoolDynamicPhase Phase {get;private set;}=HellSchoolDynamicPhase.Warming;
        public HellSchoolDynamicSite Current {get;private set;}
        public int EventCount {get;private set;}
        public float Progress {get;private set;}
        public float Strength {get;private set;}
        readonly HellSchoolDynamicAnomalyPlan plan;
        readonly HellSchoolDynamicSettings settings;
        float elapsed,next,age,fadeStart;
        int attempt;
        public HellSchoolDynamicClock(HellSchoolDynamicAnomalyPlan plan,HellSchoolDynamicSettings settings=null)
        {
            this.plan=plan;this.settings=settings??new HellSchoolDynamicSettings();this.settings.Validate();
            next=this.settings.Warmup+Delay();
        }
        float Delay(){return settings.MinimumInterval+HellSchoolArchitecturePlan.Hash(attempt,0,plan.Seed,5119)%1000/1000f*settings.IntervalVariation;}
        public void Tick(float dt,bool enabled,bool safe,Vector3 player,Vector3 forward)
        {
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<0)throw new ArgumentOutOfRangeException(nameof(dt));
            if(dt==0)return;
            elapsed+=dt;
            if(Current!=null)
            {
                if((!enabled || !safe) && Phase!=HellSchoolDynamicPhase.Fade){Phase=HellSchoolDynamicPhase.Fade;age=0;fadeStart=Strength;}
                age+=dt;
                if(Phase==HellSchoolDynamicPhase.Fade){
                    Strength=fadeStart*Math.Max(0,1-age/.6f);
                    if(age>=.6f)Clear();
                    return;
                }
                Progress=Math.Min(1,age/3.2f);
                Strength=Envelope(Progress);
                if(Progress>=1)Clear();
                return;
            }
            Phase=elapsed<settings.Warmup?HellSchoolDynamicPhase.Warming:HellSchoolDynamicPhase.Idle;
            if(elapsed<next || !enabled)return;
            attempt++;next=elapsed+Delay();
            if(!safe || EventCount>=settings.MaximumEvents)return;
            for(int i=0;i<plan.Sites.Count;i++){
                var site=plan.Sites[(attempt+i-1)%plan.Sites.Count];
                var offset=site.Center-player;float distance=offset.magnitude;
                float dot=Vector3.Dot(offset.normalized,forward);
                if(distance<settings.MinimumDistance||distance>settings.MaximumDistance||dot>.90f)continue;
                Start(site);break;
            }
        }
        public static float Envelope(float t)
        {
            float x=t<.3f?t/.3f:t>.65f?(1-t)/.35f:1;
            x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);
        }
        public void Force(HellSchoolDynamicSite site){Start(site);}
        void Start(HellSchoolDynamicSite site){Current=site;age=0;Progress=Strength=0;Phase=HellSchoolDynamicPhase.Active;EventCount++;}
        public void Preview(float progress){if(Current==null)return;Progress=Math.Max(0,Math.Min(1,progress));Strength=Envelope(Progress);}
        public void Clear(){Current=null;Strength=Progress=0;Phase=HellSchoolDynamicPhase.Idle;}
    }
}
