param([string]$IdleSource,[string]$DeathSource,[int]$Width=350,[int]$Height=400)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime') -Path (Join-Path $PSScriptRoot 'AngrySkullAtlas.cs')
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$folder=Join-Path $root 'Assets/GameRes/Enemies'
[AngrySkullAtlas]::Build($IdleSource,$DeathSource,$folder,$PSScriptRoot)
$template=[IO.File]::ReadAllText((Join-Path $folder 'DemanderDeath.png.meta'))
foreach($entry in @(@('13.png','AngrySkullIdle',3,2),@('AngrySkullDeath.png','AngrySkullDeath',4,3))){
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
$m=[regex]::Match($json,'(?s)\{\s*"id": 13,.*?(?=\{\s*"id": 14,)')
if(-not $m.Success){throw 'Enemy13 not found'}
$block=$m.Value.Replace('"deathImage": null','"deathImage": "Enemies/AngrySkullDeath"').Replace('"image": null','"image": "Enemies/13"').Replace('"frameRate": 0','"frameRate": 6')
$json=$json.Substring(0,$m.Index)+$block+$json.Substring($m.Index+$m.Length)
[IO.File]::WriteAllText($config,$json)
'Installed AngrySkull: 6 idle frames at6fps, 12 death frames at8fps; 640px full cells, fixed ground/origin, exact idle-to-death first frame.'

