using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class BatAlignmentCheck {
 static Vector2 Fangs(Texture2D t,int i,int cols,int cell){
  double sx=0,sy=0;int n=0,ox=i%cols*cell,oy=i/cols*cell;
  for(int y=(int)Math.Round(cell*.35);y<(int)Math.Round(cell*.97);y++)
   for(int x=(int)Math.Round(cell*.28);x<(int)Math.Round(cell*.72);x++){
    Color32 c=t.GetPixel(ox+x,t.height-1-oy-y);
    if(c.a>=224&&c.r>180&&c.g>175&&c.b>145){sx+=x;sy+=y;n++;}
   }
  if(n<30)throw new Exception("Missing face marker "+i);
  return new Vector2((float)(sx/n),(float)(sy/n));
 }
 static Texture2D Read(string path){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(path));return t;}
 public static void Run(){try{
  var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/PoisonBatIdle.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var death=AssetDatabase.LoadAllAssetsAtPath("Assets/PoisonBatDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var it=Read("Assets/PoisonBatIdle.png");var dt=Read("Assets/PoisonBatDeath.png");
  var first=Fangs(it,0,3,512);var origin=new Vector2(first.x-256,256-first.y);
  int[] hover={0,-10,-10,0,10,10};int[] fall={0,-20,-15,15,40,80,125,142,142,142,142,142};
  for(int i=0;i<6;i++){
   var f=Fangs(it,i,3,512);var r=idle[i].rect;
   var actual=new Vector2(f.x-(r.x-i%3*512)-256,256-f.y-(r.y-(1-i/3)*512));
   var expected=origin+new Vector2(0,-hover[i]);
   if(Vector2.Distance(actual,expected)>.72f)throw new Exception("Idle face drift frame "+i+": "+actual+" expected "+expected);
   if(r.width!=512||r.height!=512)throw new Exception("Idle frame scale changed");
  }
  for(int i=0;i<12;i++){
   var f=Fangs(dt,i,4,640);var actual=new Vector2(f.x-death[i].pivot.x,640-f.y-death[i].pivot.y);
   if(Vector2.Distance(actual,origin+new Vector2(0,-fall[i]))>.1f)throw new Exception("Death face drift "+i);
  }
  Debug.Log("BAT_ALIGNMENT_PASS: six imported idle rectangles keep horizontal face drift below one source pixel, preserve 20px hover; twelve death pivots align the face and final landing.");
  PoisonBatAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
