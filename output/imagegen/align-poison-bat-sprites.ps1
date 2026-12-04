$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$culture=[Globalization.CultureInfo]::InvariantCulture
function ReadFangs($path,$columns,$count,$cell){
 $b=[Drawing.Bitmap]::new($path);$result=@()
 try {for($i=0;$i -lt $count;$i++){
  $ox=($i%$columns)*$cell;$oy=[int][Math]::Floor($i/$columns)*$cell;$sx=0.0;$sy=0.0;$n=0
  for($y=[int]($cell*.35);$y -lt [int]($cell*.97);$y++){for($x=[int]($cell*.28);$x -lt [int]($cell*.72);$x++){
   $c=$b.GetPixel($ox+$x,$oy+$y)
   if($c.A -ge 224 -and $c.R -gt 180 -and $c.G -gt 175 -and $c.B -gt 145){$sx+=$x;$sy+=$y;$n++}
  }}
  if($n -lt 30){throw "Missing face marker in frame $i"}
  $result+=,[double[]]@(($sx/$n),($sy/$n))
 }}finally{$b.Dispose()};return ,$result
}
$idlePath=Join-Path $root 'Assets/GameRes/Enemies/7.png'
$deathPath=Join-Path $root 'Assets/GameRes/Enemies/PoisonBatDeath.png'
$idle=ReadFangs $idlePath 3 6 512;$death=ReadFangs $deathPath 4 12 640
$idleMeta=[IO.File]::ReadAllText($idlePath+'.meta');$deathMeta=[IO.File]::ReadAllText($deathPath+'.meta')
# Shift the transparent sampling rectangles, not the artwork. UI.Image ignores a
# sprite's pivot during ordinary idle playback; pivot-only edits cannot fix it.
$hover=@(0,-10,-10,0,10,10)
for($i=0;$i -lt 6;$i++){
 $x=($i%3)*512+[int][Math]::Round($idle[$i][0]-$idle[0][0])
 $y=(1-[int][Math]::Floor($i/3))*512+[int][Math]::Round($idle[0][1]+$hover[$i]-$idle[$i][1])
 if($x -lt 0 -or $y -lt 0 -or $x+512 -gt 1536 -or $y+512 -gt 1024){throw "Crop outside atlas: $i"}
 $pattern='(?s)(      name: 7_'+$i+'\r?\n      rect:\r?\n        serializedVersion: 2\r?\n)        x: \d+\r?\n        y: \d+'
 $idleMeta=[regex]::Replace($idleMeta,$pattern,('${1}        x: '+$x+"`n        y: "+$y))
}
# Keep the face horizontally fixed while preserving recoil and a continuous fall.
# After impact the body stays on the same ground level through the final twitch.
$fall=@(0,-20,-15,15,40,80,125,142,142,142,142,142)
$idleFaceX=$idle[0][0]-256;$idleFaceY=256-$idle[0][1]
for($i=0;$i -lt 12;$i++){
 $px=(($death[$i][0]-$idleFaceX)/640).ToString('R',$culture)
 $py=((640-$death[$i][1]-$idleFaceY+$fall[$i])/640).ToString('R',$culture)
 $pattern='(?s)(      name: PoisonBatDeath_'+$i.ToString('00')+'\r?\n.*?      pivot: )\{x: [^,]+, y: [^}]+\}'
 $deathMeta=[regex]::Replace($deathMeta,$pattern,('${1}{x: '+$px+', y: '+$py+'}'))
}
[IO.File]::WriteAllText($idlePath+'.meta',$idleMeta)
[IO.File]::WriteAllText($deathPath+'.meta',$deathMeta)
'Aligned bat idle sampling rectangles and death face pivots; PNGs unchanged.'
