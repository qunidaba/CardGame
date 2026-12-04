$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$culture=[Globalization.CultureInfo]::InvariantCulture
function ReadAnchors($path,$cols,$count,$cell){
 $b=[Drawing.Bitmap]::new($path);$rows=@()
 try{for($i=0;$i -lt $count;$i++){
  $ox=($i%$cols)*$cell;$oy=[int][Math]::Floor($i/$cols)*$cell
  $l=$cell;$r=-1;$bottom=-1;$hl=$cell;$hr=-1;$ht=$cell
  for($y=0;$y -lt $cell;$y++){for($x=0;$x -lt $cell;$x++){
   $c=$b.GetPixel($ox+$x,$oy+$y);if($c.A -lt 224){continue}
   $l=[Math]::Min($l,$x);$r=[Math]::Max($r,$x);$bottom=[Math]::Max($bottom,$y)
   if($y -lt $cell*.4 -and $c.R -gt 170 -and $c.G -gt 165 -and $c.B -gt 135){$hl=[Math]::Min($hl,$x);$hr=[Math]::Max($hr,$x);$ht=[Math]::Min($ht,$y)}
  }}
  $rows+=[pscustomobject]@{center=($l+$r)*.5;bottom=$bottom;hornX=($hl+$hr)*.5;hornTop=$ht}
 }}finally{$b.Dispose()};return ,$rows
}
$idlePath=Join-Path $root 'Assets/GameRes/Enemies/4.png';$deathPath=Join-Path $root 'Assets/GameRes/Enemies/CyclopsDeath.png'
$a=ReadAnchors $idlePath 3 6 512;$b=ReadAnchors $deathPath 4 12 640
$idle=[IO.File]::ReadAllText($idlePath+'.meta');$death=[IO.File]::ReadAllText($deathPath+'.meta')
$hover=@(0,-6,-6,0,6,6)
for($i=0;$i -lt 6;$i++){
 if($a[$i].hornTop -ge 512){throw "Missing crown marker $i"}
 $x=($i%3)*512+16+[int][Math]::Round($a[$i].hornX-$a[0].hornX)
 $y=(1-[int][Math]::Floor($i/3))*512+16+$a[0].hornTop-$a[$i].hornTop+$hover[$i]
 if($x -lt 0 -or $x+480 -gt 1536 -or $y -lt 0 -or $y+480 -gt 1024){throw "Invalid crop $i"}
 $p='(?s)(      name: 4_'+$i+'\r?\n      rect:\r?\n        serializedVersion: 2\r?\n)        x: \d+\r?\n        y: \d+\r?\n        width: \d+\r?\n        height: \d+'
 $idle=[regex]::Replace($idle,$p,('${1}        x: '+$x+"`n        y: "+$y+"`n        width: 480`n        height: 480"))
}
$first=[regex]::Match($death,'      pivot: \{x: ([^,]+), y: ([^}]+)\}')
$baseX=[double]::Parse($first.Groups[1].Value,$culture);$baseY=[double]::Parse($first.Groups[2].Value,$culture)
for($i=0;$i -lt 12;$i++){
 $px=$baseX;$py=$baseY
 if($i -ge 5){$py+=($b[5].bottom-$b[$i].bottom)/640}
 if($i -ge 8){$px+=($b[$i].center-$b[7].center)/640}
 $p='(?s)(      name: CyclopsDeath_'+$i.ToString('00')+'\r?\n.*?      pivot: )\{x: [^,]+, y: [^}]+\}'
 $death=[regex]::Replace($death,$p,('${1}{x: '+$px.ToString('R',$culture)+', y: '+$py.ToString('R',$culture)+'}'))
}
[IO.File]::WriteAllText($idlePath+'.meta',$idle);[IO.File]::WriteAllText($deathPath+'.meta',$death)
'CYCLOPS_ALIGNMENT: six fixed 480px crops; crown registered with 12px hover; fall preserved and grounded corpse stabilized.'
