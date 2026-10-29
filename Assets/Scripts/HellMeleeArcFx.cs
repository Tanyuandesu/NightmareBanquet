using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// HTML v7.4 Rusher melee arc, enhanced with TWO mirrored slash arcs and
    /// a procedural red halo, white-hot center and moving tip highlights.
    ///
    /// Pure camera/screen-space rendering. No collision, damage, movement,
    /// particles, point lights or changes to the HTML .18s swing timer.
    /// Only two shared GPU textures are allocated while Rushers exist.
    /// </summary>
    public static class HellMeleeArcFx
    {
        private const float RightStart = -.35f;
        private const float RightEnd = 1.15f;
        private const float LeftStart = Mathf.PI + .35f;
        private const float LeftEnd = Mathf.PI - 1.15f;
        private const float RadiusToWidth = .62f;

        // Texture space is [-Extent, Extent] in units of the arc radius.
        // Extent includes the broad glow, keeping every pixel inside the quad.
        private const float Extent = 1.34f;
        private const int ArcResolution = 192;
        private const int TipResolution = 48;

        private static Texture2D pairedArcs;
        private static Texture2D hotTip;
        private static int users;

        public static void Acquire()
        {
            users++;
            if (pairedArcs == null) pairedArcs = BuildArcTexture();
            if (hotTip == null) hotTip = BuildTipTexture();
        }

        public static void Release()
        {
            users = Mathf.Max(0, users - 1);
            if (users != 0) return;

            if (pairedArcs != null) Object.Destroy(pairedArcs);
            if (hotTip != null) Object.Destroy(hotTip);
            pairedArcs = null;
            hotTip = null;
        }

        /// <summary>
        /// Uses HTML ctx.arc geometry on BOTH sides at once:
        /// right angles [-.35, 1.15] and mirrored left angles
        /// [PI+.35, PI-1.15]. Radius = projected enemy width*.62.
        /// Alpha fades with the existing e.swing/e.swingMax ratio.
        /// </summary>
        public static void DrawRusher(Vector2 center, float projectedWidth,
                                      float lifeFraction)
        {
            if (Event.current == null ||
                Event.current.type != EventType.Repaint ||
                projectedWidth <= 0f || lifeFraction <= 0f)
                return;

            if (pairedArcs == null || hotTip == null)
            {
                // Handle editor domain reload without requiring any prefab.
                if (pairedArcs == null) pairedArcs = BuildArcTexture();
                if (hotTip == null) hotTip = BuildTipTexture();
            }

            // This reproduces the original HTML projected arc's diameter,
            // with only a small extra region outside it for the soft bloom.
            float radius = Mathf.Max(2f, projectedWidth * RadiusToWidth);
            float width = 2f * Extent * radius;
            float progress = 1f - Mathf.Clamp01(lifeFraction);
            float opacity = Mathf.Clamp01(lifeFraction);
            float flash = 1f + .14f * Mathf.Sin(progress * Mathf.PI);
            Rect rect = new Rect(center.x - width * .5f,
                                 center.y - width * .5f, width, width);

            Color previous = GUI.color;
            // A diffuse secondary halo sits behind the crisp core.
            GUI.color = new Color(1f, .36f, .46f, opacity * .26f);
            float outerWidth = width * 1.095f;
            GUI.DrawTexture(new Rect(center.x - outerWidth * .5f,
                                     center.y - outerWidth * .5f,
                                     outerWidth, outerWidth), pairedArcs);

            // White-hot interior, pink/red inner stroke and dark red glow are
            // blended in a single cached texture, not 100s of GUI line calls.
            GUI.color = new Color(1f, 1f, 1f, opacity * flash);
            GUI.DrawTexture(rect, pairedArcs);

            // A small light travels along each arc during the attack. Both
            // hands are visible, even though the Rusher's HTML AI still uses
            // its side value for strafe decisions.
            float rightAngle = Mathf.Lerp(RightStart, RightEnd, progress);
            float leftAngle = Mathf.Lerp(LeftStart, LeftEnd, progress);
            float tipSize = Mathf.Clamp(radius * .37f, 3.5f, 22f);
            GUI.color = new Color(1f, 1f, 1f, Mathf.Sqrt(opacity) * .95f);
            DrawTip(center, radius, rightAngle, tipSize);
            DrawTip(center, radius, leftAngle, tipSize);
            GUI.color = previous;
        }

        private static void DrawTip(Vector2 center, float radius, float angle,
                                    float size)
        {
            Vector2 p = center +
                        new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            GUI.DrawTexture(new Rect(p.x - size * .5f, p.y - size * .5f,
                                     size, size), hotTip);
        }

        private static Texture2D BuildArcTexture()
        {
            var texture = new Texture2D(ArcResolution, ArcResolution,
                                        TextureFormat.RGBA32, false)
            {
                name = "HTML Rusher dual red slash - procedural glow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color32[] pixels = new Color32[ArcResolution * ArcResolution];
            for (int y = 0; y < ArcResolution; y++)
            {
                for (int x = 0; x < ArcResolution; x++)
                {
                    float px = ((x + .5f) / ArcResolution * 2f - 1f) * Extent;
                    // Pixels are written bottom-to-top in Unity, while HTML
                    // canvas y grows DOWN. Negate y to preserve the HTML arc.
                    float py = -((y + .5f) / ArcResolution * 2f - 1f) * Extent;
                    float d = Mathf.Min(DistanceToArc(px, py, true),
                                        DistanceToArc(px, py, false));

                    // Signed-distance glow: wide soft red haze, bright pink
                    // shoulder, then a thin pale core. An alpha gradient looks
                    // luminous even when URP Bloom is not enabled.
                    float outer = Gaussian(d, .18f);
                    float red = Gaussian(d, .090f);
                    float inner = Gaussian(d, .032f);
                    float alpha = Mathf.Clamp01(outer * .18f +
                                                red * .42f + inner * .63f);
                    Color color = Color.Lerp(
                        new Color(.70f, .035f, .12f),
                        new Color(1f, .29f, .36f),
                        red);
                    color = Color.Lerp(color, new Color(1f, .98f, .89f),
                                       Mathf.Pow(inner, 1.15f) * .92f);
                    color.a = alpha;
                    pixels[y * ArcResolution + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D BuildTipTexture()
        {
            var texture = new Texture2D(TipResolution, TipResolution,
                                        TextureFormat.RGBA32, false)
            {
                name = "HTML Rusher slash hot tip - procedural glow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[TipResolution * TipResolution];
            for (int y = 0; y < TipResolution; y++)
            {
                for (int x = 0; x < TipResolution; x++)
                {
                    float dx = ((x + .5f) / TipResolution - .5f) * 2f;
                    float dy = ((y + .5f) / TipResolution - .5f) * 2f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = Gaussian(distance, .55f);
                    float inner = Gaussian(distance, .19f);
                    Color color = Color.Lerp(new Color(1f, .18f, .31f),
                                             new Color(1f, .99f, .89f), inner);
                    color.a = Mathf.Clamp01(outer * .24f + inner * .76f);
                    pixels[y * TipResolution + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static float Gaussian(float value, float sigma)
        {
            float ratio = value / sigma;
            return Mathf.Exp(-.5f * ratio * ratio);
        }

        private static float DistanceToArc(float x, float y, bool right)
        {
            float angle = Mathf.Atan2(y, x);
            float closestAngle;
            if (right)
            {
                closestAngle = Mathf.Clamp(angle, RightStart, RightEnd);
            }
            else
            {
                // Left-hand arc crosses PI and the -PI wrap, so unwrap
                // negative angles to follow the HTML anticlockwise stroke.
                if (angle < 0f) angle += Mathf.PI * 2f;
                closestAngle = Mathf.Clamp(angle, LeftEnd, LeftStart);
            }
            float dx = x - Mathf.Cos(closestAngle);
            float dy = y - Mathf.Sin(closestAngle);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
