using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class GoblinWizardDirectionCheck {
 static Rect Face(Texture2D t,Rect r){
  int size=(int)r.width;var seen=new bool[size*size];var pixels=t.GetPixels32();var q=new Queue<int>();int largest=0;Rect best=new Rect();
  Func<int,bool> green=n=>{var c=pixels[((int)r.y+n/size)*t.width+(int)r.x+n%size];return c.a>=224&&c.g>55&&c.g>c.r*1.08&&c.g>c.b*1.3;};
  for(int n=0;n<seen.Length;n++){
   if(seen[n]||!green(n))continue;seen[n]=true;q.Enqueue(n);int area=0,l=size,right=-1,b=size,top=-1;
   while(q.Count>0){int k=q.Dequeue(),x=k%size,y=k/size;area++;l=Math.Min(l,x);right=Math.Max(right,x);b=Math.Min(b,y);top=Math.Max(top,y);
    foreach(int v in new[]{x>0?k-1:-1,x<size-1?k+1:-1,y>0?k-size:-1,y<size-1?k+size:-1})
     if(v>=0&&!seen[v]&&green(v)){seen[v]=true;q.Enqueue(v);}
   }if(area>largest){largest=area;best=new Rect(l,b,right-l+1,top-b+1);}
  }
  if(largest<100)throw new Exception("Missing face");return best;
 }
 static float CrystalX(Texture2D t,Rect r){double sx=0;int n=0;
  for(int y=0;y<r.height;y++)for(int x=0;x<r.width;x++){
   Color32 c=t.GetPixel((int)r.x+x,(int)r.y+y);
   if(c.a>=224&&c.g>160&&c.b>150&&c.r<c.g*.8){sx+=x;n++;}
  }if(n<30)throw new Exception("Missing staff crystal");return (float)(sx/n);
 }
 public static void Run(){try{
  var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/GoblinWizardDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes("Assets/GoblinWizardDeath.png"));
  float startHead=Face(t,frames[0].rect).center.x-frames[0].pivot.x,startCrystal=CrystalX(t,frames[0].rect)-frames[0].pivot.x;
  for(int i=5;i<12;i++){
   Rect face=Face(t,frames[i].rect);int white=0;
   for(int y=(int)face.y;y<face.yMax;y++)for(int x=(int)face.x;x<face.xMax;x++){
    Color32 c=t.GetPixel((int)frames[i].rect.x+x,(int)frames[i].rect.y+y);
    if(c.a>=224&&c.r>185&&c.g>180&&c.b>160)white++;
   }
   if(white>4)throw new Exception("Eye reopened in frame "+i+" ("+white+" white pixels)");
   if(i>=8){float head=face.center.x-frames[i].pivot.x,crystal=CrystalX(t,frames[i].rect)-frames[i].pivot.x;
    if(head>startHead-30||crystal<startCrystal+100||crystal<head+80)throw new Exception("Corpse/staff reversed in frame "+i);
   }
  }
  Debug.Log("GOBLIN_WIZARD_DIRECTION_PASS: head falls left, staff crystal falls right, no eye reopening after frame six.");
  GoblinWizardAlignmentCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
