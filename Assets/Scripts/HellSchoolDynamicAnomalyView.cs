using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    public sealed class HellSchoolDynamicAnomalyView : IDisposable
    {
        public HellSchoolLighting Lighting {get;set;}
        public HellSchoolDynamicAnomalyPlan Plan {get;}
        public HellSchoolDynamicClock Clock {get;private set;}
        public bool Enabled {get;private set;}=true;
        public bool PreviewFrozen {get;private set;}
        public int VertexCount {get;private set;}
        GameObject root;
        Mesh mesh;
        Material material;
        MeshRenderer renderer;
        HellSchoolDynamicSite displayed;
        readonly float ceiling;
        HellSchoolDynamicSettings settings=new HellSchoolDynamicSettings();
        public HellSchoolDynamicAnomalyView(HellSchoolDynamicAnomalyPlan plan,Transform parent,float ceiling)
        {
            Plan=plan;Clock=new HellSchoolDynamicClock(plan);this.ceiling=ceiling;
            try{
                var shader=Resources.Load<Shader>("HellSchoolDynamic");
                if(shader==null || !shader.isSupported)throw new InvalidOperationException("Missing SchoolDynamic shader");
                material=new Material(shader){name="SchoolDynamic_Low"};
                mesh=new Mesh{name="SchoolDynamic_ActiveOnly"};
                root=new GameObject("SchoolDynamic_Overlay");root.transform.SetParent(parent,false);
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;root.SetActive(false);
            }catch{Dispose();throw;}
        }
        public void Configure(HellSchoolDynamicSettings value)
        {
            if(value==null)throw new ArgumentNullException(nameof(value));
            value.Validate();settings=value;Reset();
        }
        public void SetEnabled(bool value){Enabled=value;PreviewFrozen=false;Clock.Clear();Draw();}
        public void Tick(float dt,bool safe,Vector3 player,Vector3 forward)
        {
            if(PreviewFrozen || root==null)return;
            Clock.Tick(dt,Enabled,safe,player,forward);
            try{Draw();}
            catch(Exception error){Clock.Clear();Enabled=false;Dispose();Debug.LogError("Dynamic school effect disabled: "+error.Message);}
        }
        public bool Force(HellSchoolDynamicKind kind,int index=0)
        {
            int count=0;
            foreach(var site in Plan.Sites)if(site.Kind==kind){
                if(count++!=index)continue;
                Clock.Force(site);Clock.Preview(.5f);PreviewFrozen=true;Draw();return true;
            }
            return false;
        }
        public void Preview(float progress){Clock.Preview(progress);PreviewFrozen=true;Draw();}
        public void Resume(){PreviewFrozen=false;}
        public void Reset(){Clock=new HellSchoolDynamicClock(Plan,settings);PreviewFrozen=false;Draw();}
        void Draw()
        {
            Lighting?.UpdateLamp(Clock.Current,Clock.Strength);
            if(root==null)return;
            var site=Clock.Current;
            if(site==null || Clock.Strength==0){root.SetActive(false);return;}
            if(displayed!=site){Build(site);displayed=site;}
            material.SetFloat("_Strength",Clock.Strength);
            material.SetFloat("_Progress",Clock.Progress);
            material.SetFloat("_Kind",(float)site.Kind);
            root.SetActive(true);
        }
        void Build(HellSchoolDynamicSite site)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
            Action<Vector3,Vector3,Vector3,Vector3,bool> quad=(a,b,c,d,tube)=>{
                int v=vertices.Count;vertices.AddRange(new[]{a,b,c,d});
                uv.AddRange(tube?new[]{new Vector2(-1,-1),new Vector2(-1,-1),new Vector2(-1,-1),new Vector2(-1,-1)}:
                    new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)});
                indices.AddRange(new[]{v,v+1,v+2,v,v+2,v+3});
            };
            if(site.Kind==HellSchoolDynamicKind.Hesitation)
                foreach(var q in site.Tubes)quad(q.A-Vector3.up*.001f,q.B-Vector3.up*.001f,q.C-Vector3.up*.001f,q.D-Vector3.up*.001f,true);
            var center=site.Center;
            if(site.Kind==HellSchoolDynamicKind.Hesitation)center.y=ceiling-.002f;
            var r=site.Right*(site.Width*.5f);var u=site.Up*(site.Height*.5f);
            quad(center-r-u,center-r+u,center+r+u,center+r-u,false);
            // Upload only when choosing a different site. Never rebuild the school chunks.
            mesh.Clear();mesh.SetVertices(vertices);mesh.uv=uv.ToArray();mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
            VertexCount=vertices.Count;
        }
        public void Dispose()
        {
            Lighting?.UpdateLamp(null,0);
            if(root!=null){root.SetActive(false);Release(root);root=null;}
            if(mesh!=null){Release(mesh);mesh=null;}
            if(material!=null){Release(material);material=null;}
            displayed=null;VertexCount=0;
        }
        static void Release(UnityEngine.Object value)
        {if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
    }
}
