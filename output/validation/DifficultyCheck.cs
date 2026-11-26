using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Roguelike;
using Roguelike.Data;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class DifficultyCheck
{
    private static BindingFlags Private = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
    static void Require(bool value, string message) { if(!value) throw new Exception(message); }
    static void Field(object obj,string name,object value) { obj.GetType().GetField(name,Private).SetValue(obj,value); }
    public static void Run()
    {
        try
        {
            Require(RunSaveSystem.SaveDir.Contains("DifficultyValidation"), "Refusing to touch real saves");
            typeof(SavesStore).GetField("data",Private).SetValue(null,new Dictionary<string,string>());
            var config = new AllConfig();
            config.potions.Add(new PotionData { id=1, name="Test potion", rarity="Common" });
            typeof(ConfigLoader).GetField("cachedConfig",Private).SetValue(null,config);
            typeof(ConfigLoader).GetField("isLoaded",Private).SetValue(null,true);
            Require(DifficultySystem.HighestUnlocked == 0,"Fresh profile must only unlock zero");
            DifficultySystem.Complete(0); Require(DifficultySystem.HighestUnlocked == 1,"Clear zero unlocks one");
            DifficultySystem.Complete(0); Require(DifficultySystem.HighestUnlocked == 1,"Replaying zero must not unlock two");
            for(int i=1;i<=5;i++) { DifficultySystem.Complete(i); Require(DifficultySystem.HighestUnlocked==Math.Min(i+1,5),"Unlock progression"); }
            for(int level=0;level<=5;level++)
            {
                var run = new RunData { difficulty=level };
                var map = (Dictionary<string,object>)typeof(RunSaveSystem).GetMethod("RunToDict",Private).Invoke(null,new object[]{run});
                var roundtrip = (RunData)typeof(RunSaveSystem).GetMethod("DictToRun",Private).Invoke(null,new object[]{map});
                Require(roundtrip.difficulty==level,"Difficulty lost in save roundtrip");
                map.Remove("difficulty");
                var legacy=(RunData)typeof(RunSaveSystem).GetMethod("DictToRun",Private).Invoke(null,new object[]{map});
                Require(legacy.difficulty==0,"Old saves must default to zero");
                Require(DifficultySystem.EnemyBuff(run)==(level==5?1:0),"Enemy buff threshold");
                var manager = new BattleManager(); Field(manager,"runData",run);
                Require(manager.MaxMulligans==(level>=3?1:2),"Mulligan count");
                Require(manager.MaxMulliganCards==(level>=4?4:int.MaxValue),"Mulligan limit");
                var enemies = new List<EnemyData> { new EnemyData { goldRange=new List<int>{100,100} } };
                RewardSystem.ForcePotionDrop = true;
                var rewards = new RewardSystem();
                var reward = rewards.GenerateCombatReward(run,false,false,enemies);
                Require(reward.gold==(level>=1?80:100),"Enemy gold reduction");
                Require((reward.potionId>0)==(level<2),"Normal potion restriction must override forced drops");
                Require(rewards.GenerateCombatReward(run,true,false,enemies).potionId>0,"Elite potion must remain");
                Require(rewards.GenerateCombatReward(run,false,true,enemies).potionId>0,"Boss potion must remain");
                Require(RunResultData.Capture(run,true).difficulty==level,"History difficulty snapshot");
            }
            var bm=new BattleManager(); Field(bm,"runData",new RunData{difficulty=4});
            Field(bm,"<IsPlayerTurn>k__BackingField",true);
            var hand=new HandArea(); var cards=new List<CardData>();
            for(int i=2;i<7;i++) cards.Add(new CardData{rank=i,suit=Suit.Spade});
            hand.AddCards(cards); foreach(var c in cards) hand.ToggleSelect(c);
            Field(bm,"handArea",hand); Field(bm,"deckPile",new DeckPile());
            Require(!bm.TryMulligan() && hand.Count==5 && bm.MulligansRemaining==1,"Five-card rejection must not consume hand or use");
            hand.ToggleSelect(cards[4]);
            Require(bm.TryMulligan() && hand.Count==1 && bm.MulligansRemaining==0,"Four-card mulligan must succeed");
            // 实际强化方法在同一个基础数据上重建，不修改配置，也不会在读档时累加。
            var directorGo=new GameObject("Director"); directorGo.SetActive(false);
            var director=directorGo.AddComponent<RunDirector>();
            var enemy=new EnemyData {id=4,name="Goblin",hp=100,maxHp=100,goldRange=new List<int>{10,20}};
            enemy.intents.Add(new IntentData {value=20});
            var buff=typeof(RunDirector).GetMethod("ApplyEnemyBuff",Private);
            var first=(EnemyData)buff.Invoke(director,new object[]{enemy,1});
            var resumed=(EnemyData)buff.Invoke(director,new object[]{enemy,1});
            Require(first.hp==120 && resumed.hp==120 && enemy.hp==100 && first.intents[0].value==23,"Strengthening and reload must match without mutating base");
            SavesStore.SetInt("difficulty.highestUnlocked",0);
            var cheatRun=new RunData {difficulty=0};
            Field(director,"<RunData>k__BackingField",cheatRun);
            Field(director,"<InRun>k__BackingField",true);
            int historyBefore=RunHistory.Count;
            director.DebugWinRun();
            Require(!director.InRun && DifficultySystem.HighestUnlocked==1 && RunHistory.Count==historyBefore+1,"One-click win must finish run, record history and unlock difficulty");
            director.DebugWinRun();
            Require(RunHistory.Count==historyBefore+1,"Repeated cheat win must not duplicate results");
            var pending=new BattleManager();
            Field(pending,"<IsWin>k__BackingField",true);
            var ending=(System.Collections.IEnumerator)typeof(BattleManager).GetMethod("FinishWinRoutine",Private).Invoke(pending,null);
            bool winEvent=false; pending.OnBattleOver += _=>winEvent=true;
            Require(ending.MoveNext(),"Pending victory should initially wait");
            pending.AbortBattle();
            while(ending.MoveNext()) {}
            Require(!winEvent,"Aborted battle must not produce delayed victory");
            // 没有奖励系统也应完成最终 Boss 结算，证明没有进入奖励生成分支。
            var finalRun=new RunData {difficulty=0,actId=1,isBossBattle=true};
            Field(director,"<RunData>k__BackingField",finalRun);
            Field(director,"<InRun>k__BackingField",true);
            Field(director,"rewardSystem",null);
            int beforeFinal=RunHistory.Count;
            typeof(RunDirector).GetMethod("HandleBattleOver",Private).Invoke(director,new object[]{true});
            Require(!director.InRun && finalRun.battlesWon==1 && RunHistory.Count==beforeFinal+1,
                "Final boss must bypass rewards and record victory");
            Render();
            Debug.Log("DIFFICULTY_PASS: rule regressions, cheat win/history/unlock/idempotence, aborted victory cancellation, arrow boundaries/locked selection, horizontal button labels and UI rendering verified.");
            EditorApplication.Exit(0);
        }
        catch(Exception error) { Debug.LogError(error); EditorApplication.Exit(1); }
    }
    static void Render()
    {
        var settings=ScriptableObject.CreateInstance<TMP_Settings>();
        typeof(TMP_Settings).GetField("s_Instance",Private).SetValue(null,settings);
        typeof(TMP_Settings).GetField("m_fallbackFontAssets",Private).SetValue(settings,new List<TMP_FontAsset>());
        var osFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/ValidationFont.ttf");
        var font=TMP_FontAsset.CreateFontAsset(osFont);
        Require(font!=null,"Validation font failed to load");
        typeof(TMP_Settings).GetField("m_defaultFontAsset",Private).SetValue(settings,font);
        var camera=new GameObject("Camera").AddComponent<Camera>();
        camera.transform.position=new Vector3(0,0,-10); camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Color.black;
        var target=new RenderTexture(1280,800,24); camera.targetTexture=target;
        var canvas=new GameObject("Canvas",typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1;
        var panelGo=new GameObject("DifficultyPanel",typeof(RectTransform),typeof(DifficultyPanel));
        panelGo.transform.SetParent(canvas.transform,false);
        var panel=panelGo.GetComponent<DifficultyPanel>(); panel.Init(); panel.Show(_=>{});
        var prev=panelGo.transform.Find("DifficultyCard/PreviousDifficulty").GetComponent<Button>();
        var next=panelGo.transform.Find("DifficultyCard/NextDifficulty").GetComponent<Button>();
        var startButton=panelGo.transform.Find("DifficultyCard/Start").GetComponent<Button>();
        Require(!prev.interactable && next.interactable,"Initial arrow boundary");
        for(int i=0;i<8;i++) next.onClick.Invoke();
        Require((int)typeof(DifficultyPanel).GetField("selected",Private).GetValue(panel)==5 && !next.interactable && !startButton.interactable,"Upper arrow clamp and locked difficulty");
        for(int i=0;i<8;i++) prev.onClick.Invoke();
        Require((int)typeof(DifficultyPanel).GetField("selected",Private).GetValue(panel)==0 && !prev.interactable && startButton.interactable,"Lower arrow clamp and unlocked difficulty");
        var arrow=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DifficultyArrow.png");
        Require(arrow!=null,"Generated arrow asset import");
        foreach(var button in new[]{prev,next}) { var glyph=button.transform.Find("Arrow").GetComponent<Image>(); glyph.sprite=arrow; glyph.enabled=true; }
        foreach(var name in new[]{"Start","Cancel"})
        {
            var label=panelGo.transform.Find("DifficultyCard/"+name+"/Label").GetComponent<TMP_Text>();
            Require(!label.enableWordWrapping && label.rectTransform.rect.width>200,"Button label must remain horizontal");
        }
        foreach(var label in panel.GetComponentsInChildren<TMP_Text>(true)) { label.font=font; label.ForceMeshUpdate(); }
        typeof(DifficultyPanel).GetField("selected",Private).SetValue(panel,5);
        typeof(DifficultyPanel).GetMethod("Refresh",Private).Invoke(panel,null);
        Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active=target;
        var texture=new Texture2D(1280,800,TextureFormat.RGBA32,false);
        texture.ReadPixels(new Rect(0,0,1280,800),0,0); texture.Apply();
        string output=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Results");
        Directory.CreateDirectory(output); File.WriteAllBytes(Path.Combine(output,"difficulty.png"),texture.EncodeToPNG());
    }
}
