using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class ScarecrowImportCheck {
 public static void Run() {
  try {
   var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/TutorialScarecrow.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
   if(frames.Length!=6)throw new Exception("Expected six sprite frames, got "+frames.Length);
   foreach(var frame in frames)if(frame.rect.width!=512 || frame.rect.height!=512)throw new Exception("Inconsistent sprite rectangles");
   var image=new Texture2D(2,2);image.LoadImage(System.IO.File.ReadAllBytes("Assets/TutorialScarecrow.png"));
   int minBase=int.MaxValue,maxBase=0;
   for(int i=0;i<6;i++) {
    int left=(i%3)*512,bottom=i<3?512:0;
    int foot=512,solid=0;
    for(int y=0;y<512;y++)for(int x=0;x<512;x++){var c=image.GetPixel(left+x,bottom+y);if(c.a>.85f){solid++;foot=Math.Min(foot,y);}}
    if(solid<10000)throw new Exception("Empty sprite frame "+i);
    minBase=Math.Min(minBase,foot);maxBase=Math.Max(maxBase,foot);
   }
   if(maxBase-minBase>4)throw new Exception("Base alignment varies by "+(maxBase-minBase)+" pixels");
   if(image.GetPixel(0,0).a>.01f)throw new Exception("Background is not transparent");
   Debug.Log("SCARECROW_PASS: six ordered 512px sprites, transparent background, aligned bases (variation "+(maxBase-minBase)+"px).");
   EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}
 }
}
