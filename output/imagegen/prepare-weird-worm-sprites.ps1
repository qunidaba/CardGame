param([string]$IdleSource,[string]$DeathSource,[switch]$DeathOnly)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
function GraphicsFor($bitmap){$g=[Drawing.Graphics]::FromImage($bitmap);$g.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy;$g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::NearestNeighbor;$g.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::Half;return $g}
function Normalize($source,$width,$height){$inputImage=[Drawing.Bitmap]::new($source);$outputImage=[Drawing.Bitmap]::new($width,$height,[Drawing.Imaging.PixelFormat]::Format32bppArgb);$g=GraphicsFor $outputImage;$g.DrawImage($inputImage,[Drawing.Rectangle]::new(0,0,$width,$height),0,0,$inputImage.Width,$inputImage.Height,[Drawing.GraphicsUnit]::Pixel);$g.Dispose();$inputImage.Dispose();return $outputImage}
function Bounds($bmp,$cell){$l=$cell;$t=$cell;$r=0;$b=0;for($y=0;$y -lt $cell;$y++){for($x=0;$x -lt $cell;$x++){if($bmp.GetPixel($x,$y).A -ge 224){$l=[Math]::Min($l,$x);$r=[Math]::Max($r,$x);$t=[Math]::Min($t,$y);$b=[Math]::Max($b,$y)}}};return @($l,$t,$r,$b)}
function Meta($path,$prefix,$columns,$rows,$cell,$px,$py,$old,$legacyPrefix){
 $template=[IO.File]::ReadAllText((Join-Path $root 'Assets/GameRes/Enemies/GoblinBerserkerDeath.png.meta'))
 $header=$template.Substring(0,$template.IndexOf('  spriteSheet:'))
 $guid=if($old){[regex]::Match($old,'guid: ([a-f0-9]+)').Groups[1].Value}else{[Guid]::NewGuid().ToString('N')}
 $header=[regex]::Replace($header,'guid: [a-f0-9]+',"guid: $guid")
 $sheet="  spriteSheet:`n    serializedVersion: 2`n    sprites:`n";$table="    nameFileIdTable:`n"
 for($i=0;$i -lt $columns*$rows;$i++){
  $x=($i%$columns)*$cell;$y=($rows-1-[Math]::Floor($i/$columns))*$cell
  $name=if($rows -eq 2){"${prefix}_$i"}else{$prefix+'_'+$i.ToString('00')}
  $match=[regex]::Match($old,"(?m)^      ${legacyPrefix}_${i}: (-?\d+)")
  $id=if($match.Success){$match.Groups[1].Value}else{(500000+$i).ToString()}
  $pivotX=$px.ToString([Globalization.CultureInfo]::InvariantCulture);$pivotY=$py.ToString([Globalization.CultureInfo]::InvariantCulture)
  $sheet+="    - serializedVersion: 2`n      name: $name`n      rect:`n        serializedVersion: 2`n        x: $x`n        y: $y`n        width: $cell`n        height: $cell`n      alignment: 9`n      pivot: {x: $pivotX, y: $pivotY}`n      border: {x: 0, y: 0, z: 0, w: 0}`n      outline: []`n      physicsShape: []`n      bones: []`n      spriteID: $([Guid]::NewGuid().ToString('N'))`n      internalID: $id`n      vertices: []`n      indices: `n      edges: []`n      weights: []`n"
  $table+="      ${name}: $id`n"
 }
 [IO.File]::WriteAllText($path,$header+$sheet+"    outline: []`n    physicsShape: []`n    bones: []`n    spriteID: $([Guid]::NewGuid().ToString('N'))`n    internalID: 0`n    vertices: []`n    indices: `n    edges: []`n    weights: []`n    secondaryTextures: []`n"+$table+"  spritePackingTag: `n  userData: `n  assetBundleName: `n  assetBundleVariant: `n")
}
$idlePath=Join-Path $root 'Assets/GameRes/Enemies/11.png';$deathPath=Join-Path $root 'Assets/GameRes/Enemies/WeirdWormDeath.png'
$old=[IO.File]::ReadAllText($idlePath+'.meta');$oldDeath=if(Test-Path ($deathPath+'.meta')){[IO.File]::ReadAllText($deathPath+'.meta')}else{''}
if(-not(Test-Path (Join-Path $PSScriptRoot 'weird-worm-before.png'))){Copy-Item -LiteralPath $idlePath -Destination (Join-Path $PSScriptRoot 'weird-worm-before.png')}
$idle=Normalize $IdleSource 1536 1024;$raw=Normalize $DeathSource 2560 1920
$a=Bounds $idle 512;$b=Bounds $raw 640;$scale=($a[3]-$a[1]+1)/($b[3]-$b[1]+1)
$originX=320+(($b[0]+$b[2])/2-320)*$scale+256-($a[0]+$a[2])/2
$firstBottom=320+($b[3]-320)*$scale
$originY=640-1-$firstBottom+256-(512-1-$a[3])
$death=[Drawing.Bitmap]::new(2560,1920,[Drawing.Imaging.PixelFormat]::Format32bppArgb);$g=GraphicsFor $death
for($i=0;$i -lt 12;$i++){$x=($i%4)*640;$y=[Math]::Floor($i/4)*640;$g.DrawImage($raw,[Drawing.Rectangle]::new([int]($x+(1-$scale)*320),[int]($y+(1-$scale)*320),[int](640*$scale),[int](640*$scale)),[Drawing.Rectangle]::new($x,$y,640,640),[Drawing.GraphicsUnit]::Pixel)}
$g.Dispose();$raw.Dispose()
if(-not $DeathOnly){
 $idle.Save($idlePath,[Drawing.Imaging.ImageFormat]::Png)
 Meta ($idlePath+'.meta') '11' 3 2 512 0.5 0.5 $old '11'
}
$death.Save($deathPath,[Drawing.Imaging.ImageFormat]::Png)
# 保留固定空间原点，让蠕虫失力伏地保持连续。
Meta ($deathPath+'.meta') 'WeirdWormDeath' 4 3 640 ($originX/640) ($originY/640) $oldDeath 'WeirdWormDeath'
$idle.Dispose();$death.Dispose()
& (Join-Path $PSScriptRoot 'align-weird-worm-sprites.ps1')
'Installed weird worm idle/death sheets with matched size and a fixed death-effect origin.'
