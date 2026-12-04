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
function WizardBounds($bmp,$rect){
 $l=$rect.Width;$r=-1;$top=$rect.Height;$bottom=-1
 for($y=0;$y -lt $rect.Height;$y++){for($x=0;$x -lt $rect.Width;$x++){
  if($bmp.GetPixel($rect.X+$x,$rect.Y+$y).A -lt 224){continue}
  $l=[Math]::Min($l,$x);$r=[Math]::Max($r,$x);$top=[Math]::Min($top,$y);$bottom=[Math]::Max($bottom,$y)
 }}
 if($r -lt $l){throw 'Empty wizard frame'}
 return [pscustomobject]@{center=($l+$r)*.5;top=$top;bottom=$bottom;height=$bottom-$top+1}
}
function Ground($bmp,$ox,$oy,$cell){
 for($y=$cell-1;$y -ge 0;$y--){for($x=0;$x -lt $cell;$x++){
  if($bmp.GetPixel($ox+$x,$oy+$y).A -ge 224){return $y}
 }};throw 'Empty frame'
}
$idlePath=Join-Path $root 'Assets/GameRes/Enemies/17.png';$deathPath=Join-Path $root 'Assets/GameRes/Enemies/DemanderDeath.png'
$idleMeta=[IO.File]::ReadAllText($idlePath+'.meta')
$m=[regex]::Match($idleMeta,'(?s)name: DemanderIdle_0.*?        x: (\d+).*?        y: (\d+).*?        width: (\d+).*?        height: (\d+)')
if(-not $m.Success){throw 'Missing original idle crop'}
$idle=[Drawing.Bitmap]::new($idlePath)
$ix=[int]$m.Groups[1].Value;$iy=[int]$m.Groups[2].Value;$iw=[int]$m.Groups[3].Value;$ih=[int]$m.Groups[4].Value
$a=WizardBounds $idle ([Drawing.Rectangle]::new($ix,$idle.Height-$iy-$ih,$iw,$ih))
$cell=960;$half=480;$raw=Normalize $DeathSource ($cell*4) ($cell*3)
$b=WizardBounds $raw ([Drawing.Rectangle]::new(0,0,$cell,$cell));$scale=$a.height/$b.height
$death=[Drawing.Bitmap]::new(($cell*4),($cell*3),[Drawing.Imaging.PixelFormat]::Format32bppArgb);$g=GraphicsFor $death
for($i=0;$i -lt 12;$i++){
 $x=($i%4)*$cell;$y=[int][Math]::Floor($i/4)*$cell
 $g.DrawImage($raw,[Drawing.Rectangle]::new([int]($x+(1-$scale)*$half),[int]($y+(1-$scale)*$half),[int]($cell*$scale),[int]($cell*$scale)),[Drawing.Rectangle]::new($x,$y,$cell,$cell),[Drawing.GraphicsUnit]::Pixel)
}
$g.Dispose();$raw.Dispose();$idle.Dispose()
$first=WizardBounds $death ([Drawing.Rectangle]::new(0,0,$cell,$cell))
$px=($first.center-($a.center-$iw*.5))/$cell
$old=if(Test-Path ($deathPath+'.meta')){[IO.File]::ReadAllText($deathPath+'.meta')}else{''}
Meta ($deathPath+'.meta') 'DemanderDeath' 4 3 $cell $px 0.5 $old 'DemanderDeath'
$meta=[IO.File]::ReadAllText($deathPath+'.meta');$culture=[Globalization.CultureInfo]::InvariantCulture
for($i=0;$i -lt 12;$i++){
 $bottom=Ground $death (($i%4)*$cell) ([int][Math]::Floor($i/4)*$cell) $cell
 $py=(($cell-$bottom-($ih*.5-$a.bottom))/$cell).ToString('R',$culture)
 $pattern='(?s)(      name: DemanderDeath_'+$i.ToString('00')+'\r?\n.*?      pivot: )\{x: [^,]+, y: [^}]+\}'
 $meta=[regex]::Replace($meta,$pattern,('${1}{x: '+$px.ToString('R',$culture)+', y: '+$py+'}'))
}
$death.Save($deathPath,[Drawing.Imaging.ImageFormat]::Png);$death.Dispose()
[IO.File]::WriteAllText($deathPath+'.meta',$meta)
Add-Type -ReferencedAssemblies @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime') -Path (Join-Path $PSScriptRoot 'DemanderClothRegistration.cs')
$registered=[Drawing.Bitmap]::new($deathPath)
$startCloth=[DemanderClothRegistration]::Center($registered,0,0)
for($i=0;$i -lt 12;$i++){
 $clothCenter=[DemanderClothRegistration]::Center($registered,($i%4)*960,[int][Math]::Floor($i/4)*960)
 $pivotX=($px+($clothCenter-$startCloth)/960).ToString('R',$culture)
 $pattern='(?s)(      name: DemanderDeath_'+$i.ToString('00')+'\r?\n.*?      pivot: )\{x: [^,]+, y: ([^}]+)\}'
 $meta=[regex]::Replace($meta,$pattern,('${1}{x: '+$pivotX+', y: ${2}}'))
}
$registered.Dispose()
[IO.File]::WriteAllText($deathPath+'.meta',$meta)
'Installed twelve demander death frames in fixed 960px cells; initial size and floor matched to original idle crop. Idle unchanged.'

