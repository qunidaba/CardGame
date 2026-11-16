$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = 'C:/Users/Op/My project'
$source = 'C:/Users/Op/.codex/generated_images/01a1d400-c8f4-7683-83b9-f15d4efc444a/exec-72ee587b-29d9-4722-a7d9-96a6943e2052.png'
$asset = "$root/Assets/GameRes/Enemies/6.png"
if (!(Test-Path "$root/output/imagegen/locksmith-wraith-before-six-frame.png")) { Copy-Item -LiteralPath $asset -Destination "$root/output/imagegen/locksmith-wraith-before-six-frame.png" }
$im = [Drawing.Bitmap]::FromFile($source)
$sheet = [Drawing.Bitmap]::new(2340,568)
$g = [Drawing.Graphics]::FromImage($sheet)
$g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
$g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
$bounds = @()
for ($i=0; $i -lt 6; $i++) {
  $col=$i%3; $row=[math]::Floor($i/3)
  $x0=[int][math]::Round($col*$im.Width/3); $x1=[int][math]::Round(($col+1)*$im.Width/3)
  $y0=[int]($row*$im.Height/2); $y1=[int](($row+1)*$im.Height/2)
  $left=$x1; $right=$x0; $top=$y1; $bottom=$y0
  for($y=$y0;$y -lt $y1;$y++){for($x=$x0;$x -lt $x1;$x++){if($im.GetPixel($x,$y).A -gt 16){$left=[math]::Min($left,$x);$right=[math]::Max($right,$x);$top=[math]::Min($top,$y);$bottom=[math]::Max($bottom,$y)}}}
  $bounds += ,@($left,$top,($right-$left+1),($bottom-$top+1))
}
# One common scale preserves proportions; align the stable key edge and top.
$scale=500.0/(($bounds | ForEach-Object {$_[3]} | Measure-Object -Maximum).Maximum)
$bob=@(0,-3,-3,0,3,3)
for($i=0;$i -lt 6;$i++){
  $b=$bounds[$i]; $w=[int][math]::Round($b[2]*$scale);$h=[int][math]::Round($b[3]*$scale)
  $dst=[Drawing.Rectangle]::new($i*390+20,30+$bob[$i],$w,$h)
  $src=[Drawing.Rectangle]::new($b[0],$b[1],$b[2],$b[3])
  $g.DrawImage($im,$dst,$src,[Drawing.GraphicsUnit]::Pixel)
}
$g.Dispose();$im.Dispose();$sheet.Save($asset,[Drawing.Imaging.ImageFormat]::Png);$sheet.Dispose()
$metaPath="$asset.meta"; $meta=Get-Content -Raw $metaPath
$ids=@('-6782302341368541446','-880257771379440607','-2528083772896966970','-1368239171755281494','642600000000000004','642600000000000005')
$table='';$sprites='';$names=''
for($i=0;$i -lt 6;$i++){
 $table+="  - first:`n      213: $($ids[$i])`n    second: 6_$i`n"
 $names+="      6_${i}: $($ids[$i])`n"
 $sid=[guid]::NewGuid().ToString('N')
 $sprites+="    - serializedVersion: 2`n      name: 6_$i`n      rect:`n        serializedVersion: 2`n        x: $($i*390)`n        y: 0`n        width: 390`n        height: 568`n      alignment: 0`n      pivot: {x: 0.5, y: 0.5}`n      border: {x: 0, y: 0, z: 0, w: 0}`n      outline: []`n      physicsShape: []`n      tessellationDetail: 0`n      bones: []`n      spriteID: $sid`n      internalID: $($ids[$i])`n      vertices: []`n      indices: `n      edges: []`n      weights: []`n"
}
$meta=[regex]::Replace($meta,'(?s)  internalIDToNameTable:.*?  externalObjects:',"  internalIDToNameTable:`n${table}  externalObjects:")
$meta=[regex]::Replace($meta,'(?s)    sprites:.*?    outline: \[\]\r?\n    physicsShape:',"    sprites:`n${sprites}    outline: []`n    physicsShape:")
$meta=[regex]::Replace($meta,'(?s)    nameFileIdTable:.*?  spritePackingTag:',"    nameFileIdTable:`n${names}  spritePackingTag:")
[IO.File]::WriteAllText($metaPath,$meta)
$configPath="$root/Assets/GameRes/Config/enemies.json"
$config=Get-Content -Raw $configPath
$config=[regex]::Replace($config,'("id": 6,.*?"frameRate": )4', '${1}6', [Text.RegularExpressions.RegexOptions]::Singleline)
[IO.File]::WriteAllText($configPath,$config)
Write-Output "Installed six 390x568 frames at 6 fps. Source $($bounds | ConvertTo-Json -Compress)"
