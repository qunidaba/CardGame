param([string]$Source)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$src=[Drawing.Bitmap]::new($Source)
if($src.Width -ne 1448 -or $src.Height -ne 1086){throw 'Unexpected source dimensions'}
$cell=442;$padding=40
$dst=[Drawing.Bitmap]::new(($cell*4),($cell*3),[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($dst)
$g.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy
# Frame seven extends left of the nominal x=724 separator. Use the actual
# transparent gap at x=680 so its bit stays attached to its own frame.
for($i=0;$i -lt 12;$i++){
 $col=$i%4;$row=[int][Math]::Floor($i/4)
 $left=$col*362;$right=$left+362
 if($i -eq 5){$right=680}
 if($i -eq 6){$left=680}
 # This revision's airborne eighth key extends left of x=1086.
 if($i -eq 6){$right=1054}
 if($i -eq 7){$left=1054}
 $targetX=$col*$cell+$padding+$left-$col*362
 $targetY=$row*$cell+$padding
 $g.DrawImage($src,[Drawing.Rectangle]::new($targetX,$targetY,($right-$left),362),[Drawing.Rectangle]::new($left,($row*362),($right-$left),362),[Drawing.GraphicsUnit]::Pixel)
}
$g.Dispose();$src.Dispose()
$out=Join-Path $PSScriptRoot 'locksmith-ghost-death-padded.png'
$dst.Save($out,[Drawing.Imaging.ImageFormat]::Png);$dst.Dispose()
& (Join-Path $PSScriptRoot 'prepare-locksmith-ghost-death.ps1') -DeathSource $out
