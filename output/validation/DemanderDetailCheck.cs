using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class DemanderDetailCheck {
 static Rect Face(Texture2D t,Rect r){
  int w=(int)r.width,h=(int)r.height;var mask=new bool[w*h];var seen=new bool[w*h];var q=new Queue<int>();int biggest=0;Rect best=new Rect();
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){Color32 c=t.GetPixel((int)r.x+x,(int)r.y+y);mask[y*w+x]=c.a>=224&&c.r>175&&c.g>165&&c.b>145;}
  for(int i=0;i<mask.Length;i++){
   if(!mask[i]||seen[i])continue;seen[i]=true;q.Enqueue(i);int n=0,l=w,right=-1,b=h,top=-1;
   while(q.Count>0){int k=q.Dequeue(),x=k%w,y=k/w;n++;l=Math.Min(l,x);right=Math.Max(right,x);b=Math.Min(b,y);top=Math.Max(top,y);
    foreach(int v in new[]{x>0?k-1:-1,x<w-1?k+1:-1,y>0?k-w:-1,y<h-1?k+w:-1})if(v>=0&&mask[v]&&!seen[v]){seen[v]=true;q.Enqueue(v);}
   }if(n>biggest){biggest=n;best=new Rect(l,b,right-l+1,top-b+1);}
  }if(biggest<100)throw new Exception("Face marker missing");return best;
 }

 public static void Run(){try{
  var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/DemanderDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  if(frames.Length!=12)throw new Exception("Frame count");
  var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes("Assets/DemanderDeath.png"));
  var faceMethod=typeof(DemanderDetailCheck).GetMethod("Face",BindingFlags.Static|BindingFlags.NonPublic);
  float firstGround=0,firstCloth=0,firstHeight=0;
  var target=new RenderTexture(960,960,24);target.Create();
  var camera=new GameObject("DetailCamera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=480;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.targetTexture=target;
  var canvas=new GameObject("DetailCanvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
  var image=new GameObject("CompleteFrame",typeof(RectTransform),typeof(Image)).GetComponent<Image>();image.transform.SetParent(canvas.transform,false);image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);image.rectTransform.sizeDelta=new Vector2(960,960);
  for(int k=0;k<12;k++){
   var s=frames[k];var r=s.rect;var face=(Rect)faceMethod.Invoke(null,new object[]{tex,r});float x=face.center.x-s.pivot.x;
   int ground=960,top=0,clothLeft=960,clothRight=-1;
   for(int y=0;y<960;y++)for(int j=0;j<960;j++){
    Color32 c=tex.GetPixel((int)r.x+j,(int)r.y+y);if(c.a<224)continue;
    ground=Math.Min(ground,y);
    top=Math.Max(top,y);
    if(c.r>60&&c.r>c.g*1.6&&c.r>c.b*1.12){clothLeft=Math.Min(clothLeft,j);clothRight=Math.Max(clothRight,j);}
    if(j<2||j>957||y<2||y>957)throw new Exception("Frame clipped: "+k);
   }
   
   
   float floor=ground-s.pivot.y;if(k==0)firstGround=floor;else if(Math.Abs(floor-firstGround)>2)throw new Exception("Ground moves: "+k);
   float cloth=(clothLeft+clothRight)*.5f-s.pivot.x;
   if(k==0){firstCloth=cloth;firstHeight=top-ground+1;}else if(Math.Abs(cloth-firstCloth)>2)throw new Exception("Robe drifts sideways: "+k);
   if(k>=10&&(top-ground+1)>firstHeight*.6f)throw new Exception("Robe has not collapsed");
   Debug.Log("DETAIL_FRAME "+k+" head="+x+" ground="+floor);
   if(new[]{0,5,7,11}.Contains(k)){
    image.sprite=s;image.rectTransform.pivot=s.pivot/960;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;var p=new Texture2D(960,960,TextureFormat.RGBA32,false);p.ReadPixels(new Rect(0,0,960,960),0,0);p.Apply();File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath),"DemanderDeathPreview_"+k.ToString("00")+".png"),p.EncodeToPNG());RenderTexture.active=null;
   }
  }
  Debug.Log("DEMANDER_DETAIL_PASS: 12 complete sprites, mask retained, stable ground and robe center, collapsed final cloth pile, no clipping.");
  DemanderAnimationCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}

