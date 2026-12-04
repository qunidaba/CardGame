using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class CocoonSpiderAlignmentCheck {
 static Vector3 Anchor(Texture2D t,Rect rect){
  int gl=(int)rect.width,gr=-1,b=-1;
  for(int y=0;y<(int)rect.height;y++)for(int x=0;x<(int)rect.width;x++){
   Color32 c=t.GetPixel((int)rect.x+x,(int)(rect.y+rect.height)-1-y);if(c.a<224)continue;b=Math.Max(b,y);
   if(c.r>110&&c.r<220&&c.g>100&&c.g<220&&c.b>110&&c.b>c.g*1.02){gl=Math.Min(gl,x);gr=Math.Max(gr,x);}
  }
  if(gr<gl)throw new Exception("Missing cocoon");
  return new Vector3((gl+gr)*.5f,b,gr-gl+1);
 }
 static Texture2D Read(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
 public static void Run(){try{
  var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/CocoonSpiderIdle.png").OfType<Sprite>().OrderBy(s=>s.name).First();
  var death=AssetDatabase.LoadAllAssetsAtPath("Assets/CocoonSpiderDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var it=Read("Assets/CocoonSpiderIdle.png");var dt=Read("Assets/CocoonSpiderDeath.png");
  var first=Anchor(it,idle.rect);float center=first.x-idle.rect.width*.5f,ground=idle.rect.height*.5f-first.y;
  if(idle.rect.width!=416||idle.rect.height!=360)throw new Exception("Original idle crop changed");
  for(int i=0;i<12;i++){
   var a=Anchor(dt,death[i].rect);var p=death[i].pivot;
   if(Math.Abs(a.x-p.x-center)>.1f||Math.Abs(640-a.y-p.y-ground)>.1f)throw new Exception("Body/floor drift "+i);
   if(i==0&&Math.Abs(a.z-first.z)>2)throw new Exception("Idle to death size mismatch");
   if(death[i].rect.width!=640||death[i].rect.height!=640)throw new Exception("Variable death sampling size");
  }
  Debug.Log("COCOON_SPIDER_ALIGNMENT_PASS: original idle crop retained, first cocoon diameter matched, twelve constant-size death frames with stable cocoon center and floor.");
  CocoonSpiderAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
