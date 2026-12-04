using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class WeirdWormAlignmentCheck {
 static Vector2 Anchor(Texture2D t,int i,int cols,int cell){
  int ml=cell,mr=-1,bottom=-1;
  for(int y=0;y<cell;y++)for(int x=0;x<cell;x++){
   Color32 c=t.GetPixel(i%cols*cell+x,t.height-1-i/cols*cell-y);if(c.a<224)continue;
   if(!(c.r>c.g*1.5&&c.r>c.b*1.2))bottom=Math.Max(bottom,y);
   if(x<cell*.35&&c.r>180&&c.g>170&&c.b>140){ml=Math.Min(ml,x);mr=Math.Max(mr,x);}
  }
  if(mr<ml)throw new Exception("Missing mouth marker "+i);
  return new Vector2((ml+mr)*.5f,bottom);
 }
 static Texture2D Read(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
 public static void Run(){try{
  var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/WeirdWormIdle.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var death=AssetDatabase.LoadAllAssetsAtPath("Assets/WeirdWormDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var it=Read("Assets/WeirdWormIdle.png");var dt=Read("Assets/WeirdWormDeath.png");
  var first=Anchor(it,0,3,512);float head=first.x-256,ground=256-first.y;
  for(int i=0;i<6;i++){
   var a=Anchor(it,i,3,512);var r=idle[i].rect;
   float x=a.x-(r.x-i%3*512)-240,y=512-a.y-(r.y-(1-i/3)*512)-240;
   if(Math.Abs(x-head)>.6f||Math.Abs(y-ground)>.1f)throw new Exception("Idle head/floor drift "+i);
   if(r.width!=480||r.height!=480)throw new Exception("Idle resizing "+i);
  }
  for(int i=0;i<12;i++){
   var a=Anchor(dt,i,4,640);var p=death[i].pivot;
   if(Math.Abs(a.x-p.x-head)>.1f||Math.Abs(640-a.y-p.y-ground)>.1f)throw new Exception("Death head/floor drift "+i);
   if(death[i].rect.width!=640||death[i].rect.height!=640)throw new Exception("Death resizing");
  }
  Debug.Log("WEIRD_WORM_IMPORT_ALIGNMENT_PASS: six fixed 480px idle crops, twelve fixed 640px death crops, registered mouth and ground.");
  WeirdWormAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
