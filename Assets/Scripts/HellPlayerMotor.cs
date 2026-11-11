using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Phase 1 port of HTML updatePlayer()/look(): flat 3.8 units/s movement,
    /// 72 degree horizontal prototype FOV, mouse look with +/- .78 rad pitch.
    /// No sprint, jump, weapons, or new FPS movement mechanics.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class HellPlayerMotor : MonoBehaviour
    {
        // HTML settings.moveSpeed and mouseSensitivity are user-editable in F3.
        private const float MouseYawDegreesPerPixel = .0026f * Mathf.Rad2Deg;
        private const float MousePitchDegreesPerPixel = .00225f * Mathf.Rad2Deg;
        private const float PitchLimit = .78f * Mathf.Rad2Deg;

        private CharacterController controller;
        private Camera view;
        private float pitch;
        private float verticalVelocity;
        private float footstepTimer;
        private HellPlayerDash dash;
        private bool alive = true;

        public Camera View => view;
        public bool IsAlive => alive;
        public HellPlayerDash Dash => dash;

        public void Initialize(Vector3 position, float yaw)
        {
            controller = GetComponent<CharacterController>();
            // HTML player occupies radius .2 in a 1x1 passage. The old 1.65m
            // controller and 1.52m eye made the 1-cell corridor look 3x taller.
            controller.height = HellWorldScale.PlayerColliderHeight;
            controller.radius = HellWorldScale.PlayerColliderRadius;
            controller.center = new Vector3(0, HellWorldScale.PlayerColliderHeight * .5f, 0);
            controller.skinWidth = .025f;
            controller.stepOffset = .08f;
            controller.slopeLimit = 45f;
            controller.minMoveDistance = 0;
            dash = GetComponent<HellPlayerDash>();

            var cameraObject = new GameObject("FPS Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.localPosition = new Vector3(0, HellRuntimeProportions.Profile.EyeHeight, 0);
            view = cameraObject.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color32(5, 6, 7, 255);
            // HTML fov=72 is HORIZONTAL. Unity Camera.fieldOfView is VERTICAL.
            view.fieldOfView = Camera.HorizontalToVerticalFieldOfView(HellWorldScale.HorizontalFovDegrees, view.aspect);
            view.nearClipPlane = .03f;
            view.farClipPlane = 70f;
            cameraObject.AddComponent<AudioListener>();

            ResetAt(position, yaw);
        }

        public void ResetAt(Vector3 position, float yaw)
        {
            if (controller == null) controller = GetComponent<CharacterController>();
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            verticalVelocity = 0;
            footstepTimer = 0f;
            pitch = 0;
            if (dash != null) dash.ResetForRun();
            if (view != null)
            {
                view.transform.localPosition=new Vector3(0,HellRuntimeProportions.Profile.EyeHeight,0);
                view.transform.localRotation=Quaternion.identity;
            }
            alive = true;
            controller.enabled = true;
        }

        public void RestoreProportionTestPose(Vector3 position,float yaw,float cameraPitch)
        {
            ResetAt(position,yaw);
            pitch=Mathf.Clamp(cameraPitch,-PitchLimit,PitchLimit);
            if (view!=null) view.transform.localRotation=Quaternion.Euler(-pitch,0,0);
        }

        public void SetAlive(bool value)
        {
            alive = value;
            if (!alive && dash != null) dash.Stop();
        }

        /// <summary>
        /// HTML fire(): player.pitch += .022 before tracing the revolver.
        /// Positive HTML pitch means aiming upward.
        /// </summary>
        public void ApplyRevolverKick()
        {
            if (!alive || view == null) return;
            ApplyPitchKick(.022f);
        }

        public void ApplyShotgunKick() { ApplyPitchKick(HellShotgunBallistics.RecoilRadians); }

        private void ApplyPitchKick(float radians)
        {
            if (!alive || view == null) return;
            pitch = Mathf.Clamp(pitch + radians * Mathf.Rad2Deg, -PitchLimit, PitchLimit);
            view.transform.localRotation = Quaternion.Euler(-pitch, 0, 0);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen) return;
            if (mouse != null &&
                (mouse.leftButton.wasPressedThisFrame ||
                 mouse.rightButton.wasPressedThisFrame) &&
                Cursor.lockState != CursorLockMode.Locked && alive)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (!alive) return;

            if (Cursor.lockState == CursorLockMode.Locked && mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                transform.Rotate(0, delta.x * MouseYawDegreesPerPixel * HellTuning.Current.MouseSensitivity, 0, Space.Self);
                // Unity Input System mouse delta Y is positive upward; HTML
                // movementY is positive downward. Translate the sign here,
                // then preserve HTML positive-pitch = look-up convention.
                pitch = Mathf.Clamp(pitch + delta.y * MousePitchDegreesPerPixel * HellTuning.Current.MouseSensitivity,
                                    -PitchLimit, PitchLimit);
                // HTML positive pitch moves the horizon DOWN (looking up).
                // Unity positive X Euler points the camera down, so invert it.
                view.transform.localRotation = Quaternion.Euler(-pitch, 0, 0);
            }

            if (keyboard == null) return;
            float dt = Time.deltaTime;
            if (dash == null) dash = GetComponent<HellPlayerDash>();
            if (dash != null)
            {
                dash.TickRecharge(dt);
                if (keyboard.leftShiftKey.wasPressedThisFrame ||
                    keyboard.rightShiftKey.wasPressedThisFrame)
                    dash.TryStart(keyboard, transform);
            }

            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -1f;
            else verticalVelocity += Physics.gravity.y * dt;

            bool performingDash = dash != null && dash.IsDashing;
            Vector3 groundMovement;
            if (performingDash)
            {
                // ConsumeMovement handles the last partial frame precisely.
                // All movement still passes through CharacterController.Move,
                // so the dash does not tunnel through school walls.
                groundMovement = dash.ConsumeMovement(dt);
            }
            else
            {
                float forward = (keyboard.wKey.isPressed ? 1f : 0f) -
                                (keyboard.sKey.isPressed ? 1f : 0f);
                float strafe = (keyboard.dKey.isPressed ? 1f : 0f) -
                               (keyboard.aKey.isPressed ? 1f : 0f);
                Vector2 input = Vector2.ClampMagnitude(new Vector2(strafe, forward), 1);
                groundMovement = (transform.right * input.x +
                                  transform.forward * input.y) * HellTuning.Current.MoveSpeed * dt;
            }
            Vector3 beforeMove = transform.position;
            controller.Move(groundMovement + Vector3.up * verticalVelocity * dt);
            Vector3 actual = transform.position - beforeMove;
            actual.y = 0f;
            // HTML plays a very quiet footstep every .3s while walking.
            // Require actual movement, not just WASD held against a wall.
            if (!performingDash && actual.sqrMagnitude > .00001f)
            {
                footstepTimer -= dt;
                if (footstepTimer <= 0f)
                {
                    footstepTimer = .30f;
                    HellCombatAudio.Play(HellSfx.Step);
                }
            }
            else footstepTimer = 0f;
        }

        private void LateUpdate()
        {
            if (view != null)
                view.fieldOfView = Camera.HorizontalToVerticalFieldOfView(HellWorldScale.HorizontalFovDegrees, view.aspect);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
