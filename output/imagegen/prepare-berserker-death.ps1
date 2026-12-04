param([string]$Source)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$path=Join-Path $root 'Assets/GameRes/Enemies/GoblinBerserkerDeath.png'
$old=[IO.File]::ReadAllText($path+'.meta')
if(-not(Test-Path (Join-Path $PSScriptRoot 'berserker-death-ten-frame-backup.png'))){Copy-Item -LiteralPath $path -Destination (Join-Path $PSScriptRoot 'berserker-death-ten-frame-backup.png')}
$inputImage=[Drawing.Bitmap]::new($Source)
$raw=[Drawing.Bitmap]::new(2560,1920,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
function GraphicsFor($bitmap){$g=[Drawing.Graphics]::FromImage($bitmap);$g.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy;$g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::NearestNeighbor;$g.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::Half;return $g}
$g=GraphicsFor $raw;$g.DrawImage($inputImage,[Drawing.Rectangle]::new(0,0,2560,1920),0,0,$inputImage.Width,$inputImage.Height,[Drawing.GraphicsUnit]::Pixel);$g.Dispose();$inputImage.Dispose()
function Bounds($bmp,$cell=512){$l=$cell;$t=$cell;$r=0;$b=0;for($y=0;$y -lt $cell;$y++){for($x=0;$x -lt $cell;$x++){if($bmp.GetPixel($x,$y).A -ge 224){$l=[Math]::Min($l,$x);$r=[Math]::Max($r,$x);$t=[Math]::Min($t,$y);$b=[Math]::Max($b,$y)}}};return @($l,$t,$r,$b)}
function Foot($bmp,$col,$row,$cell=512){for($y=$cell-1;$y -ge 200;$y--){for($x=0;$x -lt $cell;$x++){if($bmp.GetPixel($col*$cell+$x,$row*$cell+$y).A -ge 224){return ($cell-1-$y)}}};throw 'Empty death frame'}
$idle=[Drawing.Bitmap]::new((Join-Path $root 'Assets/GameRes/Enemies/3.png'))
$a=Bounds $idle;$b=Bounds $raw 640;$floor=Foot $idle 0 0;$idle.Dispose()
$scale=($a[3]-$a[1]+1)/($b[3]-$b[1]+1)
$originX=320+(($b[0]+$b[2])/2-320)*$scale+240.5-($a[0]+$a[2])/2
$out=[Drawing.Bitmap]::new(2560,1920,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=GraphicsFor $out
for($i=0;$i -lt 12;$i++){$x=($i%4)*640;$y=[Math]::Floor($i/4)*640;$g.DrawImage($raw,[Drawing.Rectangle]::new([int]($x+(1-$scale)*320),[int]($y+(1-$scale)*320),[int](640*$scale),[int](640*$scale)),[Drawing.Rectangle]::new($x,$y,640,640),[Drawing.GraphicsUnit]::Pixel)}
$g.Dispose();$raw.Dispose();$out.Save($path,[Drawing.Imaging.ImageFormat]::Png)
$header=$old.Substring(0,$old.IndexOf('  spriteSheet:'))
$sheet="  spriteSheet:`n    serializedVersion: 2`n    sprites:`n";$table="    nameFileIdTable:`n"
for($i=0;$i -lt 12;$i++){
 $x=($i%4)*640;$row=[Math]::Floor($i/4);$y=(2-$row)*640;$foot=Foot $out ($i%4) $row 640
 $py=((239+$foot-$floor)/640).ToString([Globalization.CultureInfo]::InvariantCulture)
 $px=($originX/640).ToString([Globalization.CultureInfo]::InvariantCulture);$name='BerserkerDeath_'+$i.ToString('00');$id=400000+$i
 $sheet+="    - serializedVersion: 2`n      name: $name`n      rect:`n        serializedVersion: 2`n        x: $x`n        y: $y`n        width: 640`n        height: 640`n      alignment: 9`n      pivot: {x: $px, y: $py}`n      border: {x: 0, y: 0, z: 0, w: 0}`n      outline: []`n      physicsShape: []`n      bones: []`n      spriteID: $([Guid]::NewGuid().ToString('N'))`n      internalID: $id`n      vertices: []`n      indices: `n      edges: []`n      weights: []`n"
 $table+="      ${name}: $id`n"
}
$out.Dispose()
[IO.File]::WriteAllText($path+'.meta',$header+$sheet+"    outline: []`n    physicsShape: []`n    bones: []`n    spriteID: $([Guid]::NewGuid().ToString('N'))`n    internalID: 0`n    vertices: []`n    indices: `n    edges: []`n    weights: []`n    secondaryTextures: []`n"+$table+"  spritePackingTag: `n  userData: `n  assetBundleName: `n  assetBundleVariant: `n")
'Installed twelve ordered berserker death frames; texture GUID preserved.'
