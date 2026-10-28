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
        private const float MoveSpeed = 3.8f;
        private const float MouseYawDegreesPerPixel = .0026f * Mathf.Rad2Deg;
        private const float MousePitchDegreesPerPixel = .00225f * Mathf.Rad2Deg;
        private const float PitchLimit = .78f * Mathf.Rad2Deg;

        private CharacterController controller;
        private Camera view;
        private float pitch;
        private float verticalVelocity;
        private bool alive = true;

        public Camera View => view;
        public bool IsAlive => alive;

        public void Initialize(Vector3 position, float yaw)
        {
            controller = GetComponent<CharacterController>();
            controller.height = 1.65f;
            controller.radius = .2f;
            controller.center = new Vector3(0, .825f, 0);
            controller.skinWidth = .025f;
            controller.stepOffset = .22f;
            controller.slopeLimit = 45f;
            controller.minMoveDistance = 0;

            var cameraObject = new GameObject("FPS Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.52f, 0);
            view = cameraObject.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color32(5, 6, 7, 255);
            // HTML fov=72 is HORIZONTAL. Unity Camera.fieldOfView is VERTICAL.
            view.fieldOfView = Camera.HorizontalToVerticalFieldOfView(72f, view.aspect);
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
            pitch = 0;
            if (view != null) view.transform.localRotation = Quaternion.identity;
            alive = true;
            controller.enabled = true;
        }

        public void SetAlive(bool value) { alive = value; }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                Cursor.lockState != CursorLockMode.Locked && alive)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (!alive) return;

            if (Cursor.lockState == CursorLockMode.Locked && mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                transform.Rotate(0, delta.x * MouseYawDegreesPerPixel, 0, Space.Self);
                pitch = Mathf.Clamp(pitch - delta.y * MousePitchDegreesPerPixel,
                                    -PitchLimit, PitchLimit);
                view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }

            if (keyboard == null) return;
            float forward = (keyboard.wKey.isPressed ? 1f : 0f) -
                            (keyboard.sKey.isPressed ? 1f : 0f);
            float strafe = (keyboard.dKey.isPressed ? 1f : 0f) -
                           (keyboard.aKey.isPressed ? 1f : 0f);
            Vector2 input = Vector2.ClampMagnitude(new Vector2(strafe, forward), 1);
            Vector3 movement = transform.right * input.x + transform.forward * input.y;

            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -1f;
            else verticalVelocity += Physics.gravity.y * Time.deltaTime;

            movement = movement * MoveSpeed + Vector3.up * verticalVelocity;
            controller.Move(movement * Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (view != null)
                view.fieldOfView = Camera.HorizontalToVerticalFieldOfView(72f, view.aspect);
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
