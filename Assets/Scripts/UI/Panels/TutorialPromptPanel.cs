using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 开始旅途前的双选提示，供教程推荐和重新开局确认共用。
/// 运行时构建，无需预制体。
/// </summary>
public class TutorialPromptPanel : BasePanel
{
    private bool built;
    private TMP_FontAsset font;
    private Action onLeft, onRight;
    private TextMeshProUGUI title, body, leftLabel, rightLabel;

    public void Show(Action enter, Action skip)
    {
        ShowPrompt("新手教程", "检测到你是第一次开始游戏。\n建议先进行【新手教程】，快速了解战斗、牌型、命格与命运花色。\n\n你也可以跳过，直接开始冒险。",
            "进入新手教程", enter, "跳过，直接开始", skip);
    }

    public void ShowRestart(Action restart)
    {
        ShowPrompt("重新开始", "现有未结束的游戏，重新开始一局游戏将导致现有的游戏算作失败，是否继续？",
            "取消", null, "确认重新开始", restart);
    }

    public void ShowPrompt(string heading, string message, string left, Action first, string right, Action second)
    {
        EnsureBuilt();
        title.text = heading;
        body.text = message;
        leftLabel.text = left;
        rightLabel.text = right;
        onLeft = first;
        onRight = second;
        Show();
    }

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;

        font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

        var overlay = gameObject.GetComponent<Image>();
        if (overlay == null) overlay = gameObject.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0.65f);
        overlay.raycastTarget = true;

        var rootRt = gameObject.GetComponent<RectTransform>();
        if (rootRt != null)
        {
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
        }

        var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(transform, false);
        var crt = card.GetComponent<RectTransform>();
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(820f, 440f);
        crt.anchoredPosition = Vector2.zero;
        card.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.16f, 0.99f);

        title = CreateText(card.transform, "Title", 40, TextAlignmentOptions.Center);
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(760, 56));

        body = CreateText(card.transform, "Body", 26, TextAlignmentOptions.Center);
        body.enableWordWrapping = true;
        Anchor(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(720, 200));

        var row = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(card.transform, false);
        var rrt = row.GetComponent<RectTransform>();
        rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0f);
        rrt.pivot = new Vector2(0.5f, 0f);
        rrt.anchoredPosition = new Vector2(0f, 40f);
        rrt.sizeDelta = new Vector2(720f, 64f);
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 28f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        leftLabel = MakeButton(row.transform, true, () => Choose(onLeft));
        rightLabel = MakeButton(row.transform, false, () => Choose(onRight));
    }

    private void Choose(Action cb)
    {
        var action = cb;
        onLeft = null;
        onRight = null;
        Hide();
        action?.Invoke();
    }

    private TextMeshProUGUI MakeButton(Transform parent, bool primary, Action onClick)
    {
        var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var img = go.GetComponent<Image>();
        img.color = primary ? new Color(0.30f, 0.42f, 0.30f, 1f) : new Color(0.22f, 0.24f, 0.32f, 1f);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.highlightedColor = primary ? new Color(0.40f, 0.55f, 0.40f, 1f) : new Color(0.32f, 0.36f, 0.48f, 1f);
        colors.pressedColor = primary ? new Color(0.22f, 0.32f, 0.22f, 1f) : new Color(0.16f, 0.18f, 0.24f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(() => onClick?.Invoke());

        var label = CreateText(go.transform, "Label", 26, TextAlignmentOptions.Center);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        return label;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}
