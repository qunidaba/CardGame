using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class CyclopsAlignmentCheck {
 static Vector4 Anchor(Texture2D t,int i,int cols,int cell){
  int l=cell,r=-1,b=-1,hl=cell,hr=-1,ht=cell;
  for(int y=0;y<cell;y++)for(int x=0;x<cell;x++){
   Color32 c=t.GetPixel(i%cols*cell+x,t.height-1-i/cols*cell-y);if(c.a<224)continue;
   l=Math.Min(l,x);r=Math.Max(r,x);b=Math.Max(b,y);
   if(y<cell*.4&&c.r>170&&c.g>165&&c.b>135){hl=Math.Min(hl,x);hr=Math.Max(hr,x);ht=Math.Min(ht,y);}
  }
  return new Vector4((l+r)*.5f,b,(hl+hr)*.5f,ht);
 }
 static Texture2D Read(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
 public static void Run(){try{
  var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/CyclopsIdle.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var death=AssetDatabase.LoadAllAssetsAtPath("Assets/CyclopsDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var it=Read("Assets/CyclopsIdle.png");var dt=Read("Assets/CyclopsDeath.png");
  var first=Anchor(it,0,3,512);int[] hover={0,-6,-6,0,6,6};
  for(int i=0;i<6;i++){
   var a=Anchor(it,i,3,512);var r=idle[i].rect;
   float x=a.z-(r.x-i%3*512)-240,y=512-a.w-(r.y-(1-i/3)*512)-240;
   if(Math.Abs(x-(first.z-256))>.6f||Math.Abs(y-(256-first.w-hover[i]))>.1f)throw new Exception("Idle registration "+i);
   if(r.width!=480||r.height!=480)throw new Exception("Idle frame scaling "+i);
  }
  float ground=0,corpse=0;
  for(int i=0;i<12;i++){
   var a=Anchor(dt,i,4,640);var p=death[i].pivot;
   if(i<5&&Math.Abs(p.y-death[0].pivot.y)>.1f)throw new Exception("Fall origin changed");
   if(i==5)ground=640-a.y-p.y;
   if(i>5&&Math.Abs(640-a.y-p.y-ground)>.1f)throw new Exception("Ground drift "+i);
   if(i==7)corpse=a.x-p.x;
   if(i>7&&Math.Abs(a.x-p.x-corpse)>.1f)throw new Exception("Corpse drift "+i);
  }
  Debug.Log("CYCLOPS_IMPORT_ALIGNMENT_PASS: fixed 480px idle crops, registered crown with 12px hover; death fall retained and final floor/corpse stable.");
  CyclopsAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
