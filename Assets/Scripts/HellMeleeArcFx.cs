using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Pure IMGUI presentation of HTML v7.4 drawEnemy() melee stroke.
    /// No GameObject, physics, attack timing or hit detection.
    /// Call only from a Repaint OnGUI while the existing melee swing is live.
    /// </summary>
    public static class HellMeleeArcFx
    {
        /// <summary>
        /// HTML: ctx.arc(p.sx, top+h*.38, w*.62,
        ///   side>0 ? -.35 : PI+.35, side>0 ? 1.15 : PI-1.15, side<0)
        /// strokeStyle="#f05a62", lineWidth=clamp(w*.08,2,8),
        /// globalAlpha=clamp(swing/swingMax,0,1).
        /// </summary>
        public static void DrawRusher(Vector2 center, float projectedWidth,
                                      int side, float lifeFraction)
        {
            if (Event.current == null ||
                Event.current.type != EventType.Repaint ||
                projectedWidth <= 0f || lifeFraction <= 0f)
                return;

            float radius = projectedWidth * .62f;
            float thickness = Mathf.Clamp(projectedWidth * .08f, 2f, 8f);
            float start = side > 0 ? -.35f : Mathf.PI + .35f;
            float end = side > 0 ? 1.15f : Mathf.PI - 1.15f;
            const int segments = 28;

            Matrix4x4 originalMatrix = GUI.matrix;
            Color originalColor = GUI.color;
            GUI.color = new Color(240f / 255f, 90f / 255f, 98f / 255f,
                                  Mathf.Clamp01(lifeFraction));

            Vector2 a = Point(center, radius, start);
            for (int i = 1; i <= segments; i++)
            {
                float angle = Mathf.Lerp(start, end, i / (float)segments);
                Vector2 b = Point(center, radius, angle);
                Vector2 delta = b - a;
                float length = delta.magnitude;
                if (length > .0001f)
                {
                    // A small overlap hides segment joins without a material,
                    // shader, line mesh, or per-attack object allocation.
                    GUI.matrix = originalMatrix;
                    GUIUtility.RotateAroundPivot(
                        Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, a);
                    GUI.DrawTexture(
                        new Rect(a.x - thickness * .23f,
                                 a.y - thickness * .5f,
                                 length + thickness * .46f, thickness),
                        Texture2D.whiteTexture);
                }
                a = b;
            }
            GUI.matrix = originalMatrix;
            GUI.color = originalColor;
        }

        private static Vector2 Point(Vector2 origin, float radius, float angle)
        {
            // Screen-space Y grows downward, just as in HTML canvas.
            return origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
    }
}
