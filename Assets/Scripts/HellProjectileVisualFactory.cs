using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Phase 5.5 purely cosmetic projectile visuals. Shared procedural textures,
    /// materials and quad mesh are generated once; instances have NO colliders,
    /// lights, Rigidbody, particle physics or damage callbacks.
    /// Gameplay position, radius, damage, speed and lifetime stay in
    /// HellEnemyProjectileField. Later bosses may reuse these effects.
    /// </summary>
    public sealed class HellProjectileVisualFactory : IDisposable
    {
        public sealed class Visual
        {
            internal GameObject Root;
            internal Transform Halo;
            internal Transform Core;
            internal Transform Tip;
            internal Transform AimMarker;
            internal HellEnemyProjectileField.HellShotKind Kind;
            internal TrailRenderer ArcTrail;
            internal bool TrailStarted;

            public void Release()
            {
                if (Root == null) return;
                // Clear colliders/renderers in the same frame even though
                // Unity defers actual Destroy until the end of the frame.
                Root.SetActive(false);
                UnityEngine.Object.Destroy(Root);
                Root = null;
            }
        }

        private static float ProjectileHeight => HellRuntimeProportions.ProjectileHeight;
        private const float RailTrailLength = 1.20f;
        private readonly List<Texture2D> textures = new List<Texture2D>();
        private readonly List<Material> materials = new List<Material>();
        private readonly Mesh sharedQuad;
        private readonly Material cyanGlow;
        private readonly Material amberGlow;
        private readonly Material amberAimGlow;
        private readonly Material rubyGlow;
        private readonly Material railHalo;
        private readonly Material railCore;
        private readonly Material bossGlow;
        private readonly Material bossAimGlow;
        private readonly Material bossRailHalo;
        private readonly Material bossRailCore;
        private bool disposed;

        public HellProjectileVisualFactory()
        {
            sharedQuad = BuildQuad();
            cyanGlow = CreateMaterial("Shooter blue energy glow",
                MakeOrbTexture("Shooter cyan orb", new Color(0.04f, .45f, .64f),
                               new Color(.27f, .88f, 1f), new Color(.93f, 1f, 1f)));
            amberGlow = CreateMaterial("Warden amber energy glow",
                MakeOrbTexture("Warden amber orb", new Color(.67f, .19f, .02f),
                               new Color(1f, .66f, .20f), new Color(1f, .99f, .79f)));
            amberAimGlow = CreateMaterial("Amber held center aim highlight",
                MakeOrbTexture("Amber centered aiming flare",new Color(.76f,.32f,.04f),
                               new Color(1f,.82f,.31f),new Color(1f,1f,.94f)));
            rubyGlow = CreateMaterial("Rail bright red head",
                MakeOrbTexture("Prefect rail head", new Color(.69f, .02f, .07f),
                               new Color(1f, .22f, .27f), new Color(1f, .93f, .82f)));
            railHalo = CreateMaterial("Rail red luminous tail",
                MakeBeamTexture("Red rail halo", new Color(.95f, .02f, .08f),
                                new Color(1f, .37f, .39f), false));
            railCore = CreateMaterial("Rail white-hot spine",
                MakeBeamTexture("Red rail core", new Color(1f, .16f, .23f),
                                new Color(1f, .94f, .82f), true));
            // Stable transparent order: outer beam, inner spine, hot tip.
            railCore.renderQueue = (int)RenderQueue.Transparent + 1;
            rubyGlow.renderQueue = (int)RenderQueue.Transparent + 2;
            bossGlow = CreateMaterial("Boss violet energy",
                MakeOrbTexture("Boss purple orb", new Color(.36f,.02f,.50f),
                    new Color(.74f,.19f,1f),new Color(.98f,.82f,1f)));
            bossAimGlow = CreateMaterial("Boss inner arc delayed aim marker",
                MakeOrbTexture("Boss aiming violet-white charge",
                    new Color(.48f,.04f,.69f),new Color(.93f,.49f,1f),
                    new Color(1f,.98f,1f)));
            bossRailHalo = CreateMaterial("Boss violet rail halo",
                MakeBeamTexture("Boss purple rail halo", new Color(.39f,.01f,.60f),
                    new Color(.76f,.23f,1f),false));
            bossRailCore = CreateMaterial("Boss violet rail spine",
                MakeBeamTexture("Boss purple rail core", new Color(.72f,.18f,.97f),
                    new Color(.99f,.92f,1f),true));
            bossRailCore.renderQueue = (int)RenderQueue.Transparent + 1;
        }

        public Visual Create(HellEnemyProjectileField.HellShotKind kind,
                             Transform parent, bool centerAmber = false)
        {
            if (disposed) throw new ObjectDisposedException(nameof(HellProjectileVisualFactory));
            var root = new GameObject("FX - " + kind + " (visual only)");
            root.transform.SetParent(parent, false);
            var visual = new Visual { Root = root, Kind = kind };

            if (kind == HellEnemyProjectileField.HellShotKind.Rail ||
                kind == HellEnemyProjectileField.HellShotKind.BossRail)
            {
                bool violet = kind == HellEnemyProjectileField.HellShotKind.BossRail;
                visual.Halo = AddLayer(root.transform, violet ? "Violet outer beam" : "Red outer beam",
                                      violet ? bossRailHalo : railHalo);
                visual.Core = AddLayer(root.transform, violet ? "Violet rail core" : "White hot red core",
                                      violet ? bossRailCore : railCore);
                visual.Tip = AddLayer(root.transform, "Rail head", violet ? bossGlow : rubyGlow);
            }
            else
            {
                Material mat = kind == HellEnemyProjectileField.HellShotKind.Warden
                    ? amberGlow : kind == HellEnemyProjectileField.HellShotKind.Boss
                        ? bossGlow : cyanGlow;
                visual.Halo = AddLayer(root.transform, "Soft radial halo", mat);
                visual.Core = AddLayer(root.transform, "Luminous core", mat);
                if(centerAmber && (kind == HellEnemyProjectileField.HellShotKind.Warden ||
                                   kind == HellEnemyProjectileField.HellShotKind.Boss))
                    visual.AimMarker = AddLayer(root.transform,
                        kind == HellEnemyProjectileField.HellShotKind.Boss
                            ? "Boss inner wing release-aim marker"
                            : "Held center orb bright aiming marker",
                        kind == HellEnemyProjectileField.HellShotKind.Boss
                            ? bossAimGlow : amberAimGlow);
                if (kind == HellEnemyProjectileField.HellShotKind.Boss)
                {
                    // Violet path trail follows only Boss ultimate bullets.
                    // Physics/collision stay exclusively in the shot field.
                    var trail = root.AddComponent<TrailRenderer>();
                    trail.sharedMaterial = bossRailHalo;
                    trail.time = .36f;
                    trail.startWidth = .125f;
                    trail.endWidth = 0f;
                    trail.minVertexDistance = .045f;
                    trail.numCornerVertices = 2;
                    trail.numCapVertices = 2;
                    trail.alignment = LineAlignment.View;
                    trail.textureMode = LineTextureMode.Stretch;
                    trail.shadowCastingMode = ShadowCastingMode.Off;
                    trail.receiveShadows = false;
                    trail.emitting = false;
                    trail.colorGradient = new Gradient
                    {
                        colorKeys = new[]
                        {
                            new GradientColorKey(new Color(.92f,.58f,1f),0f),
                            new GradientColorKey(new Color(.47f,.14f,.85f),1f)
                        },
                        alphaKeys = new[]
                        {
                            new GradientAlphaKey(.85f,0f),
                            new GradientAlphaKey(0f,1f)
                        }
                    };
                    visual.ArcTrail = trail;
                }
            }
            return visual;
        }

        public void Place(Visual visual, Vector3 planarPosition,
                          Vector3 planarVelocity, Camera view,
                          float amberHoldProgress = -1f,
                          bool centerAmber = false,
                          float releaseFlash = 0f)
        {
            if (visual == null || visual.Root == null) return;
            Vector3 head = new Vector3(planarPosition.x, ProjectileHeight + planarPosition.y, planarPosition.z);
            if (visual.ArcTrail != null)
            {
                // No spurious segment connecting origin to initial spawn.
                visual.Root.transform.position = head;
                if (!visual.TrailStarted)
                {
                    visual.ArcTrail.Clear();
                    visual.ArcTrail.emitting = true;
                    visual.TrailStarted = true;
                }
            }
            Vector3 forward = new Vector3(planarVelocity.x, 0f, planarVelocity.z).normalized;
            Vector3 toViewer = view != null ? view.transform.position - head : Vector3.back;
            Quaternion facing = toViewer.sqrMagnitude > .0001f
                ? Quaternion.LookRotation(toViewer.normalized, Vector3.up)
                : Quaternion.identity;

            if (visual.Kind != HellEnemyProjectileField.HellShotKind.Rail &&
                visual.Kind != HellEnemyProjectileField.HellShotKind.BossRail)
            {
                bool heavy = visual.Kind == HellEnemyProjectileField.HellShotKind.Warden ||
                             visual.Kind == HellEnemyProjectileField.HellShotKind.Boss;
                // The soft halo is larger than the collision radius on purpose.
                // It is non-interactive and cannot change hit detection.
                float pulse = 1f + Mathf.Sin(Time.time * (heavy ? 9f : 13f)) * .045f;
                float haloSize = (heavy ? .42f : .33f) * pulse;
                float coreSize = heavy ? .205f : .165f;
                if (visual.Kind == HellEnemyProjectileField.HellShotKind.Warden ||
                    visual.AimMarker != null)
                {
                    // Yellow center and selected violet inner arcs visibly
                    // charge before their one-time release-time correction.
                    // All animation is cosmetic: neither projectile radius
                    // nor collision timing change.
                    float charge = amberHoldProgress >= 0f
                        ? Mathf.Clamp01((amberHoldProgress - .65f) / .35f) : 0f;
                    float flicker = .5f + .5f * Mathf.Sin(Time.time * 23f);
                    if (amberHoldProgress >= 0f)
                    {
                        haloSize *= 1.08f + charge * (.20f + flicker * .18f);
                        coreSize *= 1.04f + charge * (.18f + flicker * .20f);
                    }
                    if (releaseFlash > 0f)
                    {
                        haloSize *= 1f + releaseFlash * .45f;
                        coreSize *= 1f + releaseFlash * .65f;
                    }
                }
                SetLayer(visual.Halo, head, facing, haloSize, haloSize);
                // Nudge the brighter core toward the camera so transparent
                // layers have deterministic far-to-near sorting without Z-fight.
                Vector3 bias = facing * Vector3.forward * .006f;
                SetLayer(visual.Core, head + bias, facing, coreSize, coreSize);
                if (visual.AimMarker != null)
                {
                    float charge = amberHoldProgress >= 0f
                        ? Mathf.Clamp01((amberHoldProgress - .65f)/.35f) : 0f;
                    float markerSize = amberHoldProgress >= 0f
                        ? .13f * (1f + charge*.4f +
                          Mathf.Sin(Time.time*15f)*.13f)
                        : .13f * Mathf.Clamp01(releaseFlash);
                    visual.AimMarker.gameObject.SetActive(markerSize > .006f);
                    if (markerSize > .006f)
                        SetLayer(visual.AimMarker, head + bias * 2f,
                                 facing, markerSize, markerSize);
                }
                return;
            }

            // Rail direction is a moving 1.2-cell tracer, not an instantaneous
            // infinite laser. Its collision is still just the original fast
            // projectile at its HEAD, matching the HTML projectile() rule.
            if (forward.sqrMagnitude < .5f) forward = Vector3.forward;
            Vector3 beamCenter = head - forward * RailTrailLength * .5f;
            Vector3 cameraRay = view != null
                ? (view.transform.position - beamCenter).normalized : Vector3.up;
            Vector3 screenUp = Vector3.Cross(cameraRay, forward);
            if (screenUp.sqrMagnitude < .0001f)
                screenUp = Vector3.Cross(Vector3.up, forward);
            screenUp.Normalize();
            Vector3 screenNormal = Vector3.Cross(forward, screenUp).normalized;
            Quaternion orient = Quaternion.LookRotation(screenNormal, screenUp);

            SetLayer(visual.Halo, beamCenter, orient, RailTrailLength, .235f);
            SetLayer(visual.Core, beamCenter, orient, RailTrailLength * .96f, .069f);
            SetLayer(visual.Tip, head, facing, .175f, .175f);
        }

        private Transform AddLayer(Transform parent, string title, Material material)
        {
            var obj = new GameObject(title);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = sharedQuad;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj.transform;
        }

        private static void SetLayer(Transform layer, Vector3 point,
                                     Quaternion rotation, float width, float height)
        {
            if (layer == null) return;
            layer.SetPositionAndRotation(point, rotation);
            layer.localScale = new Vector3(width, height, 1f);
        }

        private static Mesh BuildQuad()
        {
            var quad = new Mesh { name = "Shared projectile FX quad" };
            quad.vertices = new[]
            {
                new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0),
                new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0)
            };
            quad.uv = new[]
            {
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(1, 1), new Vector2(0, 1)
            };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateNormals();
            return quad;
        }

        private Texture2D MakeOrbTexture(string name, Color outer, Color middle, Color core)
        {
            const int resolution = 64;
            var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var colors = new Color32[resolution * resolution];
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float dx = (x + .5f) / resolution * 2f - 1f;
                    float dy = (y + .5f) / resolution * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float haze = Mathf.Pow(Mathf.Clamp01(1f - r), 1.7f);
                    float energy = Mathf.Pow(Mathf.Clamp01(1f - r / .62f), 2.4f);
                    float hot = Mathf.Pow(Mathf.Clamp01(1f - r / .29f), 1.65f);
                    Color c = Color.Lerp(outer, middle, Mathf.Clamp01(energy * 2.0f));
                    c = Color.Lerp(c, core, Mathf.Clamp01(hot * 1.7f));
                    c.a = Mathf.Clamp01(haze * .88f + energy * .30f + hot * .22f);
                    colors[y * resolution + x] = c;
                }
            }
            tex.SetPixels32(colors);
            tex.Apply(false, true);
            textures.Add(tex);
            return tex;
        }

        private Texture2D MakeBeamTexture(string name, Color outside, Color inside, bool hotCore)
        {
            const int width = 128, height = 32;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var colors = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // +X is the flight direction. Fade toward the old tail,
                    // keep the projectile head hot and clearly dangerous.
                    float along = (x + .5f) / width;
                    float across = Mathf.Abs(((y + .5f) / height) * 2f - 1f);
                    float radial = Mathf.Pow(Mathf.Clamp01(1f - across),
                                             hotCore ? .68f : 2.15f);
                    float taper = Mathf.Pow(along, hotCore ? .45f : .70f);
                    float brightness = Mathf.Clamp01((1f - across) * (hotCore ? 2f : 1.3f));
                    Color c = Color.Lerp(outside, inside, brightness);
                    c.a = Mathf.Clamp01(radial * taper * (hotCore ? .99f : .76f));
                    colors[y * width + x] = c;
                }
            }
            tex.SetPixels32(colors);
            tex.Apply(false, true);
            textures.Add(tex);
            return tex;
        }

        private Material CreateMaterial(string name, Texture2D texture)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) throw new InvalidOperationException(
                "No compatible transparent unlit shader found for projectile FX.");

            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            // URP transparent: depth tested, no depth writes, soft alpha blend.
            // This produces a luminous-looking projectile WITHOUT point lights,
            // Bloom dependency, custom ShaderGraph or changes to the URP asset.
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend"))
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend"))
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            materials.Add(mat);
            return mat;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (Material mat in materials)
                if (mat != null) UnityEngine.Object.Destroy(mat);
            foreach (Texture2D tex in textures)
                if (tex != null) UnityEngine.Object.Destroy(tex);
            if (sharedQuad != null) UnityEngine.Object.Destroy(sharedQuad);
            materials.Clear();
            textures.Clear();
        }
    }
}

