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
    $extra = $ClipName -match '-(cat|heart)$'
    $decoder = @('-c:v','libvpx-vp9')
    if ($extra) {
        $inputFile = Join-Path $PSScriptRoot "android\movies\$ClipName.webp"
        $decoder = @()
    }
    if (!(Test-Path -LiteralPath $inputFile)) { throw "Missing clip: $ClipName" }
    $frames = Join-Path $build $ClipName
    New-Item -ItemType Directory -Force -Path $frames | Out-Null
    # Full chroma color and an independent lossless alpha plane. Both are decoded by .NET.
    $mask = Join-Path $frames 'alpha.raw'
    & $ffmpeg -nostdin -v error -y @decoder -i $inputFile -an -vf 'format=rgba,format=yuvj444p' -c:v mjpeg -q:v 3 (Join-Path $frames '%04d.jpg') -an -vf 'format=rgba,alphaextract' -c:v rawvideo -pix_fmt gray -f rawvideo $mask
    if ($LASTEXITCODE -ne 0) { throw "Cannot decode $ClipName. FFmpeg must include libvpx-vp9." }
    $expected = if ($extra) { 80 } elseif ($ClipName -eq 'full-lift') { 28 } else { 107 }
    $image = [Drawing.Image]::FromFile((Join-Path $frames '0001.jpg'))
    try { $pixels = $image.Width * $image.Height } finally { $image.Dispose() }
    if ((Get-Item $mask).Length -ne $pixels * $expected) { throw "$ClipName expected $expected frames." }
    $alpha = [byte[]]::new($pixels)
    $dest = Join-Path $build "$ResourceName.bin"
    $reader = [IO.File]::OpenRead($mask)
    $writer = [IO.BinaryWriter]::new([IO.File]::Create($dest))
    try {
        $writer.Write([int]$expected)
        for ($i=1; $i -le $expected; $i++) {
            $jpg = [IO.File]::ReadAllBytes((Join-Path $frames ('{0:d4}.jpg' -f $i)))
            if ($reader.Read($alpha,0,$pixels) -ne $pixels) { throw "Short mask at frame $i" }
            $stream = [IO.MemoryStream]::new()
            try {
                $zip = [IO.Compression.DeflateStream]::new($stream,[IO.Compression.CompressionMode]::Compress,$true)
                try { $zip.Write($alpha,0,$pixels) } finally { $zip.Dispose() }
                $writer.Write([int]($jpg.Length + $stream.Length + 4))
                $writer.Write([int]$jpg.Length)
                $writer.Write($jpg)
                $writer.Write($stream.ToArray())
            } finally { $stream.Dispose() }
        }
    } finally { $reader.Dispose(); $writer.Dispose() }
    Write-Host "$ClipName  $expected frames"
    return "/resource:$dest,$ResourceName"
}

Add-Type -AssemblyName System.Drawing
$resources = @()
foreach ($name in 'poses','full','desk','q-reactions','full-reactions','desk-reactions','q-guess','full-guess','desk-guess','q-daily','full-daily','desk-daily') {
    $resources += "/resource:$PSScriptRoot\assets\$name.png,$name"
}
$icon = Join-Path $PSScriptRoot 'assets\Kiana.ico'
$resources += "/resource:$icon,crown"
foreach ($shape in 'q','full','desk') {
    foreach ($action in 'idle','pat','lift','sleep','heart','cat') {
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
