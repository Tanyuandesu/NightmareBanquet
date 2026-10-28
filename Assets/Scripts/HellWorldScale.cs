namespace TaninSokuJigoku
{
    /// <summary>
    /// Spatial conversion contract for the verified HTML prototype.
    /// In HTML, the projected wall height is proj / distance, i.e. one grid
    /// unit tall. Keep X/Z units unchanged so speed, enemy ranges, and weapon
    /// spread all remain calibrated to the original maze.
    /// </summary>
    public static class HellWorldScale
    {
        public const float Cell = 1f;
        public const float WallHeight = 1f;
        public const float CameraEyeHeight = .5f;
        public const float PlayerColliderHeight = .88f;
        public const float PlayerColliderRadius = .2f;
        public const float FloorThickness = .2f;
        public const float CeilingThickness = .16f;
        public const float HorizontalFovDegrees = 72f;
        public const float MoveSpeed = 3.8f;
    }
}
