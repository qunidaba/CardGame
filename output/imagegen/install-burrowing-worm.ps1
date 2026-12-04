param([string]$IdleSource,[string]$DeathSource,[string]$BurrowSource,[string]$EmergeSource)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime') -Path (Join-Path $PSScriptRoot 'BurrowingWormAtlas.cs')
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$folder=Join-Path $root 'Assets/GameRes/Enemies'
[BurrowingWormAtlas]::Build($IdleSource,$DeathSource,$BurrowSource,$EmergeSource,$folder,$PSScriptRoot)
$template=[IO.File]::ReadAllText((Join-Path $folder 'DemanderDeath.png.meta'))
foreach($entry in @(@('14.png','BurrowingWormIdle',3,2),@('BurrowingWormDeath.png','BurrowingWormDeath',4,3),@('14_burrow.png','BurrowingWormBurrow',4,2),@('14_emerge.png','BurrowingWormEmerge',4,2))){
 $metaPath=Join-Path $folder ($entry[0]+'.meta');$old=if(Test-Path $metaPath){[IO.File]::ReadAllText($metaPath)}else{''}
 $guid=if($old){[regex]::Match($old,'guid: ([a-f0-9]+)').Groups[1].Value}else{[Guid]::NewGuid().ToString('N')}
 $ids=[regex]::Matches($old,'(?m)^      internalID: (-?\d+)')
 $header=$template.Substring(0,$template.IndexOf('  spriteSheet:'))
 $header=[regex]::Replace($header,'guid: [a-f0-9]+',"guid: $guid")
 $sheet="  spriteSheet:`n    serializedVersion: 2`n    sprites:`n";$table="    nameFileIdTable:`n"
 for($i=0;$i -lt $entry[2]*$entry[3];$i++){
  $name=$entry[1]+'_'+$i.ToString('00');$id=if($i -lt $ids.Count){$ids[$i].Groups[1].Value}else{(500000+$i).ToString()}
  $x=($i%$entry[2])*640;$y=($entry[3]-1-[Math]::Floor($i/$entry[2]))*640
  $sheet+="    - serializedVersion: 2`n      name: $name`n      rect:`n        serializedVersion: 2`n        x: $x`n        y: $y`n        width: 640`n        height: 640`n      alignment: 9`n      pivot: {x: 0.5, y: 0.5}`n      border: {x: 0, y: 0, z: 0, w: 0}`n      outline: []`n      physicsShape: []`n      bones: []`n      spriteID: $([Guid]::NewGuid().ToString('N'))`n      internalID: $id`n      vertices: []`n      indices: `n      edges: []`n      weights: []`n"
  $table+="      ${name}: $id`n"
 }
 [IO.File]::WriteAllText($metaPath,$header+$sheet+"    outline: []`n    physicsShape: []`n    bones: []`n    spriteID: $([Guid]::NewGuid().ToString('N'))`n    internalID: 0`n    vertices: []`n    indices: `n    edges: []`n    weights: []`n    secondaryTextures: []`n"+$table+"  spritePackingTag: `n  userData: `n  assetBundleName: `n  assetBundleVariant: `n")
}
$config=Join-Path $root 'Assets/GameRes/Config/enemies.json';$json=[IO.File]::ReadAllText($config)
$m=[regex]::Match($json,'(?s)\{\s*"id": 14,.*?(?=\{\s*"id": 15,)')
if(-not $m.Success){throw 'Enemy14 not found'}
$block=$m.Value.Replace('"deathImage": null','"deathImage": "Enemies/BurrowingWormDeath"').Replace('"image": null','"image": "Enemies/14"').Replace('"frameRate": 0','"frameRate": 8').Replace('"burrowImage": "14_burrow"','"burrowImage": "Enemies/14_burrow"').Replace('"emergeImage": "14_emerge"','"emergeImage": "Enemies/14_emerge"')
$json=$json.Substring(0,$m.Index)+$block+$json.Substring($m.Index+$m.Length)
[IO.File]::WriteAllText($config,$json)
'Installed 6 idle, 12 death, 8 burrow and 8 emerge frames with shared 640px cells, fixed origins and exact transition boundaries.'
