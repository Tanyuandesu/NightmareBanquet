using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Phase 9.5 visual-only melee slashes for Warden (amber) and Boss (violet).
    /// Reuses the two-sided HTML-style radius, arc angles and soft-glow treatment
    /// already established for Rusher. No damage, collision or gameplay objects.
    /// </summary>
    public static class HellHeavyMeleeArcFx
    {
        private const int Resolution = 160;
        private const int TipResolution = 48;
        private const float Extent = 1.39f;
        private const float StartRight = -.35f;
        private const float EndRight = 1.15f;
        private const float StartLeft = Mathf.PI + .35f;
        private const float EndLeft = Mathf.PI - 1.15f;
        private static Texture2D amberArc, violetArc, amberTip, violetTip;
        private static int users;

        public static void Acquire()
        {
            users++;
            if (amberArc == null) amberArc = BuildArc(false);
            if (violetArc == null) violetArc = BuildArc(true);
            if (amberTip == null) amberTip = BuildTip(false);
            if (violetTip == null) violetTip = BuildTip(true);
        }

        public static void Release()
        {
            users = Mathf.Max(0, users - 1);
            if (users > 0) return;
            if (amberArc != null) Object.Destroy(amberArc);
            if (violetArc != null) Object.Destroy(violetArc);
            if (amberTip != null) Object.Destroy(amberTip);
            if (violetTip != null) Object.Destroy(violetTip);
            amberArc = violetArc = amberTip = violetTip = null;
        }

        /// <param name="violet">Boss violet rather than Warden amber.</param>
        /// <param name="life">Existing melee swing seconds / original duration.</param>
        public static void Draw(Vector2 center, float projectedWidth,
                                float life, bool violet, float sizeMultiplier = 1f)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint ||
                projectedWidth <= 0f || life <= 0f) return;
            if (amberArc == null || violetArc == null ||
                amberTip == null || violetTip == null)
            {
                if (amberArc == null) amberArc = BuildArc(false);
                if (violetArc == null) violetArc = BuildArc(true);
                if (amberTip == null) amberTip = BuildTip(false);
                if (violetTip == null) violetTip = BuildTip(true);
            }

            float progress = 1f - Mathf.Clamp01(life);
            float alpha = Mathf.Clamp01(life);
            float radius = Mathf.Max(2f, projectedWidth * .62f * sizeMultiplier);
            float spriteSize = radius * 2f * Extent;
            Texture2D arc = violet ? violetArc : amberArc;
            Texture2D tip = violet ? violetTip : amberTip;

            Color old = GUI.color;
            // Two overlaid passes make glow visible without scene Bloom.
            GUI.color = violet ? new Color(.77f, .45f, 1f, alpha * .27f) :
                                 new Color(1f, .72f, .33f, alpha * .27f);
            float halo = spriteSize * 1.10f;
            GUI.DrawTexture(new Rect(center.x - halo*.5f, center.y - halo*.5f,
                                     halo, halo), arc);

            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(center.x - spriteSize*.5f,
                                     center.y - spriteSize*.5f,
                                     spriteSize, spriteSize), arc);

            // Independent moving glints on each side of the enemy silhouette.
            float tipSize = Mathf.Clamp(radius * .42f, 3.5f, 28f);
            GUI.color = new Color(1f, 1f, 1f, Mathf.Sqrt(alpha) * .93f);
            TipAt(center, radius, Mathf.Lerp(StartRight, EndRight, progress), tipSize, tip);
            TipAt(center, radius, Mathf.Lerp(StartLeft, EndLeft, progress), tipSize, tip);
            GUI.color = old;
        }

        private static void TipAt(Vector2 center, float radius, float angle,
                                  float size, Texture2D texture)
        {
            float x = center.x + Mathf.Cos(angle) * radius;
            float y = center.y + Mathf.Sin(angle) * radius;
            GUI.DrawTexture(new Rect(x - size*.5f, y - size*.5f, size, size), texture);
        }

        private static Texture2D BuildArc(bool violet)
        {
            var texture = NewTexture(Resolution,
                violet ? "Boss violet melee arc" : "Warden amber melee arc");
            var pixels = new Color32[Resolution * Resolution];
            Color outside = violet ? new Color(.36f, .035f, .58f) :
                                     new Color(.64f, .26f, .04f);
            Color shoulder = violet ? new Color(.81f, .37f, 1f) :
                                      new Color(1f, .74f, .25f);
            Color core = violet ? new Color(.98f, .89f, 1f) :
                                  new Color(1f, .98f, .78f);

            for (int y = 0; y < Resolution; y++)
                for (int x = 0; x < Resolution; x++)
                {
                    float px = ((x+.5f) / Resolution * 2f - 1f) * Extent;
                    float py = -((y+.5f) / Resolution * 2f - 1f) * Extent;
                    float d = Mathf.Min(Distance(px, py, true),
                                        Distance(px, py, false));
                    float outer = Gaussian(d, .20f);
                    float mid = Gaussian(d, .095f);
                    float hot = Gaussian(d, .030f);
                    Color c = Color.Lerp(outside, shoulder, mid);
                    c = Color.Lerp(c, core, Mathf.Pow(hot, 1.1f) * .92f);
                    c.a = Mathf.Clamp01(.21f * outer + .41f * mid + .65f * hot);
                    pixels[y * Resolution + x] = c;
                }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D BuildTip(bool violet)
        {
            var texture = NewTexture(TipResolution,
                violet ? "Boss white-violet slash glint" : "Warden white-amber slash glint");
            var pixels = new Color32[TipResolution * TipResolution];
            Color edge = violet ? new Color(.7f, .23f, 1f) :
                                  new Color(1f, .53f, .15f);
            Color center = violet ? new Color(1f, .96f, 1f) :
                                    new Color(1f, .99f, .87f);
            for (int y = 0; y < TipResolution; y++)
                for (int x = 0; x < TipResolution; x++)
                {
                    float dx = ((x+.5f)/TipResolution-.5f)*2f;
                    float dy = ((y+.5f)/TipResolution-.5f)*2f;
                    float r = Mathf.Sqrt(dx*dx+dy*dy);
                    float soft = Gaussian(r, .55f);
                    float hot = Gaussian(r, .18f);
                    Color c = Color.Lerp(edge, center, hot);
                    c.a = Mathf.Clamp01(.24f*soft+.78f*hot);
                    pixels[y*TipResolution+x] = c;
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D NewTexture(int size, string name)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private static float Gaussian(float x, float sigma)
        {
            float z = x / sigma;
            return Mathf.Exp(-.5f*z*z);
        }

        private static float Distance(float x, float y, bool right)
        {
            float angle = Mathf.Atan2(y, x);
            float a;
            if (right) a = Mathf.Clamp(angle, StartRight, EndRight);
            else
            {
                if (angle < 0f) angle += Mathf.PI * 2f;
                a = Mathf.Clamp(angle, EndLeft, StartLeft);
            }
            float dx = x - Mathf.Cos(a), dy = y - Mathf.Sin(a);
            return Mathf.Sqrt(dx*dx+dy*dy);
        }
    }
}
