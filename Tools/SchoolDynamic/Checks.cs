using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Globalization;
using UnityEngine;
using TaninSokuJigoku;
class DynamicChecks
{
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 static string Fingerprint(HellSchoolDynamicAnomalyPlan p){return string.Join(";",p.Sites.Select(s=>s.Kind+"/"+s.ZoneId+"/"+s.Cell+"/"+s.Center.x+"/"+s.Center.y+"/"+s.Center.z+"/"+s.Priority));}
 static void Main(){
  var csv=new StringBuilder("size,seed,profile,lamps,hesitation,shadows,rejectedLamps,rejectedWalls,planMs,maxVertices\n");
  var sites=new StringBuilder("size,seed,profile,kind,zone,cellX,cellY,x,y,z,priority\n");
  int count=0;double ticks=0;int tickCount=0;
  foreach(var map in HellSchoolAnalysisExporter.BuildTestMaps())
  foreach(var profile in new[]{HellSchoolScaleProfile.C,HellSchoolScaleProfile.Reference,HellSchoolScaleProfile.A}){
   var arch=HellSchoolArchitecturePlan.Build(map,profile);
   var layout=HellSchoolPropPlacementPlanner.Build(map,HellSchoolSpatialAnalyzer.Analyze(map),arch);
   string staticBefore=string.Join(";",HellSchoolInstitutionPlan.Build(layout).Records.Select(r=>r.Normal+"/"+r.Changed));
   var random=typeof(HellMapGenerator).GetField("random",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(map);
   var state=random.GetType().GetField("state",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
   object before=state.GetValue(random);
   var timer=System.Diagnostics.Stopwatch.StartNew();
   var plan=HellSchoolDynamicAnomalyPlan.Build(map,arch,layout);timer.Stop();double ms=timer.Elapsed.TotalMilliseconds;
   Check(Fingerprint(plan)==Fingerprint(HellSchoolDynamicAnomalyPlan.Build(map,arch,layout)),"Site fingerprint");
   Check(plan.Sites.Count<=6,"Candidate cap");
   Check(!map.IsTraining || plan.Sites.Count==0,"Training exclusion");
   foreach(var s in plan.Sites){
    Check(!map.IsWall(s.Cell.x,s.Cell.y),"Site walkable cell");
    if(s.Kind==HellSchoolDynamicKind.Hesitation)Check(s.Tubes.Count>0 && arch.Lamps.Any(l=>l.Cell.x==s.Cell.x && l.Cell.y==s.Cell.y),"Real lamp");
    Check(plan.Sites.All(q=>q==s || q.Kind!=s.Kind || (q.Center-s.Center).sqrMagnitude>=16),"Overlapping same-kind candidates");
    sites.AppendLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10}",map.Size,map.Seed,profile.Name,s.Kind,s.ZoneId,s.Cell.x,s.Cell.y,s.Center.x,s.Center.y,s.Center.z,s.Priority));
   }
   int meshes=Resources.FindObjectsOfTypeAll<Mesh>().Length,mats=Resources.FindObjectsOfTypeAll<Material>().Length,maxV=0;
   for(int cycle=0;cycle<20;cycle++){
    using(var view=new HellSchoolDynamicAnomalyView(plan,null,profile.WallHeight)){
     foreach(var site in plan.Sites){
      view.Clock.Force(site);view.Preview(.5f);maxV=Math.Max(maxV,view.VertexCount);
      Check(view.Clock.Strength==1 && view.VertexCount<=12,"Active plateau/mesh budget");
      float t=view.Clock.Progress;view.Tick(0,true,new Vector3(),Vector3.forward);
      Check(view.Clock.Progress==t,"Preview freeze");
      view.SetEnabled(false);Check(view.Clock.Current==null,"Off reset");
      view.SetEnabled(true);
     }
     view.Reset();
    }
    Check(Resources.FindObjectsOfTypeAll<Mesh>().Length==meshes && Resources.FindObjectsOfTypeAll<Material>().Length==mats,"Lifecycle");
   }
   float firstStart=-1;
   foreach(int fps in new[]{15,30,60,144}){
    var clock=new HellSchoolDynamicClock(plan);
    float started=-1;
    timer.Restart();
    for(int frame=0;frame<fps*600;frame++){
     var origin=plan.Sites.Count>0?plan.Sites[0].Center+Vector3.right*6:new Vector3();
     clock.Tick(1f/fps,true,true,origin,Vector3.forward);tickCount++;
     if(started<0 && clock.EventCount>0)started=(frame+1f)/fps;
     Check(clock.EventCount<=3 && clock.Strength>=0 && clock.Strength<=1,"Clock limits");
    }
    timer.Stop();ticks+=timer.Elapsed.TotalMilliseconds;
    if(firstStart<0)firstStart=started;
    Check(Math.Abs(started-firstStart)<.3f,"Framerate-dependent first event");
    Check(plan.Sites.Count==0 || clock.EventCount==3,"Natural clock");
    if(plan.Sites.Count>0){
     clock.Force(plan.Sites[0]);clock.Tick(1,false,false,new Vector3(),Vector3.forward);
     Check(clock.Current==null,"Cancelled event");
     clock.Force(plan.Sites[0]);clock.Tick(0,true,true,new Vector3(),Vector3.forward);Check(clock.Progress==0,"Pause clock");
     clock.Clear();Check(clock.Current==null,"Reset");
     var paused=new HellSchoolDynamicClock(plan);paused.Force(plan.Sites[0]);paused.Tick(.8f,true,true,new Vector3(),Vector3.forward);
     float level=paused.Strength;paused.Tick(0,true,false,new Vector3(),Vector3.forward);Check(paused.Strength==level,"Pause fade");
     paused.Tick(.1f,true,false,new Vector3(),Vector3.forward);Check(paused.Phase==HellSchoolDynamicPhase.Fade,"Safety fade");
     paused.Tick(.6f,true,false,new Vector3(),Vector3.forward);Check(paused.Current==null,"Fade restore");
     var blocked=new HellSchoolDynamicClock(plan);
     for(int n=0;n<600;n++)blocked.Tick(1,true,false,new Vector3(),Vector3.forward);
     Check(blocked.EventCount==0,"Unsafe start");
     var disabled=new HellSchoolDynamicClock(plan);
     for(int n=0;n<600;n++)disabled.Tick(1,false,true,new Vector3(),Vector3.forward);
     Check(disabled.EventCount==0,"Off start");
    }
   }
   Check(staticBefore==string.Join(";",HellSchoolInstitutionPlan.Build(layout).Records.Select(r=>r.Normal+"/"+r.Changed)),"Static information altered");
   Check(Equals(before,state.GetValue(random)),"Gameplay RNG changed");
   Check(Resources.FindObjectsOfTypeAll<Collider>().Length==0,"No new physics");
   csv.AppendLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6},{7},{8:F4},{9}",map.Size,map.Seed,profile.Name,arch.Lamps.Count,plan.Sites.Count(s=>s.Kind==HellSchoolDynamicKind.Hesitation),plan.Sites.Count(s=>s.Kind==HellSchoolDynamicKind.Shadow),plan.RejectedLamps,plan.RejectedWalls,ms,maxV));
   count++;
  }
  Directory.CreateDirectory("Artifacts/SchoolDynamic");
  File.WriteAllText("Artifacts/SchoolDynamic/audit.csv",csv.ToString());File.WriteAllText("Artifacts/SchoolDynamic/sites.csv",sites.ToString());
  Console.WriteLine("Passed "+count+" plans; 20 create/force/disable/release cycles; 15/30/60/144 FPS 600 seconds. Total simulated tick host ms="+ticks+" ticks="+tickCount);
 }
}
