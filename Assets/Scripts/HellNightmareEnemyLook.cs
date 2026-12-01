using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>Presentation only. The existing actor caster continues to use the source atlas and UVs.</summary>
    internal static class HellNightmareEnemyLook
    {
        // Values are shared with the visible Nightmare shader.
        internal enum Style { Rusher = 0, Shooter = 1, Prefect = 2, Warden = 3, Boss = 4, Weapon = 5 }

        internal const string Resource = "HellNightmareEnemy";
        private const string StyleProperty = "_NightmareStyle";
        private const string Frame = "_NightmareFrame";
        private const string Facing = "_NightmareFacing";
        private const string AtlasFace = "_NightmarePixelLab";
        private const string Shot = "_NightmareShot";

        private static bool warned;

        internal static Shader FindShader()
        {
            var shader = Resources.Load<Shader>(Resource);
            if (shader != null && shader.isSupported) return shader;
            if (!warned)
            {
                warned = true;
                Debug.LogWarning("Nightmare enemy shader unavailable; using the original enemy materials.");
            }
            return null;
        }

        internal static bool UsesNightmare(Material material) => material.HasProperty(StyleProperty);

        internal static void Configure(Material material, Style style, bool atlasFace = false)
        {
            if (!UsesNightmare(material)) return;
            material.SetFloat(StyleProperty, (float)style);
            material.SetFloat(AtlasFace, atlasFace ? 1f : 0f);
        }

        internal static void SetFrame(Material material, Vector4 bounds)
        {
            if (UsesNightmare(material)) material.SetVector(Frame, bounds);
        }

        internal static void SetFacing(Material material, int direction)
        {
            if (!UsesNightmare(material)) return;
            // South art is frontal. Hide the eye marks on the three rear-facing frames.
            float facing = direction >= 3 && direction <= 5 ? 2f :
                direction == 2 ? 1f : direction == 6 ? -1f : 0f;
            material.SetFloat(Facing, facing);
        }

        internal static void SetReaction(Material material, bool hit, bool shot = false, bool blink = false)
        {
            if (!UsesNightmare(material)) return;
            material.SetColor("_BaseColor", blink ? new Color(1f,.72f,1f) :
                hit ? new Color(1f,.68f,.68f) : Color.white);
            material.SetFloat(Shot, shot ? 1f : 0f);
        }

        internal static Material CreateSubstitute(Material source, Shader fallback)
        {
            if (!UsesNightmare(source)) return new Material(fallback);
            var ghost = new Material(source) { renderQueue = (int)RenderQueue.Transparent };
            ghost.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            ghost.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            ghost.SetFloat("_ZWrite", 0);
            ghost.SetFloat("_Cull", (float)CullMode.Off);
            return ghost;
        }

        internal static void CopySubstituteFrame(Material source, MaterialPropertyBlock block, Texture texture)
        {
            block.SetTexture("_BaseMap", texture);
            if (texture != null)
                block.SetVector("_BaseMap_TexelSize", new Vector4(
                    1f / texture.width, 1f / texture.height, texture.width, texture.height));
            block.SetVector(Frame, source.GetVector(Frame));
            block.SetFloat(Facing, source.GetFloat(Facing));
            block.SetFloat(Shot, source.GetFloat(Shot));
        }
    }
}
