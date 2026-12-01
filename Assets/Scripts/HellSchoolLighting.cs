using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    // One formal map owns global shader data. Previews never register as Current.
    public sealed class HellSchoolLighting : IDisposable
    {
        public static HellSchoolLighting Current {get;private set;}
        // User-approved fourth lighting choice: C Dramatic (distinct from proportion C).
        static HellSchoolLightingProfile selected=HellSchoolLightingProfile.C;
        public HellSchoolLightingProfile Profile {get;private set;}
        public HellSchoolLightingField Field {get;}
        public int TextureCount => disposed?0:1+patches.Count;
        sealed class Patch {public Texture2D Texture;public Color32[] Pixels;public int X,Y,Cells;}
        readonly Dictionary<Vector2Int,Patch> patches=new Dictionary<Vector2Int,Patch>();
        readonly Texture2D texture;
        Patch activePatch;
        HellSchoolDynamicSite lastSite;
        float strength;
        bool disposed;

        public HellSchoolLighting(HellMapGenerator map,HellSchoolArchitecturePlan arch)
        {
            foreach(var name in new[]{"HellSchoolArchitectureLighting","HellSchoolPropsLighting"}){
                var shader=Resources.Load<Shader>(name);
                if(shader==null || !shader.isSupported)throw new InvalidOperationException("Missing lighting shader "+name);
            }
            Field=new HellSchoolLightingField(map,arch);
            try{
                texture=NewTexture(Field.Width,Field.CopyPixels(),"SchoolLightField_ABC");
                Current=this;Select(selected);
            }catch{Dispose();throw;}
        }
        static Texture2D NewTexture(int width,Color32[] data,string name)
        {
            var result=new Texture2D(width,width,TextureFormat.RGBA32,false,true){name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            try{result.SetPixels32(data);result.Apply(false,true);return result;}
            catch{Release(result);throw;}
        }
        public void Select(HellSchoolLightingProfile profile)
        {
            if(!Enum.IsDefined(typeof(HellSchoolLightingProfile),profile))throw new ArgumentOutOfRangeException(nameof(profile));
            Profile=selected=profile;
            if(Current!=this || disposed)return;
            var p=HellSchoolLightingParameters.For(profile);
            Shader.SetGlobalFloat("_HellLightingEnabled",profile==HellSchoolLightingProfile.Baseline?0:1);
            Shader.SetGlobalFloat("_HellLightingChannel",Math.Max(0,(int)profile-1));
            Shader.SetGlobalVector("_HellLightingParams",new Vector4(p.Ambient,p.Gain,p.Occlusion,p.MinimumEnemyVisibility));
            Shader.SetGlobalTexture("_HellLightField",texture);
            Shader.SetGlobalVector("_HellLightBounds",new Vector4(0,0,Field.Size,Field.Width));
            UpdateLamp(lastSite,strength);
        }
        internal const float HesitationDim = .22f;

        public void UpdateLamp(HellSchoolDynamicSite site,float amount)
        {
            lastSite=site;strength=amount;activePatch=null;
            if(Current!=this || disposed)return;
            Shader.SetGlobalFloat("_HellLampDim",0);
            if(Profile==HellSchoolLightingProfile.Baseline || site==null || site.Kind!=HellSchoolDynamicKind.Hesitation || amount<=0)return;
            Patch patch;
            if(!patches.TryGetValue(site.Cell,out patch)){
                int x,y,cells;var pixels=Field.LampPixels(site.Cell,out x,out y,out cells);
                patch=new Patch{Pixels=pixels,X=x,Y=y,Cells=cells};
                patch.Texture=NewTexture(cells*2,pixels,"SchoolLightField_Event");
                patches.Add(site.Cell,patch);
            }
            activePatch=patch;
            Shader.SetGlobalTexture("_HellDynamicField",patch.Texture);
            Shader.SetGlobalVector("_HellDynamicBounds",new Vector4(patch.X,patch.Y,patch.Cells,patch.Cells*2));
            Shader.SetGlobalFloat("_HellLampDim",HesitationDim*amount);
        }
        public float Sample(Vector3 world,bool actor=false,bool boss=false)
        {
            if(Profile==HellSchoolLightingProfile.Baseline)return 1;
            var p=HellSchoolLightingParameters.For(Profile);
            var pixel=HellSchoolLightingField.SamplePixels(Field.PixelData,Field.Size,0,0,world);
            float light=HellSchoolLightingField.Channel(pixel,(int)Profile-1)*8;
            if(activePatch!=null)light-=HellSchoolLightingField.Channel(
                HellSchoolLightingField.SamplePixels(activePatch.Pixels,activePatch.Cells,activePatch.X,activePatch.Y,world),(int)Profile-1)*8*HesitationDim*strength;
            float value=(p.Ambient+p.Gain*HellSchoolLightingField.Response(light))*(1-p.Occlusion*pixel.a/255f);
            return actor?HellSchoolLightingField.ProtectActor(value,boss?.88f:p.MinimumEnemyVisibility):value;
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            if(Current==this){Shader.SetGlobalFloat("_HellLightingEnabled",0);Shader.SetGlobalFloat("_HellLampDim",0);Shader.SetGlobalTexture("_HellLightField",null);Shader.SetGlobalTexture("_HellDynamicField",null);Current=null;}
            if(texture!=null)Release(texture);
            foreach(var p in patches.Values)Release(p.Texture);
            patches.Clear();activePatch=null;
        }
        static void Release(UnityEngine.Object value)
        {if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
    }
}
