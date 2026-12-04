param([string]$IdleSource,[string]$DeathSource)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
function Normalize([string]$source,[string]$target,[int]$width){
 $inputImage=[Drawing.Bitmap]::new($source)
 $outputImage=[Drawing.Bitmap]::new($width,1024,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $graphics=[Drawing.Graphics]::FromImage($outputImage)
 $graphics.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy
 $graphics.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
 $graphics.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::Half
 $graphics.DrawImage($inputImage,[Drawing.Rectangle]::new(0,0,$width,1024),0,0,$inputImage.Width,$inputImage.Height,[Drawing.GraphicsUnit]::Pixel)
 $graphics.Dispose();$inputImage.Dispose()
 $outputImage.Save($target,[Drawing.Imaging.ImageFormat]::Png)
 return $outputImage
}
function Foot($bitmap,$column,$row){
 for($y=511;$y -ge 200;$y--){for($x=0;$x -lt 512;$x++){if($bitmap.GetPixel($column*512+$x,$row*512+$y).A -ge 224){return (511-$y)}}};throw 'Empty frame'
}
function Meta([string]$path,[string]$prefix,[int]$columns,$bitmap,[int]$floor,[string]$old){
 $template=[IO.File]::ReadAllText((Join-Path $root 'Assets/GameRes/Enemies/GoblinDeath.png.meta'))
 $header=$template.Substring(0,$template.IndexOf('  spriteSheet:'))
 $assetGuid=if($old){[regex]::Match($old,'guid: ([a-f0-9]+)').Groups[1].Value}else{[Guid]::NewGuid().ToString('N')}
 $header=[regex]::Replace($header,'guid: [a-f0-9]+',"guid: $assetGuid")
 $header=[regex]::Replace($header,'(?s)  internalIDToNameTable:.*?  externalObjects:',"  internalIDToNameTable: []`n  externalObjects:")
 $sheet="  spriteSheet:`n    serializedVersion: 2`n    sprites:`n";$table="    nameFileIdTable:`n"
 for($i=0;$i -lt $columns*2;$i++){
  $x=($i%$columns)*512;$y=if($i -lt $columns){512}else{0}
  $foot=Foot $bitmap ($i%$columns) ([Math]::Floor($i/$columns))
  $pivot=((256+$foot-$floor)/512).ToString([Globalization.CultureInfo]::InvariantCulture)
  $match=[regex]::Match($old,"(?m)^      ${prefix}_${i}: (-?\d+)")
  $id=if($match.Success){$match.Groups[1].Value}else{(300000+$i).ToString()}
  $sheet+="    - serializedVersion: 2`n      name: ${prefix}_$i`n      rect:`n        serializedVersion: 2`n        x: $x`n        y: $y`n        width: 512`n        height: 512`n      alignment: 9`n      pivot: {x: 0.5, y: $pivot}`n      border: {x: 0, y: 0, z: 0, w: 0}`n      outline: []`n      physicsShape: []`n      bones: []`n      spriteID: $([Guid]::NewGuid().ToString('N'))`n      internalID: $id`n      vertices: []`n      indices: `n      edges: []`n      weights: []`n"
  $table+="      ${prefix}_${i}: $id`n"
 }
 [IO.File]::WriteAllText($path,$header+$sheet+"    outline: []`n    physicsShape: []`n    bones: []`n    spriteID: $([Guid]::NewGuid().ToString('N'))`n    internalID: 0`n    vertices: []`n    indices: `n    edges: []`n    weights: []`n    secondaryTextures: []`n"+$table+"  spritePackingTag: `n  userData: `n  assetBundleName: `n  assetBundleVariant: `n")
}
$idlePath=Join-Path $root 'Assets/GameRes/Enemies/2.png'
$deathPath=Join-Path $root 'Assets/GameRes/Enemies/BeetleDeath.png'
$old=[IO.File]::ReadAllText($idlePath+'.meta')
$deathOld=if(Test-Path ($deathPath+'.meta')){[IO.File]::ReadAllText($deathPath+'.meta')}else{''}
if(-not(Test-Path (Join-Path $PSScriptRoot 'beetle-before.png'))){Copy-Item -LiteralPath $idlePath -Destination (Join-Path $PSScriptRoot 'beetle-before.png')}
$idle=Normalize $IdleSource $idlePath 1536
$death=Normalize $DeathSource $deathPath 2560
# 以第一帧的轮廓宽度统一像素密度，避免切到死亡图集时甲虫突然变大。
function HorizontalBounds($bitmap){
 $left=512;$right=0
 for($y=0;$y -lt 512;$y++){for($x=0;$x -lt 512;$x++){if($bitmap.GetPixel($x,$y).A -ge 224){$left=[Math]::Min($left,$x);$right=[Math]::Max($right,$x)}}}
 return @($left,$right)
}
$idleBounds=HorizontalBounds $idle;$deathBounds=HorizontalBounds $death
$scale=($idleBounds[1]-$idleBounds[0]+1)/($deathBounds[1]-$deathBounds[0]+1)
$shift=($idleBounds[0]+$idleBounds[1])/2-(256+(($deathBounds[0]+$deathBounds[1])/2-256)*$scale)
$aligned=[Drawing.Bitmap]::new(2560,1024,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics=[Drawing.Graphics]::FromImage($aligned)
$graphics.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy
$graphics.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
$graphics.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::Half
for($i=0;$i -lt 10;$i++){
 $x=($i%5)*512;$y=[Math]::Floor($i/5)*512
 $target=[Drawing.Rectangle]::new([int]($x+(1-$scale)*256+$shift),[int]($y+(1-$scale)*256),[int](512*$scale),[int](512*$scale))
 $graphics.DrawImage($death,$target,[Drawing.Rectangle]::new($x,$y,512,512),[Drawing.GraphicsUnit]::Pixel)
}
$graphics.Dispose();$death.Dispose();$death=$aligned
$death.Save($deathPath,[Drawing.Imaging.ImageFormat]::Png)
$floor=Foot $idle 0 0
Meta ($idlePath+'.meta') '2' 3 $idle $floor $old
Meta ($deathPath+'.meta') 'BeetleDeath' 5 $death $floor $deathOld
$idle.Dispose();$death.Dispose()
'Installed beetle idle/death sprites with aligned ground and preserved idle texture GUID.'
