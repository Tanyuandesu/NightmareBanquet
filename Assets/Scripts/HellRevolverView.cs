using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Temporary pixel-style revolver silhouette from the HTML gun() drawing.
    /// No Sprite/Prefab dependency; replaceable later without touching ballistics.
    /// </summary>
    public sealed class HellRevolverView : MonoBehaviour
    {
        private HellWeaponController weapon;
        private float recoil;
        private float muzzle;
        private float hitMarker;
        private bool lastHeadshot;

        public void Bind(HellWeaponController source)
        {
            if (weapon != null) weapon.ShotFired -= OnShotFired;
            weapon = source;
            if (weapon != null) weapon.ShotFired += OnShotFired;
            ResetView();
        }

        public void ResetView()
        {
            recoil = muzzle = hitMarker = 0;
            lastHeadshot = false;
        }

        private void OnShotFired(HellShotResult shot)
        {
            recoil = 1f;
            muzzle = .085f;
            if (shot.HitTarget)
            {
                hitMarker = .13f;
                lastHeadshot = shot.Headshot;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            recoil = Mathf.Max(0, recoil - dt * 7);
            muzzle = Mathf.Max(0, muzzle - dt);
            hitMarker = Mathf.Max(0, hitMarker - dt);
        }

        private static void Draw(float x, float y, float w, float h, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || weapon == null) return;

            float s = Mathf.Min(Screen.width / 640f, Screen.height / 360f);
            float cx = Screen.width * .5f;
            float y = Screen.height - (52f - recoil * 9f) * s;
            float x = cx;

            Color dark = new Color32(11, 12, 14, 255);
            Color metal = new Color32(41, 44, 47, 255);
            Color silver = new Color32(98, 100, 103, 255);
            Color brass = new Color32(115, 105, 91, 255);
            Color grip = new Color32(56, 23, 26, 255);
            Color old = GUI.color;
            int oldDepth = GUI.depth;
            GUI.depth = -8;

            Draw(x - 18*s, y + 19*s, 36*s, 42*s, dark);
            Draw(x - 8*s, y - 5*s, 16*s, 34*s, metal);
            Draw(x - 5*s, y - 27*s, 10*s, 29*s, silver);
            Draw(x - 13*s, y + 8*s, 26*s, 18*s, brass);
            Draw(x - 11*s, y + 26*s, 22*s, 25*s, grip);
            if (muzzle > 0)
            {
                Draw(x - 8*s, y - 41*s, 16*s, 14*s, new Color32(244, 214, 138, 255));
                Draw(x - 4*s, y - 49*s, 8*s, 10*s, new Color32(182, 106, 49, 255));
            }

            if (hitMarker > 0)
            {
                Color mark = lastHeadshot
                    ? new Color32(247, 211, 120, 255)
                    : new Color32(243, 230, 214, 255);
                float yy = Screen.height * .5f;
                float w = Mathf.Max(2f, s);
                Draw(cx - 15*s, yy - 15*s, 6*s, w, mark);
                Draw(cx + 9*s, yy - 15*s, 6*s, w, mark);
                Draw(cx - 15*s, yy + 14*s, 6*s, w, mark);
                Draw(cx + 9*s, yy + 14*s, 6*s, w, mark);
            }

            GUI.depth = oldDepth;
            GUI.color = old;
        }

        private void OnDestroy()
        {
            if (weapon != null) weapon.ShotFired -= OnShotFired;
        }
    }
}
