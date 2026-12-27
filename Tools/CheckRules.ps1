param([string] $Editor = 'C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor')
$ErrorActionPreference = "Stop"
$mono = "$Editor/Data/MonoBleedingEdge"
$env:MONO_PATH = "$Editor/Data/Managed/UnityEngine;$Editor/Data/Managed"
$out = Join-Path $env:TEMP "KiyiRules-$PID.exe"
$modules = "$Editor/Data/Managed/UnityEngine"
$src = "$PSScriptRoot/../Assets/Kiyi/Scripts"
& "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /langversion:latest "/out:$out" "/r:$modules/UnityEngine.CoreModule.dll" "/r:$modules/Unity.Scripting.dll" "/r:$modules/UnityEngine.ManagedKernelModule.dll" "/r:$mono/lib/mono/4.7.2-api/Facades/netstandard.dll" "$PSScriptRoot/RulesTest.cs" "$src/Driving.cs" "$src/Curriculum.cs" "$src/Instructor.cs" "$src/TrafficFlow.cs" "$src/TourRoute.cs"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
& "$mono/bin/mono.exe" $out
$code = $LASTEXITCODE
Remove-Item -LiteralPath $out
exit $code
