using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using TaninSokuJigoku;
using UnityEngine;

static class ShadowPilotChecks
{
    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static int Main(string[] args)
    {
        var rows = new StringBuilder("size,seed,proportion,status,lampX,lampY,eyeX,eyeY,eyeZ,litX,litZ,shadedX,shadedZ\n");
        int tested = 0, usable = 0, actors = 0;
        foreach (var map in HellSchoolAnalysisExporter.BuildTestMaps().Where(map => !map.IsTraining))
        foreach (var scale in new[] { HellSchoolScaleProfile.C, HellSchoolScaleProfile.A, HellSchoolScaleProfile.Reference })
        {
            tested++;
            var architecture = HellSchoolArchitecturePlan.Build(map, scale);
            var plan = HellSchoolShadowPilotPlan.Find(map, architecture);
            if (plan == null)
            {
                rows.AppendLine($"{map.Size},{map.Seed},{scale.Name},no-view,,,,,,,,,");
                continue;
            }
            var replay = HellSchoolShadowPilotPlan.Find(map, architecture);
            Require(replay != null && (replay.Eye - plan.Eye).sqrMagnitude < .000001 &&
                (replay.LightPosition - plan.LightPosition).sqrMagnitude < .000001, "Nondeterministic pilot pose.");
            Require(architecture.Lamps.Any(lamp => (lamp.Center - plan.Lamp.Center).sqrMagnitude < .000001), "Invented lamp.");
            Require(HellSchoolShadowPilotPlan.Walkable(map, plan.Eye) &&
                HellSchoolShadowPilotPlan.Walkable(map, plan.LitFloor) &&
                HellSchoolShadowPilotPlan.Walkable(map, plan.ShadedFloor), "A pilot probe lies in a wall.");
            Require(HellSchoolShadowPilotPlan.Clear(map, plan.Eye, plan.LitFloor) &&
                HellSchoolShadowPilotPlan.Clear(map, plan.Eye, plan.ShadedFloor), "Floor is hidden from camera.");
            Require(HellSchoolShadowPilotPlan.Clear(map, plan.LightPosition, plan.LitFloor) &&
                !HellSchoolShadowPilotPlan.Clear(map, plan.LightPosition, plan.ShadedFloor, -.17f), "Missing wall occlusion.");
            Require((plan.LightPosition - plan.ShadedFloor).magnitude < HellSchoolShadowPilotPlan.Range, "Shaded point outside light range.");
            if (plan.TryActorView(map, out var actor, out var moved, out var eye, out var focus))
            {
                actors++;
                Require(HellSchoolShadowPilotPlan.Walkable(map, actor) && HellSchoolShadowPilotPlan.Walkable(map, moved) &&
                    HellSchoolShadowPilotPlan.Walkable(map, eye) && HellSchoolShadowPilotPlan.Walkable(map, focus), "Blocked actor capture");
                Require(HellSchoolShadowPilotPlan.Clear(map, plan.LightPosition, actor) &&
                    HellSchoolShadowPilotPlan.Clear(map, eye, actor), "Actor hidden from lamp or camera");
            }
            usable++;
            rows.AppendFormat(CultureInfo.InvariantCulture, "{0},{1},{2},ready,{3},{4},{5:F3},{6:F3},{7:F3},{8:F3},{9:F3},{10:F3},{11:F3}\n",
                map.Size, map.Seed, scale.Name, plan.Lamp.Cell.x, plan.Lamp.Cell.y, plan.Eye.x, plan.Eye.y, plan.Eye.z,
                plan.LitFloor.x, plan.LitFloor.z, plan.ShadedFloor.x, plan.ShadedFloor.z);
        }
        Require(usable > 0, "No suitable wall shadow pilot across the fixed seeds.");
        var acceptedMap = HellMapGenerator.Build(50, 3256626108u);
        var accepted = HellSchoolShadowPilotPlan.Find(acceptedMap, HellSchoolArchitecturePlan.Build(acceptedMap,HellSchoolScaleProfile.C));
        Require(accepted != null && accepted.Lamp.Cell.x == 14 && accepted.Lamp.Cell.y == 42, "A acceptance lamp changed.");
        Require(accepted.TryActorView(acceptedMap, out var acceptanceActor, out _, out var acceptanceEye, out _),
            "A acceptance seed has no actor capture site.");
        Console.WriteLine("Accepted A map supports actor capture at " + acceptanceActor.ToString("F3") +
            " with camera " + acceptanceEye.ToString("F3") + ".");
        File.WriteAllText(args[0], rows.ToString());
        Console.WriteLine($"{tested} seed/profile cases, {usable} suitable wall views, {actors} actor capture views. This checks geometry only.");
        return 0;
    }
}
