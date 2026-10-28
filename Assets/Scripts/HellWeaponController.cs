using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    public struct HellShotResult
    {
        public bool Manual;
        public bool HitTarget;
        public bool Headshot;
        public float Damage;
        public float WallDistance;
        public float SpreadDegrees;
        public Vector3 EndPoint;
    }

    /// <summary>
    /// Phase 3 single-slot weapon controller. The firing cadence and accuracy
    /// reproduce HTML fire() and revolverShotAngle(). A later weapon-selection
    /// service can delegate to this component without changing damage receivers.
    /// </summary>
    public sealed class HellWeaponController : MonoBehaviour
    {
        private HellPlayerMotor motor;
        private HellMapGenerator map;
        private HellShotRandom random;
        private float lastShot = -1000f;
        private bool suppressedUntilRelease;
        private bool lockedLastFrame;
        private bool active;

        public int ShotCount { get; private set; }
        public int HitCount { get; private set; }
        public int ManualShots { get; private set; }
        public int HeldShots { get; private set; }
        public HellShotResult LastShot { get; private set; }
        public event Action<HellShotResult> ShotFired;

        public void Initialize(HellPlayerMotor playerMotor, HellMapGenerator world)
        {
            motor = playerMotor;
            ResetForRun(world);
        }

        public void ResetForRun(HellMapGenerator world)
        {
            map = world;
            random = new HellShotRandom(world.Seed);
            lastShot = -1000f;
            ShotCount = HitCount = ManualShots = HeldShots = 0;
            LastShot = default;
            lockedLastFrame = false;
            suppressedUntilRelease = Mouse.current != null && Mouse.current.leftButton.isPressed;
            active = true;
        }

        public void SetActive(bool value)
        {
            active = value;
            if (!value) suppressedUntilRelease = true;
        }

        private void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || motor == null || !active || !motor.IsAlive) return;

            bool held = mouse.leftButton.isPressed;
            bool locked = Cursor.lockState == CursorLockMode.Locked;

            // The HTML uses the first click to request Pointer Lock, not to fire.
            // Ignore any button press overlapping lock acquisition until released.
            if (!locked)
            {
                if (held) suppressedUntilRelease = true;
                lockedLastFrame = false;
                return;
            }

            if (!lockedLastFrame && held) suppressedUntilRelease = true;
            lockedLastFrame = true;

            if (!held) suppressedUntilRelease = false;
            if (suppressedUntilRelease) return;

            // HTML: pointerdown first calls fire(true), then updatePlayer()
            // calls fire(false) while held. Cooldown blocks same-frame duplicate.
            if (mouse.leftButton.wasPressedThisFrame) TryFire(true);
            if (held) TryFire(false);
        }

        private bool TryFire(bool manual)
        {
            float time = Time.time;
            float minInterval = 1f / HellRevolverBallistics.ShotsPerSecond(manual);
            if (time - lastShot < minInterval) return false;

            lastShot = time;
            ShotCount++;
            if (manual) ManualShots++; else HeldShots++;

            // HTML raises player.pitch before trace(), not merely a viewmodel.
            motor.ApplyRevolverKick();

            // Important: the HTML calculates accuracy from the nearest WALL
            // along the unswayed horizontal facing direction, even if a target
            // is nearer and even if the view is pitched vertically.
            Transform view = motor.View.transform;
            Vector3 horizontal = Vector3.ProjectOnPlane(motor.transform.forward, Vector3.up).normalized;
            float wallDistance = map.WallRayDistance(view.position, horizontal,
                                                      HellRevolverBallistics.Range);
            float offset = HellRevolverBallistics.SpreadOffsetDegrees(
                wallDistance, random.Next(), random.Next());
            Vector3 direction = Quaternion.AngleAxis(offset, Vector3.up) * view.forward;

            HellShotResult result = new HellShotResult
            {
                Manual = manual,
                WallDistance = wallDistance,
                SpreadDegrees = offset,
                EndPoint = view.position + direction * HellRevolverBallistics.Range
            };

            // Use the actual 3D scene for bullet occlusion and hitscan. Future
            // enemies only need HellHitbox + IHellDamageReceiver.
            if (Physics.Raycast(view.position, direction, out RaycastHit hit,
                                HellRevolverBallistics.Range, Physics.DefaultRaycastLayers,
                                QueryTriggerInteraction.Collide))
            {
                result.EndPoint = hit.point;
                HellHitbox hitbox = hit.collider.GetComponent<HellHitbox>();
                if (hitbox != null &&
                    hitbox.ApplyShot(HellRevolverBallistics.Damage, hit.point, out float damage))
                {
                    result.HitTarget = true;
                    result.Headshot = hitbox.IsHead;
                    result.Damage = damage;
                    HitCount++;
                }
            }

            LastShot = result;
            ShotFired?.Invoke(result);
            return true;
        }
    }
}
