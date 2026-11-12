using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TaninSokuJigoku
{
    public enum HellSchoolDecorationMode { Off, OrderedWallOnly, LegacyWallOnly }
    public static class HellSchoolDecorations
    {
        public static HellSchoolDecorationMode Mode=HellSchoolDecorationMode.OrderedWallOnly;
    }
    public sealed class HellSchoolPlacementSettings
    {
        public int MaximumProps=64, MaximumPerRegion=6, MaximumPerKind=12, MaximumVertices=24000;
        public float Density=1;
        public bool UseLegacy;
    }
    public sealed class HellSchoolPlacedProp
    {
        public HellSchoolPropKind Kind {get; internal set;}
        public int Variant {get; internal set;}
        public uint Seed {get; internal set;}
        public int RegionId {get; internal set;}
        public Vector2Int Cell {get; internal set;}
        public Vector2Int Normal {get; internal set;}
        public Vector3 Position {get; internal set;}
        public float Yaw {get; internal set;}
        public Vector3 Min {get; internal set;}
        public Vector3 Max {get; internal set;}
        public int ZoneId {get;internal set;}
        public HellSchoolZoneRole ZoneRole {get;internal set;}
        public int AnchorId {get;internal set;}
        public HellSchoolAnchorRole AnchorRole {get;internal set;}
        public string SelectionReason {get;internal set;}
        public string Reason {get; internal set;}
        public HellSchoolScaleProfile Profile {get; internal set;}
        public HellSchoolPropParameters Parameters => new HellSchoolPropParameters{Kind=Kind,Variant=Variant,Seed=Seed,Profile=Profile};
    }
    public sealed class HellSchoolPropPlacementPlan
    {
        public IReadOnlyList<HellSchoolZone> Zones {get;internal set;}
        public IReadOnlyList<HellSchoolAnchor> Anchors {get;internal set;}
        public IReadOnlyList<HellSchoolPlacedProp> Items {get; internal set;}
        public IReadOnlyDictionary<string,int> Rejections {get; internal set;}
        public uint Seed {get; internal set;}
        public bool IsOrdered {get;internal set;}
        public int Budget {get; internal set;}
    }
}
