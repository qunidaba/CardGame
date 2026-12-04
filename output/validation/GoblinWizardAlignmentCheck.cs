using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class GoblinWizardAlignmentCheck {
 static Vector3 Bounds(Texture2D t,Rect r){int l=(int)r.width,right=-1,top=(int)r.height,b=-1;
  for(int y=0;y<r.height;y++)for(int x=0;x<r.width;x++){
   Color32 c=t.GetPixel((int)r.x+x,(int)(r.y+r.height)-1-y);if(c.a<224)continue;
   l=Math.Min(l,x);right=Math.Max(right,x);top=Math.Min(top,y);b=Math.Max(b,y);
  }return new Vector3((l+right)*.5f,b,b-top+1);
 }
 static Texture2D Read(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
 static int Floating(Texture2D t,Rect r){
  int size=(int)r.width;var seen=new bool[size*size];var pixels=t.GetPixels32();var q=new Queue<int>();int ground=size;var bottoms=new List<int>();
  Func<int,bool> solid=n=>pixels[((int)r.y+n/size)*t.width+(int)r.x+n%size].a>=224;
  for(int n=0;n<seen.Length;n++){
   if(seen[n]||!solid(n))continue;seen[n]=true;q.Enqueue(n);int area=0,bottom=size;
   while(q.Count>0){int k=q.Dequeue();area++;int x=k%size,y=k/size;bottom=Math.Min(bottom,y);
    foreach(int v in new[]{x>0?k-1:-1,x<size-1?k+1:-1,y>0?k-size:-1,y<size-1?k+size:-1})
     if(v>=0&&!seen[v]&&solid(v)){seen[v]=true;q.Enqueue(v);}
   }if(area>=100){bottoms.Add(bottom);ground=Math.Min(ground,bottom);}
  }return bottoms.Count(b=>b>ground+12);
 }
 public static void Run(){try{
  var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/GoblinWizardIdle.png").OfType<Sprite>().OrderBy(s=>s.name).First();
  var death=AssetDatabase.LoadAllAssetsAtPath("Assets/GoblinWizardDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var it=Read("Assets/GoblinWizardIdle.png");var dt=Read("Assets/GoblinWizardDeath.png");
  if(idle.rect.width!=331||idle.rect.height!=401||death.Length!=12)throw new Exception("Idle crop/import count");
  var a=Bounds(it,idle.rect);var first=Bounds(dt,death[0].rect);float ground=idle.rect.height*.5f-a.y;
  if(Math.Abs(first.z-a.z)>2||Math.Abs(first.x-death[0].pivot.x-(a.x-idle.rect.width*.5f))>.1f)throw new Exception("Initial size/origin mismatch");
  foreach(var s in death){var b=Bounds(dt,s.rect);
   if(s.rect.width!=960||s.rect.height!=960||Math.Abs(960-b.y-s.pivot.y-ground)>.1f)throw new Exception("Scale/ground mismatch");
   if(Math.Abs(s.pivot.x-death[0].pivot.x)>.1f)throw new Exception("Fall re-centered");
  }
  for(int i=10;i<12;i++)if(Floating(dt,death[i].rect)>0)throw new Exception("Final staff/body floating "+i);
  Debug.Log("GOBLIN_WIZARD_ALIGNMENT_PASS: original idle crop retained, matched initial height, twelve fixed-size frames, stable floor and final staff/body supported.");
  GoblinWizardAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
