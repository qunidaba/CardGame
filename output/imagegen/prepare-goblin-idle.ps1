$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime') -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class GoblinTextureImport {
    // 将生成图的软透明通道规范为像素素材的二值透明；不重绘角色。
    public static int[] Prepare(string source, string destination) {
        using (var input = new Bitmap(source))
        using (var bitmap = new Bitmap(input.Width, input.Height, PixelFormat.Format32bppArgb)) {
            using (var g = Graphics.FromImage(bitmap)) {
                g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                g.DrawImageUnscaled(input, 0, 0);
            }
            var data = bitmap.LockBits(new Rectangle(0,0,bitmap.Width,bitmap.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            var bytes = new byte[data.Stride * bitmap.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            int left=512, top=512, right=0, bottom=0;
            for (int y=0; y<bitmap.Height; y++)
            for (int x=0; x<bitmap.Width; x++) {
                int p=y*data.Stride+x*4;
                bool solid=bytes[p+3]>=224;
                bytes[p+3]=(byte)(solid?255:0);
                if (!solid) { bytes[p]=bytes[p+1]=bytes[p+2]=0; continue; }
                int cx=x%512, cy=y%512;
                left=Math.Min(left,cx); top=Math.Min(top,cy);
                right=Math.Max(right,cx+1); bottom=Math.Max(bottom,cy+1);
            }
            Marshal.Copy(bytes,0,data.Scan0,bytes.Length);
            bitmap.UnlockBits(data);
            bitmap.Save(destination,ImageFormat.Png);
            return new int[]{Math.Max(0,left-8),Math.Max(0,top-8),Math.Min(512,right+8),Math.Min(512,bottom+8)};
        }
    }
}
'@

$workspace = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$sourceRoot = 'C:/Users/Op/.codex/generated_images/01a1d412-7274-7f41-a9b4-d7154bcc4c51'
$specs = @(
    @{id=1; key='goblin'; source='exec-8dbf2da8-c14e-475d-8155-ca4d0dd40134.png'},
    @{id=3; key='goblin-berserker'; source='exec-08e78cb5-cf60-4eca-9d48-235f280679a1.png'},
    @{id=16; key='goblin-shaman'; source='exec-fa811765-88dc-488f-8b05-a8f4d487386e.png'}
)
$backupRoot = Join-Path $PSScriptRoot 'goblin-remake-before'
[void][IO.Directory]::CreateDirectory($backupRoot)
$template = [IO.File]::ReadAllText((Join-Path $workspace 'Assets/GameRes/Enemies/17.png.meta'))
foreach ($spec in $specs) {
    $asset = Join-Path $workspace "Assets/GameRes/Enemies/$($spec.id).png"
    $meta = $asset + '.meta'
    foreach ($file in @($asset,$meta)) {
        $backup = Join-Path $backupRoot ([IO.Path]::GetFileName($file))
        if (-not (Test-Path -LiteralPath $backup)) { Copy-Item -LiteralPath $file -Destination $backup }
    }
    $original = [IO.File]::ReadAllText((Join-Path $backupRoot "$($spec.id).png.meta"))
    $guid = [regex]::Match($original,'(?m)^guid: (\w+)').Groups[1].Value
    $ids = @([regex]::Matches($original,'(?m)^      internalID: (-?\d+)') | ForEach-Object { $_.Groups[1].Value })
    $raw = Join-Path $PSScriptRoot "$($spec.key)-idle-source.png"
    Copy-Item -LiteralPath (Join-Path $sourceRoot $spec.source) -Destination $raw
    $box = [GoblinTextureImport]::Prepare($raw,$asset)
    $width=$box[2]-$box[0]; $height=$box[3]-$box[1]
    $slices=''; $table=''
    for ($i=0;$i -lt 6;$i++) {
        $name="$($spec.id)_$i"
        $fileId=if($i -lt $ids.Count){$ids[$i]}else{[string]($spec.id*100000+$i)}
        $x=($i%3)*512+$box[0]
        $y=1024-([Math]::Floor($i/3)*512+$box[1]+$height)
        $spriteId=[guid]::NewGuid().ToString('N')
        $slices += @"
    - serializedVersion: 2
      name: $name
      rect:
        serializedVersion: 2
        x: $x
        y: $y
        width: $width
        height: $height
      alignment: 0
      pivot: {x: 0.5, y: 0.5}
      border: {x: 0, y: 0, z: 0, w: 0}
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: $spriteId
      internalID: $fileId
      vertices: []
      indices:
      edges: []
      weights: []

"@
        $table += "      ${name}: $fileId`n"
    }
    $updated = [regex]::Replace($template,'(?m)^guid: \w+',"guid: $guid")
    $sliceStart=$updated.IndexOf('    sprites:')
    $sliceEnd=$sliceStart+[regex]::Match($updated.Substring($sliceStart),'(?m)^    outline: \[\]').Index
    $updated=$updated.Substring(0,$sliceStart)+"    sprites:`n"+$slices+$updated.Substring($sliceEnd)
    $updated=[regex]::Replace($updated,'(?ms)^    nameFileIdTable:.*?(?=^  spritePackingTag:)',"    nameFileIdTable:`n$table")
    [IO.File]::WriteAllText($meta,$updated)
    $spec.slice=@{x=$box[0];yFromTop=$box[1];width=$width;height=$height}
    $spec.asset=$asset
    Write-Output "$($spec.key): 6 frames, shared crop $width x $height, original texture GUID retained"
}
$specs | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $PSScriptRoot 'goblin-idle-import.json') -Encoding utf8
