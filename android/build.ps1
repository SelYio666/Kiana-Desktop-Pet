#requires -Version 5.1
[CmdletBinding()]
param([switch]$SkipMedia,[switch]$Lite,[string]$Tools,[string]$KeyStore=$env:PET_STORE)
$ErrorActionPreference='Stop'
if(!$Tools){$Tools=Join-Path $env:ANDROID_HOME 'build-tools/35.0.1'}
$platform=Join-Path $env:ANDROID_HOME 'platforms/android-35/android.jar'
if(!$env:JAVA_HOME -or !(Test-Path $platform)){throw 'Set JAVA_HOME and ANDROID_HOME for JDK 21 and Android 35.'}
$env:Path="$env:JAVA_HOME\bin;$env:Path"
if(!$SkipMedia){& "$PSScriptRoot/media.ps1"}
$mode=if($Lite){'lite'}else{'full'}
$assets="$PSScriptRoot/build/$mode-payload"
$stills="$PSScriptRoot/build/stills"
New-Item -ItemType Directory -Force $assets,$stills | Out-Null
$legacy=Join-Path $assets 'walk.static.webp'
if(Test-Path -LiteralPath $legacy){Remove-Item -LiteralPath $legacy}
foreach($img in Get-ChildItem "$PSScriptRoot/build/assets/*.png" -Exclude 'walk.png'){
    $still=Join-Path $stills ($img.BaseName+'.static.webp')
    if(!(Test-Path $still) -or (Get-Item $still).LastWriteTime -lt $img.LastWriteTime){
        & ffmpeg.exe -nostdin -loglevel error -y -i $img.FullName -frames:v 1 -c:v libwebp -quality 92 $still
        if($LASTEXITCODE){throw "Cannot encode $($img.Name)"}
    }
    Copy-Item -LiteralPath $still -Destination $assets -Force
}
Copy-Item "$PSScriptRoot/walk.png" "$assets/walk.png" -Force
foreach($form in 'q','full','desk'){
    foreach($action in 'heart','cat','idle','lift','pat','sleep'){
        $source=if($action -in 'heart','cat'){'movies'}else{'build/assets'}
        Copy-Item "$PSScriptRoot/$source/$form-$action.webp" $assets -Force
    }
}
$pack=@(Get-Item "$PSScriptRoot/wardrobe.png") + @(Get-ChildItem "$PSScriptRoot/extra" -Filter '*.webp' -File)
if($pack.Count -ne 37){throw 'Expected 36 animation clips and one wardrobe atlas.'}
foreach($clip in $pack){
    if(!$Lite){Copy-Item -LiteralPath $clip.FullName -Destination $assets -Force}
    if($clip.Extension -ne '.webp'){continue}
    $thumb=Join-Path $assets ($clip.BaseName+'.preview.webp')
    if(!(Test-Path $thumb) -or (Get-Item $thumb).LastWriteTime -lt $clip.LastWriteTime){
        & ffmpeg.exe -nostdin -loglevel error -y -i $clip.FullName -ss 1.55 -vf 'scale=-2:152:flags=lanczos' -frames:v 1 -c:v libwebp -quality 86 $thumb
        if($LASTEXITCODE -or !(Test-Path $thumb) -or (Get-Item $thumb).Length -eq 0){throw "Cannot render $($clip.Name)"}
    }
}
function Invoke-BuildTool([string]$file,[string[]]$options) {
    & $file @options
    if($LASTEXITCODE -ne 0){throw "Build step failed: $file"}
}
Push-Location $PSScriptRoot
try{
    $run='build/run-'+[DateTime]::UtcNow.Ticks
    New-Item -ItemType Directory -Force "$run/classes","$run/dex","dist"|Out-Null
    $aapt="$Tools/aapt2.exe"
    Invoke-BuildTool $aapt @('compile','--dir','res','-o',"$run/res.zip")
    Invoke-BuildTool $aapt @('compile','--dir','build/res','-o',"$run/icons.zip")
    Invoke-BuildTool $aapt @('link','--manifest','AndroidManifest.xml','-I',$platform,'-o',"$run/app.apk",'-A',$assets,'--java',"$run/gen",'-0','webp',"$run/res.zip","$run/icons.zip")
    $sources=@(Get-ChildItem src,"$run/gen" -Recurse -Filter *.java |Select-Object -ExpandProperty FullName)
    Invoke-BuildTool 'javac.exe' (@('-encoding','UTF-8','--release','8','-classpath',$platform,'-d',"$run/classes")+$sources)
    Invoke-BuildTool 'jar.exe' @('cf',"$run/src.jar",'-C',"$run/classes",'.')
    Invoke-BuildTool 'java.exe' @('-cp',"$Tools/lib/d8.jar",'com.android.tools.r8.D8','--lib',$platform,'--min-api','28','--output',"$run/dex","$run/src.jar")
    Invoke-BuildTool 'jar.exe' @('uf',"$run/app.apk",'-C',"$run/dex",'classes.dex')
    Invoke-BuildTool "$Tools/zipalign.exe" @('-f','4',"$run/app.apk","$run/aligned.apk")
    if(!$KeyStore){
        $KeyStore="$PSScriptRoot/build/local-test.p12"
        $env:PET_STORE_PASSWORD='android'
        if(!(Test-Path $KeyStore)){
            Invoke-BuildTool 'keytool.exe' @('-genkeypair','-alias','local','-keyalg','RSA','-keysize','3072','-validity','10000','-keystore',$KeyStore,'-storepass:env','PET_STORE_PASSWORD','-dname','CN=Kiana Local Test')
        }
    }
    $file='dist/Kiana-Pet-Android.apk'
    $sign=@('-jar',"$Tools/lib/apksigner.jar")
    Invoke-BuildTool 'java.exe' ($sign+@('sign','--ks',$KeyStore,'--ks-pass','env:PET_STORE_PASSWORD','--out',$file,"$run/aligned.apk"))
    Invoke-BuildTool 'java.exe' ($sign+@('verify','--verbose',$file))
    Invoke-BuildTool "$Tools/zipalign.exe" @('-c','4',$file)
    Get-FileHash -Algorithm SHA256 $file
}finally{Pop-Location}
