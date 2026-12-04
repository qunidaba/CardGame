$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$culture=[Globalization.CultureInfo]::InvariantCulture
function ReadWorm($path,$cols,$count,$cell){
 $b=[Drawing.Bitmap]::new($path);$rows=@()
 try{for($i=0;$i -lt $count;$i++){
  $ox=($i%$cols)*$cell;$oy=[int][Math]::Floor($i/$cols)*$cell;$ml=$cell;$mr=-1;$bottom=-1
  for($y=0;$y -lt $cell;$y++){for($x=0;$x -lt $cell;$x++){
   $c=$b.GetPixel($ox+$x,$oy+$y);if($c.A -lt 224){continue}
   # Register the body floor; seepage growing underneath must not lift the worm.
   if(-not ($c.R -gt $c.G*1.5 -and $c.R -gt $c.B*1.2)){$bottom=[Math]::Max($bottom,$y)}
   if($x -lt $cell*.35 -and $c.R -gt 180 -and $c.G -gt 170 -and $c.B -gt 140){$ml=[Math]::Min($ml,$x);$mr=[Math]::Max($mr,$x)}
  }}
  if($mr -lt $ml){throw "Missing mouth marker $i"}
  $rows+=[pscustomobject]@{mouth=($ml+$mr)*.5;bottom=$bottom}
 }}finally{$b.Dispose()};return ,$rows
}
$idlePath=Join-Path $root 'Assets/GameRes/Enemies/11.png';$deathPath=Join-Path $root 'Assets/GameRes/Enemies/WeirdWormDeath.png'
$a=ReadWorm $idlePath 3 6 512;$b=ReadWorm $deathPath 4 12 640
$idle=[IO.File]::ReadAllText($idlePath+'.meta');$death=[IO.File]::ReadAllText($deathPath+'.meta')
for($i=0;$i -lt 6;$i++){
 $x=($i%3)*512+16+[int][Math]::Round($a[$i].mouth-$a[0].mouth)
 $y=(1-[int][Math]::Floor($i/3))*512+16+$a[0].bottom-$a[$i].bottom
 if($x -lt 0 -or $x+480 -gt 1536 -or $y -lt 0 -or $y+480 -gt 1024){throw "Invalid crop $i"}
 $p='(?s)(      name: 11_'+$i+'\r?\n      rect:\r?\n        serializedVersion: 2\r?\n)        x: \d+\r?\n        y: \d+\r?\n        width: \d+\r?\n        height: \d+'
 $idle=[regex]::Replace($idle,$p,('${1}        x: '+$x+"`n        y: "+$y+"`n        width: 480`n        height: 480"))
}
for($i=0;$i -lt 12;$i++){
 $px=(($b[$i].mouth-($a[0].mouth-256))/640).ToString('R',$culture)
 $py=((640-$b[$i].bottom-(256-$a[0].bottom))/640).ToString('R',$culture)
 $p='(?s)(      name: WeirdWormDeath_'+$i.ToString('00')+'\r?\n.*?      pivot: )\{x: [^,]+, y: [^}]+\}'
 $death=[regex]::Replace($death,$p,('${1}{x: '+$px+', y: '+$py+'}'))
}
[IO.File]::WriteAllText($idlePath+'.meta',$idle);[IO.File]::WriteAllText($deathPath+'.meta',$death)
'WEIRD_WORM_ALIGNMENT: constant 480px idle crops; mouth and ground registered without per-frame resizing.'
