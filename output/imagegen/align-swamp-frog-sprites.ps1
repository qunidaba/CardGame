$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$culture=[Globalization.CultureInfo]::InvariantCulture
function ReadAnchors($path,$cols,$count,$cell){
 $b=[Drawing.Bitmap]::new($path);$rows=@()
 try{for($i=0;$i -lt $count;$i++){
  $ox=($i%$cols)*$cell;$oy=[int][Math]::Floor($i/$cols)*$cell
  $l=$cell;$r=-1;$bottom=-1;$el=$cell;$er=-1
  for($y=0;$y -lt $cell;$y++){for($x=0;$x -lt $cell;$x++){
   $c=$b.GetPixel($ox+$x,$oy+$y);if($c.A -lt 224){continue}
   $l=[Math]::Min($l,$x);$r=[Math]::Max($r,$x);$bottom=[Math]::Max($bottom,$y)
   if($y -lt $cell*.48 -and $c.R -gt 210 -and $c.G -gt 140 -and $c.B -lt 100){$el=[Math]::Min($el,$x);$er=[Math]::Max($er,$x)}
  }}
  $fl=$cell;$fr=-1
  for($y=$bottom-24;$y -le $bottom;$y++){for($x=[int]($cell*.08);$x -lt [int]($cell*.38);$x++){
   if($b.GetPixel($ox+$x,$oy+$y).A -ge 224){$fl=[Math]::Min($fl,$x);$fr=[Math]::Max($fr,$x)}
  }}
  $rl=$cell;$rr=-1
  for($y=$bottom-24;$y -le $bottom;$y++){for($x=[int]($cell*.39);$x -lt [int]($cell*.684);$x++){
   if($b.GetPixel($ox+$x,$oy+$y).A -ge 224){$rl=[Math]::Min($rl,$x);$rr=[Math]::Max($rr,$x)}
  }}
  $rows+=[pscustomobject]@{center=($l+$r)*.5;bottom=$bottom;eye=($el+$er)*.5;foot=($fl+$fr)*.5;rightFoot=($rl+$rr)*.5}
 }}finally{$b.Dispose()};return ,$rows
}
$idlePath=Join-Path $root 'Assets/GameRes/Enemies/10.png';$deathPath=Join-Path $root 'Assets/GameRes/Enemies/SwampFrogDeath.png'
$a=ReadAnchors $idlePath 3 6 512;$b=ReadAnchors $deathPath 4 12 640
$idle=[IO.File]::ReadAllText($idlePath+'.meta');$death=[IO.File]::ReadAllText($deathPath+'.meta')
# Sampling rectangles fix UI.Image idle alignment without editing the raster.
# Every frame MUST sample the same size: variable sampling sizes visibly scale
# the entire frog in UI.Image. Register the body center and floor by translation.
$firstShift=16
for($i=0;$i -lt 6;$i++){
 $size=480
 $x=($i%3)*512+16+[int][Math]::Round($a[$i].center-$a[0].center)
 $y=(1-[int][Math]::Floor($i/3))*512+16+$a[0].bottom-$a[$i].bottom
 $y=[Math]::Min($y,1024-$size)
 if($x -lt 0 -or $x+$size -gt 1536 -or $y -lt 0 -or $y+$size -gt 1024){throw "Invalid crop $i"}
 $p='(?s)(      name: 10_'+$i+'\r?\n      rect:\r?\n        serializedVersion: 2\r?\n)        x: \d+\r?\n        y: \d+\r?\n        width: \d+\r?\n        height: \d+'
 $idle=[regex]::Replace($idle,$p,('${1}        x: '+$x+"`n        y: "+$y+"`n        width: "+$size+"`n        height: "+$size))
}
$baseX=($b[0].center-($a[0].center-$firstShift-240))/640
for($i=0;$i -lt 12;$i++){
 $px=$baseX
 if($i -ge 8){$px+=($b[$i].center-$b[8].center)/640}
 $py=(640-$b[$i].bottom-(256-$a[0].bottom))/640
 $p='(?s)(      name: SwampFrogDeath_'+$i.ToString('00')+'\r?\n.*?      pivot: )\{x: [^,]+, y: [^}]+\}'
 $death=[regex]::Replace($death,$p,('${1}{x: '+$px.ToString('R',$culture)+', y: '+$py.ToString('R',$culture)+'}'))
}
[IO.File]::WriteAllText($idlePath+'.meta',$idle);[IO.File]::WriteAllText($deathPath+'.meta',$death)
'SWAMP_FROG_ALIGNMENT_PASS: six identical 480px sampling sizes, body center and floor registered by translation only.'
