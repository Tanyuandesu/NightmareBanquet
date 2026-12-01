using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using UnityEngine;
using TaninSokuJigoku;
class LightingChecks
{
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 static string Hash(HellSchoolLightingField field)
 {
  using(var hash=System.Security.Cryptography.SHA256.Create()){
   byte[] b=field.Pixels.SelectMany(c=>new[]{c.r,c.g,c.b,c.a}).ToArray();
   return BitConverter.ToString(hash.ComputeHash(b)).Replace("-","");
  }
 }
 static void Main()
 {
  Directory.CreateDirectory("Artifacts/SchoolLighting");
  var csv=new StringBuilder("size,seed,profile,proportion,lamps,textureBytes,buildMs,min,max,enemyMin,fingerprint\n");
  var samples=new StringBuilder("size,seed,profile,cellX,cellY,environment,actor,boss,dynamicActor\n");
  foreach(var map in HellSchoolAnalysisExporter.BuildTestMaps())
  foreach(var proportion in new[]{HellSchoolScaleProfile.C,HellSchoolScaleProfile.Reference,HellSchoolScaleProfile.A})
  {
   var arch=HellSchoolArchitecturePlan.Build(map,proportion);
   var random=typeof(HellMapGenerator).GetField("random",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(map);
   var state=random.GetType().GetField("state",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   var rng=state.GetValue(random);
   var timer=System.Diagnostics.Stopwatch.StartNew();
   var field=new HellSchoolLightingField(map,arch);timer.Stop();
   string fingerprint=Hash(field);
   Check(fingerprint==Hash(new HellSchoolLightingField(map,arch)),"Non deterministic field");
   // Every single-lamp patch must be zero behind blocked rays. Checks source semantic, not only final clamped brightness.
   foreach(var lamp in arch.Lamps){
    int x,y,n;var data=field.LampPixels(lamp.Cell,out x,out y,out n);
    for(int py=0;py<n*2;py++)for(int px=0;px<n*2;px++){
     var c=data[py*n*2+px];
     if(c.r+c.g+c.b>0){
      // Independent fine-step traversal checks lit rays against the authoritative grid.
      float ax=lamp.Cell.x+.5f,ay=lamp.Cell.y+.5f,bx=x+(px+.5f)/2,by=y+(py+.5f)/2;
      for(int step=0;step<=400;step++){
       float t=step/400f;
       Check(!map.IsWall((int)Math.Floor(ax+(bx-ax)*t),(int)Math.Floor(ay+(by-ay)*t)),"Independent wall ray");
      }
     }
     if(!field.Visible(lamp.Cell,x+(px+.5f)/2,y+(py+.5f)/2))Check(c.r==0 && c.g==0 && c.b==0,"Light through wall");
    }
   }
   foreach(HellSchoolLightingProfile profile in Enum.GetValues(typeof(HellSchoolLightingProfile))){
    float low=float.MaxValue,high=0,enemyLow=float.MaxValue;
    using(var view=new HellSchoolLighting(map,arch)){
     view.Select(profile);
     foreach(var c in map.WalkableCells){
      var pos=HellMapGenerator.CellCenter(c.x,c.y);
      float value=view.Sample(pos),actor=view.Sample(pos,true),boss=view.Sample(pos,true,true);
      low=Math.Min(low,value);high=Math.Max(high,value);enemyLow=Math.Min(enemyLow,actor);
      Check(actor>=HellSchoolLightingParameters.For(profile).MinimumEnemyVisibility && boss>=.88f,"Actor safety floor");
      if(profile==HellSchoolLightingProfile.Baseline)Check(value==1 && actor==1,"Baseline recovery");
     }
     foreach(var lamp in arch.Lamps.Take(1)){
      var site=new HellSchoolDynamicSite{Kind=HellSchoolDynamicKind.Hesitation,Cell=lamp.Cell};
      var pos=HellMapGenerator.CellCenter(lamp.Cell.x,lamp.Cell.y);
      float normal=view.Sample(pos,true);
      view.UpdateLamp(site,1);float changed=view.Sample(pos,true);
      Check(changed<=normal,"Lamp dim increased light");
      view.UpdateLamp(null,0);Check(view.Sample(pos,true)==normal,"Dynamic did not restore");
      samples.AppendLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5:F4},{6:F4},{7:F4},{8:F4}",
        map.Size,map.Seed,profile,lamp.Cell.x,lamp.Cell.y,view.Sample(pos),normal,view.Sample(pos,true,true),changed));
     }
    }
    csv.AppendLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6:F3},{7:F4},{8:F4},{9:F4},{10}",
     map.Size,map.Seed,profile,proportion.Name,arch.Lamps.Count,field.Width*field.Width*4,timer.Elapsed.TotalMilliseconds,low,high,enemyLow,fingerprint));
   }
   int textures=Resources.FindObjectsOfTypeAll<Texture2D>().Length,materials=Resources.FindObjectsOfTypeAll<Material>().Length;
   for(int i=0;i<20;i++){
    using(var view=new HellSchoolLighting(map,arch)){
     foreach(HellSchoolLightingProfile p in Enum.GetValues(typeof(HellSchoolLightingProfile))){
      view.Select(p);
      foreach(var lamp in arch.Lamps.Take(3))view.UpdateLamp(new HellSchoolDynamicSite{Kind=HellSchoolDynamicKind.Hesitation,Cell=lamp.Cell},1);
      view.UpdateLamp(null,0);
     }
     Check(view.TextureCount<=4,"Unbounded event textures");
    }
    Check(HellSchoolLighting.Current==null && Shader.Globals["_HellLightingEnabled"]==0,"Global light leak");
    Check(Resources.FindObjectsOfTypeAll<Texture2D>().Length==textures && Resources.FindObjectsOfTypeAll<Material>().Length==materials,"Resource leak");
   }
   Check(Equals(rng,state.GetValue(random)),"Map RNG changed");
   Check(Resources.FindObjectsOfTypeAll<Collider>().Length==0,"Added collider");
  }
  File.WriteAllText("Artifacts/SchoolLighting/audit.csv",csv.ToString());
  File.WriteAllText("Artifacts/SchoolLighting/samples.csv",samples.ToString());
  Console.WriteLine("Passed 31 maps x 3 proportions x 4 profiles; wall occlusion, determinism, enemy floors, dynamic recovery; 1860 lifecycle loops.");
 }
}
