using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
public static class BurrowingWormAtlas {
 public const int Cell=640;
 public static Rectangle Bounds(Bitmap b){
  int l=b.Width,t=b.Height,r=-1,d=-1;
  for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).A>=224){l=Math.Min(l,x);t=Math.Min(t,y);r=Math.Max(r,x);d=Math.Max(d,y);}
  if(r<l)throw new Exception("Empty frame");return Rectangle.FromLTRB(l,t,r+1,d+1);
 }
 static double Root(Bitmap b,Rectangle r){
  double sum=0;int count=0;
  for(int y=Math.Max(r.Top,r.Bottom-Math.Max(3,r.Height/12));y<r.Bottom;y++)for(int x=r.Left;x<r.Right;x++)if(b.GetPixel(x,y).A>=224){sum+=x;count++;}
  return sum/count;
 }
 static Bitmap CleanCell(Bitmap raw,int columns,int rows,int i){
  int w=raw.Width/columns,h=raw.Height/rows;var f=new Bitmap(w,h,PixelFormat.Format32bppArgb);
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){var c=raw.GetPixel(i%columns*w+x,i/columns*h+y);if(c.A>=224)f.SetPixel(x,y,Color.FromArgb(255,c.R,c.G,c.B));}
  return f;
 }
 public static Bitmap[] Prepare(string path,int cols,int rows,int reference,double width,double height){
  using(var raw=new Bitmap(path)){
   var frames=new Bitmap[cols*rows];using(var f=CleanCell(raw,cols,rows,reference)){
    var b=Bounds(f);double sx=width/b.Width,sy=height/b.Height;
    for(int i=0;i<frames.Length;i++)using(var source=CleanCell(raw,cols,rows,i)){
     var r=Bounds(source);double root=Root(source,r);
     frames[i]=new Bitmap(Cell,Cell,PixelFormat.Format32bppArgb);
     using(var g=Graphics.FromImage(frames[i])){
      g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
      g.DrawImage(source,new Rectangle((int)Math.Round(320-root*sx),(int)Math.Round(540-r.Bottom*sy),(int)Math.Round(source.Width*sx),(int)Math.Round(source.Height*sy)),new Rectangle(0,0,source.Width,source.Height),GraphicsUnit.Pixel);
     }
    }
   }return frames;
  }
 }
 public static void Save(Bitmap[] frames,int columns,string path){
  using(var atlas=new Bitmap(columns*Cell,frames.Length/columns*Cell,PixelFormat.Format32bppArgb)){
   using(var g=Graphics.FromImage(atlas)){g.CompositingMode=CompositingMode.SourceCopy;for(int i=0;i<frames.Length;i++)g.DrawImageUnscaled(frames[i],i%columns*Cell,i/columns*Cell);}
   atlas.Save(path,ImageFormat.Png);
  }
 }
 public static void UpdateTransitions(string burrow,string emerge,string root,string previews){
  using(var currentIdle=new Bitmap(Path.Combine(root,"14.png")))
  using(var idle=CleanCell(currentIdle,3,2,0)){
   var size=Bounds(idle);var b=Prepare(burrow,4,2,0,size.Width,size.Height);var e=Prepare(emerge,4,2,7,size.Width,size.Height);
   b[0].Dispose();b[0]=(Bitmap)idle.Clone();e[7].Dispose();e[7]=(Bitmap)idle.Clone();e[0].Dispose();e[0]=(Bitmap)b[7].Clone();
   Save(b,4,Path.Combine(root,"14_burrow.png"));Save(e,4,Path.Combine(root,"14_emerge.png"));
   b[2].Save(Path.Combine(previews,"worm-head-dive-preview.png"));e[3].Save(Path.Combine(previews,"worm-impact-recoil-preview.png"));
   foreach(var set in new[]{b,e})foreach(var f in set)f.Dispose();
  }
 }
 public static void Build(string idle,string death,string burrow,string emerge,string root,string previews){
  // All animation frames retain full 640px rectangles and one fixed pixel scale.
  var a=Prepare(idle,3,2,0,340,400);
  var bounds=Bounds(a[0]);var d=Prepare(death,4,3,0,bounds.Width,bounds.Height);
  var b=Prepare(burrow,4,2,0,bounds.Width,bounds.Height);
  var e=Prepare(emerge,4,2,7,bounds.Width,bounds.Height);
  // Exact state boundaries prevent a new pose/scale flashing at a transition.
  d[0].Dispose();d[0]=(Bitmap)a[0].Clone();b[0].Dispose();b[0]=(Bitmap)a[0].Clone();
  e[7].Dispose();e[7]=(Bitmap)a[0].Clone();e[0].Dispose();e[0]=(Bitmap)b[7].Clone();
  Save(a,3,Path.Combine(root,"14.png"));Save(d,4,Path.Combine(root,"BurrowingWormDeath.png"));
  Save(b,4,Path.Combine(root,"14_burrow.png"));Save(e,4,Path.Combine(root,"14_emerge.png"));
  Directory.CreateDirectory(previews);
  a[0].Save(Path.Combine(previews,"worm-idle-preview.png"));d[11].Save(Path.Combine(previews,"worm-death-preview.png"));
  b[7].Save(Path.Combine(previews,"worm-underground-preview.png"));
  foreach(var set in new[]{a,d,b,e})foreach(var frame in set)frame.Dispose();
 }
}
