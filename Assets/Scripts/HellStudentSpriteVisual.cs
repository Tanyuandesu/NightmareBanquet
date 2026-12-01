using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Phase 1 PixelLab visual adapter. Contains NO hitboxes or combat logic.
    /// Legacy visual still owns triggers, warnings, and melee/shot FX.
    /// Available only when the local Resources art pack has been imported.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class HellStudentSpriteVisual : MonoBehaviour
    {
        // Append Fists: preserve the numeric values of existing enum items.
        public enum HeldWeapon { Bat, Megaphone, RedPen, Grimoire, Boss, Fists }

        private const int Cell = 124;
        private const int Columns = 9;
        private const int BodyRows = 17;
        private const int WeaponRows = 8;
        private const float CanvasWorldHeight = 1.21f;
        private const float VisibleWorldHeight = .86f;
        private const float WalkFps = 8f;

        private static readonly string[] Names =
        {
            "South", "South-East", "East", "North-East",
            "North", "North-West", "West", "South-West"
        };

        private Texture2D bodyAtlas, weaponAtlas, attackAtlas, attackWeaponAtlas;
        private Texture2D closedBook, openBook;
        private Texture2D bossFingerAtlas, displayedBodyAtlas;
        private bool bossUsesFinger;
        private bool bookOpen;
        private bool hasAttackWeaponAtlas;
        private bool usingAttackWeaponTexture;
        private bool hasAttackAtlas;
        private bool usingAttackTexture;
        private float recoveryUntil, shotFinishUntil, lastShotFlash;
        private bool previousSwing;
        private Material bodyMaterial, weaponMaterial;
        private Mesh bodyMesh, weaponMesh;
        private MeshRenderer bodyRenderer, weaponRenderer;
        private Transform billboard, bodyQuad, weaponQuad;
        private Transform player;
        private Camera view;
        private NavMeshAgent navAgent;
        private HellEnemyPerception perception;
        private HellEnemyHealth health;
        private HellRusherCombat rusher;
        private HellRangedEnemyCombat ranged;
        private HellBossBrain boss;
        private HeldWeapon held;
        private string skinId = HellStudentSkinCatalog.DefaultSkinId;
        private Vector2 weaponGrip = new Vector2(47f, 74f);
        private bool hasWeaponGrip = true;
        private Vector2[,] weaponFrameOffsets;
        // Different pose families share a weapon texture but must NOT share
        // alignment deltas. This table follows the real South melee frames.
        private Vector2[,] weaponAttackFrameOffsets;
        private float[] batAttackAngles;
        // Shared idle bat was authored against Student A's (47,74) hand.
        private Vector2 overlaySourceGrip = new Vector2(47f, 74f);
        // Visual-only yaw: never rotate the gameplay root / NavMeshAgent.
        private const float TurnDegreesPerSecond = 480f;
        private const float DirectionHysteresisDegrees = 6f;
        private Vector3 lastFacing = Vector3.forward;
        private Vector3 previousWorldPosition;
        private bool hasWorldPositionSample;
        private bool hasFacingSample;
        private int lastDirection = -1;
        private readonly int[] lastLampDirections = { -1, -1 };
#if UNITY_EDITOR
        private int previewWalkFrame = -1;
        private float previewAttackProgress = -1;

        public void SetShadowPreviewPose(Vector3 facing, int walkFrame, float attackProgress)
        {
            // Only the stand-in created without health or combat is eligible.
            if (health != null || rusher != null || ranged != null || boss != null)
                throw new System.InvalidOperationException("Shadow preview cannot drive a combat actor.");
            lastFacing = facing.normalized;
            hasFacingSample = true;
            previewWalkFrame = walkFrame;
            previewAttackProgress = attackProgress;
        }

        public bool HasShadowPreviewAttack => hasAttackAtlas;
#endif
        private int lastBodyRow = -1, lastBodyCol = -1;
        private int lastWeaponRow = -1, lastWeaponCol = -1;
        private bool ready;
        private HellEnemyScaleAnchor proportion;

        public bool Ready => ready;
        public string SkinId => skinId;

        // Read-only rendering snapshot for anomaly outlines/echoes. No texture copies.
        public bool TryGetAnomalyFrame(out Texture2D atlas, out Transform quad,
                                       out Vector4 rect, out Vector2 pixels)
        {
            atlas = displayedBodyAtlas; quad = bodyQuad;
            pixels = new Vector2(Cell, Cell); rect = Vector4.zero;
            if (!ready || atlas == null || quad == null || lastBodyRow < 0) return false;
            int rows = usingAttackTexture ? 1 : BodyRows;
            rect = new Vector4(lastBodyCol / (float)Columns,
                1f - (lastBodyRow + 1f) / rows,
                (lastBodyCol + 1f) / Columns, 1f - lastBodyRow / (float)rows);
            return true;
        }

        public bool Initialize(HellEnemyHealth hp, Transform target, HeldWeapon weapon,
                               HellRusherCombat melee = null,
                               HellRangedEnemyCombat rangedCombat = null,
                               HellBossBrain bossCombat = null)
        {
            // The skin identity is independent of the existing combat class.
            HellStudentSkinTag tag = GetComponent<HellStudentSkinTag>();
            HellStudentSkinDefinition skin = HellStudentSkinCatalog.Resolve(
                tag != null ? tag.SkinId : null);
            skinId = skin.SkinId;
            bodyAtlas = skin.Load("Body");
            bool needsOverlay = weapon == HeldWeapon.Bat || weapon == HeldWeapon.Megaphone;
            string overlayName = weapon == HeldWeapon.Bat
                ? "BatOverlay" : "MegaphoneOverlay";
            weaponAtlas = needsOverlay ? skin.Load(overlayName) : null;
            bool borrowedOverlay = needsOverlay &&
                Resources.Load<Texture2D>(
                    "HellStudent/" + skinId + "/" + overlayName) == null;

            // No art? The old HTML pixel renderer remains fully operational.
            if (bodyAtlas == null || (needsOverlay && weaponAtlas == null))
            {
                string missing = bodyAtlas == null ? "Body" : overlayName;
                HellStudentSkinCatalog.WarnOnce(skinId + "/" + missing,
                    "HELL PixelLab [" + skinId + "]: missing required " +
                    missing + (missing == "Body"
                        ? " (" + skin.ExpectedPath(missing) + ")"
                        : " (searched skin-specific, HellStudent/Shared/" +
                          missing + ", and HellStudent/" + missing + ")") +
                    "; legacy enemy visual retained.");
                return false;
            }
            if (bodyAtlas.width != Cell * Columns ||
                bodyAtlas.height != Cell * BodyRows ||
                (needsOverlay &&
                 (weaponAtlas.width != Cell * Columns ||
                  weaponAtlas.height != Cell * WeaponRows)))
            {
                HellStudentSkinCatalog.WarnOnce(skinId + "/dimensions",
                    "HELL PixelLab [" + skinId +
                    "]: invalid Body or overlay size; expected 1116x2108 " +
                    "and 1116x992. Legacy visual retained.");
                return false;
            }

            held = weapon;
            if (needsOverlay)
            {
                hasWeaponGrip = skin.TryGetGrip(held == HeldWeapon.Bat,
                                                out weaponGrip);
                if (!hasWeaponGrip && borrowedOverlay)
                {
                    // First-pass preview deliberately keeps Student A's old
                    // procedural swing/recoil, pending hand alignment tests.
                    weaponGrip = new Vector2(47f, 74f);
                    hasWeaponGrip = true;
                    HellStudentSkinCatalog.WarnOnce(skinId + "/shared-" + held,
                        "HELL PixelLab [" + skinId + "]: shared " + overlayName +
                        " loaded with Student A's temporary grip (47,74). " +
                        "Inspect hand alignment in TRAINING; optional " +
                        "WeaponGrip.txt / WeaponOffsets.txt can correct it.");
                }
                else if (!hasWeaponGrip)
                    HellStudentSkinCatalog.WarnOnce(skinId + "/unaligned-" + held,
                        "HELL PixelLab [" + skinId + "]: local overlay has no " +
                        "valid WeaponGrip.txt; holding authored position.");
                weaponFrameOffsets = skin.LoadWeaponOffsets(
                    held == HeldWeapon.Bat ? "Bat" : "Megaphone");
                if (held == HeldWeapon.Bat)
                {
                    weaponAttackFrameOffsets = skin.LoadWeaponOffsets("BatAttack");
                    skin.TryLoadBatAttackAngles(out batAttackAngles);
                    // A borrowed full-cell overlay is aligned to the
                    // ORIGINAL Student A grip, not the current student.
                    overlaySourceGrip = borrowedOverlay
                        ? new Vector2(47f, 74f) : weaponGrip;
                    if (batAttackAngles != null && !hasWeaponGrip)
                    {
                        HellStudentSkinCatalog.WarnOnce(skinId + "/bat-socket",
                            "HELL PixelLab [" + skinId +
                            "]: BatAttackAngles needs a valid WeaponGrip; " +
                            "falling back to procedural weapon animation.");
                        batAttackAngles = null;
                    }
                }
            }
            health = hp;
            player = target;
            rusher = melee;
            ranged = rangedCombat;
            boss = bossCombat;
            perception = GetComponent<HellEnemyPerception>();
            navAgent = GetComponent<NavMeshAgent>();
            var motor = player != null ? player.GetComponent<HellPlayerMotor>() : null;
            view = motor != null ? motor.View : Camera.main;

            // Real PixelLab 9-cell (idle + 8 frames) front attack.
            // Warden cast is included in Git; other attack sheets may still
            // come from the existing local art packs.
            string attackName =
                weapon == HeldWeapon.Fists ? "FistAttackSouth" :
                weapon == HeldWeapon.Bat ? "BatAttackSouth" :
                weapon == HeldWeapon.RedPen ? "FingerAttackSouth" :
                weapon == HeldWeapon.Grimoire || weapon == HeldWeapon.Boss
                    ? "BookAttackSouth" : "MegaphoneAttackSouth";
            attackAtlas = skin.Load(attackName);
            hasAttackAtlas = attackAtlas != null &&
                             attackAtlas.width == Cell * Columns &&
                             attackAtlas.height == Cell;
            attackWeaponAtlas = held == HeldWeapon.Bat
                ? skin.Load("BatAttackSouth_Weapon") : null;
            hasAttackWeaponAtlas = attackWeaponAtlas != null &&
                                   attackWeaponAtlas.width == Cell * Columns &&
                                   attackWeaponAtlas.height == Cell;
            if (hasAttackWeaponAtlas)
            {
                attackWeaponAtlas.filterMode = FilterMode.Point;
                attackWeaponAtlas.wrapMode = TextureWrapMode.Clamp;
            }
            if (attackAtlas != null && !hasAttackAtlas)
                Debug.LogWarning("HELL PixelLab: attack sheet has invalid dimensions. " +
                                 "Expected one South row, 1116x124 PNG: " + attackAtlas.name);
            if (hasAttackAtlas)
            {
                attackAtlas.filterMode = FilterMode.Point;
                attackAtlas.wrapMode = TextureWrapMode.Clamp;
                Debug.Log("HELL PixelLab: real South attack frames loaded for " + held);
            }
            else
            {
                HellStudentSkinCatalog.WarnOnce(skinId + "/" + attackName,
                    "HELL PixelLab [" + skinId + "]: missing/invalid " +
                    attackName + " (1116x124) at " + skin.ExpectedPath(attackName) +
                    (!needsOverlay ? "; legacy visual retained." :
                    "; existing procedural weapon animation retained."));
            }

            // Unarmed Prefect and book Warden require real body attacks;
            // missing/invalid art retains the complete legacy visual.
            if (!needsOverlay && !hasAttackAtlas) return false;
            if (held == HeldWeapon.Boss)
            {
                bossFingerAtlas = skin.Load("FingerAttackSouth");
                if (boss == null || bossFingerAtlas == null ||
                    bossFingerAtlas.width != Cell * Columns || bossFingerAtlas.height != Cell)
                {
                    HellStudentSkinCatalog.WarnOnce(skinId + "/BossFinger",
                        "HELL PixelLab [" + skinId +
                        "]: Boss requires FingerAttackSouth (1116x124) and " +
                        "a Boss brain; legacy enemy visual retained.");
                    return false;
                }
                bossFingerAtlas.filterMode = FilterMode.Point;
                bossFingerAtlas.wrapMode = TextureWrapMode.Clamp;
            }
            if (held == HeldWeapon.Grimoire)
            {
                closedBook = BuildBookTexture(false);
                openBook = BuildBookTexture(true);
                weaponAtlas = closedBook;
            }
            bodyAtlas.filterMode = FilterMode.Point;
            bodyAtlas.wrapMode = TextureWrapMode.Clamp;
            if (weaponAtlas != null)
            {
                weaponAtlas.filterMode = FilterMode.Point;
                weaponAtlas.wrapMode = TextureWrapMode.Clamp;
            }

            var root = new GameObject("PixelLab " + skinId + " - visual only");
            root.transform.SetParent(transform, false);
            billboard = root.transform;
            CreateLayer("Student body", bodyAtlas, BodyLook(),
                        out bodyQuad, out bodyMesh, out bodyRenderer, out bodyMaterial);
            CreateLayer("Independent held weapon", weaponAtlas != null ? weaponAtlas : bodyAtlas,
                        HellNightmareEnemyLook.Style.Weapon,
                        out weaponQuad, out weaponMesh, out weaponRenderer, out weaponMaterial);

            // Character and weapon use separate transparent quads and atlases.
            // Weapon overlay cells have pixel-accurate hand offsets for Student A.
            bodyRenderer.sortingOrder = 0;
            weaponRenderer.sortingOrder = 1;
            // An unarmed Rusher attacks through its BODY sprite only.
            // Never render the bat overlay, even as a temporary prop.
            weaponRenderer.enabled = held != HeldWeapon.RedPen &&
                                     held != HeldWeapon.Boss &&
                                     held != HeldWeapon.Fists;
            // Valid attachment pose even if a cast asks for its origin before the first LateUpdate.
            float initialCanvas=CanvasWorldHeight*(boss!=null ? .90f : 1f);
            bodyQuad.localPosition=new Vector3(0,.5f,0);
            bodyQuad.localScale=new Vector3(initialCanvas,initialCanvas,1);
            weaponQuad.localPosition=held==HeldWeapon.Grimoire
                ? new Vector3(.35f,.81f,.018f) : new Vector3(0,.5f,.012f);
            weaponQuad.localScale=held==HeldWeapon.Grimoire
                ? new Vector3(.38f,.38f,1) : bodyQuad.localScale;
            proportion=HellEnemyScaleAnchor.For(gameObject);
            proportion.ConfigureStudent(bodyAtlas,boss!=null);
            proportion.ApplyStudent(billboard);
            ready = true;
            Debug.Log("HELL PixelLab: " + Names[0] + " " + skinId + " + " + held +
                      " visual loaded (8 directions; no bone rigging).");
            return true;
        }

        // South source art raises the character's LEFT hand (screen-right).
        // Pixel coordinate is measured from the top-left of a 124px cell.
        // ShowCell compensates quad handedness, so local X is negated here
        // too; this does not mirror the source character.
        public bool TryGetPrefectFingertip(out Vector3 position)
        {
            position = transform.position;
            if (!ready || (held != HeldWeapon.RedPen && held != HeldWeapon.Boss) || !hasAttackAtlas ||
                view == null || health == null || !health.Alive) return false;
            Vector3 toward = view.transform.position - transform.position;
            toward.y = 0f;
            Quaternion facing = toward.sqrMagnitude > .0001f
                ? Quaternion.LookRotation(toward, Vector3.up) : billboard.rotation;
            float scale = bodyQuad.localScale.y;
            var source=new Vector3(-(80f/Cell-.5f)*scale,
                .5f+(.5f-50f/Cell)*scale,.012f);
            position=transform.position+facing*(proportion!=null?proportion.Point(source):source);
            return true;
        }

        public bool TryGetBookOrigin(out Vector3 position)
        {
            position=transform.position;
            if (!ready || held!=HeldWeapon.Grimoire || weaponQuad==null) return false;
            position=weaponQuad.position;
            return true;
        }

        private static Texture2D BuildBookTexture(bool open)
        {
            const int size = 48;
            var pixels = new Color32[size * size];
            Color32 ink = new Color32(25, 18, 33, 255);
            Color32 cover = new Color32(85, 36, 71, 255);
            Color32 gold = new Color32(219, 172, 87, 255);
            Color32 paper = new Color32(239, 219, 173, 255);
            Color32 shade = new Color32(183, 151, 118, 255);
            if (open)
            {
                PaintBookRect(pixels, 3, 10, 42, 29, ink);
                PaintBookRect(pixels, 4, 12, 40, 25, cover);
                PaintBookRect(pixels, 6, 13, 17, 22, paper);
                PaintBookRect(pixels, 25, 13, 17, 22, paper);
                PaintBookRect(pixels, 22, 14, 4, 22, shade);
                PaintBookRect(pixels, 23, 14, 2, 22, ink);
                for (int y = 17; y < 33; y += 4)
                {
                    PaintBookRect(pixels, 9, y, 10, 1, shade);
                    PaintBookRect(pixels, 29, y, 10, 1, shade);
                }
                PaintBookRect(pixels, 22, 35, 4, 7, gold);
            }
            else
            {
                PaintBookRect(pixels, 13, 5, 24, 38, ink);
                PaintBookRect(pixels, 15, 7, 20, 34, cover);
                PaintBookRect(pixels, 16, 8, 2, 32, gold);
                PaintBookRect(pixels, 33, 10, 2, 28, paper);
                PaintBookRect(pixels, 20, 11, 10, 1, gold);
                PaintBookRect(pixels, 20, 36, 10, 1, gold);
                PaintBookRect(pixels, 23, 20, 4, 10, gold);
                PaintBookRect(pixels, 20, 23, 10, 4, gold);
                PaintBookRect(pixels, 24, 23, 2, 4, paper);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = open ? "OpenBook" : "ClosedBook",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static void PaintBookRect(Color32[] pixels, int x, int y,
                                           int width, int height, Color32 color)
        {
            for (int row = y; row < y + height; row++)
                for (int col = x; col < x + width; col++)
                    pixels[(47 - row) * 48 + col] = color;
        }

        private HellNightmareEnemyLook.Style BodyLook()
        {
            if (boss != null || held == HeldWeapon.Boss) return HellNightmareEnemyLook.Style.Boss;
            switch (held)
            {
                case HeldWeapon.Megaphone: return HellNightmareEnemyLook.Style.Shooter;
                case HeldWeapon.RedPen: return HellNightmareEnemyLook.Style.Prefect;
                case HeldWeapon.Grimoire: return HellNightmareEnemyLook.Style.Warden;
                default: return HellNightmareEnemyLook.Style.Rusher;
            }
        }

        private void CreateLayer(string name, Texture2D atlas, HellNightmareEnemyLook.Style look,
                                 out Transform layer, out Mesh mesh,
                                 out MeshRenderer renderer, out Material material)
        {
            var child = new GameObject(name);
            child.transform.SetParent(billboard, false);
            layer = child.transform;
            layer.localScale = new Vector3(CanvasWorldHeight, CanvasWorldHeight, 1f);

            mesh = new Mesh { name = name + " UV frame quad" };
            mesh.vertices = new[]
            {
                new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0),
                new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0)
            };
            mesh.uv = new Vector2[4];
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            child.AddComponent<MeshFilter>().sharedMesh = mesh;

            Shader shader = HellNightmareEnemyLook.FindShader() ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = new Material(shader) { name = name + " point-filtered cutout" };
            HellNightmareEnemyLook.Configure(material, look, look != HellNightmareEnemyLook.Style.Weapon);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", atlas);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", atlas);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            if (material.HasProperty("_AlphaClip"))
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", .5f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }

            renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            HellSchoolActorLighting.Bind(renderer,transform,boss!=null);
        }

        private static void ShowCell(Mesh mesh, Material material, int row, int col, int rows)
        {
            float u0 = (float)col / Columns, u1 = (float)(col + 1) / Columns;
            float v0 = 1f - (float)(row + 1) / rows;
            float v1 = 1f - (float)row / rows;
            HellNightmareEnemyLook.SetFrame(material, new Vector4(u0, v0, u1, v1));
            // The front side of a camera-facing quad has its local X axis
            // opposite the viewing camera's screen-right axis. Flip UV X
            // so the user's right hand remains on the correct screen side.
            mesh.uv = new[]
            {
                new Vector2(u1, v0), new Vector2(u0, v0),
                new Vector2(u0, v1), new Vector2(u1, v1)
            };
        }

        private bool IsAttackLocked()
        {
            return boss != null && (boss.IsAiming || boss.IsFiringCannon ||
                       boss.IsMeleeWarning || boss.IsSwinging) ||
                   rusher != null && (rusher.WindingUp || rusher.VisualSwing) ||
                   ranged != null && (ranged.IsAiming || ranged.IsMeleeWarning ||
                                       ranged.IsSwinging);
        }

        private Vector3 SamplePlanarMotion()
        {
            Vector3 position = transform.position;
            Vector3 delta = hasWorldPositionSample
                ? position - previousWorldPosition : Vector3.zero;
            previousWorldPosition = position;
            hasWorldPositionSample = true;
            delta.y = 0f;

            // Agent.Move-based strafes and retreats may not publish an
            // accurate agent.velocity. Actual displacement takes priority.
            // Ignore teleport/blink-sized position changes.
            if (delta.sqrMagnitude > .00000625f && delta.sqrMagnitude < .36f)
                return delta;

            if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
            {
                Vector3 velocity = navAgent.velocity;
                velocity.y = 0f;
                if (velocity.sqrMagnitude > .015f) return velocity;
            }
            return Vector3.zero;
        }

        private int DirectionFacingCamera(Vector3 motion)
        {
            Vector3 towardCamera = view != null
                ? view.transform.position - transform.position
                : player != null ? player.position - transform.position : Vector3.back;
            towardCamera.y = 0f;
            if (towardCamera.sqrMagnitude < .001f) towardCamera = Vector3.back;
            towardCamera.Normalize();


            // A plain Walk cycle cannot depict strafing or backpedaling.
            // Therefore travel direction wins whenever the actor moves.
            // During a committed attack (or while stationary and watching
            // the player) the body can face the player again.
            Vector3 desired = lastFacing;
            bool attackLocked = IsAttackLocked();
            if (!attackLocked && motion.sqrMagnitude > .00000625f)
                desired = motion;
            else if (player != null && (attackLocked ||
                    perception != null && perception.Pursuing &&
                    perception.PlayerVisible))
                desired = player.position - transform.position;

            desired.y = 0f;
            if (desired.sqrMagnitude > .0001f)
            {
                desired.Normalize();
                if (!hasFacingSample)
                {
                    lastFacing = desired;
                    hasFacingSample = true;
                }
                else if (Time.deltaTime > 0f)
                {
                    lastFacing = Vector3.RotateTowards(
                        lastFacing, desired,
                        TurnDegreesPerSecond * Mathf.Deg2Rad * Time.deltaTime,
                        0f).normalized;
                }
            }

            return DirectionFrom(lastFacing, towardCamera, ref lastDirection);
        }

        private static int DirectionFrom(Vector3 facing, Vector3 observer, ref int previous)
        {
            Vector3 screenRight = Vector3.Cross(observer, Vector3.up).normalized;
            float angle = Mathf.Atan2(Vector3.Dot(facing, screenRight),
                Vector3.Dot(facing, observer)) * Mathf.Rad2Deg;
            int nearest = (Mathf.RoundToInt(angle / 45f) + 8) % 8;
            if (previous >= 0 && nearest != previous)
            {
                // A 6-degree dead zone prevents 8-direction flicker at
                // boundaries during tiny navigation/pathfinding corrections.
                float currentCenter = previous * 45f;
                if (Mathf.Abs(Mathf.DeltaAngle(currentCenter, angle)) <
                    22.5f + DirectionHysteresisDegrees)
                    return previous;
            }
            previous = nearest;
            return nearest;
        }

        /// <summary>
        /// Attack progress is an animation-only read of the established
        /// combat timers. Nothing in here calls Fire, damages the player,
        /// shifts the NavMeshAgent, or changes attack cadence.
        /// </summary>
        private bool TryAttackPose(out float progress)
        {
            progress = 0f;
            if (boss != null)
            {
                bossUsesFinger = boss.IsAiming || boss.IsFiringCannon ||
                                 boss.FingerVisualRemaining > 0f;
                if (bossUsesFinger)
                {
                    if (boss.IsAiming)
                        progress = .40f * Mathf.Clamp01(boss.AimProgress / .30f);
                    else if (boss.IsFiringCannon)
                        progress = .51f; // original FireCannon event: firing frame 5
                    else
                        progress = .51f + .45f * Mathf.Clamp01(1f -
                            boss.FingerVisualRemaining / HellBossBrain.VisualRecoverySeconds);
                    return true;
                }
                if (boss.PurpleVisualRemaining > 0f)
                {
                    // Purple Fan is immediate in gameplay. Start at open
                    // palms (frame 4), hold through inner-shot delayed release.
                    progress = boss.PurpleVisualRemaining > HellBossBrain.VisualRecoverySeconds
                        ? .40f : .51f + .45f * Mathf.Clamp01(1f -
                            boss.PurpleVisualRemaining / HellBossBrain.VisualRecoverySeconds);
                    return true;
                }
                if (boss.IsSwinging)
                {
                    progress = .52f + .36f * (1f - boss.SwingOpacity);
                    return true;
                }
                return false;
            }
            if (rusher != null)
            {
                bool winding = rusher.WindingUp;
                bool swinging = rusher.VisualSwing;
                if (previousSwing && !swinging)
                    recoveryUntil = Time.time + .16f;
                previousSwing = swinging;

                if (winding)
                {
                    progress = .53f * Mathf.Clamp01(rusher.WarningProgress);
                    return true;
                }
                if (swinging)
                {
                    progress = .53f + .29f * (1f - rusher.SwingOpacity);
                    return true;
                }
                if (Time.time < recoveryUntil)
                {
                    progress = .82f + .18f *
                        (1f - (recoveryUntil - Time.time) / .16f);
                    return true;
                }
                return false;
            }

            if (ranged != null)
            {
                if (held == HeldWeapon.Grimoire)
                {
                    // Preserve melee gameplay too, reusing the same cast pose.
                    if (ranged.IsMeleeWarning)
                    {
                        progress = .40f * ranged.MeleeProgress;
                        return true;
                    }
                    if (ranged.IsSwinging)
                    {
                        progress = .51f + .45f * (1f - ranged.SwingOpacity);
                        return true;
                    }
                    float remaining = ranged.WardenCastRemaining;
                    if (remaining <= 0f) return false;
                    float elapsed = HellRangedEnemyCombat.WardenCastDuration - remaining;
                    // Frames 1-3 gather; frame 4 holds through all delayed
                    // releases; frames 5-8 recover. No projectile timing changes.
                    progress = elapsed < .16f ? .40f * elapsed / .16f :
                        remaining > HellRangedEnemyCombat.WardenCastRecovery ? .40f :
                        .51f + .45f * (1f - remaining /
                            HellRangedEnemyCombat.WardenCastRecovery);
                    return true;
                }
                if (held == HeldWeapon.RedPen)
                {
                    // Prefect: windup holds the aiming frame until EXISTING
                    // combat fires the rail; flash then triggers recoil and
                    // recovery. Visuals never decide projectile spawn time.
                    float prefectFlash = ranged.ShotFlash;
                    if (prefectFlash > lastShotFlash + .025f)
                        shotFinishUntil = Time.time + .32f;
                    lastShotFlash = prefectFlash;
                    if (ranged.IsAiming)
                    {
                        progress = Mathf.Min(.40f,
                            .40f * Mathf.Clamp01(ranged.AimProgress / .30f));
                        return true;
                    }
                    if (prefectFlash > 0f || Time.time < shotFinishUntil)
                    {
                        float elapsed = Mathf.Clamp01(
                            1f - (shotFinishUntil - Time.time) / .32f);
                        progress = .51f + .45f * elapsed;
                        return true;
                    }
                    return false;
                }
                float flash = ranged.ShotFlash;
                // Detect an independent shot, not an arbitrary FPS update.
                if (flash > lastShotFlash + .025f)
                    shotFinishUntil = Time.time + .20f;
                lastShotFlash = flash;
                if (flash > 0f || Time.time < shotFinishUntil)
                {
                    float t = Mathf.Clamp01((shotFinishUntil - Time.time) / .20f);
                    progress = 1f - t;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Rotate each pre-aligned full-cell weapon overlay around the
        /// student's right hand, not around the 124px canvas centre.
        /// The arm remains part of the source body sprite, so the fallback
        /// is an intentionally limited weapon-motion preview.
        /// </summary>
        private void SetAttackMotion(int direction, int frame,
                                     bool attacking, bool useAttackArt,
                                     float progress, float scale,
                                     bool useFrameWeapon)
        {
            if (held == HeldWeapon.Fists)
            {
                // Real South punches supply all torso/arm motion. No bat,
                // procedural weapon swing, grip/socket or additional hitbox.
                bodyQuad.localRotation = Quaternion.identity;
                weaponQuad.localRotation = Quaternion.identity;
                return;
            }
            if (held == HeldWeapon.Grimoire)
            {
                bodyQuad.localRotation = Quaternion.identity;
                weaponQuad.localRotation = Quaternion.identity;
                // Billboard-local +X is screen-left. Outside face silhouette,
                // fixed relative to the actor, independent of 8-way travel pose.
                weaponQuad.localPosition = new Vector3(.35f * scale,
                    .81f + .015f * Mathf.Sin(Time.time * 2.6f), .018f);
                weaponQuad.localScale = new Vector3(.38f * scale, .38f * scale, 1f);
                if (bookOpen != attacking || lastWeaponRow < 0)
                {
                    bookOpen = attacking;
                    Texture2D book = bookOpen ? openBook : closedBook;
                    if (weaponMaterial.HasProperty("_BaseMap"))
                        weaponMaterial.SetTexture("_BaseMap", book);
                    if (weaponMaterial.HasProperty("_MainTex"))
                        weaponMaterial.SetTexture("_MainTex", book);
                    weaponMesh.uv = new[]
                    {
                        new Vector2(1f,0f), new Vector2(0f,0f),
                        new Vector2(0f,1f), new Vector2(1f,1f)
                    };
                    lastWeaponRow = 0;
                }
                return;
            }
            if (held == HeldWeapon.RedPen || held == HeldWeapon.Boss)
            {
                bodyQuad.localRotation = Quaternion.identity;
                return;
            }
            var pose = EvaluateWeaponPose(direction, frame, attacking, useAttackArt, progress, scale, useFrameWeapon);
            bodyQuad.localRotation = pose.BodyRotation;
            weaponQuad.localRotation = pose.Rotation;
            weaponQuad.localPosition = pose.Position;
        }

        private readonly struct WeaponPose
        {
            public readonly Vector3 Position;
            public readonly Quaternion Rotation, BodyRotation;
            public WeaponPose(Vector3 position, Quaternion rotation, Quaternion bodyRotation)
            {
                Position = position;
                Rotation = rotation;
                BodyRotation = bodyRotation;
            }
        }

        private WeaponPose EvaluateWeaponPose(int direction, int frame, bool attacking,
            bool useAttackArt, float progress, float scale, bool useFrameWeapon)
        {
            // A shared weapon still needs different sockets for walking
            // and the real body attack. Frame 0..8 now tracks the BODY pose,
            // not the idle weapon UV cell. No gameplay hitbox is moved.
            Vector2[,] sockets = held == HeldWeapon.Bat && useAttackArt &&
                                  weaponAttackFrameOffsets != null
                ? weaponAttackFrameOffsets : weaponFrameOffsets;
            Vector2 offsetPixels = sockets == null ? Vector2.zero :
                sockets[Mathf.Clamp(direction, 0, 7),
                        Mathf.Clamp(frame, 0, 8)];
            // Source PNG x increases to the right and y downward. The quad
            // has its X axis reversed by ShowCell; keep authored handedness.
            Vector3 offsetWorld = new Vector3(-offsetPixels.x,
                -offsetPixels.y, 0f) * (CanvasWorldHeight / Cell * scale);
            if (held == HeldWeapon.Bat && useAttackArt &&
                !useFrameWeapon && batAttackAngles != null &&
                weaponAttackFrameOffsets != null)
            {
                // Use the *actual* body attack frame and hand location,
                // never the old -142 degree procedural bat arc.
                // UV X was reversed by ShowCell. Both the image-X right
                // and image-Y down correspond to NEGATIVE billboard axes.
                int pose = Mathf.Clamp(frame, 0, 8);
                Vector2 target = weaponGrip +
                    weaponAttackFrameOffsets[0, pose];
                float pxWorld = CanvasWorldHeight / Cell * scale;
                Vector3 targetLocal = new Vector3(
                    Cell * .5f - target.x, Cell * .5f - target.y, 0f)
                    * pxWorld;
                Vector3 sourceLocal = new Vector3(
                    Cell * .5f - overlaySourceGrip.x,
                    Cell * .5f - overlaySourceGrip.y, 0f) * pxWorld;
                Quaternion poseRotation = Quaternion.Euler(
                    0f, 0f, batAttackAngles[pose]);
                Vector3 attackHandShift = targetLocal - poseRotation * sourceLocal;
                return new WeaponPose(new Vector3(attackHandShift.x, .5f + attackHandShift.y, .012f),
                    poseRotation, Quaternion.identity);
            }
            if (useFrameWeapon)
            {
                // Both attack images occupy matching 124px cells. The weapon
                // overlay contains a unique hand-aligned placement per frame:
                // absolutely no procedural rotation / re-anchoring is needed.
                return new WeaponPose(new Vector3(0f, .5f, .012f) + offsetWorld,
                    Quaternion.identity, Quaternion.identity);
            }
            if (!hasWeaponGrip)
            {
                // No reliable grip calibration for this character. Do not
                // rotate Student B's weapon about Student A's hand position.
                return new WeaponPose(new Vector3(0f, .5f, .012f) + offsetWorld,
                    Quaternion.identity, Quaternion.identity);
            }
            float rotation = 0f;
            float bodyTilt = 0f;
            float forward = 0f;
            if (attacking)
            {
                if (held == HeldWeapon.Bat)
                {
                    // Lift across shoulder, strike down, settle.
                    float lift = Mathf.SmoothStep(0f, 1f,
                        Mathf.Clamp01(progress / .53f));
                    if (progress <= .53f) rotation = -142f * lift;
                    else if (progress < .82f)
                    {
                        float strike = Mathf.SmoothStep(0f, 1f,
                            Mathf.Clamp01((progress - .53f) / .29f));
                        rotation = Mathf.Lerp(-142f, 16f, strike);
                    }
                    else
                    {
                        float recover = Mathf.SmoothStep(0f, 1f,
                            Mathf.Clamp01((progress - .82f) / .18f));
                        rotation = Mathf.Lerp(16f, 0f, recover);
                    }
                    bodyTilt = -3f * Mathf.Sin(progress * Mathf.PI);
                    forward = -1.7f * Mathf.Sin(progress * Mathf.PI);
                }
                else
                {
                    // Megaphone comes up for each slow blue orb, recoils,
                    // then drops. Shooting does not freeze navigation.
                    float lift = Mathf.SmoothStep(0f, 1f,
                        Mathf.Clamp01(progress / .32f));
                    float lower = Mathf.SmoothStep(0f, 1f,
                        Mathf.Clamp01((progress - .55f) / .45f));
                    rotation = Mathf.Lerp(0f, -58f, lift) * (1f - lower);
                    if (progress > .18f && progress < .65f)
                        rotation += 8f * Mathf.Sin((progress - .18f) / .47f *
                                                   Mathf.PI);
                    bodyTilt = 1.4f * Mathf.Sin(progress * Mathf.PI);
                }
            }
            // A real South body atlas already contains the torso motion.
            // Avoid adding another procedural body tilt over PixelLab art.
            if (held == HeldWeapon.Bat && useAttackArt)
            {
                bodyTilt = 0f;
                forward = 0f;
            }

            // Per-direction weapon overlays remain independent of the body.
            // Rotate about THIS skin's calibrated South hand pivot.
            // All walk/attack overlays remain full pre-aligned 124px cells.
            Vector2 grip = (weaponGrip - new Vector2(Cell * .5f, Cell * .5f))
                           / Cell * CanvasWorldHeight;
            Vector2 rotated = Quaternion.Euler(0f, 0f, rotation) * grip;
            Vector2 shift = (grip - rotated) * scale;
            var position = new Vector3(shift.x,
                .5f + shift.y + forward / Cell * CanvasWorldHeight * scale,
                direction == 0 || direction == 1 ||
                direction == 2 || direction == 7 ? .012f : -.012f) +
                offsetWorld;
            return new WeaponPose(position, Quaternion.Euler(0f, 0f, rotation),
                Quaternion.Euler(0f, 0f, bodyTilt));
        }

        private void LateUpdate()
        {
            if (!ready || billboard == null || view == null) return;
            Vector3 towards = view.transform.position - transform.position;
            towards.y = 0;
            if (towards.sqrMagnitude > .0001f)
                billboard.rotation = Quaternion.LookRotation(towards, Vector3.up);

            Vector3 motion = SamplePlanarMotion();
            int direction = DirectionFacingCamera(motion);
            bool attacking = TryAttackPose(out float attackProgress);
            bool walking = motion.sqrMagnitude > .00000625f;
            if (held != HeldWeapon.Megaphone && attacking) walking = false;
            int frame = walking ? Mathf.FloorToInt(Time.time * WalkFps) % 8 + 1 : 0;
#if UNITY_EDITOR
            if (previewWalkFrame >= 0)
            {
                frame = previewWalkFrame;
                attacking = previewAttackProgress >= 0f;
                attackProgress = previewAttackProgress;
            }
#endif
            bool useAttackArt = attacking && hasAttackAtlas;
            bool useAttackWeapon = useAttackArt && hasAttackWeaponAtlas;
            Texture2D atlas = useAttackArt
                ? (boss != null && bossUsesFinger ? bossFingerAtlas : attackAtlas)
                : bodyAtlas;
            // Both attack states use a South atlas. Switching book -> finger
            // must rebind even when useAttackArt stays true across the switch.
            if (usingAttackTexture != useAttackArt || displayedBodyAtlas != atlas)
            {
                if (bodyMaterial.HasProperty("_BaseMap"))
                    bodyMaterial.SetTexture("_BaseMap", atlas);
                if (bodyMaterial.HasProperty("_MainTex"))
                    bodyMaterial.SetTexture("_MainTex", atlas);
                usingAttackTexture = useAttackArt;
                displayedBodyAtlas = atlas;
                lastBodyRow = lastBodyCol = -1;
            }
            if (usingAttackWeaponTexture != useAttackWeapon)
            {
                Texture2D weaponTexture = useAttackWeapon
                    ? attackWeaponAtlas : weaponAtlas;
                if (weaponMaterial.HasProperty("_BaseMap"))
                    weaponMaterial.SetTexture("_BaseMap", weaponTexture);
                if (weaponMaterial.HasProperty("_MainTex"))
                    weaponMaterial.SetTexture("_MainTex", weaponTexture);
                usingAttackWeaponTexture = useAttackWeapon;
                lastWeaponRow = lastWeaponCol = -1;
            }

            // Only South is drawn for attacks. When another facing angle
            // remains visible, the old body continues for a transitional
            // frame; the swing overlay still follows its valid direction.
            int bodyRow = useAttackArt ? 0 :
                frame == 0 ? 0 :
                (held == HeldWeapon.Bat || held == HeldWeapon.Fists ? 9 : 1) + direction;
            int bodyCol = useAttackArt
                ? Mathf.Clamp(Mathf.FloorToInt(attackProgress * 8f) + 1, 1, 8)
                : frame == 0 ? direction : frame;
            if (lastBodyRow != bodyRow || lastBodyCol != bodyCol)
            {
                ShowCell(bodyMesh, bodyMaterial, bodyRow, bodyCol, useAttackArt ? 1 : BodyRows);
                HellNightmareEnemyLook.SetFacing(bodyMaterial, useAttackArt ? 0 : direction);
                lastBodyRow = bodyRow;
                lastBodyCol = bodyCol;
            }
            int weaponDirection = attacking && useAttackArt ? 0 : direction;
            int weaponFrame = useAttackWeapon ? bodyCol : attacking ? 0 : frame;
            if (held != HeldWeapon.Grimoire && held != HeldWeapon.Fists &&
                (lastWeaponRow != weaponDirection || lastWeaponCol != weaponFrame))
            {
                ShowCell(weaponMesh, weaponMaterial, weaponDirection, weaponFrame,
                         useAttackWeapon ? 1 : WeaponRows);
                lastWeaponRow = weaponDirection;
                lastWeaponCol = weaponFrame;
            }

            // Same close-up silhouette limit as the HTML renderer.
            Vector3 cameraForward = view.transform.parent != null
                ? view.transform.parent.forward : view.transform.forward;
            cameraForward.y = 0;
            cameraForward.Normalize();
            Vector3 displacement = transform.position - view.transform.position;
            displacement.y = 0;
            float perp = Vector3.Dot(displacement, cameraForward);
            float scale = 1f;
            if (perp > .001f && view.pixelHeight > 0)
            {
                float projection = (view.pixelWidth * .5f) /
                    Mathf.Tan(HellWorldScale.HorizontalFovDegrees * Mathf.Deg2Rad * .5f);
                float heightOnScreen = projection * VisibleWorldHeight *
                    (boss != null ? .90f : 1f) / perp;
                if (heightOnScreen > view.pixelHeight * 1.8f)
                    scale = view.pixelHeight * 1.8f / heightOnScreen;
            }
            if (HellRuntimeProportions.AdjustActors) scale=1f;
            if (boss != null) scale *= .90f;
            bodyQuad.localScale = new Vector3(CanvasWorldHeight * scale,
                                               CanvasWorldHeight * scale, 1f);
            weaponQuad.localScale = bodyQuad.localScale;
            bodyQuad.localPosition = new Vector3(0f, .5f, 0f);
            // Keep an independent weapon layer; attack motion runs around
            // the static right-hand anchor rather than rotating the avatar.
            // When a real South attack plays but no matching per-frame
            // weapon texture exists, the shared overlay still uses its idle
            // UV (column 0), while attachment chooses the actual body frame.
            int attachmentFrame = useAttackArt ? bodyCol : weaponFrame;
            SetAttackMotion(weaponDirection, attachmentFrame, attacking,
                            useAttackArt, attackProgress, scale,
                            useAttackWeapon);

            if (proportion!=null) proportion.ApplyStudent(billboard);

            bool hit = health != null && health.HitFlash > 0f;
            Color tint = boss != null && boss.BlinkFlash > 0f
                ? new Color(1f, .72f, 1f)
                : hit ? new Color(1f, .68f, .68f) : Color.white;
            if (bodyMaterial.HasProperty("_BaseColor"))
                bodyMaterial.SetColor("_BaseColor", tint);
            else if (bodyMaterial.HasProperty("_Color"))
                bodyMaterial.SetColor("_Color", tint);
            if (health != null && !health.Alive)
            {
                bodyRenderer.enabled = false;
                weaponRenderer.enabled = false;
            }

            SubmitShadows(frame, bodyCol, weaponFrame, attachmentFrame, attacking, useAttackArt, useAttackWeapon, attackProgress);
        }

        private void SubmitShadows(int frame, int bodyCol, int weaponFrame, int attachmentFrame,
            bool attacking, bool useAttackArt, bool useAttackWeapon, float attackProgress)
        {
            if (!bodyRenderer.enabled) return;
            for (int index = 0; index < HellSchoolActorShadowCaster.SourceCount; index++)
            {
                if (!HellSchoolActorShadowCaster.TryGet(index, transform.position, out var caster, out var toLamp))
                {
                    lastLampDirections[index] = -1;
                    continue;
                }
                var facing = HellSchoolActorShadowCaster.LampRotation(toLamp, lastFacing);
                int direction = DirectionFrom(lastFacing, facing * Vector3.forward, ref lastLampDirections[index]);
                SubmitShadowFrame(caster, facing, direction, frame, bodyCol, weaponFrame, attachmentFrame,
                    attacking, useAttackArt, useAttackWeapon, attackProgress);
            }
        }

        private void SubmitShadowFrame(HellSchoolActorShadowCaster caster, Quaternion facing, int direction,
            int frame, int bodyCol, int weaponFrame, int attachmentFrame,
            bool attacking, bool useAttackArt, bool useAttackWeapon, float attackProgress)
        {
            int lightBodyRow = useAttackArt || frame == 0 ? 0 :
                (held == HeldWeapon.Bat || held == HeldWeapon.Fists ? 9 : 1) + direction;
            int lightBodyCol = useAttackArt || frame != 0 ? bodyCol : direction;
            float shadowScale = boss != null ? .90f : 1f;
            Vector3 bodySize = new Vector3(CanvasWorldHeight * shadowScale, CanvasWorldHeight * shadowScale, 1f);
            Vector3 billboardScale = billboard.lossyScale;
            caster.Submit(this, bodyRenderer, displayedBodyAtlas,
                HellSchoolActorShadowCaster.AtlasFrame(lightBodyRow, lightBodyCol, useAttackArt ? 1 : BodyRows, Columns),
                billboard.position + Vector3.up * (.5f * billboardScale.y), facing * bodyQuad.localRotation,
                Vector3.Scale(billboardScale, bodySize));

            if (!weaponRenderer.enabled) return;
            if (held == HeldWeapon.Grimoire)
            {
                var bookPosition = new Vector3(.35f * shadowScale, weaponQuad.localPosition.y, .018f);
                var bookSize = new Vector3(.38f * shadowScale, .38f * shadowScale, 1f);
                caster.Submit(this, weaponRenderer, bookOpen ? openBook : closedBook, new Vector4(-1, 1, 1, 0),
                    billboard.position + facing * Vector3.Scale(billboardScale, bookPosition), facing,
                    Vector3.Scale(billboardScale, bookSize));
                return;
            }

            int lightWeaponDirection = useAttackArt ? 0 : direction;
            var weaponPose = EvaluateWeaponPose(lightWeaponDirection, attachmentFrame, attacking,
                useAttackArt, attackProgress, shadowScale, useAttackWeapon);
            caster.Submit(this, weaponRenderer, useAttackWeapon ? attackWeaponAtlas : weaponAtlas,
                HellSchoolActorShadowCaster.AtlasFrame(lightWeaponDirection, weaponFrame, useAttackWeapon ? 1 : WeaponRows, Columns),
                billboard.position + facing * Vector3.Scale(billboardScale, weaponPose.Position), facing * weaponPose.Rotation,
                Vector3.Scale(billboardScale, bodySize));
        }

        private void OnDisable()
        {
            HellSchoolActorShadowCaster.Forget(bodyRenderer);
            HellSchoolActorShadowCaster.Forget(weaponRenderer);
        }

        private void OnDestroy()
        {
            if (bodyMesh != null) Destroy(bodyMesh);
            if (weaponMesh != null) Destroy(weaponMesh);
            if (bodyMaterial != null) Destroy(bodyMaterial);
            if (weaponMaterial != null) Destroy(weaponMaterial);
            if (closedBook != null) Destroy(closedBook);
            if (openBook != null) Destroy(openBook);
        }
    }
}




