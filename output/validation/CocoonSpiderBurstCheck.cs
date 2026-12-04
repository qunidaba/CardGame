using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class CocoonSpiderBurstCheck {
 static Texture2D Read(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
 static Vector3 Anchor(Texture2D t,Rect r){
  int gl=(int)r.width,gr=-1,b=-1;
  for(int y=0;y<(int)r.height;y++)for(int x=0;x<(int)r.width;x++){
   Color32 c=t.GetPixel((int)r.x+x,(int)(r.y+r.height)-1-y);if(c.a<224)continue;b=Math.Max(b,y);
   if(c.r>110&&c.r<220&&c.g>100&&c.g<220&&c.b>110&&c.b>c.g*1.02){gl=Math.Min(gl,x);gr=Math.Max(gr,x);}
  }
  return new Vector3((gl+gr)*.5f,b,gr-gl+1);
 }
 static int Pieces(Texture2D t,Rect r){
  int size=(int)r.width;var seen=new bool[size*size];var pixels=t.GetPixels32();var q=new Queue<int>();int count=0;
  Func<int,bool> solid=n=>pixels[((int)r.y+n/size)*t.width+(int)r.x+n%size].a>=224;
  for(int n=0;n<seen.Length;n++){
   if(seen[n]||!solid(n))continue;seen[n]=true;q.Enqueue(n);int area=0;
   while(q.Count>0){int k=q.Dequeue();area++;int x=k%size,y=k/size;
    foreach(int v in new[]{x>0?k-1:-1,x<size-1?k+1:-1,y>0?k-size:-1,y<size-1?k+size:-1})
     if(v>=0&&!seen[v]&&solid(v)){seen[v]=true;q.Enqueue(v);}
   }
   if(area>=100)count++;
  }
  return count;
 }
 static int FloatingPieces(Texture2D t,Rect r){
  int size=(int)r.width;var seen=new bool[size*size];var pixels=t.GetPixels32();var q=new Queue<int>();int ground=size;
  Func<int,bool> solid=n=>pixels[((int)r.y+n/size)*t.width+(int)r.x+n%size].a>=224;
  var bottoms=new List<int>();
  for(int n=0;n<seen.Length;n++){
   if(seen[n]||!solid(n))continue;seen[n]=true;q.Enqueue(n);int area=0,bottom=size;
   while(q.Count>0){int k=q.Dequeue();area++;int x=k%size,y=k/size;bottom=Math.Min(bottom,y);
    foreach(int v in new[]{x>0?k-1:-1,x<size-1?k+1:-1,y>0?k-size:-1,y<size-1?k+size:-1})
     if(v>=0&&!seen[v]&&solid(v)){seen[v]=true;q.Enqueue(v);}
   }
   if(area>=100){bottoms.Add(bottom);ground=Math.Min(ground,bottom);}
  }
  return bottoms.Count(b=>b>ground+12);
 }
 public static void Run(){try{
  var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/CocoonSpiderIdle.png").OfType<Sprite>().OrderBy(s=>s.name).First();
  var death=AssetDatabase.LoadAllAssetsAtPath("Assets/CocoonSpiderDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var it=Read("Assets/CocoonSpiderIdle.png");var dt=Read("Assets/CocoonSpiderDeath.png");
  if(death.Length!=12||idle.rect.width!=416||idle.rect.height!=360)throw new Exception("Import count/idle crop");
  var a=Anchor(it,idle.rect);var b=Anchor(dt,death[0].rect);
  if(Math.Abs(a.z-b.z)>2||Math.Abs(b.x-death[0].pivot.x-(a.x-idle.rect.width*.5f))>.1f)throw new Exception("Initial size/origin mismatch");
  foreach(var s in death)if(s.rect.width!=960||s.rect.height!=960||Vector2.Distance(s.pivot,death[0].pivot)>.01f)throw new Exception("Burst trajectory re-centered or scaled");
  int pieces=Pieces(dt,death[5].rect);if(pieces<3)throw new Exception("Missing separated body/shell fragments: "+pieces);
  for(int i=10;i<12;i++)if(FloatingPieces(dt,death[i].rect)>0)throw new Exception("Final debris still floating in frame "+i);
  Debug.Log("COCOON_SPIDER_BURST_PASS: twelve 960px cells, matched initial cocoon, shared origin preserves trajectories, "+pieces+" separated burst fragments; every final fragment rests on ground.");
  CocoonSpiderAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
