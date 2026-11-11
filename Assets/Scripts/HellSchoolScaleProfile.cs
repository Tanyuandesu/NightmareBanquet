using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Art-test values, deliberately separate from HellWorldScale's gameplay constants.
    /// Profiles are consumed only by the isolated proportion preview factory.
    /// </summary>
    public sealed class HellSchoolScaleProfile
    {
        public static readonly HellSchoolScaleProfile Reference =
            new HellSchoolScaleProfile("Reference",1f,1f,.5f,1f);
        public static readonly HellSchoolScaleProfile A =
            new HellSchoolScaleProfile("A",1.60f,1f,.5f,1.10f);
        public static readonly HellSchoolScaleProfile B =
            new HellSchoolScaleProfile("B",1f,.94f,.5f,1f);
        public static readonly HellSchoolScaleProfile C =
            new HellSchoolScaleProfile("C",1.50f,.96f,.70f,1.06f);

        public string Name { get; }
        public float WallHeight { get; }
        public float CharacterScale { get; }
        public float EyeHeight { get; }
        public float DoorHeight { get; }
        public const float FootHeight = .001f;
        public const float StudentCanvas = 1.21f;
        public const int StudentCellPixels = 124;

        private HellSchoolScaleProfile(string name,float wallHeight,float characterScale,float eyeHeight,float doorHeight)
        {
            Name=name;
            WallHeight=wallHeight;
            CharacterScale=characterScale;
            EyeHeight=eyeHeight;
            DoorHeight=doorHeight;
        }

        public static HellSchoolScaleProfile At(int index)
        {
            switch (index)
            {
                case 1: return A;
                case 2: return B;
                case 3: return C;
                default: return Reference;
            }
        }

        // footV is the bottom opaque edge in the source frame's bottom-up UV.
        // Common ground contact is used in every test arm, including Reference.
        public float StudentCenter(float footV)
        {
            return FootHeight + (.5f-footV)*StudentCanvas*CharacterScale;
        }

        public Vector3 StudentSourcePoint(Vector3 root,Vector3 right,Vector3 facing,
            float sourceX,float sourceY,float footV)
        {
            float canvas=StudentCanvas*CharacterScale;
            return root + Vector3.up*(StudentCenter(footV)+(.5f-sourceY/StudentCellPixels)*canvas)
                + right*((.5f-sourceX/StudentCellPixels)*canvas) + facing*.012f;
        }

        internal float SurfaceHeight(float y,HellSchoolSurfaceKind kind)
        {
            if (WallHeight==HellWorldScale.WallHeight && DoorHeight==1f) return y;
            switch (kind)
            {
                case HellSchoolSurfaceKind.UpperWall:
                    return .405f+(y-.405f)*(WallHeight-.405f)/.595f;
                case HellSchoolSurfaceKind.Ceiling:
                case HellSchoolSurfaceKind.LampHousing:
                case HellSchoolSurfaceKind.LampTube:
                    return y+WallHeight-HellWorldScale.WallHeight;
                case HellSchoolSurfaceKind.WindowFrame:
                case HellSchoolSurfaceKind.FrostedPane:
                    return y+(WallHeight-HellWorldScale.WallHeight)*.25f;
                case HellSchoolSurfaceKind.DoorFrame:
                    return y*DoorHeight;
                default:
                    return y;
            }
        }
    }
}
