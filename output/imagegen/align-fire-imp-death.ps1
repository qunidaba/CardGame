$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$pngPath=Join-Path $root 'Assets/GameRes/Enemies/FireImpDeath.png'
$metaPath=$pngPath+'.meta'
Add-Type -ReferencedAssemblies @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime') -TypeDefinition @'
using System;
using System.Drawing;
public static class FireImpGroundAlignment {
 public static double[][] Read(string path) {
  using(var image=new Bitmap(path)) {
   var result=new double[12][];
   for(int i=0;i<12;i++) {
    int ox=i%4*640,oy=i/4*640,bottom=-1;
    for(int y=639;y>=0 && bottom<0;y--)for(int x=0;x<640;x++)if(image.GetPixel(ox+x,oy+y).A>=224){bottom=y;break;}
    if(bottom<0)throw new Exception("Empty frame "+i);
    int left=640,right=-1;
    for(int y=Math.Max(0,bottom-7);y<=bottom;y++)for(int x=0;x<640;x++)if(image.GetPixel(ox+x,oy+y).A>=224){left=Math.Min(left,x);right=Math.Max(right,x);}
    result[i]=new double[]{(left+right)*.5,bottom};
   }
   return result;
  }
 }
}
'@
$rows=[FireImpGroundAlignment]::Read($pngPath)
$meta=[IO.File]::ReadAllText($metaPath)
$first=[regex]::Match($meta,'      pivot: \{x: ([^,]+), y: ([^}]+)\}')
$culture=[Globalization.CultureInfo]::InvariantCulture
$px=[double]::Parse($first.Groups[1].Value,$culture);$py=[double]::Parse($first.Groups[2].Value,$culture)
$script:alignmentIndex=0
$meta=[regex]::Replace($meta,'      pivot: \{x: [^,]+, y: [^}]+\}',[Text.RegularExpressions.MatchEvaluator]{param($m)
 $i=$script:alignmentIndex;$script:alignmentIndex++
 if($i -ge 12){return $m.Value}
 $x=($px+($rows[$i][0]-$rows[0][0])/640).ToString($culture)
 $y=($py+($rows[0][1]-$rows[$i][1])/640).ToString($culture)
 return "      pivot: {x: $x, y: $y}"
})
[IO.File]::WriteAllText($metaPath,$meta)
'Calibrated twelve sprite pivots against their opaque ground footprint; raster image untouched.'
