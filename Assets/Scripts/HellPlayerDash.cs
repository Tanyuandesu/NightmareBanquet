using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// HTML doDash()/updatePlayer() Easy profile. A 2-charge, directional
    /// ground dash with a .26s 90%-damage-reduction guard window.
    /// The CharacterController still handles all wall and floor collisions
    /// through HellPlayerMotor; this class never teleports through walls.
    /// </summary>
    public sealed class HellPlayerDash : MonoBehaviour
    {
        public const int MaxCharges = 2;
        public const float TravelSpeed = 13.5f;
        public const float Duration = .18f;
        public const float GuardDuration = .26f;
        public const float RechargeSeconds = 1.1f; // Easy prof().dashTime

        private int charges = MaxCharges;
        private float recharge;
        private float rechargeSeconds = RechargeSeconds;

        public void Configure(HellRunProfile profile)
        {
            rechargeSeconds = profile.DashTime;
        }
        private float dashRemaining;
        private float guardUntil = float.NegativeInfinity;
        private Vector3 direction;

        public int Charges => charges;
        public float RechargeProgress => charges == MaxCharges
            ? 1f : Mathf.Clamp01(recharge / rechargeSeconds);
        public float RemainingDashSeconds => dashRemaining;
        public bool IsDashing => dashRemaining > 0;
        public bool Guarded => Time.time < guardUntil;
        public float DamageMultiplier => Guarded ? .1f : 1f;
        public Vector3 Direction => direction;

        public void ResetForRun()
        {
            charges = MaxCharges;
            recharge = 0f;
            dashRemaining = 0f;
            guardUntil = float.NegativeInfinity;
            direction = Vector3.zero;
        }

        public void Stop()
        {
            dashRemaining = 0;
            guardUntil = float.NegativeInfinity;
            direction = Vector3.zero;
        }

        public void TickRecharge(float dt)
        {
            if (charges >= MaxCharges) { recharge = 0f; return; }
            recharge += dt;
            while (recharge >= rechargeSeconds && charges < MaxCharges)
            {
                recharge -= rechargeSeconds;
                charges++;
                HellCombatAudio.Play(HellSfx.DashReady);
            }
            if (charges == MaxCharges) recharge = 0f;
        }

        public bool TryStart(Keyboard keyboard, Transform orientation)
        {
            if (keyboard == null || orientation == null || charges <= 0 ||
                dashRemaining > 0)
                return false;

            float f = (keyboard.wKey.isPressed ? 1f : 0f) -
                      (keyboard.sKey.isPressed ? 1f : 0f);
            float s = (keyboard.dKey.isPressed ? 1f : 0f) -
                      (keyboard.aKey.isPressed ? 1f : 0f);
            if (f == 0 && s == 0) f = 1f;
            Vector2 input = new Vector2(s, f).normalized;

            // HTML +strafe points 90 degrees clockwise in map XY.
            // Unity's local +X is identical after converting HTML Y to -Z.
            direction = (orientation.forward * input.y +
                         orientation.right * input.x).normalized;
            direction.y = 0;
            direction.Normalize();

            if (charges == MaxCharges) recharge = 0f;
            charges--;
            dashRemaining = Duration;
            guardUntil = Time.time + GuardDuration;
            HellCombatAudio.Play(HellSfx.Dash);
            return true;
        }

        /// <summary>
        /// Consumes exactly one frame of a dash. Returns a displacement in
        /// world units (no Time.deltaTime multiplication needed by the caller).
        /// Any unused frame time after dash completion stays still, matching
        /// HTML's dash branch for that tick instead of adding normal movement.
        /// </summary>
        public Vector3 ConsumeMovement(float dt)
        {
            if (dashRemaining <= 0) return Vector3.zero;
            float duration = Mathf.Min(Mathf.Max(0, dt), dashRemaining);
            dashRemaining = Mathf.Max(0f, dashRemaining - dt);
            return direction * TravelSpeed * duration;
        }
    }
}
