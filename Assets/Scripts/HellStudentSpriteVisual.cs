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
    public sealed class HellStudentSpriteVisual : MonoBehaviour
    {
        public enum HeldWeapon { Bat, Megaphone }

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

        private Texture2D bodyAtlas, weaponAtlas;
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
        private HeldWeapon held;
        // Visual-only yaw: never rotate the gameplay root / NavMeshAgent.
        private const float TurnDegreesPerSecond = 480f;
        private const float DirectionHysteresisDegrees = 6f;
        private Vector3 lastFacing = Vector3.forward;
        private Vector3 previousWorldPosition;
        private bool hasWorldPositionSample;
        private bool hasFacingSample;
        private int lastDirection = -1;
        private int lastBodyRow = -1, lastBodyCol = -1;
        private int lastWeaponRow = -1, lastWeaponCol = -1;
        private bool ready;

        public bool Ready => ready;

        public bool Initialize(HellEnemyHealth hp, Transform target, HeldWeapon weapon,
                               HellRusherCombat melee = null,
                               HellRangedEnemyCombat rangedCombat = null)
        {
            bodyAtlas = Resources.Load<Texture2D>("HellStudent/StudentA");
            weaponAtlas = Resources.Load<Texture2D>(
                weapon == HeldWeapon.Bat
                    ? "HellStudent/BatOverlay"
                    : "HellStudent/MegaphoneOverlay");

            // No art? The old HTML pixel renderer remains fully operational.
            if (bodyAtlas == null || weaponAtlas == null) return false;
            if (bodyAtlas.width != Cell * Columns ||
                bodyAtlas.height != Cell * BodyRows ||
                weaponAtlas.width != Cell * Columns ||
                weaponAtlas.height != Cell * WeaponRows)
            {
                Debug.LogWarning("HELL student art: expected 124px cells; legacy visual retained.");
                return false;
            }

            held = weapon;
            health = hp;
            player = target;
            rusher = melee;
            ranged = rangedCombat;
            perception = GetComponent<HellEnemyPerception>();
            navAgent = GetComponent<NavMeshAgent>();
            var motor = player != null ? player.GetComponent<HellPlayerMotor>() : null;
            view = motor != null ? motor.View : Camera.main;

            bodyAtlas.filterMode = FilterMode.Point;
            weaponAtlas.filterMode = FilterMode.Point;
            bodyAtlas.wrapMode = TextureWrapMode.Clamp;
            weaponAtlas.wrapMode = TextureWrapMode.Clamp;

            var root = new GameObject("PixelLab Student A - visual only");
            root.transform.SetParent(transform, false);
            billboard = root.transform;
            CreateLayer("Student body", bodyAtlas,
                        out bodyQuad, out bodyMesh, out bodyRenderer, out bodyMaterial);
            CreateLayer("Independent held weapon", weaponAtlas,
                        out weaponQuad, out weaponMesh, out weaponRenderer, out weaponMaterial);

            // Character and weapon use separate transparent quads and atlases.
            // Weapon overlay cells have pixel-accurate hand offsets for Student A.
            bodyRenderer.sortingOrder = 0;
            weaponRenderer.sortingOrder = 1;
            ready = true;
            Debug.Log("HELL PixelLab: " + Names[0] + " student + " + held +
                      " visual loaded (8 directions; no bone rigging).");
            return true;
        }

        private void CreateLayer(string name, Texture2D atlas,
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

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = new Material(shader) { name = name + " point-filtered cutout" };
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
        }

        private static void ShowCell(Mesh mesh, int row, int col, int rows)
        {
            float u0 = (float)col / Columns, u1 = (float)(col + 1) / Columns;
            float v0 = 1f - (float)(row + 1) / rows;
            float v1 = 1f - (float)row / rows;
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
            return rusher != null && (rusher.WindingUp || rusher.Swinging) ||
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
            Vector3 screenRight = Vector3.Cross(towardCamera, Vector3.up);
            screenRight.Normalize();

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

            float angle = Mathf.Atan2(
                Vector3.Dot(lastFacing, screenRight),
                Vector3.Dot(lastFacing, towardCamera)) * Mathf.Rad2Deg;
            int nearest = (Mathf.RoundToInt(angle / 45f) + 8) % 8;
            if (lastDirection >= 0 && nearest != lastDirection)
            {
                // A 6-degree dead zone prevents 8-direction flicker at
                // boundaries during tiny navigation/pathfinding corrections.
                float currentCenter = lastDirection * 45f;
                if (Mathf.Abs(Mathf.DeltaAngle(currentCenter, angle)) <
                    22.5f + DirectionHysteresisDegrees)
                    return lastDirection;
            }
            lastDirection = nearest;
            return nearest;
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
            bool walking = motion.sqrMagnitude > .00000625f;
            bool busy = rusher != null && (rusher.WindingUp || rusher.Swinging) ||
                        ranged != null && (ranged.IsAiming || ranged.IsMeleeWarning ||
                                            ranged.IsSwinging || ranged.ShotFlash > 0f);
            if (busy) walking = false; // Dedicated attack art will be phase 2.
            int frame = walking ? Mathf.FloorToInt(Time.time * WalkFps) % 8 + 1 : 0;
            int bodyRow = frame == 0 ? 0 : (held == HeldWeapon.Bat ? 9 : 1) + direction;
            int bodyCol = frame == 0 ? direction : frame;
            if (lastBodyRow != bodyRow || lastBodyCol != bodyCol)
            {
                ShowCell(bodyMesh, bodyRow, bodyCol, BodyRows);
                lastBodyRow = bodyRow;
                lastBodyCol = bodyCol;
            }
            if (lastWeaponRow != direction || lastWeaponCol != frame)
            {
                ShowCell(weaponMesh, direction, frame, WeaponRows);
                lastWeaponRow = direction;
                lastWeaponCol = frame;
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
                float heightOnScreen = projection * VisibleWorldHeight / perp;
                if (heightOnScreen > view.pixelHeight * 1.8f)
                    scale = view.pixelHeight * 1.8f / heightOnScreen;
            }
            bodyQuad.localScale = new Vector3(CanvasWorldHeight * scale,
                                               CanvasWorldHeight * scale, 1f);
            weaponQuad.localScale = bodyQuad.localScale;
            bodyQuad.localPosition = new Vector3(0f, .5f, 0f);
            // A separate depth layer makes overlap explicit; the original
            // PixelLab body art is still entirely independent from the weapon.
            weaponQuad.localPosition = new Vector3(
                0f, .5f, direction == 0 || direction == 1 ||
                direction == 2 || direction == 7 ? .012f : -.012f);

            bool hit = health != null && health.HitFlash > 0f;
            Color tint = hit ? new Color(1f, .68f, .68f) : Color.white;
            if (bodyMaterial.HasProperty("_BaseColor"))
                bodyMaterial.SetColor("_BaseColor", tint);
            else if (bodyMaterial.HasProperty("_Color"))
                bodyMaterial.SetColor("_Color", tint);
            if (health != null && !health.Alive)
            {
                bodyRenderer.enabled = false;
                weaponRenderer.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (bodyMesh != null) Destroy(bodyMesh);
            if (weaponMesh != null) Destroy(weaponMesh);
            if (bodyMaterial != null) Destroy(bodyMaterial);
            if (weaponMaterial != null) Destroy(weaponMaterial);
        }
    }
}
