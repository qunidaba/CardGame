using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
public static class SkullRigidBake {
 class Part {public Bitmap Image;public Rectangle Box;public int Area;public PointF Start=PointF.Empty,End=PointF.Empty;public float Angle=0;}
 static List<Part> Extract(Bitmap source,int threshold,bool boneOnly=false){
  int w=source.Width,h=source.Height;var mask=new bool[w*h];var seen=new bool[mask.Length];var q=new Queue<int>();var parts=new List<Part>();
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){var c=source.GetPixel(x,y);mask[y*w+x]=c.A>=threshold&&(!boneOnly||(c.R>75&&c.G>50&&c.B>40&&c.B>=c.G*.55&&c.R>c.G*.95&&c.R<c.G*1.8));}
  for(int i=0;i<mask.Length;i++){
   if(!mask[i]||seen[i])continue;q.Enqueue(i);seen[i]=true;var pixels=new List<int>();int l=w,r=0,t=h,b=0;
   while(q.Count>0){int k=q.Dequeue(),x=k%w,y=k/w;pixels.Add(k);l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);foreach(int n in new[]{x>0?k-1:-1,x<w-1?k+1:-1,y>0?k-w:-1,y<h-1?k+w:-1})if(n>=0&&mask[n]&&!seen[n]){seen[n]=true;q.Enqueue(n);}}
   if(pixels.Count<200)continue;var box=Rectangle.FromLTRB(l,t,r+1,b+1);var sprite=new Bitmap(box.Width,box.Height,PixelFormat.Format32bppArgb);
   foreach(int k in pixels){int x=k%w,y=k/w;var c=source.GetPixel(x,y);sprite.SetPixel(x-l,y-t,Color.FromArgb(255,c.R,c.G,c.B));}
   parts.Add(new Part{Image=sprite,Box=box,Area=pixels.Count});
  }return parts.OrderByDescending(p=>p.Area).ToList();
 }
 public static string Inspect(string path){using(var source=new Bitmap(path)){return string.Join("\n",new[]{false,true}.Select(a=>"bone="+a+": "+string.Join("; ",Extract(source,224,a).Select(p=>p.Area+" "+p.Box).ToArray())).ToArray());}}
 static List<Part> Partition(Bitmap source){
  var seeds=Extract(source,224,true).Take(6).ToList();if(seeds.Count!=6)throw new Exception("Six fracture regions required");
  int w=source.Width,h=source.Height;var labels=Enumerable.Repeat(-1,w*h).ToArray();var queue=new Queue<int>();
  for(int p=0;p<6;p++)for(int y=0;y<seeds[p].Image.Height;y++)for(int x=0;x<seeds[p].Image.Width;x++)if(seeds[p].Image.GetPixel(x,y).A==255){int k=(seeds[p].Box.Y+y)*w+seeds[p].Box.X+x;labels[k]=p;queue.Enqueue(k);}
  // Extend each bone region through its own dark outline/socket. A shared
  // crack is divided at the nearest region; no new shard artwork is drawn.
  while(queue.Count>0){int k=queue.Dequeue(),x=k%w,y=k/w;foreach(int n in new[]{x>0?k-1:-1,x<w-1?k+1:-1,y>0?k-w:-1,y<h-1?k+w:-1})if(n>=0&&labels[n]<0&&source.GetPixel(n%w,n/w).A>=224){labels[n]=labels[k];queue.Enqueue(n);}}
  int opaque=0,covered=0;var result=new List<Part>();
  for(int k=0;k<labels.Length;k++){if(source.GetPixel(k%w,k/w).A>=224)opaque++;if(labels[k]>=0)covered++;}
  if(covered<opaque*.99)throw new Exception("Master partition lost bone pixels");
  for(int p=0;p<6;p++){
   int l=w,r=0,t=h,b=0,n=0;for(int k=0;k<labels.Length;k++)if(labels[k]==p){l=Math.Min(l,k%w);r=Math.Max(r,k%w);t=Math.Min(t,k/w);b=Math.Max(b,k/w);n++;}
   var box=Rectangle.FromLTRB(l,t,r+1,b+1);var im=new Bitmap(box.Width,box.Height,PixelFormat.Format32bppArgb);
   for(int y=t;y<=b;y++)for(int x=l;x<=r;x++)if(labels[y*w+x]==p){var c=source.GetPixel(x,y);im.SetPixel(x-l,y-t,Color.FromArgb(255,c.R,c.G,c.B));}
   result.Add(new Part{Image=im,Box=box,Area=n});
  }
  foreach(var seed in seeds)seed.Image.Dispose();return result;
 }
 static Rectangle OpaqueBounds(Bitmap b){int l=b.Width,t=b.Height,r=-1,d=-1;for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).A>0){l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);d=Math.Max(d,y);}return Rectangle.FromLTRB(l,t,r+1,d+1);}
 static Bitmap Resize(Bitmap source,double sx,double sy){var b=new Bitmap((int)Math.Round(source.Width*sx),(int)Math.Round(source.Height*sy),PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(b)){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(source,new Rectangle(0,0,b.Width,b.Height));}return b;}
 static Bitmap Rotated(Bitmap source,float angle){int side=(int)Math.Ceiling(Math.Sqrt(source.Width*source.Width+source.Height*source.Height))+8;var b=new Bitmap(side,side,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(b)){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;g.TranslateTransform(side*.5f,side*.5f);g.RotateTransform(angle);g.DrawImage(source,-source.Width*.5f,-source.Height*.5f);}return b;}
 public static void Bake(string masterPath,string atlasPath,string previews){
  List<Part> parts;using(var master=new Bitmap(masterPath)){parts=Partition(master);}
  int l=parts.Min(p=>p.Box.Left),r=parts.Max(p=>p.Box.Right),top=parts.Min(p=>p.Box.Top),bottom=parts.Max(p=>p.Box.Bottom);
  double sx=230.0/(r-l),sy=220.0/(bottom-top);float[] angles={95,-35,15,-70,-110,45};float[] finalX={460,180,320,245,555,85};
  for(int i=0;i<6;i++){
   var p=parts[i];p.Start=new PointF((float)(320+(p.Box.Left+p.Box.Width*.5-(l+r)*.5)*sx),(float)(515+(p.Box.Top+p.Box.Height*.5-bottom)*sy));
   var resized=Resize(p.Image,sx,sy);p.Image.Dispose();p.Image=resized;p.Angle=angles[i];
   using(var rotated=Rotated(p.Image,p.Angle)){var bounds=OpaqueBounds(rotated);p.End=new PointF(finalX[i],540-(bounds.Bottom-rotated.Height*.5f));}
  }
  var frames=new Bitmap[12];using(var existing=new Bitmap(atlasPath)){for(int i=0;i<5;i++)frames[i]=existing.Clone(new Rectangle(i%4*640,i/4*640,640,640),PixelFormat.Format32bppArgb);}
  float[] progress={0,0,0,0,0,0,0,.35f ,.96f,1,1,1};int[] drawOrder={0,1,3,4,5,2};
  for(int frame=5;frame<12;frame++){
   frames[frame]=new Bitmap(640,640,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(frames[frame])){
    g.CompositingMode=CompositingMode.SourceOver;
    foreach(int j in drawOrder){var p=parts[j];float u=progress[frame],x=p.Start.X+(p.End.X-p.Start.X)*u,y=p.Start.Y+(p.End.Y-p.Start.Y)*u-(frame==5?35:0);
     using(var rotated=Rotated(p.Image,p.Angle*u)){var bounds=OpaqueBounds(rotated);y=Math.Min(y,540-(bounds.Bottom-rotated.Height*.5f));g.DrawImageUnscaled(rotated,(int)Math.Round(x-rotated.Width*.5f),(int)Math.Round(y-rotated.Height*.5f));}
    }
   }
  }
  using(var atlas=new Bitmap(2560,1920,PixelFormat.Format32bppArgb)){using(var g=Graphics.FromImage(atlas)){g.CompositingMode=CompositingMode.SourceCopy;for(int i=0;i<12;i++)g.DrawImageUnscaled(frames[i],i%4*640,i/4*640);}atlas.Save(atlasPath,ImageFormat.Png);}
  for(int i=6;i<=9;i++)frames[i].Save(Path.Combine(previews,"angry-skull-continuity-"+(i+1)+".png"));frames[11].Save(Path.Combine(previews,"angry-skull-death-preview.png"));
  var culture=System.Globalization.CultureInfo.InvariantCulture;
  float maxShift=parts.Max(p=>(float)Math.Sqrt(Math.Pow(p.End.X-p.Start.X,2)+Math.Pow(p.End.Y-p.Start.Y,2))*.04f);float maxRotation=parts.Max(p=>Math.Abs(p.Angle))*.04f;
  string audit="{\"source\":\"one generated fracture master\",\"pieceCount\":6,\"sameSourcePixelsAllFrames\":true,\"progress\":[0,0.35,0.96,1],\"frame9To10MaxTranslation\":"+maxShift.ToString(culture)+",\"frame9To10MaxRotationDegrees\":"+maxRotation.ToString(culture)+",\"parts\":["+string.Join(",",parts.Select((p,i)=>"{\"id\":"+i+",\"sourcePixels\":"+p.Area+",\"finalAngle\":"+p.Angle.ToString(culture)+"}").ToArray())+"]}";
  File.WriteAllText(Path.Combine(previews,"angry-skull-continuity-audit.json"),audit);
  foreach(var f in frames)f.Dispose();foreach(var p in parts)p.Image.Dispose();
 }
}

