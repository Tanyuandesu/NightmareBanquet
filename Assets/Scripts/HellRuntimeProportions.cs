using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    public enum HellProportionMode { Original, A, C }

    /// <summary>Session-only test selection. Switching goes through Bootstrap's same-seed rebuild.</summary>
    public static class HellRuntimeProportions
    {
        private static HellProportionMode selected=HellProportionMode.C;
        public static HellProportionMode Mode => Application.isPlaying ? selected : HellProportionMode.Original;
        public static HellSchoolScaleProfile Profile => For(Mode);
        public static bool AdjustActors => Mode==HellProportionMode.C;
        public static float ProjectileHeight => AdjustActors ? ActorHeight(.5f,DefaultStudentFoot) : .5f;
        public const float DefaultStudentFoot=.07064516f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { selected=HellProportionMode.C; }

        public static HellSchoolScaleProfile For(HellProportionMode mode)
        {
            switch (mode)
            {
                case HellProportionMode.A: return HellSchoolScaleProfile.A;
                case HellProportionMode.C: return HellSchoolScaleProfile.C;
                default: return HellSchoolScaleProfile.Reference;
            }
        }

        public static void Select(HellProportionMode mode)
        {
            if (!Enum.IsDefined(typeof(HellProportionMode),mode)) throw new ArgumentOutOfRangeException(nameof(mode));
            selected=mode;
        }

        public static float ActorHeight(float originalY,float foot)
        {
            return AdjustActors ? (originalY-foot)*Profile.CharacterScale+HellSchoolScaleProfile.FootHeight : originalY;
        }

        public static float BeamHeight(Transform owner)
        {
            if (Mode==HellProportionMode.Original || owner==null) return .5f;
            var art=owner.GetComponent<HellStudentSpriteVisual>();
            if (art!=null && art.TryGetPrefectFingertip(out var tip)) return tip.y-owner.position.y;
            var anchor=owner.GetComponent<HellEnemyScaleAnchor>();
            return anchor!=null ? anchor.Height(.5f) : ProjectileHeight;
        }
    }
}
