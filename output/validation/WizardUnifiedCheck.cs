using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Roguelike.Data;
public static class WizardUnifiedCheck {
 static Rect Face(Texture2D t,Rect r){
  int w=(int)r.width,h=(int)r.height;var mask=new bool[w*h];var seen=new bool[w*h];var q=new Queue<int>();int biggest=0;Rect best=new Rect();
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){Color32 c=t.GetPixel((int)r.x+x,(int)r.y+y);mask[y*w+x]=c.a>=224&&c.g>55&&c.g>c.r*1.015&&c.g>c.b*1.15;}
  for(int i=0;i<mask.Length;i++){
   if(!mask[i]||seen[i])continue;seen[i]=true;q.Enqueue(i);int n=0,l=w,right=-1,b=h,top=-1;
   while(q.Count>0){int k=q.Dequeue(),x=k%w,y=k/w;n++;l=Math.Min(l,x);right=Math.Max(right,x);b=Math.Min(b,y);top=Math.Max(top,y);
    foreach(int v in new[]{x>0?k-1:-1,x<w-1?k+1:-1,y>0?k-w:-1,y<h-1?k+w:-1})if(v>=0&&mask[v]&&!seen[v]){seen[v]=true;q.Enqueue(v);}
   }if(n>biggest){biggest=n;best=new Rect(l,b,right-l+1,top-b+1);}
  }if(biggest<100)throw new Exception("Face marker missing");return best;
 }
 static Vector2 Cyan(Texture2D t,Rect r){double x=0,y=0;int n=0;for(int j=0;j<r.height;j++)for(int i=0;i<r.width;i++){Color32 c=t.GetPixel((int)r.x+i,(int)r.y+j);if(c.a>=224&&c.g>160&&c.b>150&&c.r<c.g*.8){x+=i+.5;y+=j+.5;n++;}}if(n<10)throw new Exception("Staff absent from combined frame");return new Vector2((float)(x/n),(float)(y/n));}
 static Texture2D Read(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
 public static void Run(){try{
  var root=(Dictionary<string,object>)MiniJson.Deserialize(File.ReadAllText("Assets/Enemies.json"));var data=((List<object>)root["enemies"]).Cast<Dictionary<string,object>>().Single(d=>Convert.ToInt32(d["id"])==16);
  if(data.Keys.Any(k=>k.StartsWith("deathProp"))||typeof(EnemyData).GetField("deathPropImage")!=null||typeof(EnemySlotUI).GetMethod("SetDeathAnimation").GetParameters().Length!=2)throw new Exception("Separate staff still active");
  var bake=(Dictionary<string,object>)MiniJson.Deserialize(File.ReadAllText("Assets/WizardBakeCalibration.json"));var cfg=((List<object>)bake["enemies"]).Cast<Dictionary<string,object>>().Single(d=>Convert.ToInt32(d["id"])==16);
  var anchor=new Vector2(Convert.ToSingle(cfg["deathPropOffsetX"]),Convert.ToSingle(cfg["deathPropOffsetY"]));var angles=((List<object>)cfg["deathPropAngles"]).Select(Convert.ToSingle).ToArray();
  var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/GoblinWizardDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();var t=Read("Assets/GoblinWizardDeath.png");
  if(frames.Length!=12)throw new Exception("Frame count");var first=Cyan(t,frames[0].rect)-new Vector2(480,480);var vector=first-anchor;float previous=0;
  for(int k=0;k<12;k++){
   var r=frames[k].rect;if(r.width!=960||r.height!=960||Vector2.Distance(frames[k].pivot,new Vector2(480,480))>.01f)throw new Exception("Frame origin changes");
   var crystal=Cyan(t,r)-new Vector2(480,480);var expected=anchor+(Vector2)(Quaternion.Euler(0,0,-angles[k])*(Vector3)vector);
   if(Vector2.Distance(crystal,expected)>2.5f)throw new Exception("Baked staff jumps from arc "+k+": "+Vector2.Distance(crystal,expected));
   var face=Face(t,r);float x=face.center.x;
   if(k>=5){int white=0;for(int j=(int)face.y;j<face.yMax;j++)for(int i=(int)face.x;i<face.xMax;i++){Color32 c=t.GetPixel((int)r.x+i,(int)r.y+j);if(c.a>=224&&c.r>185&&c.g>180&&c.b>160)white++;}if(white>4)throw new Exception("Eye reopened "+k);}
   if(k>=4&&x>previous+16)throw new Exception("Head reverses right during fall "+k);previous=x;
   if(k>=8){
    int upper=960,nose=960;
    for(int j=(int)face.y;j<face.yMax;j++)for(int i=(int)face.x;i<face.xMax;i++){
     Color32 c=t.GetPixel((int)r.x+i,(int)r.y+j);if(c.a<224||c.g<=55||c.g<=c.r*1.015||c.g<=c.b*1.15)continue;
     float y=(j-face.y)/face.height;if(y>.72f)upper=Math.Min(upper,i);if(y>.15f&&y<.6f)nose=Math.Min(nose,i);
    }
    if(upper-nose<3)throw new Exception("Final face has no left-pointing nose "+k+": "+(upper-nose));
   }
  }
  Debug.Log("WIZARD_UNIFIED_PASS: one complete atlas, no independent staff renderer/config, clockwise fixed-base arc within2.5px across all12frames, leftward head trajectory and left-pointing final nose, eyes remain closed.");
  GoblinWizardAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
