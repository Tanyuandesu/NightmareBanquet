using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Temporary pixel-style revolver/shotgun silhouettes from the HTML gun() drawing.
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
            recoil = shot.Weapon == HellWeaponKind.Shotgun ? 1.7f : 1f;
            muzzle = shot.Weapon == HellWeaponKind.Shotgun ? .13f : .085f;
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

        /// <summary>
        /// Direct port of HTML v7.4 shotgunAmmoUI(gunY).
        /// The three brass-colored shell cells are anchored next to the gun
        /// itself, so they move with its recoil rather than the screen HUD.
        /// Original 640x360 coordinates: x=W/2+35, y=gunY-3 for capacity 3,
        /// slots 6x14 with 3px gaps. The first empty slot fills bottom-up
        /// according to the existing shell recharge timer.
        /// </summary>
        private void DrawShotgunAmmo(float gunY, float centerX, float scale)
        {
            int capacity = weapon.ShellCapacity;
            int rows = Mathf.CeilToInt(capacity / 4f);
            const float slotWidth = 6f;
            const float slotHeight = 14f;
            const float gap = 3f;

            float startX = centerX + 35f * scale;
            float startY = gunY - (3f + (rows - 1) * (slotHeight + gap)) * scale;

            Color background = new Color(5f / 255f, 6f / 255f, 7f / 255f, .82f);
            Color outline = new Color(198f / 255f, 176f / 255f, 125f / 255f, .72f);
            Color loaded = new Color32(208, 177, 111, 255);
            Color loading = new Color32(143, 124, 85, 255);
            Color casing = new Color32(92, 48, 37, 255);

            for (int i = 0; i < capacity; i++)
            {
                int column = i % 4;
                int row = i / 4;
                float xx = startX + column * (slotWidth + gap) * scale;
                float yy = startY + row * (slotHeight + gap) * scale;

                // HTML backdrop and gold 1px outline.
                Draw(xx - scale, yy - scale,
                     (slotWidth + 2f) * scale, (slotHeight + 2f) * scale,
                     background);
                Draw(xx + .5f * scale, yy + .5f * scale,
                     (slotWidth - 1f) * scale, scale, outline);
                Draw(xx + .5f * scale, yy + (slotHeight - .5f) * scale,
                     (slotWidth - 1f) * scale, scale, outline);
                Draw(xx + .5f * scale, yy + .5f * scale,
                     scale, (slotHeight - 1f) * scale, outline);
                Draw(xx + (slotWidth - .5f) * scale, yy + .5f * scale,
                     scale, (slotHeight - 1f) * scale, outline);

                float fill = i < weapon.Shells ? 1f :
                    (i == weapon.Shells && weapon.Shells < capacity
                        ? weapon.ShellRechargeProgress : 0f);
                if (fill > 0f)
                {
                    float fillHeight = Mathf.Max(1f,
                        Mathf.Floor((slotHeight - 3f) * fill));
                    Draw(xx + 2f * scale,
                         yy + (slotHeight - 2f - fillHeight) * scale,
                         (slotWidth - 3f) * scale, fillHeight * scale,
                         i < weapon.Shells ? loaded : loading);
                }

                Draw(xx + scale, yy + (slotHeight - 3f) * scale,
                     (slotWidth - 2f) * scale, 2f * scale, casing);
            }

            GUIStyle countStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(7, Mathf.RoundToInt(7f * scale)),
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(0, 0, 0, 0)
            };
            countStyle.normal.textColor = weapon.Shells > 0
                ? new Color32(217, 203, 169, 255)
                : new Color32(181, 74, 74, 255);
            Color oldColor = GUI.color;
            GUI.color = Color.white;
            GUI.Label(new Rect(startX,
                               // HTML uses fillText baseline at +23px
                               // (for one row). GUI.Label needs a top-left
                               // position about 7px above that baseline.
                               startY + (rows * (slotHeight + gap) - 1f) * scale,
                               65f * scale, 14f * scale),
                      weapon.Shells + "/" + capacity, countStyle);
            GUI.color = oldColor;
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

            if (weapon.SelectedWeapon == HellWeaponKind.Shotgun)
            {
                // Temporary HTML-style, wide double-barrel silhouette.
                // Presentation only. The eight pellet directions are computed
                // by HellWeaponController, not inferred from these rectangles.
                Draw(x - 28*s, y + 15*s, 56*s, 45*s, dark);
                Draw(x - 22*s, y + 21*s, 44*s, 31*s, grip);
                Draw(x - 13*s, y - 31*s, 10*s, 53*s, metal);
                Draw(x + 3*s, y - 31*s, 10*s, 53*s, metal);
                Draw(x - 10*s, y - 35*s, 7*s, 50*s, silver);
                Draw(x + 3*s, y - 35*s, 7*s, 50*s, silver);
                Draw(x - 16*s, y + 4*s, 32*s, 22*s, brass);
                Draw(x - 9*s, y + 28*s, 18*s, 31*s, grip);
                if (muzzle > 0)
                {
                    Draw(x - 19*s, y - 56*s, 38*s, 22*s,
                         new Color32(245, 202, 135, 255));
                    Draw(x - 9*s, y - 65*s, 18*s, 14*s,
                         new Color32(252, 232, 181, 255));
                }
                DrawShotgunAmmo(y, cx, s);
            }
            else
            {
                // Preserve the Phase-3 revolver silhouette unchanged.
                Draw(x - 18*s, y + 19*s, 36*s, 42*s, dark);
                Draw(x - 8*s, y - 5*s, 16*s, 34*s, metal);
                Draw(x - 5*s, y - 27*s, 10*s, 29*s, silver);
                Draw(x - 13*s, y + 8*s, 26*s, 18*s, brass);
                Draw(x - 11*s, y + 26*s, 22*s, 25*s, grip);
                if (muzzle > 0)
                {
                    Draw(x - 8*s, y - 41*s, 16*s, 14*s,
                         new Color32(244, 214, 138, 255));
                    Draw(x - 4*s, y - 49*s, 8*s, 10*s,
                         new Color32(182, 106, 49, 255));
                }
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
