using System;
using System.Drawing;
public static class DemanderClothRegistration {
 public static double Center(Bitmap image,int ox,int oy){
  int left=960,right=-1;
  for(int y=0;y<960;y++)for(int x=0;x<960;x++){
   var c=image.GetPixel(ox+x,oy+y);
   if(c.A>=224&&c.R>60&&c.R>c.G*1.6&&c.R>c.B*1.12){left=Math.Min(left,x);right=Math.Max(right,x);}
  }
  if(right<left)throw new Exception("Red robe absent");
  return (left+right)*.5;
 }
}
