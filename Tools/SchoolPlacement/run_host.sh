#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/../.."
repo="$PWD"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
# Separate assemblies also check that Editor diagnostics use only public runtime APIs.
mcs -warnaserror -langversion:latest -target:library -out:"$work/SchoolCore.dll" \
 Tools/SchoolPlacement/CompatibilityHost.cs \
 Assets/Scripts/HellWorldScale.cs Assets/Scripts/HellMapGenerator.cs \
 Assets/Scripts/HellSchoolSpatial*.cs Assets/Scripts/HellSchoolRegionSemantics.cs \
 Assets/Scripts/HellSchoolArchitecturePlan.cs Assets/Scripts/HellSchoolScaleProfile.cs \
 Assets/Scripts/HellSchoolLighting*.cs Assets/Scripts/HellSchoolDynamic*.cs Assets/Scripts/HellSchoolInstitutionPlan.cs Assets/Scripts/HellSchoolInformationFace.cs Assets/Scripts/HellSchoolProp*.cs Assets/Scripts/HellSchoolZones.cs \
 Assets/Scripts/HellSchoolOrderedPlacementPlanner.cs Assets/Scripts/HellSchoolLegacyPlacementPlanner.cs
mcs -warnaserror -langversion:latest -r:"$work/SchoolCore.dll" -out:"$work/checks.exe" \
 Tools/SchoolPlacement/HostChecks.cs Assets/Editor/HellSchoolPlacementDiagnostics.cs Assets/Editor/HellSchoolAnomalyAudit.cs Assets/Editor/HellSchoolAnomalyPreview.cs
mkdir -p "$work/Assets"
cd "$work"
mono checks.exe
mkdir -p "$repo/Artifacts/SchoolPlacementOrderHost"
cp Artifacts/SchoolPlacementOrder/* "$repo/Artifacts/SchoolPlacementOrderHost/"
mkdir -p "$repo/Artifacts/SchoolAnomaliesHost"
cp Artifacts/SchoolAnomalies/* "$repo/Artifacts/SchoolAnomaliesHost/"
