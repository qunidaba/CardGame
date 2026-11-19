using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;

/// <summary>
/// 牌型效果一览（从暂停菜单打开）：列出全部牌型及其效果。纯代码构建。
/// </summary>
public class HandTypePanel : BasePanel
{
    private bool built;

    public override void Init()
    {
        base.Init();
        EnsureBuilt();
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

        var card = new GameObject("HandTypeCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(transform, false);
        var crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(1000f, 860f);
        crt.anchoredPosition = Vector2.zero;
        card.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.16f, 0.98f);

        var title = CreateText(card.transform, "Title", font, 42, TextAlignmentOptions.Center);
        title.text = "牌型效果";
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -28));
        title.rectTransform.sizeDelta = new Vector2(600, 56);

        // 滚动区
        var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(card.transform, false);
        var srt = scrollGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.5f, 1f);
        srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.sizeDelta = new Vector2(900f, 650f);
        srt.anchoredPosition = new Vector2(0f, -100f);

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero;
        vrt.offsetMax = Vector2.zero;
        viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.004f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(viewport.transform, false);
        var ccr = contentGo.GetComponent<RectTransform>();
        ccr.anchorMin = new Vector2(0f, 1f);
        ccr.anchorMax = new Vector2(1f, 1f);
        ccr.pivot = new Vector2(0.5f, 1f);
        ccr.offsetMin = Vector2.zero;
        ccr.offsetMax = Vector2.zero;
        contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var list = contentGo.AddComponent<VerticalLayoutGroup>();
        list.padding = new RectOffset(6, 22, 6, 6);
        list.spacing = 10;
        list.childControlWidth = list.childControlHeight = true;
        list.childForceExpandHeight = false;
        BuildEntries(contentGo.transform, font);

        var scroll = scrollGo.GetComponent<ScrollRect>();
        scroll.viewport = vrt;
        scroll.content = ccr;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 35f;
        var track = BattlePanelTheme.Graphic(scrollGo.transform, "ScrollTrack");
        track.color = new Color(0.025f, 0.045f, 0.06f);
        var trackRt = track.rectTransform;
        trackRt.anchorMin = new Vector2(1, 0);
        trackRt.anchorMax = Vector2.one;
        trackRt.pivot = new Vector2(1, 0.5f);
        trackRt.sizeDelta = new Vector2(8, 0);
        trackRt.anchoredPosition = Vector2.zero;
        var thumb = BattlePanelTheme.Graphic(track.transform, "Handle");
        thumb.color = BattlePanelTheme.Accent(3);
        thumb.rectTransform.anchorMin = Vector2.zero;
        thumb.rectTransform.anchorMax = Vector2.one;
        thumb.rectTransform.offsetMin = thumb.rectTransform.offsetMax = Vector2.zero;
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.direction = Scrollbar.Direction.BottomToTop;
        bar.handleRect = thumb.rectTransform;
        bar.targetGraphic = thumb;
        thumb.raycastTarget = true;
        track.raycastTarget = true;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        // 关闭
        var btnGo = new GameObject("Close", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(card.transform, false);
        var brt = btnGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0f);
        brt.anchorMax = new Vector2(0.5f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.anchoredPosition = new Vector2(0, 22);
        brt.sizeDelta = new Vector2(220, 54);
        var bimg = btnGo.GetComponent<Image>();
        bimg.color = new Color(0.22f, 0.24f, 0.32f, 1f);
        var btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = bimg;
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.32f, 0.36f, 0.48f, 1f);
        colors.pressedColor = new Color(0.16f, 0.18f, 0.24f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(() =>
        {
            if (UIManager.Instance != null) UIManager.Instance.Hide<HandTypePanel>();
            else Hide();
        });

        var blabel = CreateText(btnGo.transform, "Label", font, 26, TextAlignmentOptions.Center);
        blabel.rectTransform.anchorMin = Vector2.zero;
        blabel.rectTransform.anchorMax = Vector2.one;
        blabel.rectTransform.offsetMin = Vector2.zero;
        blabel.rectTransform.offsetMax = Vector2.zero;
        blabel.text = "返回";
        BattlePanelTheme.Panel(card, 3);
        BattlePanelTheme.Button(btn, 3);
    }

    private void BuildEntries(Transform parent, TMP_FontAsset font)
    {
        int index = 0;
        foreach (HandType t in System.Enum.GetValues(typeof(HandType)))
        {
            var row = new GameObject(t.ToString(), typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 108;
            BattlePanelTheme.Surface(row.GetComponent<Image>(), 3);
            var number = CreateText(row.transform, "Number", font, 22, TextAlignmentOptions.Center);
            BattlePanelTheme.Place(number.rectTransform, new Vector2(0, 0.5f), new Vector2(35, 0), new Vector2(50, 60));
            number.text = (++index).ToString("00");
            number.color = BattlePanelTheme.Accent(3);
            var name = CreateText(row.transform, "Name", font, 25, TextAlignmentOptions.TopLeft);
            name.color = new Color(0.91f, 0.87f, 0.71f);
            name.fontStyle = FontStyles.Bold;
            name.text = HandTypeNames.Full(t);
            name.rectTransform.anchorMin = new Vector2(0, 1);
            name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.pivot = new Vector2(0.5f, 1);
            name.rectTransform.offsetMin = new Vector2(76, -42);
            name.rectTransform.offsetMax = new Vector2(-18, -12);
            var body = CreateText(row.transform, "Effects", font, 22, TextAlignmentOptions.TopLeft);
            body.rectTransform.anchorMin = Vector2.zero;
            body.rectTransform.anchorMax = Vector2.one;
            body.rectTransform.offsetMin = new Vector2(76, 10);
            body.rectTransform.offsetMax = new Vector2(-20, -48);
            body.enableAutoSizing = true;
            body.fontSizeMin = 18;
            body.fontSizeMax = 22;
            body.color = new Color(0.79f, 0.85f, 0.87f);
            var sb = new StringBuilder();
            var effects = HandEffectTable.GetEffects(HandTypeResult.Create(t));
            if (effects == null || effects.Count == 0)
            {
                sb.Append("无");
            }
            else
            {
                for (int i = 0; i < effects.Count; i++)
                {
                    if (i > 0) sb.Append("，");
                    sb.Append(HandEffectTable.Describe(effects[i].effectType, effects[i].value));
                }
            }
            body.text = sb.ToString();
        }
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions align)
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

    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
    }
}
