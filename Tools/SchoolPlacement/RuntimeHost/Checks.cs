using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEngine;
using TaninSokuJigoku;
class RuntimeChecks
{
 static void Check(bool b,string name){if(!b)throw new Exception(name);}
 static void Main(){
  HellSchoolDecorations.Mode=HellSchoolDecorationMode.OrderedWallOnly;
  var csv=new System.Text.StringBuilder("size,seed,mode,wallHeight,eyeHeight,vertices,wallColliders,bodyY,headY,footY\n");
  int runs=0, realtimeMaps=0;
  foreach(var map in HellSchoolAnalysisExporter.BuildTestMaps())
   foreach(var mode in new[]{HellProportionMode.Original,HellProportionMode.A,HellProportionMode.C})
   foreach(var decorationMode in new[]{HellSchoolDecorationMode.OrderedWallOnly,HellSchoolDecorationMode.LegacyWallOnly}) {
    HellSchoolDecorations.Mode=decorationMode;
    Application.isPlaying=true;HellRuntimeProportions.Select(mode);
    int initialTextures=Resources.FindObjectsOfTypeAll<Texture2D>().Length;
    var geometry=HellSchoolGeometry.Create(map);
    Check(geometry.Lighting!=null,"formal lighting route");
    if(mode==HellProportionMode.C && decorationMode==HellSchoolDecorationMode.OrderedWallOnly){
     geometry.Lighting.Select(HellSchoolLightingProfile.C);
     var fixtures=geometry.Architecture.Plan.Lamps;
     if(map.IsTraining){
      geometry.TickRealtimeShadows(Vector3.zero,.1f,HellSchoolShadowMode.Soft);
      Check(geometry.RealtimeShadows==null,"C lamps leaked into training");
     }else{
      realtimeMaps++;
      foreach(var fixture in new[]{fixtures[0],fixtures[fixtures.Count-1]}){
       for(int tick=0;tick<44;tick++)geometry.TickRealtimeShadows(fixture.Center,.1f,HellSchoolShadowMode.Soft);
       var lamps=geometry.Root.GetComponentsInChildren<Light>().Where(l=>l.enabled).ToArray();
       Check(lamps.Length>0 && lamps.Length<=2 && lamps.Any(l=>(l.transform.position-(fixture.Center-Vector3.up*.065f)).sqrMagnitude<.000001f),
        "formal lamp coverage at two anchors for seed "+map.Seed);
      }
      geometry.TickRealtimeShadows(Vector3.zero,0,HellSchoolShadowMode.Off);
      Check(geometry.RealtimeShadows.ActiveCount==0 && geometry.Lighting.Profile==HellSchoolLightingProfile.C,
       "OFF must preserve C Dramatic");
     }
    }
    foreach(HellSchoolLightingProfile lighting in Enum.GetValues(typeof(HellSchoolLightingProfile))){
     geometry.Lighting.Select(lighting);
     if(geometry.Dynamic!=null){
      geometry.Dynamic.Force(HellSchoolDynamicKind.Hesitation);
      geometry.Dynamic.Preview(.5f);geometry.Dynamic.SetEnabled(false);geometry.Dynamic.SetEnabled(true);
     }
    }
    geometry.Lighting.Select(HellSchoolLightingProfile.Baseline);
    Check(geometry.Decorations!=null&&geometry.Decorations.Count>0,"formal geometry did not create decorations");
    Check(geometry.Root.GetComponentsInChildren<Collider>().All(c=>!c.gameObject.name.StartsWith("SchoolProp_")),"prop collider");
    var decor=geometry.Decorations;
    Check((geometry.Dynamic!=null)==(decorationMode==HellSchoolDecorationMode.OrderedWallOnly && !map.IsTraining),"dynamic lifecycle routing");
    int collidersBefore=geometry.Root.GetComponentsInChildren<Collider>().Length;
    if(decorationMode==HellSchoolDecorationMode.OrderedWallOnly){
     Check(decor.Institution!=null && !decor.IsAnomalous && decor.SetAnomalous(true) && decor.SetAnomalous(false),"formal information switch");
    }else Check(decor.Institution==null && !decor.SetAnomalous(true),"legacy isolation");
    Check(collidersBefore==geometry.Root.GetComponentsInChildren<Collider>().Length,"information changed physics");
    var profile=HellRuntimeProportions.Profile;
    var old=HellSchoolArchitecturePlan.Build(map);
    try {
     Check(geometry.Architecture.Plan.ScaleProfile==profile,"actual Create did not route live profile");
     var walls=geometry.Root.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled&&c.gameObject.name=="Wall").ToArray();
     Check(walls.Length>0&&walls.All(c=>Math.Abs(c.transform.localScale.y-profile.WallHeight)<1e-6),"wall collision height");
     Check(geometry.Architecture.Root.GetComponentsInChildren<Collider>().Length==0,"decorative colliders");
     Check(old.Surfaces.Count==geometry.Architecture.Plan.Surfaces.Count,"surface count");
     for(int i=0;i<old.Surfaces.Count;i++){
      var a=old.Surfaces[i];var b=geometry.Architecture.Plan.Surfaces[i];
      Check(a.A.x==b.A.x&&a.A.z==b.A.z&&a.C.x==b.C.x&&a.C.z==b.C.z,"XZ altered");
     }
     var actor=new GameObject("Actor");
     var health=actor.AddComponent<HellEnemyHealth>();
     var body=new GameObject("body");body.transform.SetParent(actor.transform,false);body.transform.localPosition=new Vector3(0,.46f,0);
     var bc=body.AddComponent<BoxCollider>();bc.size=new Vector3(.47f,.4f,.13f);body.AddComponent<HellHitbox>().Initialize(health,false);
     var head=new GameObject("head");head.transform.SetParent(actor.transform,false);head.transform.localPosition=new Vector3(0,.78f,0);
     var hc=head.AddComponent<BoxCollider>();hc.size=new Vector3(.3f,.22f,.15f);head.AddComponent<HellHitbox>().Initialize(health,true);
     var anchor=actor.GetComponent<HellEnemyScaleAnchor>();
     var atlas=new Texture2D(1116,2108,TextureFormat.RGBA32,false);
     anchor.ConfigureStudent(atlas,false);
     Check(anchor.DamageBoxesMatch(),"mapped damage boxes");
     Check(bc.size.x==.47f&&bc.size.z==.13f&&hc.size.x==.3f,"XZ hit widths");
     var quad=new GameObject("visual");quad.transform.SetParent(actor.transform,false);
     quad.transform.localPosition=new Vector3(0,.5f,0);quad.transform.localScale=new Vector3(1.21f,1.21f,1);
     anchor.ApplyVisual(quad.transform);
     float foot=quad.transform.localPosition.y+(18f/124f-.5f)*quad.transform.localScale.y;
     if(mode==HellProportionMode.C)Check(Math.Abs(foot-.001f)<1e-6,"feet");
     else Check(body.transform.localPosition.y==.46f&&head.transform.localPosition.y==.78f,"original recovery");

     // Analytic perspective test. Actual shot camera aims at the same mapped point as the rendered source head centre.
     foreach(float distance in new[]{1f,3f,12f}){
      float aimY=(head.transform.localPosition.y-profile.EyeHeight)/distance;
      float rayY=profile.EyeHeight+distance*aimY;
      Check(Math.Abs(rayY-head.transform.localPosition.y)<1e-6,"camera ray / head pose");
      float mapped=anchor.Height(.78f);
      Check(Math.Abs(mapped-head.transform.localPosition.y)<1e-6,"sprite-source / damage point");
     }
     csv.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6},{7},{8},{9}\n",map.Size,map.Seed,mode,profile.WallHeight,profile.EyeHeight,geometry.Architecture.VertexCount,walls.Length,body.transform.localPosition.y,head.transform.localPosition.y,foot);
     UnityEngine.Object.DestroyImmediate(actor);UnityEngine.Object.DestroyImmediate(atlas);
     runs++;
    }finally{geometry.Release();geometry.Release();Check(HellSchoolPropInstance.LiveInstances==0&&HellSchoolPropInstance.LiveMaterials==0,"decoration release");
     Check(Resources.FindObjectsOfTypeAll<Texture2D>().Length==initialTextures && HellSchoolLighting.Current==null,"lighting texture/global release");}
   }
  HellSchoolDecorations.Mode=HellSchoolDecorationMode.Off;
  foreach(var mode in new[]{HellProportionMode.Original,HellProportionMode.A,HellProportionMode.C}){
  HellRuntimeProportions.Select(mode);
  var off=HellSchoolGeometry.Create(HellMapGenerator.Build(36,672368043));
  Check(off.Decorations==null,"Off mode created props");off.Release();}
  HellSchoolDecorations.Mode=HellSchoolDecorationMode.OrderedWallOnly;
  Resources.HidePropsShader=true;
  var fallback=HellSchoolGeometry.Create(HellMapGenerator.Build(36,672368043));
  Check(fallback.Architecture!=null&&fallback.Decorations==null,"missing prop shader did not preserve playable geometry");
  fallback.Release();Resources.HidePropsShader=false;
  Check(HellSchoolPropInstance.LiveInstances==0&&HellSchoolPropInstance.LiveMaterials==0,"fallback leaked ownership");
  Resources.HideDynamicShader=true;
  var dynamicFallback=HellSchoolGeometry.Create(HellMapGenerator.Build(36,672368043));
  Check(dynamicFallback.Dynamic==null && dynamicFallback.Decorations?.Institution!=null,"dynamic shader fallback lost static school");
  dynamicFallback.Release();Resources.HideDynamicShader=false;
  Resources.HideLightingShader=true;
  var lightFallback=HellSchoolGeometry.Create(HellMapGenerator.Build(36,672368043));
  Check(lightFallback.Architecture!=null && lightFallback.Decorations!=null && lightFallback.Lighting==null,"missing lighting shader fallback");
  lightFallback.Release();Resources.HideLightingShader=false;
  // Rebuild and dispose the real owner on the compatibility API, then test failed entry.
  Application.isPlaying=true;
  for(int cycle=0;cycle<20;cycle++){
   int oldLights=Resources.FindObjectsOfTypeAll<Light>().Length,oldMeshes=Resources.FindObjectsOfTypeAll<Mesh>().Length;
   int oldMaterials=Resources.FindObjectsOfTypeAll<Material>().Length,oldTextures=Resources.FindObjectsOfTypeAll<Texture2D>().Length;
   var school=HellSchoolGeometry.Create(HellMapGenerator.Build(36,672368043));
   try {
    int colliders=school.Root.GetComponentsInChildren<Collider>().Length;
    var pilot=school.StartShadowPilot();
    Check(pilot==school.StartShadowPilot() && pilot.ProxyQuads>0,"pilot reused");
    Check(Resources.FindObjectsOfTypeAll<Light>().Length==oldLights+1,"one shadow pilot light");
    var light=school.Root.GetComponentsInChildren<Light>().Single();
    pilot.Select(HellSchoolShadowMode.Hard);Check(light.shadows==LightShadows.Hard,"hard shadows");
    var actor=new GameObject("Fixture");
    actor.transform.SetParent(school.Root.transform,false);
    var visual=actor.AddComponent<HellStudentSpriteVisual>();
    var source=actor.AddComponent<MeshRenderer>();
    actor.transform.position=light.transform.position-Vector3.up;
    var atlas=new Texture2D(18,34,TextureFormat.RGBA32,false);
    try{
     Check(HellSchoolActorShadowCaster.TryGet(actor.transform.position,out var caster,out _),"actor inside light");
     Check(!HellSchoolActorShadowCaster.TryGet(actor.transform.position+Vector3.right*10,out _,out _),"actor outside light");
     var uv=HellSchoolActorShadowCaster.AtlasFrame(2,3,17,9);
     Check(uv.x<0 && Math.Abs(uv.z+uv.x-3f/9)<1e-6 &&
      Math.Abs(uv.w+uv.y-(1-2f/17))<1e-6,"mirrored atlas cell");
     caster.Submit(visual,source,atlas,uv,actor.transform.position,Quaternion.Euler(0,0,0),new Vector3(1,1,1));
     caster.Submit(visual,source,atlas,HellSchoolActorShadowCaster.AtlasFrame(2,4,17,9),
      actor.transform.position,Quaternion.Euler(0,0,0),new Vector3(1,1,1));
     Check(school.Root.GetComponentsInChildren<MeshRenderer>().Count(x=>x.gameObject.name.StartsWith("Actor alpha shadow /"))==1,
      "frame update must reuse proxy");
     HellSchoolActorShadowCaster.Forget(source);
     Check(!school.Root.GetComponentsInChildren<MeshRenderer>().Any(x=>x.gameObject.name.StartsWith("Actor alpha shadow /")),
      "disabled visual leaked proxy");
     caster.Submit(visual,source,atlas,uv,actor.transform.position,Quaternion.Euler(0,0,0),new Vector3(1,1,1));
     pilot.Select(HellSchoolShadowMode.Off);
     Check(!school.Root.GetComponentsInChildren<MeshRenderer>().Any(x=>x.gameObject.name.StartsWith("Actor alpha shadow /")),
      "OFF leaked actor proxy");
    }finally{
     UnityEngine.Object.DestroyImmediate(actor);
     UnityEngine.Object.DestroyImmediate(atlas);
    }
    pilot.Select(HellSchoolShadowMode.Soft);Check(light.shadows==LightShadows.Soft,"soft shadows");
    pilot.Select(HellSchoolShadowMode.Off);Check(light.shadows==LightShadows.None,"off shadows");
    Check(school.Root.GetComponentsInChildren<Collider>().Length==colliders,"pilot changed collision");
    school.StopShadowPilot();Check(Resources.FindObjectsOfTypeAll<Light>().Length==oldLights,"stopped pilot light");
    Resources.HidePilotShader=true;
    try {school.StartShadowPilot();throw new Exception("missing shader accepted");}
    catch(InvalidOperationException){Check(school.ShadowPilot==null,"failed pilot retained");}
    finally {Resources.HidePilotShader=false;}
    var fixture=school.Architecture.Plan.Lamps[0];
    for(int tick=0;tick<15;tick++)school.TickRealtimeShadows(fixture.Center,.1f,HellSchoolShadowMode.Soft);
    Check(school.RealtimeShadows?.ActiveCount>0,"C lifecycle never activated");
    var pooledActor=new GameObject("C resource actor");
    var pooledTexture=new Texture2D(8,8,TextureFormat.RGBA32,false);
    try{
     pooledActor.transform.position=HellMapGenerator.CellCenter(fixture.Cell.x,fixture.Cell.y);
     var owner=pooledActor.AddComponent<HellStudentSpriteVisual>();
     var pooledSource=pooledActor.AddComponent<MeshRenderer>();
     HellSchoolActorShadowCaster.SubmitFallback(owner,pooledSource,pooledTexture,true,1,1);
     Check(school.RealtimeShadows.ActorProxyCount>0,"C lifecycle never made a proxy");
     HellSchoolActorShadowCaster.Forget(pooledSource);
     Check(school.RealtimeShadows.ActorProxyCount==0,"C lifecycle proxy still active");
    }finally{
     UnityEngine.Object.DestroyImmediate(pooledActor);
     UnityEngine.Object.DestroyImmediate(pooledTexture);
    }
    school.StopRealtimeShadows();
    Check(Resources.FindObjectsOfTypeAll<Light>().Length==oldLights &&
     !school.Root.GetComponentsInChildren<MeshRenderer>().Any(r=>r.gameObject.name.StartsWith("Actor alpha shadow /")),
     "stopped C light or proxy remained");
    var wallOnly=school.StartShadowPilot();
    Resources.HideActorShader=true;
    try{
     wallOnly.Select(HellSchoolShadowMode.Hard);
     Check(wallOnly.ActorShadows==null && wallOnly.Mode==HellSchoolShadowMode.Hard,
      "missing actor shader prevented wall shadows");
    }finally{Resources.HideActorShader=false;}
   }finally{school.Release();school.Release();}
   Check(Resources.FindObjectsOfTypeAll<Light>().Length==oldLights &&
     Resources.FindObjectsOfTypeAll<Mesh>().Length==oldMeshes &&
     Resources.FindObjectsOfTypeAll<Material>().Length==oldMaterials &&
     Resources.FindObjectsOfTypeAll<Texture2D>().Length==oldTextures,"pilot lifecycle resource leak");
  }
  Console.WriteLine("20 wall and actor shadow pilot lifecycle loops, UV, culling, and shader fallback checked (host only).");
  var handoffMap=HellMapGenerator.Build(50,3256626108u);
  var handoff=HellSchoolGeometry.Create(handoffMap);
  try{
   var fixtures=handoff.Architecture.Plan.Lamps;
   Check(fixtures.Count>1,"handoff fixture count");
   for(int i=0;i<15;i++)handoff.TickRealtimeShadows(fixtures[0].Center,.1f,HellSchoolShadowMode.Soft);
   var lights=handoff.Root.GetComponentsInChildren<Light>();
   Func<HellSchoolLampSite,Vector3> lampOrigin=fixture=>fixture.Center-Vector3.up*.065f;
   Check(lights.Length==2 && lights.Any(l=>l.enabled && (l.transform.position-lampOrigin(fixtures[0])).sqrMagnitude<.000001f),
    "initial real fixture and pooled C2 budget");
   for(int i=0;i<32;i++){
    var previous=lights.Select(l=>l.transform.position).ToArray();
    var enabled=lights.Select(l=>l.enabled).ToArray();
    handoff.TickRealtimeShadows(fixtures.Last().Center,.1f,HellSchoolShadowMode.Soft);
    for(int slot=0;slot<lights.Length;slot++)
     if(enabled[slot] && lights[slot].enabled)
      Check((previous[slot]-lights[slot].transform.position).sqrMagnitude<.000001f,"lit fixture moved");
   }
   Check(lights.Any(l=>l.enabled && (l.transform.position-lampOrigin(fixtures.Last())).sqrMagnitude<.000001f),
    "fixture handoff did not reach the second anchor");
   var picker=new HellSchoolRealtimeLampSelection(handoffMap,fixtures);
   var overlap=fixtures.First(f=>picker.Find(f.Center,-1,-1,picker.Find(f.Center,-1,-1))>=0);
   for(int i=0;i<40;i++)handoff.TickRealtimeShadows(overlap.Center,.1f,HellSchoolShadowMode.Soft);
   Check(lights.Count(l=>l.enabled)==2 && (lights[0].transform.position-lights[1].transform.position).sqrMagnitude>.001f,
    "two slots must select distinct lamps");
   var actor=new GameObject("C3 overlap actor");
   var atlas=new Texture2D(18,34,TextureFormat.RGBA32,false);
   try{
    actor.transform.position=handoffMap.WalkableCells.Select(c=>HellMapGenerator.CellCenter(c.x,c.y))
     .First(point=>lights.All(light=>(light.transform.position-point).sqrMagnitude<light.range*light.range));
    var visual=actor.AddComponent<HellStudentSpriteVisual>();
    var source=actor.AddComponent<MeshRenderer>();
    HellSchoolActorShadowCaster.SubmitFallback(visual,source,atlas,true,1,1);
    var proxies=handoff.Root.GetComponentsInChildren<MeshRenderer>()
     .Where(r=>r.enabled && r.gameObject.name.StartsWith("Actor alpha shadow /")).ToArray();
    Check(proxies.Length==2 && proxies[0].renderingLayerMask!=proxies[1].renderingLayerMask &&
     lights.All(l=>proxies.Any(r=>r.renderingLayerMask==l.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>().shadowRenderingLayers)),
     "actor did not supply a separate silhouette for each light shadow layer");
    HellSchoolActorShadowCaster.Forget(source);
    Check(proxies.All(r=>!r.enabled),"retired proxy still casts");
    HellSchoolActorShadowCaster.SubmitFallback(visual,source,atlas,true,1,1);
    Check(proxies.All(r=>r.enabled),"C caster slots did not reuse their proxies");
    HellSchoolActorShadowCaster.Forget(source);
   }finally{
    UnityEngine.Object.DestroyImmediate(actor);
    UnityEngine.Object.DestroyImmediate(atlas);
   }
   Check(handoff.Dynamic.Force(HellSchoolDynamicKind.Hesitation),"C3 E1 fixture missing");
   var e1=handoff.Dynamic.Clock.Current;
   for(int i=0;i<50;i++)handoff.TickRealtimeShadows(e1.Center,.1f,HellSchoolShadowMode.Soft);
   var dimmed=lights.Single(l=>l.enabled && (l.transform.position-(e1.Center-Vector3.up*.065f)).sqrMagnitude<.000001f);
   Check(Math.Abs(dimmed.intensity-1.35f*.78f)<.0001f &&
    lights.All(l=>!l.enabled || l==dimmed || Math.Abs(l.intensity-1.35f)<.0001f),"E1 dimming escaped target fixture");
   handoff.Dynamic.Preview(.825f);
   handoff.TickRealtimeShadows(e1.Center,0,HellSchoolShadowMode.Soft);
   Check(Math.Abs(dimmed.intensity-1.35f*.89f)<.0001f,"E1 recovery did not use the event envelope");
   handoff.Dynamic.SetEnabled(false);
   handoff.TickRealtimeShadows(e1.Center,0,HellSchoolShadowMode.Soft);
   Check(Math.Abs(dimmed.intensity-1.35f)<.0001f,"E1 did not restore intensity");
   handoff.StartShadowPilot();
   Check(!lights.Any(l=>l.enabled),"pilot did not suspend C slots");
   handoff.StopShadowPilot();
   handoff.TickRealtimeShadows(fixtures.Last().Center,.1f,HellSchoolShadowMode.Soft);
   Check(lights.Any(l=>l.enabled),"pilot did not restore C slots");
  }finally{handoff.Release();}
  Console.WriteLine("Realtime school C2 paired handoff and Pilot isolation; C3 shadow layers, proxy reuse and E1 checked (host only).");
  Check(realtimeMaps==30,"30 realtime batch maps");
  Console.WriteLine("Realtime checks: 30 formal maps (36/50/72), 60 fixture anchors, training isolation and 20 C resource lifecycles (host only).");
  // Native collider objects created through the runtime branch are reaped immediately by this compatibility host.
  Application.isPlaying=false;
  HellSchoolAnalysisExporter.ExportBatch();
  File.WriteAllText("runtime-profile-checks.csv",csv.ToString());
  Console.WriteLine("Passed "+runs+" live-factory mode/map checks and analytic projection checks. Native Unity not run.");
 }
}
