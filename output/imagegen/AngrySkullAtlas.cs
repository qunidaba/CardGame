using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
public static class AngrySkullAtlas {
 public static bool IsBone(Color c){return c.A>=224&&c.R>60&&c.R<240&&c.G>50&&c.B>50&&c.B>=c.G*.6&&c.R>=c.G*.9&&c.R<c.G*1.6;}
 public static Rectangle Bone(Bitmap b){
  int l=b.Width,t=b.Height,r=-1,d=-1;
  for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)if(IsBone(b.GetPixel(x,y))){l=Math.Min(l,x);t=Math.Min(t,y);r=Math.Max(r,x);d=Math.Max(d,y);}
  if(r<l)throw new Exception("Skull bone absent");return Rectangle.FromLTRB(l,t,r+1,d+1);
 }
 static Bitmap Clean(Bitmap raw,int columns,int rows,int i){
  int w=raw.Width/columns,h=raw.Height/rows;var f=new Bitmap(w,h,PixelFormat.Format32bppArgb);
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){var c=raw.GetPixel(i%columns*w+x,i/columns*h+y);if(c.A>=224)f.SetPixel(x,y,Color.FromArgb(255,c.R,c.G,c.B));}
  return f;
 }
 static Bitmap[] Prepare(string path,int cols,int rows,int[] bottoms){
  using(var raw=new Bitmap(path))using(var first=Clean(raw,cols,rows,0)){
   var reference=Bone(first);double sx=220.0/reference.Width,sy=210.0/reference.Height;var frames=new Bitmap[cols*rows];
   for(int i=0;i<frames.Length;i++)using(var source=Clean(raw,cols,rows,i)){
    var r=Bone(source);frames[i]=new Bitmap(640,640,PixelFormat.Format32bppArgb);
    using(var g=Graphics.FromImage(frames[i])){
     g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
     g.DrawImage(source,new Rectangle((int)Math.Round(320-(r.Left+r.Width*.5)*sx),(int)Math.Round(bottoms[i]-r.Bottom*sy),(int)Math.Round(source.Width*sx),(int)Math.Round(source.Height*sy)),new Rectangle(0,0,source.Width,source.Height),GraphicsUnit.Pixel);
    }
   }return frames;
  }
 }
 static void Save(Bitmap[] frames,int cols,string path){
  using(var atlas=new Bitmap(cols*640,frames.Length/cols*640,PixelFormat.Format32bppArgb)){
   using(var g=Graphics.FromImage(atlas)){g.CompositingMode=CompositingMode.SourceCopy;for(int i=0;i<frames.Length;i++)g.DrawImageUnscaled(frames[i],i%cols*640,i/cols*640);}
   atlas.Save(path,ImageFormat.Png);
  }
 }
 public static void Build(string idleSource,string deathSource,string folder,string previews){
  var idle=Prepare(idleSource,3,2,new[]{440,437,435,437,441,440});
  var death=Prepare(deathSource,4,3,new[]{440,440,443,448,458,480,515,540,540,540,540,540});
  death[0].Dispose();death[0]=(Bitmap)idle[0].Clone();
  foreach(int i in new[]{10,11}){death[i].Dispose();death[i]=(Bitmap)death[9].Clone();}
  Save(idle,3,Path.Combine(folder,"13.png"));Save(death,4,Path.Combine(folder,"AngrySkullDeath.png"));
  idle[0].Save(Path.Combine(previews,"angry-skull-idle-preview.png"));death[5].Save(Path.Combine(previews,"angry-skull-unlit-preview.png"));death[11].Save(Path.Combine(previews,"angry-skull-death-preview.png"));
  foreach(var set in new[]{idle,death})foreach(var frame in set)frame.Dispose();
 }
 public static void UpdateFracture(string deathSource,string folder,string previews){
  var death=Prepare(deathSource,4,3,new[]{440,440,443,448,458,480,515,540,540,540,540,540});
  using(var existing=new Bitmap(Path.Combine(folder,"AngrySkullDeath.png"))){
   for(int i=0;i<5;i++){death[i].Dispose();death[i]=Clean(existing,4,3,i);}
  }
  foreach(int i in new[]{10,11}){death[i].Dispose();death[i]=(Bitmap)death[9].Clone();}
  Save(death,4,Path.Combine(folder,"AngrySkullDeath.png"));
  death[6].Save(Path.Combine(previews,"angry-skull-cracks-preview.png"));death[7].Save(Path.Combine(previews,"angry-skull-separation-preview.png"));death[11].Save(Path.Combine(previews,"angry-skull-death-preview.png"));
  foreach(var frame in death)frame.Dispose();
 }
 public static void ReplaceDeath(string deathSource,string folder,string previews){
  var death=Prepare(deathSource,4,3,new[]{440,442,468,505,540,540,540,540,540,540,540,540});
  using(var idle=new Bitmap(Path.Combine(folder,"13.png"))){death[0].Dispose();death[0]=Clean(idle,3,2,0);}
  foreach(int i in new[]{10,11}){death[i].Dispose();death[i]=(Bitmap)death[9].Clone();}
  Save(death,4,Path.Combine(folder,"AngrySkullDeath.png"));
  for(int i=2;i<10;i++)death[i].Save(Path.Combine(previews,"angry-skull-redraw-"+(i+1)+".png"));
  death[11].Save(Path.Combine(previews,"angry-skull-death-preview.png"));
  foreach(var frame in death)frame.Dispose();
 }
 public static void RestoreWithoutMandible(string originalPath,string editedPath,string folder,string previews){
  var death=new Bitmap[12];int[] bottoms={440,442,468,505,540,540,540,540,540,540,540,540};
  using(var original=new Bitmap(originalPath))using(var edited=new Bitmap(editedPath))using(var first=Clean(original,4,3,0)){
   var reference=Bone(first);double sx=220.0/reference.Width,sy=210.0/reference.Height;
   for(int i=0;i<12;i++)using(var registration=Clean(original,4,3,i))using(var painted=Clean(i<2?original:edited,4,3,i)){
    var r=Bone(registration);death[i]=new Bitmap(640,640,PixelFormat.Format32bppArgb);
    using(var g=Graphics.FromImage(death[i])){
     g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
     g.DrawImage(painted,new Rectangle((int)Math.Round(320-(r.Left+r.Width*.5)*sx),(int)Math.Round(bottoms[i]-r.Bottom*sy),(int)Math.Round(registration.Width*sx),(int)Math.Round(registration.Height*sy)),new Rectangle(0,0,painted.Width,painted.Height),GraphicsUnit.Pixel);
    }
   }
  }
  using(var idle=new Bitmap(Path.Combine(folder,"13.png"))){death[0].Dispose();death[0]=Clean(idle,3,2,0);}
  foreach(int i in new[]{10,11}){death[i].Dispose();death[i]=(Bitmap)death[9].Clone();}
  Save(death,4,Path.Combine(folder,"AngrySkullDeath.png"));
  death[3].Save(Path.Combine(previews,"angry-skull-no-mandible-preview.png"));death[11].Save(Path.Combine(previews,"angry-skull-death-preview.png"));
  foreach(var frame in death)frame.Dispose();
 }
 public static void AddPaintedFragments(string paintedPath,string folder,string previews){
  var death=new Bitmap[12];using(var existing=new Bitmap(Path.Combine(folder,"AngrySkullDeath.png")))using(var painted=new Bitmap(paintedPath)){
   for(int i=0;i<12;i++)using(var old=Clean(existing,4,3,i)){
    if(i<7){death[i]=(Bitmap)old.Clone();continue;}
    using(var source=Clean(painted,4,3,i))using(var normalized=new Bitmap(640,640,PixelFormat.Format32bppArgb)){
     using(var g=Graphics.FromImage(normalized)){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(source,new Rectangle(0,0,640,640));}
     int oldBottom=0,newBottom=0;for(int y=0;y<640;y++)for(int x=0;x<640;x++){if(old.GetPixel(x,y).A>0)oldBottom=Math.Max(oldBottom,y);if(normalized.GetPixel(x,y).A>0)newBottom=Math.Max(newBottom,y);}
     death[i]=new Bitmap(640,640,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(death[i])){g.CompositingMode=CompositingMode.SourceCopy;g.DrawImageUnscaled(normalized,0,oldBottom-newBottom);}
    }
   }
  }
  foreach(int i in new[]{10,11}){death[i].Dispose();death[i]=(Bitmap)death[9].Clone();}
  Save(death,4,Path.Combine(folder,"AngrySkullDeath.png"));death[11].Save(Path.Combine(previews,"angry-skull-death-preview.png"));
  foreach(var frame in death)frame.Dispose();
 }
 public static void ReplacePaintedFrame7(string paintedPath,string folder,string previews){
  var frames=new Bitmap[12];using(var old=new Bitmap(Path.Combine(folder,"AngrySkullDeath.png")))using(var painted=new Bitmap(paintedPath)){
   for(int i=0;i<12;i++)frames[i]=Clean(old,4,3,i);
   using(var source=Clean(painted,4,3,6)){
    var replacement=new Bitmap(640,640,PixelFormat.Format32bppArgb);
    using(var g=Graphics.FromImage(replacement)){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(source,new Rectangle(0,0,640,640));}
    frames[6].Dispose();frames[6]=replacement;
   }
   for(int i=0;i<12;i++)if(i!=6)for(int y=0;y<640;y++)for(int x=0;x<640;x++)if(frames[i].GetPixel(x,y).ToArgb()!=old.GetPixel(i%4*640+x,i/4*640+y).ToArgb())throw new Exception("Unrelated frame changed: "+i);
  }
  Save(frames,4,Path.Combine(folder,"AngrySkullDeath.png"));frames[6].Save(Path.Combine(previews,"angry-skull-frame7-extra-fragments.png"));
  foreach(var frame in frames)frame.Dispose();
 }
}
