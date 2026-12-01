using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    public enum HellSchoolPropKind { Blackboard, TeacherDesk, StudentDesk, Chair, RoomPlate, Noticeboard, Lockers, Clock, Speaker, FireCabinet, Washbasin, HookRack }
    public enum HellSchoolPropAnchor { Floor, Wall }

    public sealed class HellSchoolPropParameters
    {
        public HellSchoolPropKind Kind;
        public int Variant;
        public uint Seed=1;
        public float WidthScale=1, HeightScale=1, DepthScale=1;
        public int Repeat=3;
        public float Spacing=.02f;
        public Color32? Accent;
        public string InformationKey;
        public int ClockMinutes=70; // 0..719; variants also offset the demonstration hands.
        public HellSchoolScaleProfile Profile=HellSchoolScaleProfile.C;

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(HellSchoolPropKind),Kind) || Variant<0 || Variant>2 ||
                Repeat<1 || Repeat>8 || ClockMinutes<0 || ClockMinutes>=720 || float.IsNaN(Spacing) || Spacing<0 || Spacing>.2f)
                throw new ArgumentOutOfRangeException(nameof(Variant));
            foreach (float value in new[] {WidthScale,HeightScale,DepthScale})
                if (float.IsNaN(value) || float.IsInfinity(value) || value<.5f || value>1.5f)
                    throw new ArgumentOutOfRangeException(nameof(WidthScale));
            if (Profile==null) throw new ArgumentNullException(nameof(Profile));
        }
    }

    // All geometry has a bottom-centre anchor. Wall assets have their back at local z=0,
    // front facing local -Z. MountHeight is the minimum local-origin elevation.
    public sealed class HellSchoolPropDescription
    {
        public HellSchoolPropKind Kind { get; internal set; }
        public int Variant { get; internal set; }
        public float Width { get; internal set; }
        public float Height { get; internal set; }
        public float Depth { get; internal set; }
        public HellSchoolPropAnchor AnchorType { get; internal set; }
        public Vector2 Footprint => new Vector2(Width,Depth);
        public Vector3 Facing => Vector3.back;
        public float SafeClearance { get; internal set; }
        public float MountMin { get; internal set; }
        public float MountMax { get; internal set; }
        public float DoorWindowGap { get; internal set; }
        public float MaximumDensityPerSquareUnit { get; internal set; }
        public string PreferredRoomType { get; internal set; }
        public string VisualSafetyRisk { get; internal set; }
        public int MaterialVariant => Variant;
        public Vector2 ContentArea { get; internal set; }
    }

    public static class HellSchoolPropCatalog
    {
        public const int Version=1;
        public static IEnumerable<HellSchoolPropKind> Kinds
        {
            get { foreach (HellSchoolPropKind kind in Enum.GetValues(typeof(HellSchoolPropKind))) yield return kind; }
        }

        // Includes trays, handles and taps: consumers must reserve these measured bounds.
        public static HellSchoolPropDescription Describe(HellSchoolPropParameters p)
        { return HellSchoolPropFactory.Build(p).Description; }

        internal static HellSchoolPropDescription DescribeNominal(HellSchoolPropParameters p)
        {
            p.Validate();
            float w,h,d;
            bool wall=false;
            string room="Classroom";
            switch (p.Kind)
            {
                case HellSchoolPropKind.Blackboard: w=1.05f+.15f*p.Variant; h=.42f; d=.045f; wall=true; break;
                case HellSchoolPropKind.TeacherDesk: w=.48f+.08f*p.Variant; h=.42f; d=.30f; break;
                case HellSchoolPropKind.StudentDesk: w=.28f+.025f*p.Variant; h=.34f; d=.23f; break;
                case HellSchoolPropKind.Chair: w=.20f; h=.39f+.025f*p.Variant; d=.22f; break;
                case HellSchoolPropKind.RoomPlate: w=.22f+.035f*p.Variant; h=.09f; d=.025f; wall=true; room="Corridor"; break;
                case HellSchoolPropKind.Noticeboard: w=.58f+.10f*p.Variant; h=.38f; d=.035f; wall=true; room="Corridor"; break;
                case HellSchoolPropKind.Lockers: w=p.Repeat*.17f+(p.Repeat-1)*p.Spacing; h=.67f+.08f*p.Variant; d=.20f; room="Corridor/Common"; break;
                case HellSchoolPropKind.Clock: w=.18f+.025f*p.Variant; h=w; d=.035f; wall=true; room="Classroom/Common"; break;
                case HellSchoolPropKind.Speaker: w=.15f+.025f*p.Variant; h=.20f; d=.08f; wall=true; room="Classroom/Corridor"; break;
                case HellSchoolPropKind.FireCabinet: w=.22f+.02f*p.Variant; h=.32f; d=.06f; wall=true; room="Corridor"; break;
                case HellSchoolPropKind.Washbasin: w=p.Repeat*.23f+(p.Repeat-1)*p.Spacing; h=.43f; d=.26f; room="Common/Utility"; break;
                default: w=p.Repeat*.10f+(p.Repeat-1)*p.Spacing; h=.16f+.035f*p.Variant; d=.055f; wall=true; room="Utility/Classroom"; break;
            }
            // Proportions follow the human reference, with Original/A/C explicitly supported.
            float scale=p.Profile.CharacterScale/.96f;
            w*=p.WidthScale*scale; h*=p.HeightScale*scale; d*=p.DepthScale*scale;
            float mount=wall ? Math.Min(.55f,p.Profile.WallHeight-h-.04f) : 0;
            if (mount<0 || h>p.Profile.WallHeight-.025f) throw new ArgumentOutOfRangeException(nameof(p.HeightScale),"Asset does not fit below this ceiling.");
            return new HellSchoolPropDescription {
                Kind=p.Kind,Variant=p.Variant,Width=w,Height=h,Depth=d,
                AnchorType=wall?HellSchoolPropAnchor.Wall:HellSchoolPropAnchor.Floor,
                MountMin=mount,MountMax=p.Profile.WallHeight-h-.025f,DoorWindowGap=.10f,
                SafeClearance=wall?.12f:.28f,MaximumDensityPerSquareUnit=wall?1f:2f,
                PreferredRoomType=room,
                ContentArea=p.Kind==HellSchoolPropKind.Blackboard || p.Kind==HellSchoolPropKind.Noticeboard || p.Kind==HellSchoolPropKind.RoomPlate
                    ?new Vector2(w*.88f,h*.78f):new Vector2(),
                VisualSafetyRisk=wall?"Requires real wall backing; reserve door/window gap.":"Opaque solid appearance but no collision. Future layout must protect travel and combat sightlines."
            };
        }
    }
}
