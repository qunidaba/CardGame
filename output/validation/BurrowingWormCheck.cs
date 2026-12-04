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
public static class BurrowingWormCheck {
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
 static Vector3 Mouth(Texture2D t,Sprite s){
  float x=0,y=0,n=0;for(int j=0;j<640;j++)for(int i=0;i<640;i++){
   Color32 c=t.GetPixel((int)s.rect.x+i,(int)s.rect.y+j);
   if(c.a==255&&c.r>55&&c.r>c.g*1.6&&c.r>c.b*1.25&&c.b>=c.g*.9){x+=i;y+=j;n++;}
  }return n>0?new Vector3(x/n,y/n,n):Vector3.zero;
 }
 static void OneShot(EnemySlotUI slot,Image art,Sprite[] set,bool hold,Sprite[] idle){
  art.sprite=set[0];var routine=(IEnumerator)typeof(EnemySlotUI).GetMethod("OneShotRoutine",Flags).Invoke(slot,new object[]{set,hold,idle});int n=0;
  while(routine.MoveNext()){
   if(art.sprite!=set[n])throw new Exception("State frame order");
   float time=(float)typeof(WaitForSeconds).GetField("m_Seconds",Flags).GetValue(routine.Current);if(Math.Abs(time-.125f)>.001f)throw new Exception("State timing");n++;
  }
  if(n!=set.Length-1||art.sprite!=(hold?set.Last():idle[0]))throw new Exception("Burrow hold/emerge loop transition");
 }
 public static void Run(){try{
  var idle=Frames("WormIdle",6);var death=Frames("WormDeath",12);var burrow=Frames("WormBurrow",8);var emerge=Frames("WormEmerge",8);
  var ti=Read("WormIdle");var td=Read("WormDeath");var tb=Read("WormBurrow");var te=Read("WormEmerge");
  var textureSets=new[]{ti,td,tb,te};var spriteSets=new[]{idle,death,burrow,emerge};
  float firstHeight=Bounds(ti,idle[0]).height;
  for(int set=0;set<4;set++){
   float previous=set==2?1000:0;
   for(int i=0;i<spriteSets[set].Length;i++){
    var b=Bounds(textureSets[set],spriteSets[set][i]);if(Math.Abs(b.yMin-100)>2)throw new Exception("Ground moved "+set+"/"+i);
    if(set==0&&Math.Abs(b.height-firstHeight)>firstHeight*.15f)throw new Exception("Idle resizing");
    if(set==2&&b.height>previous+3)throw new Exception("Burrow reverses direction");
    previous=b.height;
   }
  }
  if(Bounds(tb,burrow.Last()).height>60||Bounds(te,emerge[0]).height>60)throw new Exception("Worm remains above ground");
  if(Bounds(td,death.Last()).height<130)throw new Exception("Dead body disappeared into hole");
  var diveMouth=Mouth(tb,burrow[2]);
  if(diveMouth.z<100||diveMouth.y>Bounds(tb,burrow[2]).center.y)throw new Exception("Mouth does not lead downward dive");
  if(Mouth(tb,burrow[3]).z>Mouth(tb,burrow[0]).z*.05f)throw new Exception("Head remains above ground after dive");
  if(Bounds(te,emerge[3]).height<Bounds(te,emerge[4]).height+40)throw new Exception("No recoil compression after breakout");
  if(Mouth(te,emerge[3]).x<Mouth(ti,idle[0]).x+50)throw new Exception("Head does not recoil backward");
  Equal(ti,idle[0],td,death[0]);Equal(ti,idle[0],tb,burrow[0]);Equal(ti,idle[0],te,emerge.Last());Equal(tb,burrow.Last(),te,emerge[0]);
  var root=(Dictionary<string,object>)MiniJson.Deserialize(File.ReadAllText("Assets/Enemies.json"));
  var cfg=((List<object>)root["enemies"]).Cast<Dictionary<string,object>>().Single(d=>Convert.ToInt32(d["id"])==14);
  if((string)cfg["deathImage"]!="Enemies/BurrowingWormDeath"||(string)cfg["image"]!="Enemies/14"||(string)cfg["burrowImage"]!="Enemies/14_burrow"||(string)cfg["emergeImage"]!="Enemies/14_emerge"||Convert.ToInt32(cfg["frameRate"])!=8)throw new Exception("Config not connected");
  var go=new GameObject("Worm",typeof(RectTransform),typeof(EnemySlotUI));var slot=go.GetComponent<EnemySlotUI>();slot.Build(null,null,null,220,300,new Vector2(120,120));go.SetActive(false);
  var art=(Image)typeof(EnemySlotUI).GetField("artwork",Flags).GetValue(slot);typeof(EnemySlotUI).GetField("frameRate",Flags).SetValue(slot,8f);
  OneShot(slot,art,burrow,true,null);OneShot(slot,art,emerge,false,idle);
  typeof(EnemySlotUI).GetField("frames",Flags).SetValue(slot,idle);slot.SetDeathAnimation(death,8);int count=0;float duration=0;var deathRoutine=slot.PlayDeathAnimation();
  while(deathRoutine.MoveNext()){
   if(art.sprite!=death[Math.Min(count,11)])throw new Exception("Death frame order");
   duration+=(float)typeof(WaitForSeconds).GetField("m_Seconds",Flags).GetValue(deathRoutine.Current);count++;
  }
  if(count!=13||Math.Abs(duration-1.8f)>.001f||slot.PlayDeathAnimation().MoveNext())throw new Exception("Death timing/replay");
  Debug.Log("BURROWING_WORM_PASS: 6/12/8/8 imported sprites; downward head-first dive; backward impact recoil and compression; shared ground; no haze/clipping; exact boundaries; burrow hold, emerge returns to idle; death 1.5s +0.3s hold.");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
