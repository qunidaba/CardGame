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
public static class DevourerCheck {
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
 public static void Run(){try{
  var idle=Frames("DevourerIdle",6);var death=Frames("DevourerDeath",12);
  var ti=Read("DevourerIdle");var td=Read("DevourerDeath");var start=Bounds(ti,idle[0]);
  foreach(var s in idle){var b=Bounds(ti,s);if(Math.Abs(b.yMin-100)>2||Math.Abs(b.height-start.height)>start.height*.15f||Math.Abs(b.width-start.width)>start.width*.15f)throw new Exception("Idle origin/size drift");}
  foreach(var s in death)if(Math.Abs(Bounds(td,s).yMin-100)>2)throw new Exception("Death ground moved");
  Equal(ti,idle[0],td,death[0]);Equal(td,death[9],td,death[10]);Equal(td,death[10],td,death[11]);
  var final=Bounds(td,death[11]);if(final.height>start.height*.7f||final.width<start.width*.9f)throw new Exception("Final body did not collapse into broad husk");
  var root=(Dictionary<string,object>)MiniJson.Deserialize(File.ReadAllText("Assets/Enemies.json"));
  var cfg=((List<object>)root["enemies"]).Cast<Dictionary<string,object>>().Single(d=>Convert.ToInt32(d["id"])==12);
  if((string)cfg["deathImage"]!="Enemies/DevourerDeath"||(string)cfg["image"]!="Enemies/12"||Convert.ToInt32(cfg["frameRate"])!=6||Convert.ToInt32(cfg["deathFrameRate"])!=8)throw new Exception("Config not connected");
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
  var data=new EnemyData{deathImage="Enemies/DevourerDeath",deathFrameRate=8};
  var clone=(EnemyData)typeof(Roguelike.RunDirector).GetMethod("CloneEnemy",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{data});
  if(clone.deathImage!=data.deathImage||clone.deathFrameRate!=8)throw new Exception("Strengthened clone lost animation");
  Debug.Log("DEVOURER_PASS: 6 idle/12 death sprites, fixed geometry/ground, no haze/clipping, exact idle-to-death transition, stable collapsed final frames, config linked, 1.5s death +0.3s hold, fallback and strengthened clone valid.");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}

