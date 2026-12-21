param([string] $Editor = 'C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor')
$ErrorActionPreference = "Stop"
$mono = "$Editor/Data/MonoBleedingEdge"
$env:MONO_PATH = "$Editor/Data/Managed/UnityEngine;$Editor/Data/Managed"
$out = Join-Path $env:TEMP "KiyiRules-$PID.exe"
& "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /langversion:latest "/out:$out" "/r:$Editor/Data/Managed/UnityEngine/UnityEngine.CoreModule.dll" "/r:$mono/lib/mono/4.7.2-api/Facades/netstandard.dll" "$PSScriptRoot/RulesTest.cs" "$PSScriptRoot/../Assets/Kiyi/Scripts/Driving.cs"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
& "$mono/bin/mono.exe" $out
$code = $LASTEXITCODE
Remove-Item -LiteralPath $out
exit $code
