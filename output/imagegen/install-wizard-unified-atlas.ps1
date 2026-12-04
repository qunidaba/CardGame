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
$path=Join-Path $root 'Assets/GameRes/Enemies/GoblinWizardDeath.png'
$old=[IO.File]::ReadAllText($path+'.meta')
Copy-Item -LiteralPath $DeathSource -Destination $path
Meta ($path+'.meta') 'GoblinWizardDeath' 4 3 960 0.5 0.5 $old 'GoblinWizardDeath'
$jsonPath=Join-Path $root 'Assets/GameRes/Config/enemies.json'
Copy-Item -LiteralPath $jsonPath -Destination (Join-Path $PSScriptRoot 'wizard-unified-calibration.json')
$json=[IO.File]::ReadAllText($jsonPath)
$json=[regex]::Replace($json,'(?s)("name": "哥布林巫师",.*?"deathFrameRate": 8,).*?(\r?\n            "frames":)','${1}${2}')
[IO.File]::WriteAllText($jsonPath,$json)
$archive=Join-Path $PSScriptRoot 'wizard-assembly-sources'
[IO.Directory]::CreateDirectory($archive)|Out-Null
foreach($name in @('GoblinWizardDeathStaff.png','GoblinWizardDeathStaff.png.meta')){
 $from=Join-Path $root ('Assets/GameRes/Enemies/'+$name)
 if(Test-Path -LiteralPath $from){Move-Item -LiteralPath $from -Destination (Join-Path $archive $name) -Force}
}
'Installed one combined 12-frame sprite sheet. Independent runtime staff asset/config removed.'