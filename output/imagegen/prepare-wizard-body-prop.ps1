param([string]$DeathSource,[string]$StaffSource)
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
Add-Type -ReferencedAssemblies @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime') -Path (Join-Path $PSScriptRoot 'WizardPropCalibration.cs')
$idlePath=Join-Path $root 'Assets/GameRes/Enemies/16.png';$deathPath=Join-Path $root 'Assets/GameRes/Enemies/GoblinWizardDeath.png';$propPath=Join-Path $root 'Assets/GameRes/Enemies/GoblinWizardDeathStaff.png'
$idleMeta=[IO.File]::ReadAllText($idlePath+'.meta');$m=[regex]::Match($idleMeta,'(?s)name: 16_0.*?        x: (\d+).*?        y: (\d+).*?        width: (\d+).*?        height: (\d+)')
$idle=[Drawing.Bitmap]::new($idlePath);$ix=[int]$m.Groups[1].Value;$iy=[int]$m.Groups[2].Value;$iw=[int]$m.Groups[3].Value;$ih=[int]$m.Groups[4].Value
$idleRect=[Drawing.Rectangle]::new($ix,$idle.Height-$iy-$ih,$iw,$ih)
$face=[WizardPropCalibration]::Face($idle,$idleRect);$staff=[WizardPropCalibration]::Staff($idle,$idleRect,$true);$floor=[WizardPropCalibration]::BodyFloor($idle,$idleRect)
$cell=960;$half=480;$raw=Normalize $DeathSource ($cell*4) ($cell*3)
$rawFace=[WizardPropCalibration]::Face($raw,[Drawing.Rectangle]::new(0,0,$cell,$cell));$scale=$face.Height/$rawFace.Height
$death=[Drawing.Bitmap]::new(($cell*4),($cell*3),[Drawing.Imaging.PixelFormat]::Format32bppArgb);$g=GraphicsFor $death
for($i=0;$i -lt 12;$i++){$x=($i%4)*$cell;$y=[int][Math]::Floor($i/4)*$cell;$g.DrawImage($raw,[Drawing.Rectangle]::new([int]($x+(1-$scale)*$half),[int]($y+(1-$scale)*$half),[int]($cell*$scale),[int]($cell*$scale)),[Drawing.Rectangle]::new($x,$y,$cell,$cell),[Drawing.GraphicsUnit]::Pixel)}
$g.Dispose();$raw.Dispose();$idle.Dispose()
$firstFace=[WizardPropCalibration]::Face($death,[Drawing.Rectangle]::new(0,0,$cell,$cell))
$px=(($firstFace.X+$firstFace.Width*.5)-($face.X+$face.Width*.5-$iw*.5))/$cell
$old=[IO.File]::ReadAllText($deathPath+'.meta');Meta ($deathPath+'.meta') 'GoblinWizardDeath' 4 3 $cell $px 0.5 $old 'GoblinWizardDeath'
$meta=[IO.File]::ReadAllText($deathPath+'.meta');$culture=[Globalization.CultureInfo]::InvariantCulture
for($i=0;$i -lt 12;$i++){$bottom=Ground $death (($i%4)*$cell) ([int][Math]::Floor($i/4)*$cell) $cell;$py=(($cell-$bottom-($ih*.5-$floor))/$cell).ToString('R',$culture);$pattern='(?s)(      name: GoblinWizardDeath_'+$i.ToString('00')+'\r?\n.*?      pivot: )\{x: [^,]+, y: [^}]+\}';$meta=[regex]::Replace($meta,$pattern,('${1}{x: '+$px.ToString('R',$culture)+', y: '+$py+'}'))}
$death.Save($deathPath,[Drawing.Imaging.ImageFormat]::Png);$death.Dispose();[IO.File]::WriteAllText($deathPath+'.meta',$meta)
$staffImage=Normalize $StaffSource 256 768
$staffImage.Save($propPath,[Drawing.Imaging.ImageFormat]::Png);$staffImage.Dispose()
$prop=[Drawing.Bitmap]::new($propPath);$p=[WizardPropCalibration]::Staff($prop,[Drawing.Rectangle]::new(0,0,$prop.Width,$prop.Height),$false)
$pvx=($p[0]+.5)/$prop.Width;$pvy=($prop.Height-$p[1]-.5)/$prop.Height
$vx=$staff[2]-$staff[0];$vy=$staff[1]-$staff[3];$wx=$p[2]-$p[0];$wy=$p[1]-$p[3]
$propScale=[Math]::Sqrt($vx*$vx+$vy*$vy)/[Math]::Sqrt($wx*$wx+$wy*$wy)
$rotation=([Math]::Atan2($vy,$vx)-[Math]::Atan2($wy,$wx))*180/[Math]::PI
$offsetX=$staff[0]+.5-$iw*.5;$offsetY=$ih*.5-$staff[1]-.5
$prop.Dispose()
$template=[IO.File]::ReadAllText((Join-Path $root 'Assets/GameRes/BuffIcon/DamageReduction.png.meta'))
$guid=if(Test-Path ($propPath+'.meta')){[regex]::Match([IO.File]::ReadAllText($propPath+'.meta'),'guid: ([a-f0-9]+)').Groups[1].Value}else{[Guid]::NewGuid().ToString('N')}
$template=[regex]::Replace($template,'(?m)^guid: [a-f0-9]+',('guid: '+$guid))
$template=[regex]::Replace($template,'maxTextureSize: \d+','maxTextureSize: 4096')
$template=[regex]::Replace($template,'(?m)^    spriteID: [a-f0-9]+',('    spriteID: '+[Guid]::NewGuid().ToString('N')))
$template=[regex]::Replace($template,'(?m)^  alignment: \d+','  alignment: 9')
$template=[regex]::Replace($template,'  spritePivot: \{x: [^,]+, y: [^}]+\}',('  spritePivot: {x: '+$pvx.ToString('R',$culture)+', y: '+$pvy.ToString('R',$culture)+'}'))
[IO.File]::WriteAllText($propPath+'.meta',$template)
$jsonPath=Join-Path $root 'Assets/GameRes/Config/enemies.json';$json=[IO.File]::ReadAllText($jsonPath)
$fields='"deathPropImage": "Enemies/GoblinWizardDeathStaff",'+"`n            "+'"deathPropScale": '+$propScale.ToString('R',$culture)+','+"`n            "+'"deathPropOffsetX": '+$offsetX.ToString('R',$culture)+','+"`n            "+'"deathPropOffsetY": '+$offsetY.ToString('R',$culture)+','+"`n            "+'"deathPropRotation": '+$rotation.ToString('R',$culture)+','+"`n            "+'"deathPropAngles": [0, 0, 0, 5, 12, 24, 40, 60, 80, 90, 90, 90],'
$json=[regex]::Replace($json,'(?s)("name": "哥布林巫师",.*?"deathFrameRate": 8,).*?(\r?\n            "frames":)',('${1}'+"`n            "+$fields+'${2}'))
[IO.File]::WriteAllText($jsonPath,$json)
"Installed body-only death plus rigid staff. Pixel offsets=($offsetX,$offsetY), scale=$propScale, initial rotation=$rotation"
