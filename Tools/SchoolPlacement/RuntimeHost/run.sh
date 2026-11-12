#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/../../.."
repo="$PWD"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mcs -warnaserror -langversion:latest -out:"$work/runtime.exe" \
 Tools/SchoolPlacement/RuntimeHost/CompatibilityHost.cs Tools/SchoolPlacement/RuntimeHost/Checks.cs \
 Assets/Scripts/HellMapGenerator.cs Assets/Scripts/HellWorldScale.cs \
 Assets/Scripts/HellSchool*.cs Assets/Scripts/HellEnvironmentArt.cs \
 Assets/Scripts/HellRuntimeProportions.cs Assets/Scripts/HellEnemyScaleAnchor.cs Assets/Scripts/HellHitbox.cs \
 Assets/Editor/HellSchoolAnalysisExporter.cs
mkdir -p "$work/Assets"
cd "$work"
mono runtime.exe
mkdir -p "$repo/Artifacts/SchoolPlacementRuntimeHost"
cp runtime-profile-checks.csv "$repo/Artifacts/SchoolPlacementRuntimeHost/"
