using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Exact Easy values from v7.4 HTML settings and fire() shotgun branch.
    /// Shooter damage falloff uses the planar target distance, NOT distance
    /// from the muzzle to the 3D physics hit point.
    /// </summary>
    public static class HellShotgunBallistics
    {
        public const float PelletDamage = 16f;
        public const int PelletCount = 12;
        public const int Capacity = 3;
        public const float Cooldown = .62f;
        public const float ShellRechargeSeconds = 2.2f; // Easy prof().shellTime
        public const float Range = 14f;
        public const float YawSpreadRadians = .09f;
        public const float VerticalSpreadVirtualPixels = 38f;
        public const float RecoilRadians = .045f;

        // HTML canvas is always 640 x 360 and uses horizontal FOV=72.
        public static float VirtualProjection =>
            320f / Mathf.Tan(HellWorldScale.HorizontalFovDegrees * Mathf.Deg2Rad * .5f);

        public static float Falloff(float planarDistance)
        {
            return Mathf.Clamp(1f - planarDistance / 24f, .42f, 1f);
        }
    }
}
