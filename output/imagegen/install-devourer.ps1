param([string]$IdleSource,[string]$DeathSource,[int]$Width=350,[int]$Height=400)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime') -Path (Join-Path $PSScriptRoot 'BurrowingWormAtlas.cs')
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$folder=Join-Path $root 'Assets/GameRes/Enemies'
$idle=[BurrowingWormAtlas]::Prepare($IdleSource,3,2,0,$Width,$Height)
$size=[BurrowingWormAtlas]::Bounds($idle[0])
$death=[BurrowingWormAtlas]::Prepare($DeathSource,4,3,0,$size.Width,$size.Height)
$death[0].Dispose();$death[0]=$idle[0].Clone()
foreach($i in @(10,11)){$death[$i].Dispose();$death[$i]=$death[9].Clone()}
[BurrowingWormAtlas]::Save($idle,3,(Join-Path $folder '12.png'))
[BurrowingWormAtlas]::Save($death,4,(Join-Path $folder 'DevourerDeath.png'))
$idle[0].Save((Join-Path $PSScriptRoot 'devourer-idle-preview.png'))
$death[6].Save((Join-Path $PSScriptRoot 'devourer-jaw-collapse-preview.png'))
$death[11].Save((Join-Path $PSScriptRoot 'devourer-death-preview.png'))
foreach($set in @($idle,$death)){foreach($frame in $set){$frame.Dispose()}}
$template=[IO.File]::ReadAllText((Join-Path $folder 'DemanderDeath.png.meta'))
foreach($entry in @(@('12.png','DevourerIdle',3,2),@('DevourerDeath.png','DevourerDeath',4,3))){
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
$m=[regex]::Match($json,'(?s)\{\s*"id": 12,.*?(?=\{\s*"id": 13,)')
if(-not $m.Success){throw 'Enemy12 not found'}
$block=$m.Value.Replace('"deathImage": null','"deathImage": "Enemies/DevourerDeath"').Replace('"image": null','"image": "Enemies/12"').Replace('"frameRate": 0','"frameRate": 6')
$json=$json.Substring(0,$m.Index)+$block+$json.Substring($m.Index+$m.Length)
[IO.File]::WriteAllText($config,$json)
'Installed Devourer: 6 idle frames at6fps, 12 death frames at8fps; 640px full cells, fixed ground/origin, exact idle-to-death first frame.'
