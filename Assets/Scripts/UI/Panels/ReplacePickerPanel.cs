using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>
/// 通用「已满，选择要替换掉的」面板：
/// 顶部显示新物品，中间列出当前拥有的物品（点击 = 用它替换掉），底部为取消。
/// 遗物 / 药水共用。运行时构建 UI。
/// </summary>
public class ReplacePickerPanel : BasePanel
{
    /// <summary>候选条目</summary>
    public class Entry
    {
        public int id;
        public string name;
        public string description;
        public string colorHex = "#FFFFFF";
        public string iconPath;
    }

    private TextMeshProUGUI titleText;
    private TextMeshProUGUI newItemText;
    private TextMeshProUGUI newItemNameText;
    private TextMeshProUGUI newItemCaption;
    private TextMeshProUGUI hintText;
    private Image newItemImage;
    private Image newItemWell;
    private GameObject cardRoot;
    private Button cancelButton;
    private ScrollRect itemScroll;
    private int theme;
    private TextMeshProUGUI cancelLabel;
    private Transform list;
    private Action<int> onReplace;
    private Action onCancel;
    private bool built;

    /// <summary>newItem* 为新物品的展示信息；onReplace(被替换掉的 id) / onCancel()</summary>
    public void Show(string title, string newItemName, string newItemDesc, string newItemColor,
                     List<Entry> owned, Action<int> onReplace, Action onCancel, string cancelText = null,
                     string newItemIcon = null, bool potion = false)
    {
        this.onReplace = onReplace;
        this.onCancel = onCancel;

        EnsureBuilt();
        theme = potion ? 3 : 0;
        BattlePanelTheme.Panel(cardRoot, theme);
        BattlePanelTheme.Surface(newItemWell, theme, true);
        BattlePanelTheme.Button(cancelButton, 2);

        if (titleText != null) titleText.text = string.IsNullOrEmpty(title) ? "栏位已满" : title;
        if (cancelLabel != null) cancelLabel.text = string.IsNullOrEmpty(cancelText) ? "取消" : cancelText;

        newItemCaption.text = cancelText == "取消购买" ? "准备购买" : "新获得";
        newItemCaption.color = BattlePanelTheme.Accent(theme);
        newItemNameText.text = $"<color={newItemColor}>{newItemName}</color>";
        newItemText.text = newItemDesc ?? "";
        newItemImage.sprite = string.IsNullOrEmpty(newItemIcon) ? null : Res.Load<Sprite>(newItemIcon);
        newItemImage.enabled = newItemImage.sprite != null;
        hintText.text = $"已有{(potion ? "药水" : "遗物")}  ·  {owned?.Count ?? 0} 件    <size=75%>点击条目即可替换</size>";

        BuildList(owned);
        Show();
        Canvas.ForceUpdateCanvases();
        itemScroll.verticalNormalizedPosition = 1f;
    }

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

        var overlay = gameObject.GetComponent<Image>();
        if (overlay == null) overlay = gameObject.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0.85f);
        overlay.raycastTarget = true;

        var rootRt = gameObject.GetComponent<RectTransform>();
        if (rootRt != null)
        {
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
        }

        var card = new GameObject("ReplaceCard", typeof(RectTransform), typeof(Image));
        cardRoot = card;
        card.transform.SetParent(transform, false);
        var crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(1200f, 900f);
        card.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.16f, 0.99f);

        titleText = CreateText(card.transform, "Title", font, 34, TextAlignmentOptions.Center, new Vector2(900f, 50f));
        var trt = titleText.rectTransform;
        trt.anchorMin = new Vector2(0.5f, 1f);
        trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -28f);
        var instruction = CreateText(card.transform, "Instruction", font, 20, TextAlignmentOptions.Center, new Vector2(1040, 34));
        BattlePanelTheme.Place(instruction.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(1040, 34));
        instruction.text = "栏位已满，选择一件现有物品替换";
        instruction.color = new Color(0.67f, 0.72f, 0.8f);

        // 新物品信息
        var infoGo = new GameObject("NewItem", typeof(RectTransform), typeof(Image));
        infoGo.transform.SetParent(card.transform, false);
        var irt = infoGo.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0.5f, 1f);
        irt.anchorMax = new Vector2(0.5f, 1f);
        irt.pivot = new Vector2(0.5f, 1f);
        irt.sizeDelta = new Vector2(300f, 596f);
        irt.anchoredPosition = new Vector2(-390f, -152f);
        newItemWell = infoGo.GetComponent<Image>();
        newItemCaption = CreateText(infoGo.transform, "Caption", font, 20, TextAlignmentOptions.Center, new Vector2(248, 32));
        BattlePanelTheme.Place(newItemCaption.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(248, 32));
        newItemImage = BattlePanelTheme.Graphic(infoGo.transform, "Icon");
        BattlePanelTheme.Place(newItemImage.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -142), new Vector2(148, 148));
        newItemImage.preserveAspect = true;
        newItemNameText = CreateText(infoGo.transform, "Name", font, 27, TextAlignmentOptions.Center, new Vector2(252, 66));
        BattlePanelTheme.Place(newItemNameText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -246), new Vector2(252, 66));
        newItemNameText.fontStyle = FontStyles.Bold;
        newItemNameText.enableAutoSizing = true;
        newItemNameText.fontSizeMin = 20; newItemNameText.fontSizeMax = 27;

        newItemText = CreateText(infoGo.transform, "Text", font, 21, TextAlignmentOptions.TopLeft, new Vector2(248f, 268f));
        var nrt = newItemText.rectTransform;
        nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1);
        nrt.pivot = new Vector2(0.5f, 1);
        nrt.anchoredPosition = new Vector2(0, -296);
        newItemText.enableWordWrapping = true;
        newItemText.enableAutoSizing = true;
        newItemText.fontSizeMin = 17; newItemText.fontSizeMax = 21;
        newItemText.color = new Color(0.82f, 0.84f, 0.88f);

        // 提示
        var hint = CreateText(card.transform, "Hint", font, 20, TextAlignmentOptions.Left, new Vector2(660f, 30f));
        hintText = hint;
        var hrt = hint.rectTransform;
        hrt.anchorMin = new Vector2(0.5f, 1f);
        hrt.anchorMax = new Vector2(0.5f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = new Vector2(170f, -118f);
        hint.color = new Color(0.85f, 0.85f, 0.9f);

        // 滚动列表
        var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(card.transform, false);
        var srt = scrollGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.5f, 1f);
        srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.sizeDelta = new Vector2(700f, 596f);
        srt.anchoredPosition = new Vector2(170f, -152f);

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero;
        vrt.offsetMax = Vector2.zero;
        viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.004f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        list = content.transform;
        var crt2 = content.GetComponent<RectTransform>();
        crt2.anchorMin = new Vector2(0f, 1f);
        crt2.anchorMax = new Vector2(1f, 1f);
        crt2.pivot = new Vector2(0.5f, 1f);
        crt2.offsetMin = Vector2.zero;
        crt2.offsetMax = Vector2.zero;
        var vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 10f;
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollGo.GetComponent<ScrollRect>();
        itemScroll = scroll;
        scroll.content = crt2;
        scroll.viewport = vrt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        CardViewerTheme.Scrollbar(scroll);

        // 取消
        var cancel = new GameObject("Cancel", typeof(RectTransform), typeof(Image), typeof(Button));
        cancel.transform.SetParent(card.transform, false);
        var drt = cancel.GetComponent<RectTransform>();
        drt.anchorMin = new Vector2(0.5f, 0f);
        drt.anchorMax = new Vector2(0.5f, 0f);
        drt.pivot = new Vector2(0.5f, 0f);
        drt.anchoredPosition = new Vector2(0f, 38f);
        drt.sizeDelta = new Vector2(260f, 56f);
        var dimg = cancel.GetComponent<Image>();
        dimg.color = new Color(0.28f, 0.22f, 0.24f, 1f);
        var dbtn = cancel.GetComponent<Button>();
        cancelButton = dbtn;
        dbtn.targetGraphic = dimg;
        var dcolors = dbtn.colors;
        dcolors.highlightedColor = new Color(0.4f, 0.3f, 0.34f, 1f);
        dcolors.pressedColor = new Color(0.2f, 0.16f, 0.18f, 1f);
        dbtn.colors = dcolors;
        dbtn.onClick.AddListener(() =>
        {
            var cb = onCancel;
            onCancel = null;
            onReplace = null;
            Hide();
            cb?.Invoke();
        });
        var dlabel = CreateText(cancel.transform, "Label", font, 24, TextAlignmentOptions.Center, new Vector2(220f, 52f));
        var dlrt = dlabel.rectTransform;
        dlrt.anchorMin = Vector2.zero;
        dlrt.anchorMax = Vector2.one;
        dlrt.offsetMin = Vector2.zero;
        dlrt.offsetMax = Vector2.zero;
        dlabel.text = "取消";
        cancelLabel = dlabel;
    }

    private void BuildList(List<Entry> owned)
    {
        for (int i = list.childCount - 1; i >= 0; i--)
        {
            list.GetChild(i).gameObject.SetActive(false);
            Destroy(list.GetChild(i).gameObject);
        }

        if (owned == null) return;

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

        foreach (var item in owned)
        {
            var e = item;
            var go = new GameObject("EntryBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(list, false);
            var rowRt = go.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(692f, 88f);

            var img = go.GetComponent<Image>();
            img.color = new Color(0.18f, 0.19f, 0.25f, 1f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.3f, 0.32f, 0.42f, 1f);
            colors.pressedColor = new Color(0.14f, 0.15f, 0.2f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                var cb = onReplace;
                onReplace = null;
                onCancel = null;
                Hide();
                cb?.Invoke(e.id);
            });

            BattlePanelTheme.Button(btn, theme);
            var icon = BattlePanelTheme.Graphic(go.transform, "ItemIcon");
            icon.sprite = string.IsNullOrEmpty(e.iconPath) ? null : Res.Load<Sprite>(e.iconPath);
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            BattlePanelTheme.Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(68, 68));
            var action = CreateText(go.transform, "ReplaceAction", font, 18, TextAlignmentOptions.Center, new Vector2(68, 28));
            BattlePanelTheme.Place(action.rectTransform, new Vector2(1, 0.5f), new Vector2(-44, 0), new Vector2(68, 28));
            action.text = "替换";
            action.color = BattlePanelTheme.Accent(theme);
            var label = CreateText(go.transform, "Description", font, 20, TextAlignmentOptions.Left, new Vector2(508f, 84f));
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(96f, 10f);
            lrt.offsetMax = new Vector2(-88f, -10f);
            label.text = $"<color={e.colorHex}>{e.name}</color>\n<size=85%>{e.description}</size>";
            label.enableWordWrapping = true;
            rowRt.sizeDelta = new Vector2(692, Mathf.Max(88, Mathf.Ceil(label.GetPreferredValues(label.text, 508, Mathf.Infinity).y) + 20));
        }
    }

    // ===== 便捷构造 =====

    /// <summary>当前拥有的遗物 → 候选列表</summary>
    public static List<Entry> BuildRelicEntries(RunData runData)
    {
        var result = new List<Entry>();
        if (runData == null) return result;

        foreach (var id in runData.RelicIds)
        {
            var r = ConfigLoader.GetRelic(id);
            if (r == null) continue;
            result.Add(new Entry { id = id, name = r.name, description = r.description, colorHex = RarityUtil.ColorHex(r.rarity), iconPath = r.iconPath });
        }
        return result;
    }

    /// <summary>当前拥有的药水 → 候选列表</summary>
    public static List<Entry> BuildPotionEntries(RunData runData)
    {
        var result = new List<Entry>();
        if (runData == null) return result;

        foreach (var id in runData.PotionIds)
        {
            var p = ConfigLoader.GetPotion(id);
            if (p == null) continue;
            result.Add(new Entry { id = id, name = p.name, description = p.description, colorHex = "#7FE3A0", iconPath = p.icon });
        }
        return result;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions align, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = sizeDelta;
        return t;
    }
}
