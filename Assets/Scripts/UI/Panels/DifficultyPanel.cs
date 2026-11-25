using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;

/// <summary>新游戏的难度选择；锁定的难度允许预览规则。</summary>
public sealed class DifficultyPanel : BasePanel
{
    private TMP_FontAsset font;
    private TMP_Text details, heading, hint, levelText, lockText;
    private Button start, previous, next;
    private int selected;
    private Action<int> confirm;

    public override void Init()
    {
        base.Init();
        font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var rt = (RectTransform)transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        gameObject.AddComponent<Image>().color = new Color(.015f, .02f, .04f, .94f);
        var card = new GameObject("DifficultyCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(transform, false);
        Place((RectTransform)card.transform, Vector2.zero, new Vector2(1160, 680));
        Text(card.transform, "Title", "选择难度", new Vector2(0, 260), new Vector2(1000, 65), 42);
        Text(card.transform, "Subtitle", "通关当前最高难度，解锁下一难度 · 效果逐级叠加", new Vector2(0, 207), new Vector2(1050, 38), 21);
        BattlePanelTheme.Panel(card, 1);
        // Theme 的标题默认采用顶部锚点，这里沿用本面板的居中布局。
        for (int side = -1; side <= 1; side += 2)
        {
            var line = card.transform.Find("TitleOrnament" + side);
            var gem = card.transform.Find("TitleGem" + side);
            if (line != null) line.gameObject.SetActive(false);
            if (gem != null) gem.gameObject.SetActive(false);
        }
        levelText = Text(card.transform, "Level", "", new Vector2(0, 132), new Vector2(400, 68), 52);
        lockText = Text(card.transform, "LockState", "", new Vector2(0, 77), new Vector2(400, 32), 20);
        previous = Arrow(card.transform, false, new Vector2(-260, 115), () => Switch(-1));
        next = Arrow(card.transform, true, new Vector2(260, 115), () => Switch(1));
        heading = Text(card.transform, "SelectedTitle", "", new Vector2(0, 22), new Vector2(1000, 42), 28);
        details = Text(card.transform, "Rules", "", new Vector2(0, -88), new Vector2(950, 170), 24);
        details.alignment = TextAlignmentOptions.TopLeft;
        details.lineSpacing = 10;
        hint = Text(card.transform, "UnlockHint", "", new Vector2(0, -198), new Vector2(1000, 36), 20);
        Button(card.transform, "Cancel", "返回", new Vector2(-190, -268), new Vector2(300, 60),
            () => { confirm = null; UIManager.Instance.Hide<DifficultyPanel>(); });
        start = Button(card.transform, "Start", "开始旅途", new Vector2(190, -268), new Vector2(300, 60), Confirm);
    }

    public void Show(Action<int> onConfirm)
    {
        confirm = onConfirm;
        selected = 0;
        Refresh();
    }

    private void Refresh()
    {
        int unlocked = DifficultySystem.HighestUnlocked;
        levelText.text = $"难度 {selected}";
        levelText.color = selected <= unlocked ? new Color(.89f, .8f, 1) : new Color(.5f, .47f, .57f);
        lockText.text = selected <= unlocked ? "已解锁" : "未解锁";
        previous.interactable = selected > 0;
        next.interactable = selected < DifficultySystem.MaxDifficulty;
        heading.text = selected == 0 ? "基础旅途" : "累计生效规则";
        details.text = DifficultySystem.Description(selected);
        hint.text = selected > unlocked ? $"通关难度 {selected - 1} 后解锁" :
            unlocked == DifficultySystem.MaxDifficulty ? "全部难度已解锁" : $"通关难度 {unlocked} 可解锁难度 {unlocked + 1}";
        start.interactable = selected <= unlocked;
        BattlePanelTheme.Button(start, 1, primary: true);
    }

    private void Switch(int direction)
    {
        selected = Mathf.Clamp(selected + direction, 0, DifficultySystem.MaxDifficulty);
        Refresh();
    }

    private Button Arrow(Transform parent, bool right, Vector2 position, Action action)
    {
        var go = new GameObject(right ? "NextDifficulty" : "PreviousDifficulty", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, position, new Vector2(76, 76));
        var image = go.GetComponent<Image>();
        image.color = Color.clear; // 透明点击区域，图标保留等比。
        var glyph = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
        glyph.transform.SetParent(go.transform, false);
        var icon = glyph.GetComponent<Image>();
        icon.sprite = Res.Load<Sprite>("Battle/DifficultyArrow");
        icon.enabled = icon.sprite != null;
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        Place(icon.rectTransform, Vector2.zero, new Vector2(64, 64));
        if (right) icon.rectTransform.localScale = new Vector3(-1, 1, 1);
        var button = go.GetComponent<Button>();
        button.targetGraphic = icon;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.3f, 1.2f, 1.4f);
        colors.pressedColor = new Color(.7f, .6f, .85f);
        colors.disabledColor = new Color(.25f, .23f, .3f, .5f);
        button.colors = colors;
        button.onClick.AddListener(() => action());
        return button;
    }

    private void Confirm()
    {
        if (selected > DifficultySystem.HighestUnlocked || confirm == null) return;
        var callback = confirm;
        confirm = null;
        UIManager.Instance.Hide<DifficultyPanel>();
        callback(selected);
    }

    private Button Button(Transform parent, string name, string label, Vector2 position, Vector2 size, Action action)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, position, size);
        var button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(() => action());
        var text = Text(go.transform, "Label", label, Vector2.zero, size, 26);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        BattlePanelTheme.Button(button, 2);
        text.enableWordWrapping = false;
        return button;
    }

    private TMP_Text Text(Transform parent, string name, string value, Vector2 position, Vector2 size, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value; text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(.89f, .85f, .95f);
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        Place(text.rectTransform, position, size);
        return text;
    }

    private static void Place(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one * .5f;
        rt.anchoredPosition = position; rt.sizeDelta = size;
    }
}
