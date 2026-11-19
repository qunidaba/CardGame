$root = Get-Location
$codec = [IO.File]::ReadAllText((Join-Path $root 'Assets\Scripts\Run\JourneyLootRecord.cs'))
$journey = [IO.File]::ReadAllText((Join-Path $root 'Assets\Scripts\UI\Widgets\RunJourney.cs'))
$codec = [regex]::Replace($codec,'(?m)^using .*;\r?\n','')
$journey = [regex]::Replace($journey,'(?m)^using .*;\r?\n','')
$shop = [IO.File]::ReadAllText((Join-Path $root 'Assets\Scripts\Run\ShopSystem.cs'))
$start = $shop.IndexOf('        /// <summary>购买遗物')
$end = $shop.IndexOf('        // ===== 价格', $start)
$purchaseMethods = $shop.Substring($start,$end-$start).Replace('Random.Range','UnityEngine.Random.Range')
$stubs = @'
namespace UnityEngine { public static class Random { public static int Range(int min,int max) { return min; } } }
namespace Roguelike {
 public enum Suit { Spade, Heart, Club, Diamond }
 public class RelicSystem {} public class GrantedEnchantment { public int enchantmentId; public string cardKey; } public class EventOutcome { public List<GrantedEnchantment> enchantments=new List<GrantedEnchantment>(); }
 public class ShopEntry { public string kind; public int id,price; public bool sold; }
 public class ShopEnchantEntry { public int enchantmentId,priceCustom,priceRandom; public bool sold; }
 public class RunData {
  public int Gold, RelicCap=1, PotionCap=1, BonusGold; public List<int> RelicIds { get { return Relics; } } public List<int> PotionIds { get { return Potions; } }
  public string Target; public Dictionary<string,List<int>> cardEnchantmentIds=new Dictionary<string,List<int>>();
  public List<int> Relics=new List<int>(), Potions=new List<int>();
  public List<string> battleLog=new List<string>();
  public void LogBattle(string line) { battleLog.Add(line); }
  public bool TryAddRelic(int id) { if(Relics.Count>=RelicCap||Relics.Contains(id)) return false; Relics.Add(id); Gold+=BonusGold; return true; }
  public bool TryAddPotion(int id) { if(Potions.Count>=PotionCap) return false; Potions.Add(id); return true; }
  public bool TryReplaceRelic(int oldId,int id) { if(!Relics.Remove(oldId)) return false; Relics.Add(id); return true; }
  public bool TryReplacePotion(int oldId,int id) { if(!Potions.Remove(oldId)) return false; Potions.Add(id); return true; }
  public void AddEnchantment(int rank,Suit suit,int id) { Target=GetCardKey(rank,suit); if(!cardEnchantmentIds.ContainsKey(Target)) cardEnchantmentIds[Target]=new List<int>(); if(!cardEnchantmentIds[Target].Contains(id)) cardEnchantmentIds[Target].Add(id); }
  public static string GetCardKey(int rank,Suit suit) { return suit+"_"+rank; }
 }
}
'@
$probe = @'
public static class PurchaseProbe {
 static void Check(bool ok,string message) { if(!ok) throw new Exception(message); }
 static JourneyLootRecord Read(string line) { JourneyLootRecord r; Check(JourneyLootRecord.TryDecode(line,out r),"Invalid record"); return r; }
 public static string Run() {
  var shop=new Roguelike.ShopSystem(); var run=new Roguelike.RunData {Gold=500};
  run.LogBattle("进入商店");
  var relic=new Roguelike.ShopEntry {id=7,price=40};
  Check(shop.BuyRelic(relic,run,null),"Relic purchase failed");
  var r=Read(run.battleLog[1]); Check(r.Kind=="relic"&&r.Id==7&&r.Price==40&&r.Purchase&&run.Gold==460,"Wrong relic receipt");
  int count=run.battleLog.Count;
  Check(!shop.BuyRelic(relic,run,null)&&run.battleLog.Count==count,"Sold item logged twice");
  Check(!shop.BuyRelic(new Roguelike.ShopEntry {id=9,price=999},run,null)&&run.battleLog.Count==count,"Unaffordable purchase logged");
  var replacement=new Roguelike.ShopEntry {id=8,price=10};
  Check(!shop.BuyRelic(replacement,run,null)&&run.battleLog.Count==count,"Full-slot failure logged");
  Check(shop.BuyRelic(replacement,run,null,7)&&Read(run.battleLog[2]).ReplacedId==7,"Relic replacement lost");
  var potion=new Roguelike.ShopEntry {id=3,price=15};
  Check(shop.BuyPotion(potion,run)&&Read(run.battleLog[3]).Kind=="potion","Potion receipt missing");
  var custom=new Roguelike.ShopEnchantEntry {enchantmentId=12,priceCustom=80,priceRandom=20};
  int rank; Roguelike.Suit suit;
  Check(shop.BuyEnchant(custom,run,true,14,Roguelike.Suit.Heart,out rank,out suit),"Custom enchant failed");
  r=Read(run.battleLog[4]); Check(r.CardKey=="Heart_14"&&r.Price==80&&r.Kind=="enchantment","Wrong custom card or price");
  var random=new Roguelike.ShopEnchantEntry {enchantmentId=13,priceCustom=80,priceRandom=20};
  Check(shop.BuyEnchant(random,run,false,0,Roguelike.Suit.Diamond,out rank,out suit),"Random enchant failed");
  r=Read(run.battleLog[5]); Check(r.CardKey=="Spade_2"&&r.Price==20&&rank==2&&suit==Roguelike.Suit.Spade,"Random target was not recorded");
  run.LogBattle("遭遇：哥布林");
  var nodes=RunJourney.Build(run.battleLog);
  Check(nodes.Count==2&&nodes[0].IsShop&&nodes[0].Loot.Count==5&&nodes[0].Details.Count==1,"Shop grouping or hidden metadata failed");
  var bonusRun=new Roguelike.RunData {Gold=100,BonusGold=10};
  Check(shop.BuyRelic(new Roguelike.ShopEntry {id=1,price=40},bonusRun,null),"Bonus relic failed");
  Check(Read(bonusRun.battleLog[1]).Kind=="gold"&&Read(bonusRun.battleLog[1]).Amount==10,"Acquire bonus not recorded");
  var legacy=RunJourney.Build(new[]{"进入商店（携带金币 500）","事件结果：失去 10 金币；按当前生命获得 30 金币；下场获得 100 金币"});
  var gold=RunJourney.LegacyGoldChanges(legacy[0]);
  Check(gold.Count==2&&gold[0]==-10&&gold[1]==30,"Legacy gold includes balance or future reward");
  JourneyLootRecord invalid;
  Check(!JourneyLootRecord.TryDecode("@loot1|relic|bad",out invalid),"Corrupt record accepted");
  return "Passed actual purchase-method checks: success/failure, duplicate clicks, full slots/replacement, both enchant targets, prices, bonuses, node grouping, metadata hiding and legacy gold.";
 }
}
'@
$events = [IO.File]::ReadAllText((Join-Path $root 'Assets\Scripts\Run\EventSystem.cs'))
$eventStart = $events.IndexOf('        private static void RecordOutcome(')
$eventEnd = $events.IndexOf('        /// <summary>该事件', $eventStart)
$eventMethod = $events.Substring($eventStart,$eventEnd-$eventStart)
$eventProbe = @"
namespace Roguelike { public static class EventRecordProbe {
 public static string Run() {
  var run=new RunData {Gold=90}; run.Relics.Add(7); run.Potions.Add(3); run.Potions.Add(3);
  var outcome=new EventOutcome(); outcome.enchantments.Add(new GrantedEnchantment {enchantmentId=12,cardKey="Heart_14"});
  run.AddEnchantment(14,Suit.Heart,12); RecordOutcome(run,outcome,100,new List<int>(),new List<int>{3},new Dictionary<string,List<int>>());
  int actual=0,potions=0; bool gold=false,ench=false;
  foreach(var line in run.battleLog) { JourneyLootRecord r; if(!JourneyLootRecord.TryDecode(line,out r)) throw new Exception("Invalid outcome record");
   if(r.Amount!=0) actual++; if(r.Kind=="potion"&&r.Id==3&&r.Amount==1) potions++;
   if(r.Kind=="gold"&&r.Amount==-10) gold=true;
   if(r.Kind=="enchantment"&&r.Id==12&&r.CardKey=="Heart_14") ench=true;
  }
  if(actual!=4||potions!=1||!gold||!ench||run.Potions.Count!=2) throw new Exception("Event changes or potion multiplicity incorrect");
  var pending=new RunData {Gold=100}; RecordOutcome(pending,new EventOutcome(),100,new List<int>(),new List<int>(),new Dictionary<string,List<int>>());
  foreach(var line in pending.battleLog) { JourneyLootRecord r; JourneyLootRecord.TryDecode(line,out r); if(r.Amount!=0) throw new Exception("Pending reward recorded before acquisition"); }
  return "Passed event outcome checks: exact gold delta, added relic, duplicate-potion difference, target enchantment and no premature pending rewards.";
 }
"@ + $eventMethod + "} }"
$code = "using System;`nusing System.Collections.Generic;`nusing System.Globalization;`nusing System.Text.RegularExpressions;`n" + $codec + $journey + $stubs + "`nnamespace Roguelike { public class ShopSystem {`n" + $purchaseMethods + "`n} }`n" + $probe + $eventProbe
Add-Type -TypeDefinition $code
[PurchaseProbe]::Run()


[Roguelike.EventRecordProbe]::Run()
