using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Roguelike.Data;
public static class HolyHammerGuardAnimationCheck {
 public static void Run(){try{
 var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/HolyHammerGuardDeath.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
 var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/HolyHammerGuardIdle.png").OfType<Sprite>().OrderBy(s=>s.name).First();
 if(frames.Length!=12)throw new Exception("Death sprite import count");
 if(AssetDatabase.LoadAllAssetsAtPath("Assets/HolyHammerGuardIdle.png").OfType<Sprite>().Count()!=6)throw new Exception("Idle count"); var go=new GameObject("Enemy",typeof(RectTransform),typeof(EnemySlotUI));var slot=go.GetComponent<EnemySlotUI>();
 slot.Build(null,null,null,220,300,new Vector2(120,120));
 var flags=BindingFlags.Instance|BindingFlags.NonPublic;
 var art=(Image)typeof(EnemySlotUI).GetField("artwork",flags).GetValue(slot);art.sprite=idle;
 typeof(EnemySlotUI).GetField("frames",flags).SetValue(slot,new[]{idle});
 slot.SetDeathAnimation(null,8);
 if(slot.HasDeathAnimation || slot.PlayDeathAnimation().MoveNext())throw new Exception("Missing animation must use fallback");
 slot.SetDeathAnimation(frames,8);var routine=slot.PlayDeathAnimation();
 int count=0;float duration=0;
 while(routine.MoveNext()){
  if(art.sprite!=frames[Math.Min(count,11)])throw new Exception("Death frame order");
  float seconds=(float)typeof(WaitForSeconds).GetField("m_Seconds",flags).GetValue(routine.Current);
  if(count==12 && Math.Abs(seconds-.3f)>.001f)throw new Exception("Missing final 0.3 second hold");
  duration+=seconds;count++;
 }
 if(count!=13 || Math.Abs(duration-1.8f)>.001f || !slot.DeathAnimationPlayed || slot.PlayDeathAnimation().MoveNext())throw new Exception("One-shot completion/timing/idempotence");
 var data=new Roguelike.Data.EnemyData{deathImage="Enemies/HolyHammerGuardDeath",deathFrameRate=8};
 var clone=(EnemyData)typeof(Roguelike.RunDirector).GetMethod("CloneEnemy",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{data});
 if(clone.deathImage!=data.deathImage || clone.deathFrameRate!=8)throw new Exception("Strengthened clone lost death configuration");
 Debug.Log("HOLY_HAMMER_GUARD_ANIMATION_PASS: twelve ordered sprites, 1.5s playback plus 0.3s hold, fallback without assets, repeat prevention and clone config preservation.");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}}
}


