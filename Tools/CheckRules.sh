#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 1 || ! -d $1 ]]; then
    printf 'Kullanım: bash Tools/CheckRules.sh /Unity/6000.7.1f1/Editor\n' >&2
    exit 2
fi

editor=$(cd -- "$1" && pwd)
project=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
mono="$editor/Data/MonoBleedingEdge"
modules="$editor/Data/Managed/UnityEngine"

if [[ ! -x "$mono/bin/mono" || ! -f "$mono/lib/mono/4.5/csc.exe" ]]; then
    printf 'Unity’nin Linux Mono derleyicisi bulunamadı: %s\n' "$editor" >&2
    exit 2
fi

cd -- "$project"
mkdir -p Logs
output=$(mktemp -d Logs/kiyi-rules.XXXXXXXX)
cleanup() {
    if [[ -f "$output/KiyiRules.exe" ]]; then
        rm -- "$output/KiyiRules.exe"
    fi
    rmdir -- "$output"
}
trap cleanup EXIT

export MONO_PATH="$modules:$editor/Data/Managed${MONO_PATH:+:$MONO_PATH}"
source=Assets/Kiyi/Scripts
"$mono/bin/mono" "$mono/lib/mono/4.5/csc.exe" /nologo /langversion:latest \
    "/out:$output/KiyiRules.exe" \
    "/r:$modules/UnityEngine.CoreModule.dll" \
    "/r:$modules/Unity.Scripting.dll" \
    "/r:$modules/UnityEngine.ManagedKernelModule.dll" \
    "/r:$mono/lib/mono/4.7.2-api/Facades/netstandard.dll" \
    Tools/RulesTest.cs "$source/Driving.cs" "$source/Curriculum.cs" "$source/Instructor.cs" "$source/TrafficFlow.cs" "$source/TourRoute.cs"
"$mono/bin/mono" "$output/KiyiRules.exe"
