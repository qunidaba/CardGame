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
[InitializeOnLoad]
public static class ShopEnchantmentCheck
{
    static ShopEnchantmentCheck()
    {
        if(SessionState.GetBool("ShopEnchantmentCheck.pending",false)) EditorApplication.delayCall+=Resume;
    }
    private static BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static Button Find(ShopPanel shop,string prefix)
    {
        foreach(var button in shop.GetComponentsInChildren<Button>())
        {var label=button.GetComponentInChildren<TMP_Text>(); if(label!=null && label.text.StartsWith(prefix))return button;}
        throw new Exception("Missing shop button: "+prefix);
    }
    public static void Run()
    {
        SessionState.SetBool("ShopEnchantmentCheck.pending",true);
        EditorApplication.isPlaying=true;
    }
    static void Resume()
    {
        if(!EditorApplication.isPlaying){EditorApplication.delayCall+=Resume;return;}
        SessionState.SetBool("ShopEnchantmentCheck.pending",false);
        Execute();
    }
    static void Execute()
    {
        try
        {
            var settings=ScriptableObject.CreateInstance<TMP_Settings>();
            typeof(TMP_Settings).GetField("s_Instance",Private).SetValue(null,settings);
            typeof(TMP_Settings).GetField("m_fallbackFontAssets",Private).SetValue(settings,new List<TMP_FontAsset>());
            typeof(TMP_Settings).GetField("m_leadingCharacters",Private).SetValue(settings,new TextAsset(""));
            typeof(TMP_Settings).GetField("m_followingCharacters",Private).SetValue(settings,new TextAsset(""));
            var font=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>("Assets/ValidationFont.ttf"));
            typeof(TMP_Settings).GetField("m_defaultFontAsset",Private).SetValue(settings,font);
            typeof(SavesStore).GetField("data",Private).SetValue(null,new Dictionary<string,string>());
            var config=new AllConfig();
            config.enchantments.Add(new EnchantmentData{id=1,name="星芒刻印",description="打出此牌时，额外造成 3 点伤害。"});
            config.enchantments.Add(new EnchantmentData{id=2,name="灵辉护佑",description="打出此牌时，获得 2 点防御。"});
            typeof(ConfigLoader).GetField("cachedConfig",Private).SetValue(null,config);
            typeof(ConfigLoader).GetField("isLoaded",Private).SetValue(null,true);
            var camera=new GameObject("Camera").AddComponent<Camera>();
            camera.transform.position=new Vector3(0,0,-10);camera.orthographic=true;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.03f,.03f,.06f);
            var target=new RenderTexture(1280,800,24);camera.targetTexture=target;
            var canvas=new GameObject("Canvas",typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            var ui=new GameObject("UIManager").AddComponent<UIManager>();
            ui.canvasTransform=canvas.transform;ui.enableCheatPanel=false;ui.forceCanvasScaler=false;
            typeof(UIManager).GetMethod("Awake",Private).Invoke(ui,null);
            var shop=ui.ShowPanel<ShopPanel>();
            // 非播放模式不会触发普通 MonoBehaviour.Awake，手动还原运行时初始化。
            var panelRoot=typeof(BasePanel).GetField("panelRoot",BindingFlags.NonPublic|BindingFlags.Instance);
            panelRoot.SetValue(shop,shop.gameObject);
            var prebuiltResult=ui.ShowPanel<ShopEnchantmentResultPanel>();
            panelRoot.SetValue(prebuiltResult,prebuiltResult.gameObject);prebuiltResult.Hide();
            var prebuiltPicker=ui.ShowPanel<CardPickerPanel>();
            panelRoot.SetValue(prebuiltPicker,prebuiltPicker.gameObject);prebuiltPicker.Hide();
            var run=new RunData{Gold=100};var relics=new RelicSystem();relics.Initialize(run);
            var random=new ShopEnchantEntry{enchantmentId=1,priceRandom=10,priceCustom=15};
            var inventory=new ShopInventory();inventory.enchantments.Add(random);
            shop.ShowShop(inventory,run,relics,null);
            Find(shop,"随机附魔").onClick.Invoke();
            Check(random.sold && run.Gold==90,"Random purchase transaction");
            var result=ui.GetPanel<ShopEnchantmentResultPanel>();
            Check(result!=null && result.gameObject.activeSelf && ui.GetPanel<EventResultPanel>()==null,"Random purchase must use dedicated result");
            result.transform.Find("PurchaseCard/ReturnToShop").GetComponent<Button>().onClick.Invoke();
            Check(!result.gameObject.activeSelf && shop.gameObject.activeSelf,"Return must only hide purchase result");
            var custom=new ShopEnchantEntry{enchantmentId=2,priceRandom=10,priceCustom=15};
            inventory=new ShopInventory();inventory.enchantments.Add(custom);
            shop.ShowShop(inventory,run,relics,null);
            Find(shop,"指定牌附魔").onClick.Invoke();
            var picker=ui.GetPanel<CardPickerPanel>();
            Check(picker!=null,"Custom purchase must request card");
            picker.Hide();
            ((Action<int,Suit>)typeof(CardPickerPanel).GetField("onPick",Private).GetValue(picker))(14,Suit.Heart);
            Check(custom.sold && run.Gold==75 && result.gameObject.activeSelf && ui.GetPanel<EventResultPanel>()==null,"Custom purchase must reuse dedicated result");
            Check(result.transform.Find("PurchaseCard/EnchantmentName").GetComponent<TMP_Text>().text=="灵辉护佑","New purchase data must replace previous data");
            var frame=result.transform.Find("PurchaseCard/WorkshopFrame").GetComponent<Image>();
            frame.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ShopEnchantmentFrame.png");frame.enabled=true;
            Check(frame.sprite!=null && frame.sprite.border.x==192,"Generated frame must import as nine-slice");
            var picture=result.transform.Find("PurchaseCard/EnchantedCard").GetComponent<Image>();
            picture.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CardPreview.png");picture.enabled=true;
            foreach(var label in result.GetComponentsInChildren<TMP_Text>()){label.font=font;label.ForceMeshUpdate();}
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
            var image=new Texture2D(1280,800,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1280,800),0,0);image.Apply();
            var output=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Results");Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output,"shop-enchantment.png"),image.EncodeToPNG());
            Debug.Log("SHOP_ENCHANTMENT_PASS: real random/custom purchase callbacks, gold/sold state, dedicated panel routing, reuse, return to shop and generated nine-slice import verified.");
            EditorApplication.Exit(0);
        }
        catch(Exception error){Debug.LogError(error);EditorApplication.Exit(1);}
    }
}
