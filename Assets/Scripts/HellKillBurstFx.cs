using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Procedural short death flash. One shared material/texture/mesh, no
    /// imported sprites, light, physics colliders, gameplay hooks or damage.
    /// A small billboard appears at each actual enemy death, then fades.
    /// </summary>
    public sealed class HellKillBurstFx : MonoBehaviour
    {
        private sealed class Burst
        {
            public GameObject Root;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock Block;
            public Color Tint;
            public float Age;
        }

        private const float Life = .29f;
        private readonly List<Burst> bursts = new List<Burst>();
        private Camera view;
        private Texture2D sprite;
        private Mesh mesh;
        private Material material;

        public void Initialize(Camera activeCamera)
        {
            view = activeCamera;
            EnsureResources();
        }

        private void OnEnable()
        {
            HellEnemyHealth.KilledVisual += OnEnemyKilled;
        }

        private void OnDisable()
        {
            HellEnemyHealth.KilledVisual -= OnEnemyKilled;
            Clear();
        }

        private void OnEnemyKilled(Vector3 position, bool headshot)
        {
            if (view == null) return;
            EnsureResources();
            var root = new GameObject("FX - " +
                (headshot ? "Gold headshot burst" : "Red kill burst"));
            root.transform.SetParent(transform, true);
            root.transform.position = position;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            bursts.Add(new Burst
            {
                Root = root, Renderer = renderer,
                Block = new MaterialPropertyBlock(),
                Tint = headshot ? new Color(1f, .89f, .49f) :
                                  new Color(1f, .42f, .43f),
                Age = 0f
            });
        }

        private void Update()
        {
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                Burst burst = bursts[i];
                burst.Age += Time.deltaTime;
                float t = burst.Age / Life;
                if (t >= 1f || burst.Root == null)
                {
                    DestroyBurst(burst);
                    bursts.RemoveAt(i);
                    continue;
                }

                float intensity = Mathf.Pow(1f - t, 1.35f);
                float size = Mathf.Lerp(.24f, .61f, Mathf.Sqrt(t));
                Transform root = burst.Root.transform;
                root.localScale = Vector3.one * size;
                if (view != null)
                {
                    Vector3 toward = view.transform.position - root.position;
                    if (toward.sqrMagnitude > .0001f)
                        root.rotation = Quaternion.LookRotation(toward.normalized, Vector3.up);
                }
                Color tint = burst.Tint;
                tint.a = intensity;
                burst.Block.Clear();
                burst.Block.SetColor("_BaseColor", tint);
                burst.Block.SetColor("_Color", tint);
                burst.Renderer.SetPropertyBlock(burst.Block);
            }
        }

        public void Clear()
        {
            foreach (Burst burst in bursts) DestroyBurst(burst);
            bursts.Clear();
        }

        private static void DestroyBurst(Burst burst)
        {
            if (burst.Root == null) return;
            burst.Root.SetActive(false);
            Object.Destroy(burst.Root);
        }

        private void EnsureResources()
        {
            if (mesh != null && sprite != null && material != null) return;
            mesh = new Mesh { name = "Shared death flash quad" };
            mesh.vertices = new[]
            {
                new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0),
                new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0)
            };
            mesh.uv = new[]
            {
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(1, 1), new Vector2(0, 1)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();

            const int resolution = 64;
            sprite = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                name = "Pixel kill spark (runtime generated)",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[resolution * resolution];
            for (int y = 0; y < resolution; y++)
                for (int x = 0; x < resolution; x++)
                {
                    float xx = ((x+.5f) / resolution * 2f - 1f);
                    float yy = ((y+.5f) / resolution * 2f - 1f);
                    float radius = Mathf.Sqrt(xx*xx + yy*yy);
                    float angle = Mathf.Atan2(yy, xx);
                    float spike = 0f;
                    for (int n = 0; n < 8; n++)
                    {
                        float a = n * Mathf.PI / 4f;
                        float diff = Mathf.Abs(Mathf.DeltaAngle(
                            angle * Mathf.Rad2Deg, a * Mathf.Rad2Deg));
                        float width = 6f + radius * 5f;
                        float ray = Mathf.Clamp01(1f - diff / width);
                        float taper = Mathf.Clamp01(1f - radius / .92f);
                        spike = Mathf.Max(spike, ray * taper * taper);
                    }
                    float center = Mathf.Pow(Mathf.Clamp01(1f-radius/.35f), 1.6f);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(radius-.42f) / .075f) * .24f;
                    float alpha = Mathf.Clamp01(.96f*center + .72f*spike + ring);
                    Color shade = Color.Lerp(new Color(.9f,.72f,.67f), Color.white,
                                              Mathf.Clamp01(center*1.8f));
                    shade.a = alpha;
                    pixels[y*resolution+x] = shade;
                }
            sprite.SetPixels32(pixels);
            sprite.Apply(false, true);

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null)
            {
                Debug.LogError("HELL kill FX: no transparent shader found.");
                return;
            }
            material = new Material(shader) { name = "Death flash unlit transparent" };
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", sprite);
            if (material.HasProperty("_MainTex"))
                material.SetTexture("_MainTex", sprite);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", Color.white);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend"))
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend"))
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 0f);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        private void OnDestroy()
        {
            Clear();
            if (material != null) Destroy(material);
            if (sprite != null) Destroy(sprite);
            if (mesh != null) Destroy(mesh);
        }
    }
}
