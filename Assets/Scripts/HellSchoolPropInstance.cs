using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    public sealed class HellSchoolPropInstance : IDisposable
    {
        public GameObject Root { get; private set; }
        public HellSchoolPropDescription Description { get; private set; }
        public int VertexCount { get; private set; }
        public static int LiveInstances { get; private set; }
        public static int LiveMaterials => shared!=null?1:0;
        private static Material shared;
        private Mesh mesh;
        private bool acquired;

        public static HellSchoolPropInstance Create(HellSchoolPropParameters parameters,Transform parent=null)
        {
            return CreateMesh(HellSchoolPropFactory.Build(parameters),parent);
        }
        public static HellSchoolPropInstance Backdrop(float wallHeight)
        {
            var data=new HellSchoolPropMesh {Description=new HellSchoolPropDescription()};
            var floor=new Color32(96,106,99,255);
            data.Quad(new Vector3(-4,0,-2),new Vector3(-4,0,2),new Vector3(4,0,2),new Vector3(4,0,-2),floor);
            data.Quad(new Vector3(-4,0,1),new Vector3(-4,wallHeight,1),new Vector3(4,wallHeight,1),new Vector3(4,0,1),new Color32(168,174,154,255));
            return CreateMesh(data,null);
        }
        private static HellSchoolPropInstance CreateMesh(HellSchoolPropMesh data,Transform parent)
        {
            var instance=new HellSchoolPropInstance {Description=data.Description};
            try
            {
                if(shared==null){
                    var shader=Resources.Load<Shader>("HellSchoolProps");
                    if(shader==null || !shader.isSupported)throw new InvalidOperationException("Missing/unsupported HellSchoolProps shader.");
                    var litShader=Resources.Load<Shader>("HellSchoolPropsLighting");
                    if(litShader!=null && litShader.isSupported)shader=litShader;
                    shared=new Material(shader){name="SchoolProps_Shared"};
                }
                instance.acquired=true;LiveInstances++;
                instance.mesh=new Mesh {name="SchoolProp_"+data.Description.Kind};
                instance.mesh.SetVertices(data.vertices);
                instance.mesh.SetColors(data.colors);
                instance.mesh.SetTriangles(data.triangles,0);
                instance.mesh.RecalculateNormals();instance.mesh.RecalculateBounds();
                instance.VertexCount=data.vertices.Count;
                instance.Root=new GameObject(instance.mesh.name);
                instance.Root.transform.SetParent(parent,false);
                instance.Root.AddComponent<MeshFilter>().sharedMesh=instance.mesh;
                var renderer=instance.Root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=shared;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                return instance;
            }
            catch {instance.Dispose();throw;}
        }
        public void Dispose()
        {
            if(Root!=null){Root.SetActive(false);Release(Root);Root=null;}
            if(mesh!=null){Release(mesh);mesh=null;}
            if(acquired){LiveInstances--;acquired=false;}
            if(LiveInstances==0 && shared!=null){Release(shared);shared=null;}
        }
        private static void Release(UnityEngine.Object value)
        {
            if(Application.isPlaying)UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
