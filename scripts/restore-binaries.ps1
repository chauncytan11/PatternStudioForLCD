$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'binaries'
$dst = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dst | Out-Null

$map = @{
    'PatternStudio_net8.exe.b64' = 'PatternStudio.exe'
    'PatternStudio_net45.exe.b64' = 'PatternStudio_net45.exe'
    'PatternStudio_net45.exe.config.b64' = 'PatternStudio_net45.exe.config'
    'app.ico.b64' = 'app.ico'
}

foreach ($k in $map.Keys) {
    $in = Join-Path $src $k
    if (-not (Test-Path $in)) { continue }
    $b64 = (Get-Content -Path $in -Raw) -replace '\s',''
    $bytes = [Convert]::FromBase64String($b64)
    $out = Join-Path $dst $map[$k]
    [IO.File]::WriteAllBytes($out, $bytes)
    Write-Output "restored: dist/$($map[$k]) ($($bytes.Length) bytes)"
}

$ico = Join-Path $dst 'app.ico'
if (Test-Path $ico) {
    Copy-Item $ico (Join-Path $root 'PatternStudio\app.ico') -Force
    Write-Output 'restored: PatternStudio/app.ico'
}
