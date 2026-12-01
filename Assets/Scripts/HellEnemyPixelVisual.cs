using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Shooter / Prefect / Warden pixels transcribed from HTML v7.4
    /// drawEnemy(). Procedural point-filtered texture, ALWAYS camera-facing.
    /// No 3D humanoid placeholders and no external sprite assets.
    /// </summary>
    public sealed class HellEnemyPixelVisual : MonoBehaviour
    {
        private HellEnemyScaleAnchor proportion;
        private const int TextureWidth = 56;
        private const int TextureHeight = 100;
        private HellEnemyKind kind;
        private HellEnemyHealth health;
        private HellRangedEnemyCombat combat;
        private Transform player;
        private HellMapGenerator map;
        private Camera cameraView;
        private Transform pivot;
        private Transform quad;
        private Texture2D texture;
        private Material material;
        private Mesh mesh;
        private Color32[] pixels;
        private float height;
        private float width;
        private int lastPose = -1;
        private int lastTint = -1;
        private bool lastShotFlash;
        private bool heavyFxAcquired;

        private static Color32 C(int r, int g, int b) =>
            new Color32((byte)r, (byte)g, (byte)b, 255);

        public void Initialize(HellEnemyKind archetype, HellEnemyHealth hp,
                               HellRangedEnemyCombat attack, Transform target,
                               HellMapGenerator school)
        {
            kind = archetype;
            health = hp;
            combat = attack;
            player = target;
            map = school;
            HellPlayerMotor motor = target != null ? target.GetComponent<HellPlayerMotor>() : null;
            cameraView = motor != null ? motor.View : Camera.main;

            float scale = kind == HellEnemyKind.Warden ? 1.14f : 1f;
            height = .86f * scale;
            width = height * (kind == HellEnemyKind.Warden ? .56f : .45f);
            if (kind == HellEnemyKind.Warden)
            {
                HellHeavyMeleeArcFx.Acquire();
                heavyFxAcquired = true;
            }

            var root = new GameObject("Original HTML " + kind + " billboard");
            root.transform.SetParent(transform, false);
            pivot = root.transform;
            var image = new GameObject("drawEnemy(" + kind + ") rectangles");
            image.transform.SetParent(pivot, false);
            quad = image.transform;
            quad.localScale = new Vector3(width, height, 1f);
            quad.localPosition = new Vector3(0, .5f + height * .02f, 0);

            mesh = new Mesh { name = "Original HTML enemy pixel quad" };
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
            image.AddComponent<MeshFilter>().sharedMesh = mesh;

            texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false)
            {
                name = kind + " HTML v7.4 procedural pixels",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            pixels = new Color32[TextureWidth * TextureHeight];
            Shader shader = HellNightmareEnemyLook.FindShader() ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            material = new Material(shader) { name = kind + " HTML cutout" };
            HellNightmareEnemyLook.Configure(material, kind == HellEnemyKind.Shooter ? HellNightmareEnemyLook.Style.Shooter :
                kind == HellEnemyKind.Prefect ? HellNightmareEnemyLook.Style.Prefect : HellNightmareEnemyLook.Style.Warden);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            if (material.HasProperty("_AlphaClip"))
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", .5f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            image.AddComponent<MeshRenderer>().sharedMaterial = material;
            shadowSource = image.GetComponent<MeshRenderer>();
            shadowSource.shadowCastingMode = ShadowCastingMode.Off;
            HellSchoolActorLighting.Bind(shadowSource,transform,false);

            // Gameplay triggers, independent of the visible pixel silhouette.
            bool heavy = kind == HellEnemyKind.Warden;
            HitArea("Body", new Vector3(0, .46f, 0),
                    new Vector3(heavy ? .63f : .47f, .40f, .13f), false);
            HitArea("Head", new Vector3(0, .78f, 0),
                    new Vector3(heavy ? .35f : .30f, .22f, .15f), true);
            Redraw(0, 0);
            proportion=HellEnemyScaleAnchor.For(gameObject);
            proportion.ConfigureFallback(pixels,TextureWidth, TextureHeight,height,.5f + height * .02f);
            proportion.ApplyVisual(quad);
        }

        private void HitArea(string name, Vector3 offset, Vector3 dimensions, bool head)
        {
            var root = new GameObject(name + " - damage trigger only");
            root.transform.SetParent(pivot, false);
            root.transform.localPosition = offset;
            var collider = root.AddComponent<BoxCollider>();
            collider.size = dimensions;
            collider.isTrigger = true;
            root.AddComponent<HellHitbox>().Initialize(health, head);
        }

        // HTML renderer: normalized r(x,y,rw,rh,color) over a transparent image.
        private void R(float x, float y, float w, float h, Color32 color)
        {
            int x0 = Mathf.FloorToInt(x * TextureWidth);
            int y0 = Mathf.FloorToInt(y * TextureHeight);
            int nw = Mathf.CeilToInt(w * TextureWidth);
            int nh = Mathf.CeilToInt(h * TextureHeight);
            for (int j = Mathf.Max(0, y0); j < Mathf.Min(TextureHeight, y0 + nh); j++)
            {
                int row = (TextureHeight - 1 - j) * TextureWidth;
                for (int i = Mathf.Max(0, x0); i < Mathf.Min(TextureWidth, x0 + nw); i++)
                    pixels[row + i] = color;
            }
        }

        private void Redraw(int pose, int tint)
        {
            lastPose = pose;
            lastTint = tint;
            lastShotFlash = combat != null && combat.ShotFlash > 0;
            Array.Clear(pixels, 0, pixels.Length);
            Color32 body = tint == 1 ? C(239, 229, 217) :
                           HellEnemyArchetypes.Body(kind);
            Color32 accent = tint == 0 ? HellEnemyArchetypes.Accent(kind) : body;
            switch (kind)
            {
                case HellEnemyKind.Shooter:
                    // Exact drawEnemy() shooter branch.
                    R(.33f,.05f,.34f,.17f,C(169,160,146));
                    R(.26f,.02f,.48f,.07f,C(23,32,39));
                    R(.20f,.21f,.60f,.45f,body);
                    R(.08f,.26f,.15f,.38f,body);
                    R(.77f,.26f,.15f,.38f,body);
                    R(.29f,.65f,.19f,.34f,C(23,32,38));
                    R(.53f,.65f,.19f,.34f,C(23,32,38));
                    R(.39f,.30f,.22f,.16f,accent);
                    R(.68f,.39f,.25f,.09f,C(140,202,210));
                    break;

                case HellEnemyKind.Prefect:
                    R(.33f,.05f,.34f,.17f,C(197,180,158));
                    R(.23f,.015f,.54f,.08f,C(237,229,213));
                    R(.20f,.21f,.60f,.44f,body);
                    R(.09f,.25f,.15f,.38f,body);
                    R(.76f,.25f,.15f,.38f,body);
                    R(.29f,.64f,.19f,.35f,C(23,23,27));
                    R(.53f,.64f,.19f,.35f,C(23,23,27));
                    R(.44f,.22f,.12f,.36f,C(169,45,55));
                    if (combat != null && combat.ShotFlash > 0)
                    {
                        R(.78f,.31f,.22f,.16f,C(255,56,72));
                        R(.88f,.35f,.20f,.08f,C(255,226,173));
                    }
                    break;

                case HellEnemyKind.Warden:
                    R(.31f,.04f,.38f,.18f,C(169,136,109));
                    R(.20f,.01f,.60f,.08f,C(51,39,25));
                    R(.13f,.20f,.74f,.46f,body);
                    bool swing = pose == 9;
                    float wind = pose >= 1 && pose <= 8 ? pose / 8f : 0f;
                    float wy = swing ? .34f : .23f - wind * .13f;
                    float wl = swing ? .08f : .01f + wind * .08f;
                    float wr = swing ? .71f : .79f - wind * .08f;
                    float ww = swing ? .29f : .2f;
                    R(wl,wy,ww,.43f,body);
                    R(wr,wy,ww,.43f,body);
                    R(.23f,.64f,.25f,.35f,C(33,27,24));
                    R(.54f,.64f,.25f,.35f,C(33,27,24));
                    R(.39f,.25f,.22f,.28f,accent);
                    R(.05f,.18f,.22f,.12f,accent);
                    R(.73f,.18f,.22f,.12f,accent);
                    break;
            }
            R(.40f,.11f,.06f,.032f,C(17,17,17));
            R(.56f,.11f,.06f,.032f,C(17,17,17));
            HellNightmareEnemyLook.SetReaction(material, tint == 1, kind == HellEnemyKind.Prefect && lastShotFlash);
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
        }

        private MeshRenderer shadowSource;

        private void LateUpdate()
        {
            if (pivot == null) return;
            if (player != null)
            {
                Vector3 forward = player.position - transform.position;
                forward.y = 0;
                if (forward.sqrMagnitude > .0001f)
                    pivot.rotation = Quaternion.LookRotation(forward, Vector3.up);
            }

            int pose = combat != null && combat.IsSwinging ? 9 :
                combat != null && combat.IsMeleeWarning
                    ? Mathf.Clamp(Mathf.CeilToInt(combat.MeleeProgress * 8f),1,8) : 0;
            int tint = health != null && health.HitFlash > 0 ? 1 : 0;
            bool shootingFlash = combat != null && combat.ShotFlash > 0;
            if (pose != lastPose || tint != lastTint || shootingFlash != lastShotFlash)
                Redraw(pose, tint);

            // Same project(): h = proj / perp * .86 * type.scale;
            // close-up clamp is 1.8 * screen height.
            if (cameraView == null || quad == null) return;
            Vector3 forwardCamera = cameraView.transform.parent != null ?
                cameraView.transform.parent.forward : cameraView.transform.forward;
            forwardCamera.y = 0;
            if (forwardCamera.sqrMagnitude < .0001f) return;
            forwardCamera.Normalize();
            Vector3 displacement = transform.position - cameraView.transform.position;
            displacement.y = 0;
            float perpendicular = Vector3.Dot(displacement, forwardCamera);
            float factor = 1f;
            if (perpendicular > .001f)
            {
                float proj = (cameraView.pixelWidth * .5f) /
                    Mathf.Tan(HellWorldScale.HorizontalFovDegrees * Mathf.Deg2Rad * .5f);
                float projected = proj * height / perpendicular;
                if (projected > cameraView.pixelHeight * 1.8f)
                    factor = cameraView.pixelHeight * 1.8f / projected;
            }
            if (HellRuntimeProportions.AdjustActors) factor=1f;
            quad.localScale = new Vector3(width * factor, height * factor, 1f);
            quad.localPosition = new Vector3(0f, .5f + height * .02f * factor, 0f);
            if (proportion!=null) proportion.ApplyVisual(quad);
            HellSchoolActorShadowCaster.SubmitFallback(this, shadowSource, texture, health != null && health.Alive, width, height);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || health == null ||
                !health.Alive || cameraView == null || quad == null) return;
            if (health.Hp >= health.MaxHp &&
                (combat == null || (!combat.BlocksMovement && !combat.IsSwinging)))
                return;

            Vector3 top = quad.position + Vector3.up * quad.lossyScale.y * .5f;
            Vector3 screen = cameraView.WorldToScreenPoint(top);
            if (screen.z <= 0) return;
            if (map != null)
            {
                Vector3 from = cameraView.transform.position;
                Vector3 delta = transform.position - from;
                delta.y = 0;
                float dist = delta.magnitude;
                if (dist > .05f &&
                    map.WallRayDistance(from, delta, dist + .1f) < dist - .05f)
                    return;
            }

            float px = screen.x, py = Screen.height - screen.y;
            float pscale = Mathf.Max(.1f, cameraView.pixelHeight / 360f);
            float w = Mathf.Clamp(quad.lossyScale.x * Screen.height /
                (2f * Mathf.Tan(cameraView.fieldOfView * Mathf.Deg2Rad * .5f) *
                Mathf.Max(screen.z, .1f)), 13f * pscale, 72f * pscale);
            Color old = GUI.color;
            if (kind == HellEnemyKind.Warden && combat != null && combat.IsSwinging)
            {
                // Anchor to HTML drawEnemy: p.sx, top + h*.38.
                Vector3 bottom = quad.position - Vector3.up * quad.lossyScale.y * .5f;
                Vector3 bottomScreen = cameraView.WorldToScreenPoint(bottom);
                if (bottomScreen.z > 0f)
                {
                    float projectedHeight = Mathf.Max(0f, screen.y - bottomScreen.y);
                    HellHeavyMeleeArcFx.Draw(
                        new Vector2(px, py + projectedHeight * .38f),
                        w, combat.SwingOpacity, false, 1.06f);
                }
            }
            if (health.Hp < health.MaxHp)
            {
                Draw(px-w*.5f, py - 6f*pscale, w, 3f*pscale, C(12,8,9));
                Draw(px-w*.5f, py - 6f*pscale,
                     w * Mathf.Clamp01(health.Hp / health.MaxHp),3f*pscale,
                     health.RegenBarBlinkOn ? C(132,220,146) :
                     HellEnemyArchetypes.Accent(kind));
            }
            if (combat != null && combat.BlocksMovement)
            {
                bool lockOn = combat.IsAiming;
                float progress = lockOn ? combat.AimProgress : combat.MeleeProgress;
                float bw = Mathf.Clamp(w, 26f*pscale, 82f*pscale);
                Draw(px-bw*.5f, py-16f*pscale,bw,5f*pscale,C(12,8,5));
                Draw(px-bw*.5f+pscale, py-16f*pscale+pscale,
                     (bw-2f*pscale)*progress,3f*pscale,
                     lockOn ? C(240,59,68) : C(225,170,77));
                GUIStyle text = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = Mathf.Max(7, Mathf.RoundToInt(7f*pscale))
                };
                text.normal.textColor = lockOn ? C(240,106,112) : C(240,201,120);
                GUI.Label(new Rect(px-bw*.5f-3f,py-32f*pscale,bw+6f,13f*pscale),
                    lockOn ? "LOCK" : "CRUSH",text);
                if (lockOn)
                {
                    DrawPrefectAimLine(pscale);
                }
            }
            GUI.color = old;
        }

        // Cosmetic warning follows the locked shot bearing, never the current
        // player position. Clip before projection: the far end often passes
        // behind the camera when the Prefect aims directly at the player.
        private void DrawPrefectAimLine(float pixelScale)
        {
            Vector3 start = transform.position + Vector3.up * (proportion!=null?proportion.Height(.66f):.66f);
            float length = map != null
                ? Mathf.Min(14f, map.WallRayDistance(transform.position,
                    combat.LockedDirection, 14f)) : 14f;
            if (length <= .01f) return;
            Vector3 end = transform.position + combat.LockedDirection * length +
                          Vector3.up * HellRuntimeProportions.ProjectileHeight;
            float near = cameraView.nearClipPlane + .01f;
            float startDepth = Vector3.Dot(start - cameraView.transform.position,
                                          cameraView.transform.forward);
            float endDepth = Vector3.Dot(end - cameraView.transform.position,
                                        cameraView.transform.forward);
            if (startDepth < near && endDepth < near) return;
            if (startDepth < near)
                start = Vector3.Lerp(start, end,
                    (near - startDepth) / (endDepth - startDepth));
            else if (endDepth < near)
                end = Vector3.Lerp(start, end,
                    (startDepth - near) / (startDepth - endDepth));
            Vector3 a = cameraView.WorldToScreenPoint(start);
            Vector3 b = cameraView.WorldToScreenPoint(end);
            Line(new Vector2(a.x, Screen.height - a.y),
                 new Vector2(b.x, Screen.height - b.y),
                 Mathf.Max(1f, pixelScale), C(239,61,75));
        }

        private static void Draw(float x,float y,float w,float h,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        }

        private static void Line(Vector2 a,Vector2 b,float thickness,Color color)
        {
            Vector2 d=b-a;
            if(d.sqrMagnitude<.01f)return;
            Matrix4x4 old=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
            Draw(a.x,a.y,d.magnitude,thickness,color);
            GUI.matrix=old;
        }

        public void DisableHitboxes()
        {
            if (pivot == null) return;
            foreach (HellHitbox hitbox in pivot.GetComponentsInChildren<HellHitbox>())
            {
                Collider collider = hitbox.GetComponent<Collider>();
                if (collider != null) collider.enabled = false;
            }
        }

        private void OnDisable()
        {
            HellSchoolActorShadowCaster.Forget(shadowSource);
        }

        private void OnDestroy()
        {
            if (heavyFxAcquired)
            {
                HellHeavyMeleeArcFx.Release();
                heavyFxAcquired = false;
            }
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
            if (mesh != null) Destroy(mesh);
        }
    }
}

