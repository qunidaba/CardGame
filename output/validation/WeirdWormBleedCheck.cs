using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class WeirdWormBleedCheck {
 static int Blood(Texture2D t,Rect r){int count=0;
  for(int y=(int)r.y;y<r.y+r.height;y++)for(int x=(int)r.x;x<r.x+r.width;x++){
   Color32 c=t.GetPixel(x,y);if(c.a>=224&&c.r>=60&&c.r<160&&c.g<55&&c.b<80&&c.r>c.g*2&&c.r>c.b*1.5)count++;
  }return count;
 }
 static int Sections(Texture2D t,Rect r){
  int size=(int)r.width;var seen=new bool[size*size];var pixels=t.GetPixels32();var q=new Queue<int>();int count=0;
  Func<int,bool> solid=n=>{var c=pixels[((int)r.y+n/size)*t.width+(int)r.x+n%size];return c.a>=224&&!(c.r>c.g*1.5&&c.r>c.b*1.2);};
  for(int n=0;n<seen.Length;n++){
   if(seen[n]||!solid(n))continue;seen[n]=true;q.Enqueue(n);int area=0;
   while(q.Count>0){int k=q.Dequeue();area++;int x=k%size,y=k/size;
    foreach(int v in new[]{x>0?k-1:-1,x<size-1?k+1:-1,y>0?k-size:-1,y<size-1?k+size:-1})
     if(v>=0&&!seen[v]&&solid(v)){seen[v]=true;q.Enqueue(v);}
   }if(area>=300)count++;
  }return count;
 }
 public static void Run(){try{
  var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/WeirdWormDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes("Assets/WeirdWormDeath.png"));
  int start=Blood(t,frames[0].rect),end=Blood(t,frames[11].rect),intact=Sections(t,frames[0].rect),sections=Sections(t,frames[11].rect);
  if(end<start+100)throw new Exception("Missing progressive seepage: "+start+" to "+end);
  if(intact!=1||sections<3)throw new Exception("Missing physical separation: "+intact+" to "+sections);
  Debug.Log("WEIRD_WORM_BLEED_PASS: body separates from "+intact+" into "+sections+" sections (blood excluded); dark-red seepage grows from "+start+" to "+end+" pixels.");
  WeirdWormAlignmentCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
