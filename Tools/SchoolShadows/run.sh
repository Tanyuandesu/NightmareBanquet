#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mcs -warnaserror -langversion:latest -out:"$work/checks.exe" Tools/SchoolPlacement/CompatibilityHost.cs  Tools/SchoolDynamic/Seeds.cs Tools/SchoolShadows/Checks.cs  Assets/Scripts/{HellWorldScale,HellMapGenerator,HellSchoolArchitecturePlan,HellSchoolScaleProfile,HellSchoolSpatial*,HellSchoolRegionSemantics,HellSchoolShadowPilotPlan}.cs
mkdir -p Artifacts/SchoolShadowPilot
mono "$work/checks.exe" Artifacts/SchoolShadowPilot/siting.csv
