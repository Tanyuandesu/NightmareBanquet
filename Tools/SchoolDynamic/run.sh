#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mcs -warnaserror -langversion:latest -out:"$work/checks.exe" Tools/SchoolPlacement/CompatibilityHost.cs  Tools/SchoolDynamic/{Seeds,Checks}.cs Assets/Scripts/{HellMapGenerator,HellWorldScale,HellSchoolSpatial*,HellSchoolRegionSemantics,HellSchoolArchitecturePlan,HellSchoolScaleProfile,HellSchoolProp*,HellSchoolZones,HellSchoolOrderedPlacementPlanner,HellSchoolLegacyPlacementPlanner,HellSchoolInstitutionPlan,HellSchoolInformationFace,HellSchoolDynamic*,HellSchoolLighting*}.cs
mono "$work/checks.exe"
