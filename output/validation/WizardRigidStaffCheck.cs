using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Roguelike.Data;
public static class WizardRigidStaffCheck {
 static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static Vector2 Cyan(Texture2D t,Rect r){double x=0,y=0;int n=0;
  for(int j=0;j<r.height;j++)for(int i=0;i<r.width;i++){Color32 c=t.GetPixel((int)r.x+i,(int)r.y+j);if(c.a>=224&&c.g>160&&c.b>150&&c.r<c.g*.8){x+=i+.5;y+=j+.5;n++;}}
  if(n<10)throw new Exception("Missing crystal");return new Vector2((float)(x/n),(float)(y/n));
 }
 static Texture2D Read(string p){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(p));return t;}
 static void Capture(Camera camera,RenderTexture rt,int frame){Canvas.ForceUpdateCanvases();camera.Render();var before=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath),"WizardStaffPreview_"+frame.ToString("00")+".png"),t.EncodeToPNG());RenderTexture.active=before;UnityEngine.Object.DestroyImmediate(t);}
 public static void Run(){try{
  var root=(Dictionary<string,object>)MiniJson.Deserialize(File.ReadAllText("Assets/Enemies.json"));
  var dict=((List<object>)root["enemies"]).Cast<Dictionary<string,object>>().Single(d=>Convert.ToInt32(d["id"])==16);
  var data=(EnemyData)typeof(ConfigLoader).GetMethod("ParseEnemy",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{dict});
  if(data.deathPropImage!="Enemies/GoblinWizardDeathStaff"||data.deathPropAngles.Count!=12)throw new Exception("Prop config not parsed");
  var clone=(EnemyData)typeof(Roguelike.RunDirector).GetMethod("CloneEnemy",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{data});
  if(clone.deathPropImage!=data.deathPropImage||clone.deathPropScale!=data.deathPropScale||clone.deathPropRotation!=data.deathPropRotation||clone.deathPropOffsetX!=data.deathPropOffsetX||clone.deathPropOffsetY!=data.deathPropOffsetY||ReferenceEquals(clone.deathPropAngles,data.deathPropAngles)||!clone.deathPropAngles.SequenceEqual(data.deathPropAngles))throw new Exception("Prop config clone lost fields");
  var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/GoblinWizardIdle.png").OfType<Sprite>().OrderBy(s=>s.name).First();
  var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/GoblinWizardDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/GoblinWizardDeathStaff.png");
  var tex=Read("Assets/GoblinWizardDeath.png");
  for(int k=0;k<frames.Length;k++){
   var r=frames[k].rect;int cyan=0,white=0;
   var face=(Rect)typeof(GoblinWizardDirectionCheck).GetMethod("Face",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{tex,r});
   for(int y=(int)r.y;y<r.y+r.height;y++)for(int x=(int)r.x;x<r.x+r.width;x++){Color32 c=tex.GetPixel(x,y);if(c.a<224)continue;if(c.g>160&&c.b>150&&c.r<c.g*.8)cyan++;if(face.Contains(new Vector2(x-r.x,y-r.y))&&c.r>185&&c.g>180&&c.b>160)white++;}
   if(cyan>4)throw new Exception("Baked staff still present "+k);
   if(k>=5&&white>4)throw new Exception("Eye reopened "+k);
  }
  var camera=new GameObject("PreviewCamera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=384;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.07f,.08f,.12f,1);var render=new RenderTexture(1024,768,24);camera.targetTexture=render;
  var canvas=new GameObject("PreviewCanvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
  var go=new GameObject("Wizard",typeof(RectTransform),typeof(EnemySlotUI));go.transform.SetParent(canvas.transform,false);var slot=go.GetComponent<EnemySlotUI>();slot.Build(null,null,null,400,500,new Vector2(331,401));
  typeof(EnemySlotUI).GetProperty("Data").SetValue(slot,data,null);typeof(EnemySlotUI).GetField("frames",Private).SetValue(slot,new[]{idle});
  var art=(Image)typeof(EnemySlotUI).GetField("artwork",Private).GetValue(slot);art.sprite=idle;
  foreach(Transform child in go.transform)if(child.gameObject!=art.gameObject)child.gameObject.SetActive(false);
  slot.SetDeathAnimation(frames,8,sprite);var routine=slot.PlayDeathAnimation();var advance=typeof(EnemySlotUI).GetMethod("AdvanceDeathProp",Private);
  Vector3 pivot=Vector3.zero,initialVector=Vector3.zero;Vector2 size=Vector2.zero;float duration=0,last=0;int count=0;
  var staffTex=Read("Assets/GoblinWizardDeathStaff.png");var crystalLocal=(Cyan(staffTex,sprite.rect)-sprite.pivot)*data.deathPropScale;
  var idleTex=Read("Assets/GoblinWizardIdle.png");var referenceCrystal=Cyan(idleTex,idle.rect)-idle.rect.size*.5f;
  while(routine.MoveNext()){
   var prop=(Image)typeof(EnemySlotUI).GetField("deathProp",Private).GetValue(slot);if(prop==null)throw new Exception("No prop Image");var rt=prop.rectTransform;
   if(count==0){pivot=rt.anchoredPosition;size=rt.sizeDelta;initialVector=rt.localRotation*(Vector3)crystalLocal;if(Vector3.Distance(pivot+initialVector,referenceCrystal)>1.1f)throw new Exception("Initial staff fails to match idle: "+Vector3.Distance(pivot+initialVector,referenceCrystal));}
   if(Vector3.Distance(rt.anchoredPosition,pivot)>.001f||Vector2.Distance(rt.sizeDelta,size)>.001f)throw new Exception("Staff translated or resized");
   float seconds=(float)typeof(WaitForSeconds).GetField("m_Seconds",Private).GetValue(routine.Current);duration+=seconds;
   if(count<12){float angle=data.deathPropAngles[count];advance.Invoke(slot,new object[]{.0625f});float half=Mathf.Lerp(last,angle,.5f);var expected=pivot+Quaternion.Euler(0,0,-half)*initialVector;var actual=(Vector3)rt.anchoredPosition+rt.localRotation*(Vector3)crystalLocal;if(Vector3.Distance(actual,expected)>.01f)throw new Exception("Arc discontinuity midpoint "+count);
    advance.Invoke(slot,new object[]{.0625f});expected=pivot+Quaternion.Euler(0,0,-angle)*initialVector;actual=(Vector3)rt.anchoredPosition+rt.localRotation*(Vector3)crystalLocal;if(Vector3.Distance(actual,expected)>.01f)throw new Exception("Arc endpoint mismatch "+count);
    if(Math.Abs((actual-pivot).magnitude-initialVector.magnitude)>.01f)throw new Exception("Staff length changed");
    last=angle;if(new[]{0,4,5,6,7,8,9,11}.Contains(count))Capture(camera,render,count);
   }else if(Math.Abs(seconds-.3f)>.001f)throw new Exception("Missing final hold");count++;
  }
  if(count!=13||Math.Abs(duration-1.8f)>.001f)throw new Exception("Death timing");
  Debug.Log("WIZARD_RIGID_STAFF_PASS: parsed/cloned prop fields, exact idle matching, fixed root and constant length, continuous clockwise arcs at midpoint and endpoint of all12frames, closed eyes and no baked duplicate staff, 1.5s plus0.3s hold.");
  WeirdWormAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
