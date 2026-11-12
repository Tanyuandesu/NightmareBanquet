#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/../.."
repo="$PWD"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mcs -warnaserror -langversion:latest -out:"$work/checks.exe" \
 Tools/SchoolPlacement/CompatibilityHost.cs Tools/SchoolPlacement/HostChecks.cs \
 Assets/Scripts/HellWorldScale.cs Assets/Scripts/HellMapGenerator.cs \
 Assets/Scripts/HellSchoolSpatial*.cs Assets/Scripts/HellSchoolRegionSemantics.cs \
 Assets/Scripts/HellSchoolArchitecturePlan.cs Assets/Scripts/HellSchoolScaleProfile.cs \
 Assets/Scripts/HellSchoolProp*.cs Assets/Editor/HellSchoolPlacementDiagnostics.cs
mkdir -p "$work/Assets"
cd "$work"
mono checks.exe
mkdir -p "$repo/Artifacts/SchoolPlacementHost"
cp Artifacts/SchoolPlacement/* "$repo/Artifacts/SchoolPlacementHost/"
