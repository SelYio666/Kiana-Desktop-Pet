#requires -Version 5.1
[CmdletBinding()]
param([switch]$Test)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework 4.8 on 64-bit Windows.' }
$ffmpeg = (Get-Command ffmpeg.exe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$build = Join-Path $PSScriptRoot 'build'
$out = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $build,$out | Out-Null

function Write-AnimationResource {
    param([string]$ClipName, [string]$ResourceName)
    $inputFile = Join-Path $PSScriptRoot "assets\animations\$ClipName.webm"
    if (!(Test-Path -LiteralPath $inputFile)) { throw "Missing clip: $ClipName" }
    $frames = Join-Path $build $ClipName
    New-Item -ItemType Directory -Force -Path $frames | Out-Null
    # Keep the alpha channel. The built-in VP9 decoder can discard it.
    & $ffmpeg -nostdin -v error -y -c:v libvpx-vp9 -i $inputFile -an -vf 'format=rgba' (Join-Path $frames '%04d.png')
    if ($LASTEXITCODE -ne 0) { throw "Cannot decode $ClipName. FFmpeg must include libvpx-vp9." }
    $list = @(Get-ChildItem -LiteralPath $frames -Filter '*.png' -File | Sort-Object Name)
    $expected = if ($ClipName -eq 'full-lift') { 28 } else { 107 }
    if ($list.Count -ne $expected) { throw "$ClipName expected $expected frames, got $($list.Count)." }
    $dest = Join-Path $build "$ResourceName.bin"
    $writer = [IO.BinaryWriter]::new([IO.File]::Create($dest))
    try {
        $writer.Write([int]$list.Count)
        foreach ($frame in $list) {
            $png = [IO.File]::ReadAllBytes($frame.FullName)
            $writer.Write([int]$png.Length)
            $writer.Write($png)
        }
    } finally { $writer.Dispose() }
    Write-Host "$ClipName  $($list.Count) frames"
    return "/resource:$dest,$ResourceName"
}

$resources = @()
foreach ($name in 'poses','full','desk') {
    $resources += "/resource:$PSScriptRoot\assets\$name.png,$name"
}
$icon = Join-Path $PSScriptRoot 'assets\Kiana.ico'
$resources += "/resource:$icon,crown"
foreach ($shape in 'q','full','desk') {
    foreach ($action in 'idle','pat','lift','sleep') {
        $clip = "$shape-$action"
        $resource = $clip
        if ($action -eq 'idle') {
            $resource = if ($shape -eq 'q') { 'idle' } else { $shape + 'idle' }
        }
        $resources += Write-AnimationResource $clip $resource
    }
}
$exe = Join-Path $out 'Kiana-Desktop-Pet.exe'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -File -Filter '*.cs' | Sort-Object Name | Select-Object -ExpandProperty FullName)
& $compiler /nologo /optimize+ /target:winexe /codepage:65001 "/win32icon:$icon" @resources "/out:$exe" @sources
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
if ($Test) {
    foreach ($mode in '--check','--window-test') {
        $p = Start-Process -FilePath $exe -WorkingDirectory $build -ArgumentList $mode -WindowStyle Hidden -PassThru -Wait
        if ($p.ExitCode -ne 0) { throw "Failed $mode. See test-error.txt or live-error.txt in build." }
        Write-Host "$mode passed"
    }
}
Write-Host "Built $exe"
