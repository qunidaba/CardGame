using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Roguelike.Data;
public static class BakeWizardUnified {
 static float F(Dictionary<string,object> d,string k)=>Convert.ToSingle(d[k]);
 static Image Picture(string name,Transform parent,Sprite sprite){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var im=go.GetComponent<Image>();im.sprite=sprite;im.raycastTarget=false;var rt=im.rectTransform;rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.pivot=new Vector2(sprite.pivot.x/sprite.rect.width,sprite.pivot.y/sprite.rect.height);rt.sizeDelta=sprite.rect.size;return im;}
 public static void Run(){try{
  var root=(Dictionary<string,object>)MiniJson.Deserialize(File.ReadAllText("Assets/WizardBakeCalibration.json"));
  var d=((List<object>)root["enemies"]).Cast<Dictionary<string,object>>().Single(e=>Convert.ToInt32(e["id"])==16);
  var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/GoblinWizardDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var staff=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/GoblinWizardDeathStaff.png");var angles=((List<object>)d["deathPropAngles"]).Select(Convert.ToSingle).ToArray();
  const int cell=960;var target=new RenderTexture(cell,cell,24,RenderTextureFormat.ARGB32){antiAliasing=1};target.Create();
  var camera=new GameObject("BakeCamera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=cell*.5f;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.targetTexture=target;
  var canvas=new GameObject("BakeCanvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
  var actor=new GameObject("Actor",typeof(RectTransform)).GetComponent<RectTransform>();actor.SetParent(canvas.transform,false);actor.anchorMin=actor.anchorMax=actor.pivot=new Vector2(.5f,.5f);actor.sizeDelta=new Vector2(cell,cell);actor.anchoredPosition=Vector2.zero;
  var prop=Picture("Staff",actor,staff);prop.rectTransform.sizeDelta=staff.rect.size*F(d,"deathPropScale");prop.rectTransform.anchoredPosition=new Vector2(F(d,"deathPropOffsetX"),F(d,"deathPropOffsetY"));
  var body=Picture("Body",actor,frames[0]);body.rectTransform.anchoredPosition=Vector2.zero;
  // Bake the staff over the body, including during the fall; gameplay still
  // receives one combined sprite per frame, with no separate prop renderer.
  prop.transform.SetAsLastSibling();
  var sourceBody=new Texture2D(2,2);sourceBody.LoadImage(File.ReadAllBytes("Assets/GoblinWizardDeath.png"));
  var faceMethod=typeof(WizardUnifiedCheck).GetMethod("Face",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
  var firstFace=(Rect)faceMethod.Invoke(null,new object[]{sourceBody,frames[0].rect});float startHead=firstFace.center.x-frames[0].pivot.x;
  // Register the body along one leftward fall trajectory; do not drag the staff
  // with it or let generated framing offsets snap the head right after landing.
  float[] headOffsets={0,0,-30,-58,-88,-133,-173,-198,-213,-213,-213,-213};
  var atlas=new Texture2D(cell*4,cell*3,TextureFormat.RGBA32,false);var frame=new Texture2D(cell,cell,TextureFormat.RGBA32,false);
  var dir=Path.GetDirectoryName(Application.dataPath);
  for(int i=0;i<12;i++){
   body.sprite=frames[i];body.rectTransform.pivot=new Vector2(frames[i].pivot.x/cell,frames[i].pivot.y/cell);
   var face=(Rect)faceMethod.Invoke(null,new object[]{sourceBody,frames[i].rect});
   body.rectTransform.anchoredPosition=new Vector2(startHead+headOffsets[i]-(face.center.x-frames[i].pivot.x),0);
   prop.rectTransform.localRotation=Quaternion.Euler(0,0,F(d,"deathPropRotation")-angles[i]);
   Canvas.ForceUpdateCanvases();camera.Render();var before=RenderTexture.active;RenderTexture.active=target;frame.ReadPixels(new Rect(0,0,cell,cell),0,0);frame.Apply();RenderTexture.active=before;
   atlas.SetPixels32(i%4*cell,(2-i/4)*cell,cell,cell,frame.GetPixels32());
   if(new[]{0,4,5,6,7,8,9,11}.Contains(i))File.WriteAllBytes(Path.Combine(dir,"WizardUnifiedPreview_"+i.ToString("00")+".png"),frame.EncodeToPNG());
  }
  atlas.Apply();File.WriteAllBytes(Path.Combine(dir,"WizardUnifiedDeath.png"),atlas.EncodeToPNG());
  Debug.Log("WIZARD_UNIFIED_BAKE_PASS: twelve complete body+staff frames, same fixed rotation origin and whole-frame pivot; transparent 3840x2880 atlas exported.");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
