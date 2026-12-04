param([string]$DeathSource)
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
function SpiderAnchor($bmp,$rect){
 $l=$rect.Width;$r=-1;$bottom=-1;$gl=$rect.Width;$gr=-1
 for($y=0;$y -lt $rect.Height;$y++){for($x=0;$x -lt $rect.Width;$x++){
  $c=$bmp.GetPixel($rect.X+$x,$rect.Y+$y);if($c.A -lt 224){continue}
  $l=[Math]::Min($l,$x);$r=[Math]::Max($r,$x);$bottom=[Math]::Max($bottom,$y)
  if($c.R -gt 110 -and $c.R -lt 220 -and $c.G -gt 100 -and $c.G -lt 220 -and $c.B -gt 110 -and $c.B -gt $c.G*1.02){$gl=[Math]::Min($gl,$x);$gr=[Math]::Max($gr,$x)}
 }}
 if($gr -lt $gl){throw 'Missing cocoon marker'}
 return [pscustomobject]@{center=($l+$r)*.5;bottom=$bottom;cocoonX=($gl+$gr)*.5;cocoonWidth=$gr-$gl+1}
}
$idlePath=Join-Path $root 'Assets/GameRes/Enemies/15.png';$deathPath=Join-Path $root 'Assets/GameRes/Enemies/CocoonSpiderDeath.png'
$idleMeta=[IO.File]::ReadAllText($idlePath+'.meta')
$m=[regex]::Match($idleMeta,'(?s)name: CocoonSpiderIdle_0.*?        x: (\d+).*?        y: (\d+).*?        width: (\d+).*?        height: (\d+)')
if(-not $m.Success){throw 'Missing idle sprite rectangle'}
$idle=[Drawing.Bitmap]::new($idlePath)
$ix=[int]$m.Groups[1].Value;$iy=[int]$m.Groups[2].Value;$iw=[int]$m.Groups[3].Value;$ih=[int]$m.Groups[4].Value
$a=SpiderAnchor $idle ([Drawing.Rectangle]::new($ix,$idle.Height-$iy-$ih,$iw,$ih))
# Larger cells leave space for actual body fragments without shrinking the spider.
$cell=960;$half=480;$raw=Normalize $DeathSource ($cell*4) ($cell*3)
$b=SpiderAnchor $raw ([Drawing.Rectangle]::new(0,0,$cell,$cell))
$scale=$a.cocoonWidth/$b.cocoonWidth
$death=[Drawing.Bitmap]::new(($cell*4),($cell*3),[Drawing.Imaging.PixelFormat]::Format32bppArgb);$g=GraphicsFor $death
for($i=0;$i -lt 12;$i++){
 $x=($i%4)*$cell;$y=[int][Math]::Floor($i/4)*$cell
 $g.DrawImage($raw,[Drawing.Rectangle]::new([int]($x+(1-$scale)*$half),[int]($y+(1-$scale)*$half),[int]($cell*$scale),[int]($cell*$scale)),[Drawing.Rectangle]::new($x,$y,$cell,$cell),[Drawing.GraphicsUnit]::Pixel)
}
$g.Dispose();$raw.Dispose();$idle.Dispose()
$first=SpiderAnchor $death ([Drawing.Rectangle]::new(0,0,$cell,$cell))
$px=($first.cocoonX-($a.cocoonX-$iw*.5))/$cell
$py=($cell-$first.bottom-($ih*.5-$a.bottom))/$cell
$old=[IO.File]::ReadAllText($deathPath+'.meta')
# Every frame uses ONE origin: fragment travel must never be re-centered.
Meta ($deathPath+'.meta') 'CocoonSpiderDeath' 4 3 $cell $px $py $old 'CocoonSpiderDeath'
$death.Save($deathPath,[Drawing.Imaging.ImageFormat]::Png);$death.Dispose()
'Installed twelve burst frames in 960px cells, fixed shared pivot and original cocoon size. Idle assets untouched.'
