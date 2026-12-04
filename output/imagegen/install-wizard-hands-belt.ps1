param([string]$DeathSource)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'prepare-goblin-wizard-death.ps1') -DeathSource $DeathSource
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
Add-Type -ReferencedAssemblies @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime') -Path (Join-Path $PSScriptRoot 'WizardPropCalibration.cs')
$path=Join-Path $root 'Assets/GameRes/Enemies/GoblinWizardDeath.png'
$bitmap=[Drawing.Bitmap]::new($path)
$meta=[IO.File]::ReadAllText($path+'.meta')
$culture=[Globalization.CultureInfo]::InvariantCulture
$firstPivot=[double][regex]::Match($meta,'pivot: \{x: ([^,]+), y:').Groups[1].Value
$firstFace=[WizardPropCalibration]::Face($bitmap,[Drawing.Rectangle]::new(0,0,960,960))
$start=$firstFace.X+$firstFace.Width*.5-$firstPivot*960
$headOffsets=@(0,0,-30,-58,-88,-133,-173,-198,-213,-213,-213,-213)
for($i=0;$i -lt 12;$i++){
 $face=[WizardPropCalibration]::Face($bitmap,[Drawing.Rectangle]::new(($i%4)*960,[int][Math]::Floor($i/4)*960,960,960))
 $pivot=(($face.X+$face.Width*.5)-($start+$headOffsets[$i]))/960
 $pattern='(?s)(      name: GoblinWizardDeath_'+$i.ToString('00')+'\r?\n.*?      pivot: )\{x: [^,]+, y: ([^}]+)\}'
 $meta=[regex]::Replace($meta,$pattern,('${1}{x: '+$pivot.ToString('R',$culture)+', y: ${2}}'))
}
$bitmap.Dispose()
[IO.File]::WriteAllText($path+'.meta',$meta)
'Registered the complete frames along one leftward head trajectory. Body and staff stay in the same sprite.'
