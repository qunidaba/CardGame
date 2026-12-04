using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Roguelike.Data;
public static class AngrySkullCheck {
 static BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static Sprite[] Frames(string file,int count){
  var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/"+file+".png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  if(frames.Length!=count)throw new Exception(file+" frame count");
  foreach(var s in frames)if(s.rect.size!=new Vector2(640,640)||s.pivot!=new Vector2(320,320))throw new Exception(file+" frame geometry changes");
  return frames;
 }
 static Texture2D Read(string file){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes("Assets/"+file+".png"));return t;}
 static Rect Bounds(Texture2D t,Sprite s){
  int l=640,r=-1,b=640,top=-1;
  for(int y=0;y<640;y++)for(int x=0;x<640;x++){
   Color32 c=t.GetPixel((int)s.rect.x+x,(int)s.rect.y+y);if(c.a==0)continue;
   if(c.a!=255)throw new Exception("Semi-transparent haze remains");
   if(x<2||x>637||y<2||y>637)throw new Exception("Clipped frame");
   l=Math.Min(l,x);r=Math.Max(r,x);b=Math.Min(b,y);top=Math.Max(top,y);
  }if(r<l)throw new Exception("Empty frame");return Rect.MinMaxRect(l,b,r+1,top+1);
 }
 static void Equal(Texture2D a,Sprite sa,Texture2D b,Sprite sb){
  var aa=a.GetPixels((int)sa.rect.x,(int)sa.rect.y,640,640);var bb=b.GetPixels((int)sb.rect.x,(int)sb.rect.y,640,640);
  for(int i=0;i<aa.Length;i++)if(aa[i]!=bb[i])throw new Exception("State boundary mismatch");
 }
 static bool Bone(Color32 c)=>c.a==255&&c.r>60&&c.r<240&&c.g>50&&c.b>50&&c.b>=c.g*.6&&c.r>=c.g*.9&&c.r<c.g*1.6;
 static Rect BoneBounds(Texture2D t,Sprite s){
  int l=640,b=640,r=0,top=0;
  for(int y=0;y<640;y++)for(int x=0;x<640;x++)if(Bone(t.GetPixel((int)s.rect.x+x,(int)s.rect.y+y))){l=Math.Min(l,x);r=Math.Max(r,x);b=Math.Min(b,y);top=Math.Max(top,y);}
  return Rect.MinMaxRect(l,b,r+1,top+1);
 }
 static int BonePieceCount(Texture2D t,Sprite s){
  var mask=new bool[640*640];var seen=new bool[mask.Length];var queue=new Queue<int>();int pieces=0;
  for(int y=0;y<640;y++)for(int x=0;x<640;x++)mask[y*640+x]=Bone(t.GetPixel((int)s.rect.x+x,(int)s.rect.y+y));
  for(int i=0;i<mask.Length;i++){
   if(!mask[i]||seen[i])continue;seen[i]=true;queue.Enqueue(i);int count=0;
   while(queue.Count>0){int k=queue.Dequeue(),x=k%640,y=k/640;count++;foreach(int n in new[]{x>0?k-1:-1,x<639?k+1:-1,y>0?k-640:-1,y<639?k+640:-1})if(n>=0&&mask[n]&&!seen[n]){seen[n]=true;queue.Enqueue(n);}}
   if(count>100)pieces++;
  }return pieces;
 }
 static void CheckSkullMotion(Texture2D ti,Sprite[] idle,Texture2D td,Sprite[] death){
  var reference=BoneBounds(ti,idle[0]);
  foreach(var s in idle){Bounds(ti,s);var r=BoneBounds(ti,s);if(Math.Abs(r.center.x-reference.center.x)>2||Math.Abs(r.width-reference.width)>8||Math.Abs(r.height-reference.height)>8||Math.Abs(r.yMin-reference.yMin)>8)throw new Exception("Cranium jitter/scale");}
  float last=220;
  for(int i=0;i<death.Length;i++){
   // The restored version recoils upward while tilting before its descent.
   var opaque=Bounds(td,death[i]);var r=BoneBounds(td,death[i]);if(i>=4&&i<6&&r.yMin>last+2)throw new Exception("Skull reverses fall");last=r.yMin;
   if(i>=9&&(r.yMin<80||r.yMin>115))throw new Exception("Fragments not on ground");
   int fire=0;for(int y=0;y<640;y++)for(int x=0;x<640;x++){Color32 c=td.GetPixel((int)death[i].rect.x+x,(int)death[i].rect.y+y);if(c.a==255&&c.r>=240&&c.g>50&&c.b<c.g*.6f)fire++;}
   if(i>=5&&fire>0)throw new Exception("Fire remains after extinction "+i);
  }
  // Unequal irregular pieces can touch or overlap naturally after falling.
  var sfinal=death[11];var mask=new bool[640*640];var seen=new bool[mask.Length];var queue=new Queue<int>();var pieces=new List<Vector2>();
  for(int y=0;y<640;y++)for(int x=0;x<640;x++)mask[y*640+x]=Bone(td.GetPixel((int)sfinal.rect.x+x,(int)sfinal.rect.y+y));
  for(int i=0;i<mask.Length;i++){
   if(!mask[i]||seen[i])continue;queue.Enqueue(i);seen[i]=true;int count=0,bottom=640;
   while(queue.Count>0){int k=queue.Dequeue(),x=k%640,y=k/640;count++;bottom=Math.Min(bottom,y);foreach(int n in new[]{x>0?k-1:-1,x<639?k+1:-1,y>0?k-640:-1,y<639?k+640:-1})if(n>=0&&mask[n]&&!seen[n]){seen[n]=true;queue.Enqueue(n);}}
   if(count>100)pieces.Add(new Vector2(count,bottom));
  }
  Debug.Log("SKULL_PIECE_BOTTOMS: "+string.Join(",",pieces.Select(p=>p.y.ToString()).ToArray()));
  if(pieces.Count<7||pieces.Count>10)throw new Exception("Added bone fragments missing, got "+pieces.Count);
  if(pieces.Max(p=>p.x)/pieces.Min(p=>p.x)<4f)throw new Exception("Fragments remain too uniform");
  var scatter=BoneBounds(td,sfinal);
  if(scatter.height>Bounds(ti,idle[0]).height*.65f)throw new Exception("Fragments still stand in skull formation");
 }
 public static void Run(){try{
  var idle=Frames("AngrySkullIdle",6);var death=Frames("AngrySkullDeath",12);
  var ti=Read("AngrySkullIdle");var td=Read("AngrySkullDeath");var start=Bounds(ti,idle[0]);
  CheckSkullMotion(ti,idle,td,death);
  int breakupPieces=BonePieceCount(td,death[6]);
  Debug.Log("SKULL_FRAME7_PIECES: "+breakupPieces);
  if(breakupPieces<7)throw new Exception("Frame7 missing added fragments");
  Equal(ti,idle[0],td,death[0]);Equal(td,death[9],td,death[10]);Equal(td,death[10],td,death[11]);
  var root=(Dictionary<string,object>)MiniJson.Deserialize(File.ReadAllText("Assets/Enemies.json"));
  var cfg=((List<object>)root["enemies"]).Cast<Dictionary<string,object>>().Single(d=>Convert.ToInt32(d["id"])==13);
  if((string)cfg["deathImage"]!="Enemies/AngrySkullDeath"||(string)cfg["image"]!="Enemies/13"||Convert.ToInt32(cfg["frameRate"])!=6||Convert.ToInt32(cfg["deathFrameRate"])!=8)throw new Exception("Config not connected");
  var go=new GameObject("Devourer",typeof(RectTransform),typeof(EnemySlotUI));var slot=go.GetComponent<EnemySlotUI>();slot.Build(null,null,null,220,300,new Vector2(120,120));go.SetActive(false);
  var art=(Image)typeof(EnemySlotUI).GetField("artwork",Flags).GetValue(slot);art.sprite=idle[0];typeof(EnemySlotUI).GetField("frames",Flags).SetValue(slot,idle);
  slot.SetDeathAnimation(null,8);if(slot.HasDeathAnimation||slot.PlayDeathAnimation().MoveNext())throw new Exception("Missing asset fallback");
  slot.SetDeathAnimation(death,8);int count=0;float duration=0;var routine=slot.PlayDeathAnimation();
  while(routine.MoveNext()){
   if(art.sprite!=death[Math.Min(count,11)])throw new Exception("Death frame order");
   var time=(float)typeof(WaitForSeconds).GetField("m_Seconds",Flags).GetValue(routine.Current);
   if(Math.Abs(time-(count==12?.3f:.125f))>.001f)throw new Exception("Death frame/hold timing");duration+=time;count++;
  }
  if(count!=13||Math.Abs(duration-1.8f)>.001f||slot.PlayDeathAnimation().MoveNext())throw new Exception("Death replay/duration");
  var data=new EnemyData{deathImage="Enemies/AngrySkullDeath",deathFrameRate=8};
  var clone=(EnemyData)typeof(Roguelike.RunDirector).GetMethod("CloneEnemy",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{data});
  if(clone.deathImage!=data.deathImage||clone.deathFrameRate!=8)throw new Exception("Strengthened clone lost animation");
  Debug.Log("ANGRY_SKULL_PASS: 6 idle/12 death sprites, fixed geometry, registered floating cranium, fire extinguishes, grounded bone pieces, no haze/clipping, exact idle-to-death transition, config linked, 1.5s death +0.3s hold, fallback and strengthened clone valid.");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}


