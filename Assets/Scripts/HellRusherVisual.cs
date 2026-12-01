using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Faithful temporary port of v7.4 HTML drawEnemy(e,p) for the Rusher.
    /// The pixels and colors below are the actual HTML r(...) rectangles,
    /// not another guess at an anatomically modeled character.
    ///
    /// HTML project(): h = proj / perp * .86, w = h * .45,
    /// top = horizon - .52*h. With a .5-high camera this becomes an
    /// .86-high, .387-wide upright billboard centered at y=.5172.
    /// Damage hitboxes remain the original Phase 4 dimensions and positions.
    /// </summary>
    public sealed class HellRusherVisual : MonoBehaviour
    {
        private HellEnemyScaleAnchor proportion;
        private const int TextureWidth = 45;
        private const int TextureHeight = 100;
        private const float HtmlHeight = .86f;
        private const float HtmlWidth = HtmlHeight * .45f;
        private const float HtmlCenterY = .5f + HtmlHeight * .02f;

        private static readonly Color32 Flesh = Rgb(0xBA, 0xA0, 0x8D);
        private static readonly Color32 Hat = Rgb(0x1B, 0x17, 0x19);
        private static readonly Color32 Jacket = Rgb(0x9F, 0x30, 0x38);
        private static readonly Color32 Trim = Rgb(0xD8, 0x59, 0x5F);
        private static readonly Color32 Trousers = Rgb(0x1A, 0x18, 0x1C);
        private static readonly Color32 Eyes = Rgb(0x11, 0x11, 0x11);
        private static readonly Color32 HitTint = Rgb(0xEF, 0xE5, 0xD9);

        private HellEnemyHealth health;
        private HellRusherCombat combat;
        private Transform lookTarget;
        private Camera view;
        private Transform pivot;
        private Transform sprite;
        private Material spriteMaterial;
        private Mesh ownedMesh;
        private Texture2D spriteTexture;
        private Color32[] pixels;
        private int lastPose = -1;
        private int lastTint = -1;
        private bool meleeGlowAcquired;

        private static Color32 Rgb(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }

        public void Initialize(HellEnemyHealth hp, HellRusherCombat melee, Transform target)
        {
            health = hp;
            combat = melee;
            lookTarget = target;
            HellMeleeArcFx.Acquire();
            meleeGlowAcquired = true;
            var motor = target != null ? target.GetComponent<HellPlayerMotor>() : null;
            view = motor != null ? motor.View : Camera.main;

            var root = new GameObject("HTML Rusher sprite - 2D billboard");
            root.transform.SetParent(transform, false);
            pivot = root.transform;

            var image = new GameObject("Original drawEnemy(rusher) pixel rectangles");
            image.transform.SetParent(pivot, false);
            sprite = image.transform;
            sprite.localPosition = new Vector3(0f, HtmlCenterY, 0f);
            sprite.localScale = new Vector3(HtmlWidth, HtmlHeight, 1f);

            ownedMesh = new Mesh { name = "Rusher transparent pixel quad" };
            ownedMesh.vertices = new[]
            {
                new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f),
                new Vector3(.5f, .5f, 0f), new Vector3(-.5f, .5f, 0f)
            };
            ownedMesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 1f), new Vector2(0f, 1f)
            };
            ownedMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            ownedMesh.RecalculateNormals();
            image.AddComponent<MeshFilter>().sharedMesh = ownedMesh;

            spriteTexture = new Texture2D(
                TextureWidth, TextureHeight, TextureFormat.RGBA32, false)
            {
                name = "Rusher from HTML drawEnemy()",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            pixels = new Color32[TextureWidth * TextureHeight];

            Shader shader = HellNightmareEnemyLook.FindShader() ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            spriteMaterial = new Material(shader) { name = "HTML Rusher pixel cutout" };
            HellNightmareEnemyLook.Configure(spriteMaterial, HellNightmareEnemyLook.Style.Rusher);
            if (spriteMaterial.HasProperty("_BaseMap"))
                spriteMaterial.SetTexture("_BaseMap", spriteTexture);
            if (spriteMaterial.HasProperty("_MainTex"))
                spriteMaterial.SetTexture("_MainTex", spriteTexture);
            if (spriteMaterial.HasProperty("_BaseColor"))
                spriteMaterial.SetColor("_BaseColor", Color.white);
            if (spriteMaterial.HasProperty("_Color"))
                spriteMaterial.SetColor("_Color", Color.white);
            // Alpha-tested URP Unlit preserves rectangular pixel silhouettes
            // and writes depth, without the sorting artifacts of translucent quads.
            if (spriteMaterial.HasProperty("_AlphaClip"))
            {
                spriteMaterial.SetFloat("_AlphaClip", 1f);
                spriteMaterial.SetFloat("_Cutoff", .5f);
                spriteMaterial.EnableKeyword("_ALPHATEST_ON");
                spriteMaterial.renderQueue = (int)RenderQueue.AlphaTest;
            }

            image.AddComponent<MeshRenderer>().sharedMaterial = spriteMaterial;
            shadowSource = image.GetComponent<MeshRenderer>();
            shadowSource.shadowCastingMode = ShadowCastingMode.Off;
            HellSchoolActorLighting.Bind(shadowSource,transform,false);

            // These two INVISIBLE triggers reproduce the preceding Phase 4
            // hitboxes exactly. The sprite mesh has no collider of its own.
            HitArea("Body hitbox (unchanged)", new Vector3(0f, .46f, 0f),
                    new Vector3(.47f, .40f, .13f), false);
            HitArea("Head hitbox (unchanged)", new Vector3(0f, .78f, 0f),
                    new Vector3(.30f, .22f, .15f), true);

            Redraw(0, 0);
            proportion=HellEnemyScaleAnchor.For(gameObject);
            proportion.ConfigureFallback(pixels,TextureWidth, TextureHeight,HtmlHeight,HtmlCenterY);
            proportion.ApplyVisual(sprite);
        }

        private void HitArea(string name, Vector3 center, Vector3 size, bool head)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(pivot, false);
            obj.transform.localPosition = center;
            var collider = obj.AddComponent<BoxCollider>();
            collider.size = size;
            collider.isTrigger = true;
            obj.AddComponent<HellHitbox>().Initialize(health, head);
        }

        /// <summary>
        /// ctx.fillRect(floor(x*w),floor(y*h),ceil(width*w),ceil(height*h))
        /// ported at 45 by 100 source pixels, with Y inverted for Unity UVs.
        /// Later rectangles intentionally overwrite earlier rectangles.
        /// </summary>
        private void Rect(float x, float y, float w, float h, Color32 color)
        {
            int x0 = Mathf.FloorToInt(x * TextureWidth);
            int y0 = Mathf.FloorToInt(y * TextureHeight);
            int width = Mathf.CeilToInt(w * TextureWidth);
            int height = Mathf.CeilToInt(h * TextureHeight);
            for (int py = Mathf.Max(0, y0); py < Mathf.Min(TextureHeight, y0 + height); py++)
            {
                int row = (TextureHeight - 1 - py) * TextureWidth;
                for (int px = Mathf.Max(0, x0); px < Mathf.Min(TextureWidth, x0 + width); px++)
                    pixels[row + px] = color;
            }
        }

        private void Redraw(int pose, int tint)
        {
            lastPose = pose;
            lastTint = tint;
            Array.Clear(pixels, 0, pixels.Length);

            Color32 body = tint == 1 ? HitTint : Jacket;
            Color32 accent = tint == 0 ? Trim : body;

            // Original HTML rusher drawEnemy() rectangles, SAME ORDER:
            Rect(.31f, .05f, .38f, .17f, Flesh);
            Rect(.24f, .02f, .52f, .07f, Hat);
            Rect(.18f, .20f, .64f, .43f, body);

            // HTML: ry = swing ? .36 : .27 - wind*.15;
            //       rl = swing ? .16 : .03 + wind*.11;
            //       rr = swing ? .64 : .77 - wind*.11;
            //       rw = swing ? .28 : .2.
            bool swing = pose == 9;
            float wind = pose >= 1 && pose <= 8 ? pose / 8f : 0f;
            float ry = swing ? .36f : .27f - wind * .15f;
            float rl = swing ? .16f : .03f + wind * .11f;
            float rr = swing ? .64f : .77f - wind * .11f;
            float rw = swing ? .28f : .2f;
            Rect(rl, ry, rw, .35f, body);
            Rect(rr, ry, rw, .35f, body);

            Rect(.30f, .62f, .18f, .37f, Trousers);
            Rect(.54f, .62f, .18f, .37f, Trousers);
            Rect(.43f, .22f, .14f, .35f, accent);
            Rect(.40f, .11f, .06f, .032f, Eyes);
            Rect(.56f, .11f, .06f, .032f, Eyes);

            HellNightmareEnemyLook.SetReaction(spriteMaterial, tint == 1);
            spriteTexture.SetPixels32(pixels);
            spriteTexture.Apply(false, false);
        }

        private MeshRenderer shadowSource;

        private void LateUpdate()
        {
            if (pivot == null) return;
            if (lookTarget != null)
            {
                // HTML always presents the FRONT face to the player, not
                // a three-dimensional head/shoulder assembly.
                Vector3 direction = lookTarget.position - transform.position;
                direction.y = 0;
                if (direction.sqrMagnitude > .0001f)
                    pivot.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }

            int pose = combat != null && combat.VisualSwing ? 9 :
                combat != null && combat.WindingUp
                    ? Mathf.Clamp(Mathf.CeilToInt(combat.WarningProgress * 8f), 1, 8)
                    : 0;
            int tint = health != null && health.HitFlash > 0 ? 1 : 0;
            if (pose != lastPose || tint != lastTint) Redraw(pose, tint);

            // HTML clamps very close-up projection to 1.8 screen heights.
            // Most distances retain EXACT .86 world-height sprite scale.
            if (view != null && sprite != null)
            {
                Vector3 playerForward = view.transform.parent != null
                    ? view.transform.parent.forward : view.transform.forward;
                playerForward.y = 0;
                playerForward.Normalize();
                Vector3 displacement = transform.position - view.transform.position;
                displacement.y = 0;
                float perpendicular = Vector3.Dot(displacement, playerForward);
                float factor = 1f;
                if (perpendicular > .001f)
                {
                    float projection = (view.pixelWidth * .5f) /
                        Mathf.Tan(HellWorldScale.HorizontalFovDegrees * Mathf.Deg2Rad * .5f);
                    float projectedHeight = projection * HtmlHeight / perpendicular;
                    float maximum = view.pixelHeight * 1.8f;
                    if (projectedHeight > maximum)
                        factor = maximum / projectedHeight;
                }
                if (HellRuntimeProportions.AdjustActors) factor=1f;
                sprite.localScale = new Vector3(HtmlWidth * factor,
                                                HtmlHeight * factor, 1f);
                // The HTML top edge is horizon - .52*h, not exactly
                // center-anchored; keep that 2% vertical bias when clamped.
                sprite.localPosition = new Vector3(
                    0f, .5f + HtmlHeight * .02f * factor, 0f);
                if (proportion!=null) proportion.ApplyVisual(sprite);
                HellSchoolActorShadowCaster.SubmitFallback(this, shadowSource, spriteTexture, health != null && health.Alive, HtmlWidth, HtmlHeight);
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || view == null ||
                health == null || !health.Alive || sprite == null) return;
            bool attack = combat != null && combat.WindingUp;
            bool swing = combat != null && combat.VisualSwing;
            bool hurt = health.Hp < health.MaxHp;
            if (!attack && !hurt && !swing) return;

            Vector3 topWorld = sprite.position + Vector3.up * sprite.lossyScale.y * .5f;
            Vector3 screen = view.WorldToScreenPoint(topWorld);
            if (screen.z <= .01f) return;

            Vector3 toward = sprite.position - view.transform.position;
            float distance = toward.magnitude;
            if (distance > .05f &&
                Physics.Raycast(view.transform.position, toward.normalized, out RaycastHit hit,
                                distance - .04f, Physics.DefaultRaycastLayers,
                                QueryTriggerInteraction.Ignore))
            {
                // Hide HTML-style overhead bars when a wall is in between.
                // Raycast to the sprite center, NOT to the enemy's feet.
                if (hit.collider != null && hit.collider.gameObject.name == "Wall") return;
            }

            float pixelScale = Mathf.Max(.1f, view.pixelHeight / 360f);
            float top = Screen.height - screen.y;
            float center = screen.x;
            float projectedWidth = sprite.lossyScale.x *
                (view.pixelWidth * .5f /
                 Mathf.Tan(HellWorldScale.HorizontalFovDegrees * Mathf.Deg2Rad * .5f)) /
                Mathf.Max(.05f, Vector3.Dot(
                    new Vector3(toward.x, 0, toward.z),
                    new Vector3(view.transform.parent != null ?
                        view.transform.parent.forward.x : view.transform.forward.x, 0,
                        view.transform.parent != null ?
                        view.transform.parent.forward.z : view.transform.forward.z)));
            Color before = GUI.color;

            if (swing)
            {
                // HTML draws the stroke at (p.sx, top + h*.38) with radius
                // w*.62, so use the rendered billboard's SCREEN projection.
                // This keeps the arc small at distance and correctly aligned
                // even when the camera pitches or the close-up scale clamps.
                Vector3 bottomWorld = sprite.position -
                    Vector3.up * sprite.lossyScale.y * .5f;
                Vector3 bottomScreen = view.WorldToScreenPoint(bottomWorld);
                if (bottomScreen.z > .01f)
                {
                    float projectedHeight = Mathf.Max(0f, screen.y - bottomScreen.y);
                    Vector2 arcCenter = new Vector2(
                        center, top + projectedHeight * .38f);
                    HellMeleeArcFx.DrawRusher(
                        arcCenter, projectedWidth, combat.SwingOpacity);
                }
            }

            if (hurt)
            {
                float bw = Mathf.Clamp(projectedWidth, 13f * pixelScale, 72f * pixelScale);
                DrawRect(center - bw*.5f, top - 6f*pixelScale,
                    bw, 3f*pixelScale, new Color32(12, 8, 9, 224));
                DrawRect(center - bw*.5f, top - 6f*pixelScale,
                    bw * Mathf.Clamp01(health.Hp / health.MaxHp), 3f*pixelScale,
                    health.RegenBarBlinkOn
                        ? new Color32(132, 220, 146, 255) : Trim);
            }

            if (attack)
            {
                float width = Mathf.Clamp(projectedWidth*.92f,
                    26f*pixelScale, 82f*pixelScale);
                float x = center - width*.5f, y = top - 16f*pixelScale;
                DrawRect(x, y, width, 5f*pixelScale, new Color32(12, 8, 5, 235));
                DrawRect(x + pixelScale, y + pixelScale,
                    Mathf.Max(0, (width - 2f*pixelScale) * combat.WarningProgress),
                    3f*pixelScale, new Color32(228, 108, 80, 255));
                var text = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = Mathf.Max(7, Mathf.RoundToInt(7f*pixelScale)),
                    fontStyle = FontStyle.Normal
                };
                text.normal.textColor = new Color32(240, 201, 120, 255);
                GUI.Label(new Rect(x - 5f, y - 13f*pixelScale,
                    width + 10f, 12f*pixelScale), "STRIKE", text);
            }
            GUI.color = before;
        }

        private static void DrawRect(float x, float y, float w, float h, Color tint)
        {
            GUI.color = tint;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        }

        public void DisableHitboxes()
        {
            if (pivot == null) return;
            foreach (HellHitbox box in pivot.GetComponentsInChildren<HellHitbox>())
            {
                Collider collider = box.GetComponent<Collider>();
                if (collider != null) collider.enabled = false;
            }
        }

        private void OnDisable()
        {
            HellSchoolActorShadowCaster.Forget(shadowSource);
        }

        private void OnDestroy()
        {
            if (meleeGlowAcquired)
            {
                HellMeleeArcFx.Release();
                meleeGlowAcquired = false;
            }
            if (spriteMaterial != null) Destroy(spriteMaterial);
            if (spriteTexture != null) Destroy(spriteTexture);
            if (ownedMesh != null) Destroy(ownedMesh);
        }
    }
}
