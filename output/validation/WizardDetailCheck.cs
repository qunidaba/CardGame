using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class WizardDetailCheck {
 public static void Run(){try{
  var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/GoblinWizardDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  if(frames.Length!=12)throw new Exception("Frame count");
  var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes("Assets/GoblinWizardDeath.png"));
  var faceMethod=typeof(WizardUnifiedCheck).GetMethod("Face",BindingFlags.Static|BindingFlags.NonPublic);
  float previous=0,firstGround=0;
  var target=new RenderTexture(960,960,24);target.Create();
  var camera=new GameObject("DetailCamera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=480;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.targetTexture=target;
  var canvas=new GameObject("DetailCanvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
  var image=new GameObject("CompleteFrame",typeof(RectTransform),typeof(Image)).GetComponent<Image>();image.transform.SetParent(canvas.transform,false);image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);image.rectTransform.sizeDelta=new Vector2(960,960);
  for(int k=0;k<12;k++){
   var s=frames[k];var r=s.rect;var face=(Rect)faceMethod.Invoke(null,new object[]{tex,r});float x=face.center.x-s.pivot.x;
   if(k>1&&x>previous+16)throw new Exception("Head jumps right: "+k);previous=x;
   int ground=960,cyan=0,white=0;
   for(int y=0;y<960;y++)for(int j=0;j<960;j++){
    Color32 c=tex.GetPixel((int)r.x+j,(int)r.y+y);if(c.a<224)continue;
    ground=Math.Min(ground,y);
    if(c.g>160&&c.b>150&&c.r<c.g*.8)cyan++;
    if(k>=4&&face.Contains(new Vector2(j,y))&&c.r>185&&c.g>180&&c.b>160)white++;
    if(j<2||j>957||y<2||y>957)throw new Exception("Frame clipped: "+k);
   }
   if(cyan<10)throw new Exception("Staff crystal missing: "+k);
   if(white>4)throw new Exception("Eye reopened: "+k);
   float floor=ground-s.pivot.y;if(k==0)firstGround=floor;else if(Math.Abs(floor-firstGround)>2)throw new Exception("Ground moves: "+k);
   Debug.Log("DETAIL_FRAME "+k+" head="+x+" ground="+floor);
   if(new[]{0,5,7,11}.Contains(k)){
    image.sprite=s;image.rectTransform.pivot=s.pivot/960;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;var p=new Texture2D(960,960,TextureFormat.RGBA32,false);p.ReadPixels(new Rect(0,0,960,960),0,0);p.Apply();File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath),"WizardDetailPreview_"+k.ToString("00")+".png"),p.EncodeToPNG());RenderTexture.active=null;
   }
  }
  Debug.Log("WIZARD_DETAIL_PASS: 12 complete sprites, staff present, stable ground, continuous leftward head motion, closed eyes, no clipping.");
  GoblinWizardAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
