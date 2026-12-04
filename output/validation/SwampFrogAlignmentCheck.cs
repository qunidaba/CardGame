using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class SwampFrogAlignmentCheck {
 static Vector4 Anchor(Texture2D t,int i,int cols,int cell){
  int l=cell,r=-1,b=-1,el=cell,er=-1;
  for(int y=0;y<cell;y++)for(int x=0;x<cell;x++){
   Color32 c=t.GetPixel(i%cols*cell+x,t.height-1-i/cols*cell-y);if(c.a<224)continue;
   l=Math.Min(l,x);r=Math.Max(r,x);b=Math.Max(b,y);
   if(y<cell*.48&&c.r>210&&c.g>140&&c.b<100){el=Math.Min(el,x);er=Math.Max(er,x);}
  }
  int fl=cell,fr=-1;
  for(int y=b-24;y<=b;y++)for(int x=(int)Math.Round(cell*.08);x<(int)Math.Round(cell*.38);x++){
   Color32 c=t.GetPixel(i%cols*cell+x,t.height-1-i/cols*cell-y);
   if(c.a>=224){fl=Math.Min(fl,x);fr=Math.Max(fr,x);}
  }
  int rl=cell,rr=-1;
  for(int y=b-24;y<=b;y++)for(int x=(int)Math.Round(cell*.39);x<(int)Math.Round(cell*.684);x++){
   Color32 c=t.GetPixel(i%cols*cell+x,t.height-1-i/cols*cell-y);
   if(c.a>=224){rl=Math.Min(rl,x);rr=Math.Max(rr,x);}
  }
  return new Vector4((l+r)*.5f,b,(fl+fr)*.5f,(rl+rr)*.5f);
 }
 static Texture2D Read(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
 public static void Run(){try{
  var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/SwampFrogIdle.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var death=AssetDatabase.LoadAllAssetsAtPath("Assets/SwampFrogDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var it=Read("Assets/SwampFrogIdle.png");var dt=Read("Assets/SwampFrogDeath.png");
  var first=Anchor(it,0,3,512);var firstRect=idle[0].rect;
  float center=(first.x-firstRect.x)/firstRect.width-.5f;
  float floor=(512-first.y-(firstRect.y-512))/firstRect.height-.5f,ground=floor*firstRect.height;
  for(int i=0;i<6;i++){
   var a=Anchor(it,i,3,512);var r=idle[i].rect;
   float c=(a.x-(r.x-i%3*512))/r.width-.5f;
   float g=(512-a.y-(r.y-(1-i/3)*512))/r.height-.5f;
   if(Math.Abs(c-center)*480>.6f||Math.Abs(g-floor)*480>.1f)throw new Exception("Body/floor registration "+i);
   if(r.width!=480||r.height!=480)throw new Exception("Idle frame scales the frog "+i);
  }
  float corpse=0;
  for(int i=0;i<12;i++){
   var a=Anchor(dt,i,4,640);var p=death[i].pivot;
   if(Math.Abs(640-a.y-p.y-ground)>.1f)throw new Exception("Death ground drift "+i);
   if(i==8)corpse=a.x-p.x;
   if(i>8&&Math.Abs(a.x-p.x-corpse)>.1f)throw new Exception("Corpse drift "+i);
  }
  Debug.Log("SWAMP_FROG_IMPORT_ALIGNMENT_PASS: all six idle rectangles exactly 480x480 (no frame scaling), body center within 0.6px and floor fixed; death landing stable.");
  SwampFrogAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
