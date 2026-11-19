using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    // One mesh and material per light slot. Each active layer only overrides its atlas and UV.
    [DefaultExecutionOrder(1000)]
    internal sealed class HellSchoolActorShadowCaster : MonoBehaviour
    {
        public const string ShaderResource = "HellSchoolActorShadowCaster";
        private const string LayerName = "Actor alpha shadow";
        private readonly Dictionary<MeshRenderer, Layer> layers = new Dictionary<MeshRenderer, Layer>();
        private readonly List<MeshRenderer> expired = new List<MeshRenderer>();
        private readonly Stack<Layer> pooled = new Stack<Layer>();
        private Mesh quad;
        private Material material;
        private MaterialPropertyBlock properties;
        private Light lamp;
        private int atlasId, uvId;
        private uint renderingLayer;
        public int ProxyCount => layers.Count;
        private static int CasterCount => HellSchoolShadowPilot.Active != null
            ? 1 : HellSchoolRealtimeShadowController.Active != null ? HellSchoolRealtimeShadowController.Budget : 0;

        private sealed class Layer
        {
            public MeshRenderer Proxy;
            public MonoBehaviour Owner;
            public Texture Atlas;
            public Vector4 UV;
            public int Frame;
        }

        public void Initialize(Light source, Shader shader, uint renderingLayer = 1u)
        {
            lamp = source;
            this.renderingLayer = renderingLayer;
            properties = new MaterialPropertyBlock();
            atlasId = Shader.PropertyToID("_Silhouette");
            uvId = Shader.PropertyToID("_SilhouetteUV");
            material = new Material(shader) { name = "Actor alpha shadow material" };
            if (material.FindPass("ShadowCaster") < 0)
                throw new System.InvalidOperationException("Actor silhouette ShadowCaster pass is unavailable.");
            quad = new Mesh { name = "Shared actor shadow quad" };
            quad.vertices = new[] { new Vector3(-.5f,-.5f,0), new Vector3(.5f,-.5f,0),
                new Vector3(.5f,.5f,0), new Vector3(-.5f,.5f,0) };
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            quad.triangles = new[] { 0,1,2,0,2,3 };
            quad.RecalculateNormals();
            quad.RecalculateBounds();
        }

        public static bool TryGet(Vector3 anchor, out HellSchoolActorShadowCaster caster, out Vector3 toLamp)
        {
            caster = HellSchoolShadowPilot.Active?.ActorShadows;
            return InRange(anchor, caster, out toLamp);
        }

        public static int SourceCount => CasterCount;

        public static bool TryGet(int index, Vector3 anchor, out HellSchoolActorShadowCaster caster, out Vector3 toLamp)
        {
            caster = HellSchoolShadowPilot.Active != null ? HellSchoolShadowPilot.Active.ActorShadows :
                HellSchoolRealtimeShadowController.Active?.CasterAt(index);
            return InRange(anchor, caster, out toLamp);
        }

        private static bool InRange(Vector3 anchor, HellSchoolActorShadowCaster caster, out Vector3 toLamp)
        {
            toLamp = Vector3.zero;
            if (caster == null || caster.lamp == null || !caster.lamp.isActiveAndEnabled) return false;
            toLamp = caster.lamp.transform.position - anchor;
            float range = caster.lamp.range;
            if (toLamp.sqrMagnitude > range * range) return false;
            toLamp.y = 0f;
            return true;
        }

        public static Quaternion LampRotation(Vector3 horizontal, Vector3 fallback)
        {
            fallback.y = 0f;
            if (horizontal.sqrMagnitude < .0001f) horizontal = fallback;
            return Quaternion.LookRotation(horizontal.sqrMagnitude < .0001f ? Vector3.forward : horizontal);
        }

        public static Vector4 AtlasFrame(int row, int column, int rows, int columns)
        {
            // Same mirrored horizontal UV as the camera-facing PixelLab card.
            return new Vector4(-1f / columns, 1f / rows, (column + 1f) / columns, 1f - (row + 1f) / rows);
        }

        public void Submit(MonoBehaviour owner, MeshRenderer source, Texture atlas, Vector4 uv,
            Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (source == null || !source.enabled || !source.gameObject.activeInHierarchy ||
                !owner.isActiveAndEnabled || atlas == null) return;

            if (!layers.TryGetValue(source, out Layer layer))
            {
                layer = Rent(owner, source);
                layers.Add(source, layer);
            }
            if (layer.Atlas != atlas || layer.UV != uv)
            {
                properties.SetTexture(atlasId, atlas);
                properties.SetVector(uvId, uv);
                layer.Proxy.SetPropertyBlock(properties);
                layer.Atlas = atlas;
                layer.UV = uv;
            }
            var proxyTransform = layer.Proxy.transform;
            proxyTransform.SetPositionAndRotation(position, rotation);
            proxyTransform.localScale = scale;
            layer.Frame = Time.frameCount;
        }

        public static void SubmitFallback(MonoBehaviour owner, MeshRenderer source, Texture atlas, bool alive,
            float width, float height)
        {
            if (!alive || source == null) return;
            var shape = source.transform;
            // The legacy close-up clamp is a camera effect, so use native world dimensions there.
            bool scaled = HellRuntimeProportions.AdjustActors;
            Vector3 position = scaled ? shape.position : owner.transform.position + Vector3.up * (.5f + height * .02f);
            Vector3 scale = scaled ? shape.lossyScale : new Vector3(width, height, 1f);
            for (int index = 0; index < SourceCount; index++)
                if (TryGet(index, owner.transform.position, out var caster, out var toLamp))
                    caster.Submit(owner, source, atlas, new Vector4(1,1,0,0), position,
                        LampRotation(toLamp, Vector3.forward), scale);
        }

        public static void Forget(MeshRenderer source)
        {
            if (source == null) return;
            for (int index = 0; index < SourceCount; index++)
            {
                var caster = HellSchoolShadowPilot.Active != null ? HellSchoolShadowPilot.Active.ActorShadows :
                    HellSchoolRealtimeShadowController.Active?.CasterAt(index);
                if (caster == null || !caster.layers.TryGetValue(source, out var layer)) continue;
                caster.Recycle(layer);
                caster.layers.Remove(source);
            }
        }

        private void LateUpdate()
        {
            foreach (var pair in layers)
                if (pair.Key == null || !pair.Key.enabled || !pair.Key.gameObject.activeInHierarchy ||
                    pair.Value.Owner == null || !pair.Value.Owner.isActiveAndEnabled ||
                    pair.Value.Frame != Time.frameCount)
                    expired.Add(pair.Key);

            foreach (var source in expired)
            {
                Recycle(layers[source]);
                layers.Remove(source);
            }
            expired.Clear();
        }

        private Layer Rent(MonoBehaviour owner, MeshRenderer source)
        {
            Layer layer;
            if (pooled.Count > 0) layer = pooled.Pop();
            else
            {
                var obj = new GameObject(LayerName);
                obj.transform.SetParent(transform, false);
                obj.AddComponent<MeshFilter>().sharedMesh = quad;
                var proxy = obj.AddComponent<MeshRenderer>();
                proxy.sharedMaterial = material;
                proxy.renderingLayerMask = renderingLayer;
                proxy.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                proxy.receiveShadows = false;
                layer = new Layer { Proxy = proxy };
            }
            layer.Owner = owner;
            var proxyObject = layer.Proxy.gameObject;
            proxyObject.name = LayerName + " / " + owner.gameObject.name + " / " + source.gameObject.name;
            proxyObject.layer = source.gameObject.layer;
            layer.Proxy.enabled = true;
            return layer;
        }

        private void Recycle(Layer layer)
        {
            if (layer.Proxy == null) return;
            layer.Proxy.enabled = false;
            if (renderingLayer == 1u)
            {
                Destroy(layer.Proxy.gameObject);
                return;
            }
            layer.Proxy.SetPropertyBlock(null);
            layer.Owner = null;
            layer.Atlas = null;
            pooled.Push(layer);
        }

        public void Clear()
        {
            foreach (var layer in layers.Values) Recycle(layer);
            layers.Clear();
        }

        private void OnDisable() { Clear(); }

        public void Release()
        {
            Clear();
            while (pooled.Count > 0)
            {
                var proxy = pooled.Pop().Proxy;
                if (proxy != null) Destroy(proxy.gameObject);
            }
            if (quad != null) Destroy(quad);
            if (material != null) Destroy(material);
            quad = null;
            material = null;
        }

        private void OnDestroy() { Release(); }
    }
}
