#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mcs -warnaserror -langversion:latest -out:"$work/checks.exe" Tools/SchoolPlacement/RuntimeHost/CompatibilityHost.cs  Tools/SchoolDynamic/Seeds.cs Tools/SchoolLighting/Checks.cs  Assets/Scripts/{HellMapGenerator,HellWorldScale,HellSchool*,HellEnvironmentArt,HellRuntimeProportions,HellEnemyScaleAnchor,HellHitbox}.cs
mono "$work/checks.exe"
