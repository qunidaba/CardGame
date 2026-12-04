using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class HolyHammerGuardAlignmentCheck {
 static Rect Bounds(Texture2D t,Rect r){int l=(int)r.width,right=-1,b=(int)r.height,top=-1;for(int y=0;y<r.height;y++)for(int x=0;x<r.width;x++){Color32 c=t.GetPixel((int)r.x+x,(int)r.y+y);if(c.a<224)continue;l=Math.Min(l,x);right=Math.Max(right,x);b=Math.Min(b,y);top=Math.Max(top,y);}if(right<l)throw new Exception("Empty guard frame");return Rect.MinMaxRect(l,b,right+1,top+1);}
 static Texture2D Read(string path){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(path));return t;}
 public static void Run(){try{
  var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/HolyHammerGuardDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/HolyHammerGuardIdle.png").OfType<Sprite>().OrderBy(s=>s.name).First();
  var tex=Read("Assets/HolyHammerGuardDeath.png");var idleTex=Read("Assets/HolyHammerGuardIdle.png");var original=Bounds(idleTex,idle.rect);
  if(frames.Length!=12)throw new Exception("Death count");float ground=original.yMin-idle.pivot.y;
  for(int i=0;i<12;i++){
   var s=frames[i];var b=Bounds(tex,s.rect);
   if(s.rect.width!=960||s.rect.height!=960||b.xMin<2||b.yMin<2||b.xMax>958||b.yMax>958)throw new Exception("Frame clipping/geometry: "+i);
   if(Math.Abs((b.yMin-s.pivot.y)-ground)>2)throw new Exception("Ground drift: "+i);
   if(i==0&&(Math.Abs(b.height-original.height)>2||Math.Abs((b.center.x-s.pivot.x)-(original.center.x-idle.pivot.x))>2))throw new Exception("Idle/death scale or center mismatch");
  }
  var target=new RenderTexture(960,960,24);target.Create();var cam=new GameObject("GuardCamera",typeof(Camera)).GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=480;cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;cam.targetTexture=target;
  var canvas=new GameObject("GuardCanvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=10;
  var image=new GameObject("GuardArt",typeof(RectTransform),typeof(Image)).GetComponent<Image>();image.transform.SetParent(canvas.transform,false);image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);image.rectTransform.sizeDelta=new Vector2(960,960);
  foreach(int i in new[]{0,4,7,11}){
   image.sprite=frames[i];image.rectTransform.pivot=frames[i].pivot/960;Canvas.ForceUpdateCanvases();cam.Render();RenderTexture.active=target;var p=new Texture2D(960,960,TextureFormat.RGBA32,false);p.ReadPixels(new Rect(0,0,960,960),0,0);p.Apply();File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath),"HolyHammerGuardPreview_"+i.ToString("00")+".png"),p.EncodeToPNG());RenderTexture.active=null;
  }
  Debug.Log("HOLY_HAMMER_GUARD_ALIGNMENT_PASS: 12 full frames, no clipping, initial height/center matched to idle, ground stable within2nativepixels.");
  HolyHammerGuardAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
