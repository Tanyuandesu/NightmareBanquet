using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>Owns visual-only meshes, shared materials and procedural textures for one map.</summary>
    public sealed class HellSchoolArchitecture
    {
        public GameObject Root { get; private set; }
        public HellSchoolArchitecturePlan Plan { get; private set; }
        public int MeshCount => meshes.Count;
        public int MaterialCount => materials.Count;
        public int TextureCount => textures.Count;
        public int VertexCount { get; private set; }

        private readonly List<MeshRenderer> chunkRenderers = new List<MeshRenderer>();
        private readonly List<int> chunkMaterialSlots = new List<int>();
        private readonly List<Material> pilotMaterials = new List<Material>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Texture2D> textures = new List<Texture2D>();

        public static HellSchoolArchitecture Create(HellSchoolArchitecturePlan plan, Transform parent)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            var view = new HellSchoolArchitecture { Plan=plan };
            try { view.Build(parent); return view; }
            catch { view.Release(); throw; }
        }

        private void Build(Transform parent)
        {
            Root = new GameObject("SchoolArchitecture_V" + HellSchoolArchitecturePlan.Version);
            Root.transform.SetParent(parent,false);
            var shader = Resources.Load<Shader>("HellSchoolArchitecture");
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("SchoolArchitecture shader is missing or unsupported.");
            var litShader=Resources.Load<Shader>("HellSchoolArchitectureLighting");
            if(litShader!=null && litShader.isSupported)shader=litShader;
            NewMaterial(shader, "Paint", PaintTexture());
            NewMaterial(shader, "Linoleum", TileTexture(false));
            NewMaterial(shader, "AcousticCeiling", TileTexture(true));

            int chunkColumns = (Plan.Size+HellSchoolArchitecturePlan.ChunkSize-1)/HellSchoolArchitecturePlan.ChunkSize;
            var chunks = new SortedDictionary<int,List<HellSchoolSurface>>();
            foreach (var surface in Plan.Surfaces)
            {
                int key = ((surface.AnchorY/HellSchoolArchitecturePlan.ChunkSize)*chunkColumns+
                    surface.AnchorX/HellSchoolArchitecturePlan.ChunkSize)*3+surface.MaterialIndex;
                if (!chunks.TryGetValue(key,out var list))
                {
                    list = new List<HellSchoolSurface>();
                    chunks.Add(key,list);
                }
                list.Add(surface);
            }
            foreach (var pair in chunks)
            {
                // 4 vertices per quad. Keep 16-bit meshes even on the largest supported map.
                const int maxQuads = 15000;
                for (int start = 0; start < pair.Value.Count; start += maxQuads)
                    BuildMesh(pair.Value,start,Math.Min(maxQuads,pair.Value.Count-start),pair.Key%3,pair.Key);
            }
        }

        private void BuildMesh(List<HellSchoolSurface> surfaces, int first, int count, int material, int chunk)
        {
            var positions = new Vector3[count*4];
            var uv = new Vector2[positions.Length];
            var normals = new Vector3[positions.Length];
            var indices = new int[count*6];
            for (int i = 0; i < count; i++)
            {
                var q = surfaces[first+i];
                int v=i*4, t=i*6;
                positions[v]=q.A; positions[v+1]=q.B; positions[v+2]=q.C; positions[v+3]=q.D;
                uv[v]=q.UvA; uv[v+1]=q.UvB; uv[v+2]=q.UvC; uv[v+3]=q.UvD;
                var normal = Vector3.Cross(q.B-q.A,q.D-q.A).normalized;
                for (int j=0; j<4; j++) normals[v+j]=normal;
                indices[t]=v; indices[t+1]=v+1; indices[t+2]=v+2;
                indices[t+3]=v; indices[t+4]=v+2; indices[t+5]=v+3;
            }
            var mesh = new Mesh { name="SchoolChunk_"+chunk+"_"+first };
            meshes.Add(mesh);
            mesh.vertices=positions;
            mesh.uv=uv;
            mesh.normals=normals;
            mesh.triangles=indices;
            mesh.RecalculateBounds();
            // Immutable after upload. CPU topology remains available in Plan for diagnostics.
            mesh.UploadMeshData(true);
            var go = new GameObject(mesh.name);
            go.transform.SetParent(Root.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=materials[material];
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            chunkRenderers.Add(renderer);
            chunkMaterialSlots.Add(material);
            VertexCount += positions.Length;
        }

        private void NewMaterial(Shader shader, string name, Texture2D texture)
        {
            var material = new Material(shader) { name="School_"+name };
            materials.Add(material);
            material.mainTexture=texture;
            if(material.HasProperty("_HellPaintSurface"))material.SetFloat("_HellPaintSurface",name=="Paint"?1:0);
        }

        private Texture2D PaintTexture()
        {
            var texture = NewTexture(64,4,false,"SchoolPaintAtlas",TextureWrapMode.Clamp);
            texture.filterMode=FilterMode.Point;
            var colors = new Color32[64*4];
            for (int y=0; y<4; y++)
                for (int x=0; x<64; x++) colors[y*64+x]=Plan.PaintColors[x/4];
            texture.SetPixels32(colors);
            texture.Apply(false,true);
            return texture;
        }

        private Texture2D TileTexture(bool ceiling)
        {
            int size=ceiling?128:64;
            var texture = NewTexture(size,size,true,ceiling?"SchoolCeiling":"SchoolFloor",TextureWrapMode.Repeat);
            texture.filterMode=FilterMode.Trilinear;
            texture.anisoLevel=4;
            var colors = new Color32[size*size];
            for (int y=0; y<size; y++)
                for (int x=0; x<size; x++)
                {
                    int grain=(int)(HellSchoolArchitecturePlan.Hash(x,y,Plan.Seed,ceiling?101u:103u)%5)-2;
                    bool seam=x==0 || y==0;
                    bool pinhole=ceiling && x%16==7 && y%16==7;
                    int value=ceiling?185:118;
                    if (seam) value=ceiling?137:85;
                    if (pinhole) value=161;
                    colors[y*size+x]=new Color32((byte)(value+grain),(byte)(value+grain+3),(byte)(value+grain-9),255);
                }
            texture.SetPixels32(colors);
            texture.Apply(true,true);
            return texture;
        }

        private Texture2D NewTexture(int width,int height,bool mipmaps,string name,TextureWrapMode wrap)
        {
            var texture = new Texture2D(width,height,TextureFormat.RGB24,mipmaps) { name=name, wrapMode=wrap };
            textures.Add(texture);
            return texture;
        }

        internal void SetPilotReceiver(Shader shader, uint additionalLayer = 0)
        {
            // Prepare all three texture-bound materials before changing any renderer.
            if (shader != null)
            {
                if (pilotMaterials.Count != 0) throw new InvalidOperationException("Shadow pilot already installed.");
                try
                {
                    for (int slot = 0; slot < materials.Count; slot++)
                    {
                        var material = new Material(shader) { name = "School shadow pilot " + slot };
                        pilotMaterials.Add(material);
                        material.mainTexture = materials[slot].mainTexture;
                        material.SetFloat("_HellPaintSurface", slot == 0 ? 1 : 0);
                    }
                }
                catch
                {
                    foreach (var material in pilotMaterials) Dispose(material);
                    pilotMaterials.Clear();
                    throw;
                }
            }
            for (int i = 0; i < chunkRenderers.Count; i++)
            {
                var renderer = chunkRenderers[i];
                if (renderer == null) continue;
                renderer.sharedMaterial = (shader == null ? materials : pilotMaterials)[chunkMaterialSlots[i]];
                renderer.receiveShadows = shader != null;
                renderer.renderingLayerMask = 1u | additionalLayer;
            }
            if (shader == null)
            {
                foreach (var material in pilotMaterials) Dispose(material);
                pilotMaterials.Clear();
            }
        }

        public void Release()
        {
            if (pilotMaterials.Count != 0) SetPilotReceiver(null);
            chunkRenderers.Clear();
            chunkMaterialSlots.Clear();
            if (Root != null)
            {
                Root.SetActive(false);
                Dispose(Root);
                Root=null;
            }
            foreach (var mesh in meshes) Dispose(mesh);
            foreach (var material in materials) Dispose(material);
            foreach (var texture in textures) Dispose(texture);
            meshes.Clear();
            materials.Clear();
            textures.Clear();
            Plan=null;
            VertexCount=0;
        }

        private static void Dispose(UnityEngine.Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(resource);
            else UnityEngine.Object.DestroyImmediate(resource);
        }
    }
}
