param([string]$Source)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'));$idlePath=Join-Path $root 'Assets/GameRes/Enemies/5.png'
$old=[IO.File]::ReadAllText($idlePath+'.meta')
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime','System.Linq','System.Text.RegularExpressions') -Path (Join-Path $PSScriptRoot 'HolyHammerGuardIdleSix.cs')
[HolyHammerGuardIdleSix]::Build($Source,$idlePath,$PSScriptRoot)
$sourceIds=[regex]::Matches($old,'(?s)      name: 5_\d+.*?      spriteID: ([a-f0-9]+).*?      internalID: (-?\d+)')
$header=$old.Substring(0,$old.IndexOf('  spriteSheet:'))
$header=[regex]::Replace($header,'(?s)  internalIDToNameTable:.*?(?=  externalObjects:)','  internalIDToNameTable: []'+"`n")
$header=[regex]::Replace($header,'maxTextureSize: \d+','maxTextureSize: 4096')
$sheet="  spriteSheet:`n    serializedVersion: 2`n    sprites:`n";$table="    nameFileIdTable:`n";$sourceMap=@(0,-1,1,-1,2,3)
for($i=0;$i -lt 6;$i++){
 $sourceIndex=$sourceMap[$i];$name="5_$i"
 $id=if($sourceIndex -ge 0){$sourceIds[$sourceIndex].Groups[2].Value}else{(550000+$i).ToString()}
 $spriteId=if($sourceIndex -ge 0){$sourceIds[$sourceIndex].Groups[1].Value}else{[Guid]::NewGuid().ToString('N')}
 $x=$i*364
 $sheet+="    - serializedVersion: 2`n      name: $name`n      rect:`n        serializedVersion: 2`n        x: $x`n        y: 0`n        width: 364`n        height: 526`n      alignment: 0`n      pivot: {x: 0.5, y: 0.5}`n      border: {x: 0, y: 0, z: 0, w: 0}`n      outline: []`n      physicsShape: []`n      bones: []`n      spriteID: $spriteId`n      internalID: $id`n      vertices: []`n      indices: `n      edges: []`n      weights: []`n"
 $table+="      ${name}: $id`n"
}
[IO.File]::WriteAllText($idlePath+'.meta',$header+$sheet+"    outline: []`n    physicsShape: []`n    bones: []`n    spriteID: $([Guid]::NewGuid().ToString('N'))`n    internalID: 0`n    vertices: []`n    indices: `n    edges: []`n    weights: []`n    secondaryTextures: []`n"+$table+"  spritePackingTag: `n  userData: `n  assetBundleName: `n  assetBundleVariant: `n")
$config=Join-Path $root 'Assets/GameRes/Config/enemies.json';$json=[IO.File]::ReadAllText($config)
$m=[regex]::Match($json,'(?s)\{\s*"id": 5,.*?(?=\{\s*"id": 6,)');if(-not $m.Success){throw 'Guard config not found'}
$block=$m.Value.Replace('"frameRate": 4','"frameRate": 6')
$temporary=$config+'.idle-six.tmp'
[IO.File]::WriteAllText($temporary,$json.Substring(0,$m.Index)+$block+$json.Substring($m.Index+$m.Length))
[IO.File]::Move($temporary,$config,$true)
'Installed six idle frames at6fps; original four crops preserved pixel-for-pixel in slots0,2,4,5.'
