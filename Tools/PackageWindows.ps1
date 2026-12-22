# Run after building into Builds/Windows. Use a fresh output directory.
param(
    [string]$BuildPath = "$PSScriptRoot/../Builds/Windows",
    [string]$OutputPath = "$PSScriptRoot/../Builds/Distribution"
)
$ErrorActionPreference = "Stop"
$build = (Resolve-Path -LiteralPath $BuildPath).Path
$destination = [IO.Path]::GetFullPath($OutputPath)
if ($destination.StartsWith($build + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or $destination -eq $build) {
    throw 'Use an output folder outside the build.'
}
$folder = Join-Path $destination 'KiyiPark-Windows'
$zip = Join-Path $destination 'KiyiPark-Windows-x64.zip'
foreach ($file in @($folder, $zip, "$zip.sha256")) {
    if (Test-Path -LiteralPath $file) { throw "Distribution already exists at $file" }
}
foreach ($file in 'KiyiPark.exe', 'UnityPlayer.dll', 'KiyiPark_Data/globalgamemanagers', 'KiyiPark_Data/Managed/Assembly-CSharp.dll') {
    if ((Get-Item -LiteralPath (Join-Path $build $file)).Length -le 0) { throw "Missing or empty build file $file" }
}
$dirs = 'D3D12', 'KiyiPark_Data', 'MonoBleedingEdge'
foreach ($name in $dirs) {
    if (!(Test-Path -LiteralPath (Join-Path $build $name) -PathType Container)) { throw "Missing $name" }
}
$null = New-Item -ItemType Directory -Path $folder
foreach ($name in $dirs) {
    Copy-Item -LiteralPath (Join-Path $build $name) -Destination $folder -Recurse
}
Get-ChildItem -LiteralPath $build -File | Where-Object {
    $_.Extension -eq '.dll' -or $_.Name -in 'KiyiPark.exe','UnityCrashHandler64.exe'
} | Copy-Item -Destination $folder
Copy-Item -LiteralPath "$PSScriptRoot/Oyna.txt" -Destination $folder
$licenses = New-Item -ItemType Directory -Path (Join-Path $folder 'Lisanslar')
foreach ($file in 'barlow-license.txt','barlowcondensed-license.txt') {
    Copy-Item -LiteralPath "$PSScriptRoot/../Assets/Kiyi/Resources/Fonts/$file" -Destination $licenses.FullName
}
$contents = Get-ChildItem -LiteralPath $folder -File -Recurse -Force
$suspect = $contents | Where-Object { $_.Name -match '(?i)(\.pdb$|\.log$|\.cs$|\.mdb$|MCPForUnity|coplaydev|Unity\.Pipeline|UnityEditor\.)' }
if ($suspect) { throw ("Unexpected development files " + ($suspect.Name -join ', ')) }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($folder,$zip,[IO.Compression.CompressionLevel]::Optimal,$true)
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
($hash + '  ' + [IO.Path]::GetFileName($zip)) | Set-Content -LiteralPath "$zip.sha256" -Encoding ascii
[PSCustomObject]@{
    Entries = $contents.Count
    OriginalSize = ($contents | Measure-Object Length -Sum).Sum
    Archive = $zip
    ArchiveSize = (Get-Item -LiteralPath $zip).Length
    SHA256 = $hash
}
