using System;
using System.Drawing;
public static class WizardPropCalibration {
 public static Rectangle Face(Bitmap b,Rectangle r){
  int n=r.Width*r.Height;var mask=new bool[n];var seen=new bool[n];var q=new int[n];Rectangle best=new Rectangle();int biggest=0;
  for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){var c=b.GetPixel(r.X+x,r.Y+y);mask[y*r.Width+x]=c.A>=224&&c.G>55&&c.G>c.R*1.015&&c.G>c.B*1.15;}
  for(int i=0;i<n;i++){
   if(!mask[i]||seen[i])continue;int count=0,head=0,tail=0,l=r.Width,right=-1,top=r.Height,bottom=-1;q[tail++]=i;seen[i]=true;
   while(head<tail){int k=q[head++],x=k%r.Width,y=k/r.Width;count++;l=Math.Min(l,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);
    int[] v={x>0?k-1:-1,x<r.Width-1?k+1:-1,y>0?k-r.Width:-1,y<r.Height-1?k+r.Width:-1};
    foreach(int a in v)if(a>=0&&mask[a]&&!seen[a]){seen[a]=true;q[tail++]=a;}
   }if(count>biggest){biggest=count;best=new Rectangle(l,top,right-l+1,bottom-top+1);}
  }if(biggest<20)throw new Exception("Missing face");return best;
 }
 public static double[] Staff(Bitmap b,Rectangle r,bool original){
  double cx=0,cy=0;int count=0,bottom=-1;
  for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){
   var c=b.GetPixel(r.X+x,r.Y+y);if(c.A<224)continue;
   if(c.G>160&&c.B>150&&c.R<c.G*.8){cx+=x;cy+=y;count++;}
   bool wood=c.R>c.G*1.15&&c.G>c.B*1.3&&c.R<220&&c.G<170;
   if(!original||(x<r.Width*.38&&y>r.Height*.5&&wood))bottom=Math.Max(bottom,y);
  }if(count<10||bottom<0)throw new Exception("Missing staff");
  double woodX=0;int wn=0;
  if(original){
   for(int y=Math.Max(0,bottom-1);y<=bottom;y++)for(int x=0;x<r.Width*.38;x++){
    var c=b.GetPixel(r.X+x,r.Y+y);if(c.A>=224&&c.R>c.G*1.15&&c.G>c.B*1.3&&c.R<220&&c.G<170){woodX+=x;wn++;}
   }
   if(wn==0)throw new Exception("Missing wooden base");woodX/=wn;
   for(int y=bottom;y<r.Height;y++)for(int x=Math.Max(0,(int)woodX-10);x<=Math.Min(r.Width-1,(int)woodX+10);x++)if(b.GetPixel(r.X+x,r.Y+y).A>=224)bottom=Math.Max(bottom,y);
  }
  double bx=0,by=0;int bn=0;
  for(int y=Math.Max(0,bottom-1);y<=bottom;y++)for(int x=0;x<r.Width;x++){
   if(original&&Math.Abs(x-woodX)>10)continue;if(b.GetPixel(r.X+x,r.Y+y).A<224)continue;bx+=x;by+=y;bn++;
  }return new[]{bx/bn,by/bn,cx/count,cy/count};
 }
 public static int BodyFloor(Bitmap b,Rectangle r){
  int bottom=-1;for(int y=0;y<r.Height;y++)for(int x=(int)(r.Width*.42);x<r.Width;x++)if(b.GetPixel(r.X+x,r.Y+y).A>=224)bottom=Math.Max(bottom,y);return bottom;
 }
}
