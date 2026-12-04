using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class GoblinWizardStaffArcCheck {
 static Vector2 Crystal(Texture2D t,Sprite s){double x=0,y=0;int n=0;var r=s.rect;
  for(int j=0;j<r.height;j++)for(int i=0;i<r.width;i++){
   Color32 c=t.GetPixel((int)r.x+i,(int)r.y+j);
   if(c.a>=224&&c.g>160&&c.b>150&&c.r<c.g*.8){x+=i;y+=j;n++;}
  }if(n<30)throw new Exception("Crystal missing");return new Vector2((float)(x/n)-s.pivot.x,(float)(y/n)-s.pivot.y);
 }
 static Vector2 Base(Texture2D t,Sprite s){var r=s.rect;int bottom=(int)r.height;
  Func<Color32,bool> wood=c=>c.a>=224&&c.r>c.g*1.15&&c.g>c.b*1.3&&c.r<210&&c.g<150;
  for(int j=0;j<r.height;j++)for(int i=0;i<r.width;i++)if(wood(t.GetPixel((int)r.x+i,(int)r.y+j)))bottom=Math.Min(bottom,j);
  double x=0,y=0;int n=0;
  for(int j=bottom;j<=bottom+6;j++)for(int i=0;i<r.width;i++)if(wood(t.GetPixel((int)r.x+i,(int)r.y+j))){x+=i;y+=j;n++;}
  if(n<5)throw new Exception("Staff base missing");return new Vector2((float)(x/n)-s.pivot.x,(float)(y/n)-s.pivot.y);
 }
 public static void Run(){try{
  var f=AssetDatabase.LoadAllAssetsAtPath("Assets/GoblinWizardDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
  var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes("Assets/GoblinWizardDeath.png"));
  var root=Base(t,f[0]);var v=Crystal(t,f[0])-root;float length=v.magnitude;int[] degrees={0,0,0,5,12,24,40,60,80,90,90,90};
  for(int i=0;i<12;i++){
   float a=degrees[i]*Mathf.Deg2Rad;var expected=root+new Vector2(v.x*Mathf.Cos(a)+v.y*Mathf.Sin(a),-v.x*Mathf.Sin(a)+v.y*Mathf.Cos(a));
   var actual=Crystal(t,f[i]);
   if(Vector2.Distance(expected,actual)>length*.16f)throw new Exception("Staff jumps off its fixed-base arc in frame "+i+": error "+Vector2.Distance(expected,actual)+" length "+length);
  }
  Debug.Log("GOBLIN_WIZARD_STAFF_ARC_PASS: crystal follows clockwise fixed-base rotation through intermediate angles instead of translating across the character.");
  GoblinWizardDirectionCheck.Run();
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}
