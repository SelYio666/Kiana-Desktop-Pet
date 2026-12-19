# Requires Windows PowerShell, System.Drawing and FFmpeg with libvpx and libwebp.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$assets=Join-Path $PSScriptRoot '../assets'
$dest=Join-Path $PSScriptRoot 'build/assets'
New-Item -ItemType Directory -Force $dest | Out-Null
$forms='q','full','desk'
function Save-Pose($name,$x,$y,$width,$height) {
    $rect=[Drawing.Rectangle]::new($x,$y,$width,$height)
    $crop=$sheet.Clone($rect,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $bits=$crop.LockBits([Drawing.Rectangle]::new(0,0,$width,$height),3,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $data=[byte[]]::new($bits.Stride*$height)
        [Runtime.InteropServices.Marshal]::Copy($bits.Scan0,$data,0,$data.Length)
        [PetAlpha]::Clean($data)
        [Runtime.InteropServices.Marshal]::Copy($data,0,$bits.Scan0,$data.Length)
        $crop.UnlockBits($bits)
        $crop.Save((Join-Path $dest "$name.png"),[Drawing.Imaging.ImageFormat]::Png)
    } finally {$crop.Dispose()}
}
if(!('PetAlpha' -as [type])){
    Add-Type 'public static class PetAlpha { public static void Clean(byte[] p){for(int i=3;i<p.Length;i+=4)if(p[i]<16)p[i]=p[i-1]=p[i-2]=p[i-3]=0;}}'
}
for($j=0;$j -lt 3;$j++){
    $form=$forms[$j]
    $base=('poses','full','desk')[$j]
    $sheet=[Drawing.Bitmap]::new((Join-Path $assets "$base.png"))
    try {
        switch($j){
            0 {Save-Pose q-base 96 8 368 492; Save-Pose q-wave 573 12 382 490; Save-Pose q-mini 133 20 300 300}
            1 {Save-Pose full-base 48 3 410 729; Save-Pose full-wave 574 4 402 728}
            2 {Save-Pose desk-base 29 4 725 521; Save-Pose desk-wave 790 4 723 521}
        }
    } finally {$sheet.Dispose()}
    foreach($group in 'daily','reactions','guess'){
        $sheet=[Drawing.Bitmap]::new((Join-Path $assets "$form-$group.png"))
        try {
            for($i=0;$i -lt 4;$i++){
                for($k=0;$k -lt 2;$k++){
                    $name="$form-$group-$($i+4*$k)"
                    switch("$group-$j"){
                        'daily-0' {Save-Pose $name (384*$i+12) (512*$k+7) 368 491}
                        'daily-1' {Save-Pose $name ((23,322,633,947)[$i]) (627*$k+4) 296 600}
                        'daily-2' {Save-Pose $name (543*$i+31) (362*$k) 485 353}
                        'reactions-0' {Save-Pose $name (384*$i+13) (512*$k+8) 367 490}
                        'reactions-1' {Save-Pose $name ((26,327,634,941)[$i]) (627*$k+10) 292 594}
                        'reactions-2' {Save-Pose $name (543*$i+38) (362*$k+1) 471 352}
                        'guess-0' {Save-Pose $name (384*$i+10) (512*$k+2) 365 497}
                        'guess-1' {Save-Pose $name (314*$i+5) (627*$k+6) 306 612}
                        'guess-2' {Save-Pose $name (543*$i+30) (362*$k) 485 354}
                    }
                }
            }
        } finally {$sheet.Dispose()}
    }
    foreach($act in 'idle','lift','sleep','pat'){
        $clip="$form-$act"
        $inputFile=Join-Path $assets "animations/$clip.webm"
        $output=Join-Path $dest "$clip.webp"
        if((Test-Path -LiteralPath $output) -and (Get-Item $output).LastWriteTime -gt (Get-Item $inputFile).LastWriteTime){continue}
        $filter='format=yuva420p,fps=15'
        if($act -ne 'pat'){$filter+=' ,split[a][b];[b]reverse[r];[a][r]concat=n=2:v=1:a=0,fps=15'}
        & ffmpeg.exe -nostdin -loglevel error -y -c:v libvpx-vp9 -i $inputFile -an -filter_complex $filter -c:v libwebp_anim -loop 0 -quality 82 -compression_level 3 -f webp "$output.tmp"
        if($LASTEXITCODE){throw "Animation conversion failed: $clip"}
        Move-Item -LiteralPath "$output.tmp" -Destination $output -Force
        Write-Output "$clip ready"
    }
}
$icons=Join-Path $PSScriptRoot 'build/res/drawable-nodpi'
New-Item -ItemType Directory -Force $icons|Out-Null
Copy-Item -LiteralPath "$dest/q-mini.png" -Destination "$icons/pet_icon.png" -Force
