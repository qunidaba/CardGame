using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
public static class HolyHammerGuardIdleSix {
 static Rectangle Bounds(Bitmap b){int l=b.Width,r=-1,t=b.Height,d=-1;for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).A>=224){l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);d=Math.Max(d,y);}if(r<l)throw new Exception("Empty guard");return Rectangle.FromLTRB(l,t,r+1,d+1);}
 static Bitmap Cell(Bitmap source,int i){int w=source.Width/3,h=source.Height/2;var b=new Bitmap(w,h,PixelFormat.Format32bppArgb);for(int y=0;y<h;y++)for(int x=0;x<w;x++){var c=source.GetPixel(i%3*w+x,i/3*h+y);if(c.A>=224)b.SetPixel(x,y,Color.FromArgb(255,c.R,c.G,c.B));}return b;}
 public static void Build(string generatedPath,string idlePath,string previewFolder){
  string meta=File.ReadAllText(idlePath+".meta");var matches=Regex.Matches(meta,@"(?s)      name: 5_(\d+)\r?\n.*?        x: (\d+).*?        y: (\d+).*?        width: (\d+).*?        height: (\d+)");
  if(matches.Count!=4)throw new Exception("Expected existing four-frame idle");
  var originals=new Bitmap[4];using(var original=new Bitmap(idlePath))for(int i=0;i<4;i++){var m=matches[i];var r=new Rectangle(int.Parse(m.Groups[2].Value),original.Height-int.Parse(m.Groups[3].Value)-int.Parse(m.Groups[5].Value),int.Parse(m.Groups[4].Value),int.Parse(m.Groups[5].Value));originals[i]=original.Clone(r,PixelFormat.Format32bppArgb);}
  int width=originals[0].Width,height=originals[0].Height;var reference=Bounds(originals[0]);var frames=new Bitmap[6];
  frames[0]=(Bitmap)originals[0].Clone();frames[2]=(Bitmap)originals[1].Clone();frames[4]=(Bitmap)originals[2].Clone();frames[5]=(Bitmap)originals[3].Clone();
  using(var generated=new Bitmap(generatedPath))using(var neutral=Cell(generated,0)){
   var first=Bounds(neutral);double sx=(double)reference.Width/first.Width,sy=(double)reference.Height/first.Height;
   foreach(int index in new[]{1,3})using(var source=Cell(generated,index)){
    var b=Bounds(source);frames[index]=new Bitmap(width,height,PixelFormat.Format32bppArgb);
    using(var g=Graphics.FromImage(frames[index])){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
     g.DrawImage(source,new Rectangle((int)Math.Round(reference.Left+reference.Width*.5-(b.Left+b.Width*.5)*sx),(int)Math.Round(reference.Bottom-b.Bottom*sy),(int)Math.Round(source.Width*sx),(int)Math.Round(source.Height*sy)),new Rectangle(0,0,source.Width,source.Height),GraphicsUnit.Pixel);
    }
   }
  }
  using(var atlas=new Bitmap(width*6,height,PixelFormat.Format32bppArgb)){
   using(var g=Graphics.FromImage(atlas)){g.CompositingMode=CompositingMode.SourceCopy;for(int i=0;i<6;i++)g.DrawImageUnscaled(frames[i],i*width,0);}
   int[] preserved={0,2,4,5};
   // Copy original RGBA directly; Graphics compositing rounds translucent
   // outline colours even with SourceCopy.
   for(int i=0;i<4;i++)for(int y=0;y<height;y++)for(int x=0;x<width;x++)atlas.SetPixel(preserved[i]*width+x,y,originals[i].GetPixel(x,y));
   for(int i=0;i<4;i++)for(int y=0;y<height;y++)for(int x=0;x<width;x++)if(atlas.GetPixel(preserved[i]*width+x,y).ToArgb()!=originals[i].GetPixel(x,y).ToArgb())throw new Exception("Original idle pixels changed");
   atlas.Save(idlePath,ImageFormat.Png);
  }
  frames[1].Save(Path.Combine(previewFolder,"holy-hammer-guard-idle-transition-a.png"));frames[3].Save(Path.Combine(previewFolder,"holy-hammer-guard-idle-transition-b.png"));
  for(int i=0;i<4;i++)originals[i].Save(Path.Combine(previewFolder,"holy-hammer-guard-idle-original-"+i+".png"));
  foreach(var f in frames)f.Dispose();foreach(var f in originals)f.Dispose();
 }
 public static void AlignTransitions(string generatedPath,string idlePath,string previewFolder){
  Bitmap[] frames=new Bitmap[6];using(var packed=new Bitmap(idlePath)){for(int i=0;i<6;i++)frames[i]=packed.Clone(new Rectangle(i*364,0,364,526),PixelFormat.Format32bppArgb);}
  var reference=Bounds(frames[0]);using(var generated=new Bitmap(generatedPath))using(var neutral=Cell(generated,0)){
   var first=Bounds(neutral);double sx=(double)reference.Width/first.Width,sy=(double)reference.Height/first.Height;
   foreach(int i in new[]{1,3})using(var source=Cell(generated,i)){
    var b=Bounds(source);frames[i].Dispose();frames[i]=new Bitmap(364,526,PixelFormat.Format32bppArgb);
    using(var g=Graphics.FromImage(frames[i])){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
     g.DrawImage(source,new Rectangle((int)Math.Round(reference.Left+reference.Width*.5-(b.Left+b.Width*.5)*sx),(int)Math.Round(reference.Bottom-b.Bottom*sy),(int)Math.Round(source.Width*sx),(int)Math.Round(source.Height*sy)),new Rectangle(0,0,source.Width,source.Height),GraphicsUnit.Pixel);
    }
   }
  }
  using(var atlas=new Bitmap(364*6,526,PixelFormat.Format32bppArgb)){
   for(int i=0;i<6;i++)for(int y=0;y<526;y++)for(int x=0;x<364;x++)atlas.SetPixel(i*364+x,y,frames[i].GetPixel(x,y));
   atlas.Save(idlePath,ImageFormat.Png);
  }
  frames[1].Save(Path.Combine(previewFolder,"holy-hammer-guard-idle-transition-a.png"));frames[3].Save(Path.Combine(previewFolder,"holy-hammer-guard-idle-transition-b.png"));
  foreach(var frame in frames)frame.Dispose();
 }
}
