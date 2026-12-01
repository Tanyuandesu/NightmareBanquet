using System;
using System.Collections.Generic;
using System.Linq;

namespace TaninSokuJigoku
{
    // Records point only to furniture accepted by the ordered placement pass.
    public sealed class HellSchoolInformation
    {
        public HellSchoolPlacedProp Prop { get; }
        public string Normal { get; }
        public string Changed { get; internal set; }
        public string Decision { get; internal set; } = "Normal draw";
        public int ReferenceAnchor { get; internal set; }
        public int Severity { get; internal set; }
        internal HellSchoolInformation(HellSchoolPlacedProp prop, string normal)
        { Prop = prop; Normal = Changed = normal; }
    }

    public sealed class HellSchoolInstitutionPlan
    {
        public IReadOnlyList<HellSchoolInformation> Records { get; }
        private HellSchoolInstitutionPlan(List<HellSchoolInformation> records) { Records = records.AsReadOnly(); }

        public static HellSchoolInstitutionPlan Build(HellSchoolPropPlacementPlan layout, int lightPercent = 15,
            int strongPercent = 5, int strongLimit = 3)
        {
            if (lightPercent < 0 || strongPercent < 0 || lightPercent + strongPercent > 100 || strongLimit < 0)
                throw new ArgumentOutOfRangeException();
            var records = new List<HellSchoolInformation>();
            if (!layout.IsOrdered) return new HellSchoolInstitutionPlan(records);
            int room = 0;
            foreach (var p in layout.Items.OrderBy(item => item.ZoneId).ThenBy(item => item.AnchorId))
            {
                string normal;
                switch (p.Kind)
                {
                    case HellSchoolPropKind.RoomPlate:
                        if (p.AnchorRole != HellSchoolAnchorRole.DoorIdentity) continue;
                        normal = "1-" + (++room).ToString("00"); break;
                    case HellSchoolPropKind.Clock: normal = (480 + 5 * (layout.Seed % 12)).ToString(); break;
                    case HellSchoolPropKind.Noticeboard: normal = "rules.standard"; break;
                    case HellSchoolPropKind.Blackboard: normal = "duty.standard"; break;
                    default: continue;
                }
                records.Add(new HellSchoolInformation(p, normal));
            }
            ApplyExceptions(layout.Seed, records, room, lightPercent, strongPercent, strongLimit);
            return new HellSchoolInstitutionPlan(records);
        }

        private static uint Roll(uint seed, HellSchoolInformation r, uint salt)
        { return HellSchoolArchitecturePlan.Hash(r.Prop.ZoneId, r.Prop.AnchorId, seed, salt); }

        private static void ApplyExceptions(uint seed, List<HellSchoolInformation> records, int rooms,
            int light, int strong, int strongLimit)
        {
            var protectedAnchors = new HashSet<int>();
            var significant = new List<HellSchoolInformation>();
            int eligible = records.Count(r => r.Prop.Kind == HellSchoolPropKind.Blackboard ||
                records.Any(q => q != r && q.Prop.Kind == r.Prop.Kind));
            int slots = Math.Max(0, (eligible - 1) / 5);
            foreach (var r in records.OrderBy(q => Roll(seed, q, 5701)).ThenBy(q => q.Prop.AnchorId))
            {
                var peer = records.Where(q => q != r && q.Prop.Kind == r.Prop.Kind && q.Severity == 0)
                    .OrderBy(q => (q.Prop.Position - r.Prop.Position).sqrMagnitude).ThenBy(q => q.Prop.AnchorId).FirstOrDefault();
                // The printed ABC duty key on the same slate is the witness to its numbered rows.
                if (r.Prop.Kind == HellSchoolPropKind.Blackboard) peer = r;
                if (peer == null) { r.Decision = "No normal peer"; continue; }
                if (protectedAnchors.Contains(r.Prop.AnchorId)) { r.Decision = "Reserved witness"; continue; }
                int roll = (int)(Roll(seed, r, 5807) % 100);
                if (roll >= light + strong) continue;
                if (slots == 0) { r.Decision = "Density cap"; continue; }
                bool major = roll < strong;
                if (major && (significant.Count >= strongLimit ||
                    significant.Any(q => (q.Prop.Position - r.Prop.Position).sqrMagnitude < 100)))
                { r.Decision = "Strong cap or proximity"; continue; }
                // Strong variants change both instructions, duplicate an identity, or displace an entire period.
                switch (r.Prop.Kind)
                {
                    case HellSchoolPropKind.RoomPlate:
                        r.Changed = major ? peer.Normal : "1-" + (rooms + 2).ToString("00");
                        r.Decision = major ? "Duplicate identity" : "Skipped ordinal"; break;
                    case HellSchoolPropKind.Clock:
                        r.Changed = ((int.Parse(r.Normal) + (major ? 180 : 25)) % 720).ToString();
                        r.Decision = "Offset from school time"; break;
                    case HellSchoolPropKind.Noticeboard:
                        r.Changed = major ? "rules.reversed" : "rules.rollMute";
                        r.Decision = "Conflicting instruction for same cue"; break;
                    default:
                        r.Changed = major ? "duty.repeatAll" : "duty.erased";
                        r.Decision = "Duty entries violate printed ABC key"; break;
                }
                r.ReferenceAnchor = peer.Prop.AnchorId;
                protectedAnchors.Add(peer.Prop.AnchorId);
                r.Severity = major ? 2 : 1;
                if (major) significant.Add(r);
                slots--;
            }
        }
    }
}
