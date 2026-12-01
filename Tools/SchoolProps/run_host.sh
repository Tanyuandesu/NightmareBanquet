#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/../.."
repo="$PWD"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mcs -warnaserror -langversion:latest -out:"$work/props.exe" \
    Tools/SchoolProps/CompatibilityHost.cs Assets/Scripts/HellWorldScale.cs \
    Assets/Scripts/HellSchoolScaleProfile.cs Assets/Scripts/HellSchoolProp*.cs \
    Assets/Editor/HellSchoolPropGallery.cs
mkdir -p "$work/Assets"
cd "$work"
mono props.exe
mkdir -p "$repo/Artifacts/SchoolPropsHost"
cp Artifacts/SchoolProps/*.csv "$repo/Artifacts/SchoolPropsHost/"
