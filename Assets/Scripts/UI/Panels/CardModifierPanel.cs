using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;

/// <summary>
/// 牌改造面板：万能牌（改花色+点数）、变色（改花色）、镜牌（复制手牌中的另一张）。
/// 镜牌模式会列出手牌缩略图：左键选中、右键查看附魔详情，点「确认」才应用并退出。
/// 完全运行时构建 UI，无需预制体。
/// </summary>
public class CardModifierPanel : BasePanel
{
    private CardData card;
    private BattleManager battleManager;
    private Action onCloseCb;

    private TextMeshProUGUI titleText;
    private TextMeshProUGUI infoText;
    private Transform controls;
    private Transform actions;
    private GameObject panel;
    private Image previewImage;
    private TextMeshProUGUI previewTitle;
    private TextMeshProUGUI enchantText;
    private TextMeshProUGUI statusText;
    private int theme;
    private ScrollRect mirrorScroll;
    private bool built;

    // 镜牌：选中的复制目标
    private CardData mirrorTarget;

    public void ShowCard(CardData c, BattleManager bm, Action onClose)
    {
        card = c;
        battleManager = bm;
        onCloseCb = onClose;
        mirrorTarget = null;
        mirrorScroll = null;
        EnsureBuilt();
        Refresh();
        Show();
    }

    private void Refresh()
    {
        if (card == null) return;
        float mirrorPosition = mirrorScroll != null ? mirrorScroll.verticalNormalizedPosition : 1f;

        theme = card.CanWildcard ? 0 : card.CanMirror ? 1 : 3;
        BattlePanelTheme.Panel(panel, theme);
        int modes = (card.CanWildcard || card.CanSuitShift ? 1 : 0) + (card.CanMirror ? 1 : 0);
        titleText.text = modes > 1 ? "卡牌改造" : card.CanWildcard ? "万能牌" : card.CanMirror ? "镜牌" : "变色";
        infoText.text = card.CanMirror
            ? modes > 1 ? "花色与点数选择立即生效  ·  镜牌需选中目标后确认复制" : "选择另一张手牌，复制它的花色、点数与附魔"
            : card.CanWildcard ? "自由选择花色与点数  ·  更改立即生效" : "保留点数与附魔，自由更换判定花色";
        var preview = mirrorTarget ?? card;
        previewImage.sprite = Res.Load<Sprite>($"Poker/{ResourceName(preview.EffectiveRank, preview.EffectiveSuit)}");
        previewImage.enabled = previewImage.sprite != null;
        previewTitle.text = mirrorTarget != null ? "待复制的牌面" : "当前牌面";
        previewTitle.color = BattlePanelTheme.Accent(theme);
        var previewNames = preview.GetEnchantmentNames();
        EnchantedCardShimmer.Apply(previewImage, previewNames.Count > 0);
        enchantText.text = previewNames.Count > 0 ? "附魔\n" + string.Join("、", previewNames) : "暂无附魔";
        statusText.text = mirrorTarget != null ? "已选中复制目标，确认后生效" : card.CanMirror ? "尚未选择复制目标" : card.HasOverrides ? "已应用改造" : "请选择改造后的牌面";

        for (int i = controls.childCount - 1; i >= 0; i--)
        {
            controls.GetChild(i).gameObject.SetActive(false);
            Destroy(controls.GetChild(i).gameObject);
        }
        for (int i = actions.childCount - 1; i >= 0; i--)
        {
            actions.GetChild(i).gameObject.SetActive(false);
            Destroy(actions.GetChild(i).gameObject);
        }

        if (card.CanWildcard || card.CanSuitShift)
        {
            MakeLabel(card.CanWildcard ? "万能牌  /  选择花色" : "变色  /  选择花色");
            var row = MakeRow(84);
            foreach (Suit s in new[] { Suit.Spade, Suit.Heart, Suit.Club, Suit.Diamond })
            {
                var suit = s;
                var button = MakeButton(row, SuitName(suit), () =>
                {
                    if (card.CanWildcard)
                        card.SetJudgeOverride(card.EffectiveRank, (int)suit);
                    else
                        card.SetSuitOverride((int)suit);
                    AfterChange();
                }, width: 188, height: 76, selected: card.EffectiveSuit == suit);
                BattlePanelTheme.SuitBadge(button.transform, suit, new Vector2(0, 0.5f), new Vector2(38, 0), 48);
                var labelRt = button.transform.Find("Label").GetComponent<RectTransform>();
                labelRt.offsetMin = new Vector2(66, 6);
                labelRt.offsetMax = new Vector2(-12, -6);
            }
        }

        if (card.CanWildcard)
        {
            MakeLabel("万能牌  /  选择点数");
            var row = MakeRow(56);
            for (int r = 2; r <= 14; r++)
            {
                int rank = r;
                MakeButton(row, RankLabel(r), () =>
                {
                    card.SetJudgeOverride(rank, (int)card.EffectiveSuit);
                    AfterChange();
                }, width: 52, selected: card.EffectiveRank == rank);
            }
        }

        if (card.CanMirror)
        {
            MakeLabel(Application.isMobilePlatform
                ? "镜牌  /  选择复制目标    <size=75%>长按查看附魔</size>"
                : "镜牌  /  选择复制目标    <size=75%>右键查看附魔</size>");
            BuildMirrorGrid();
        }

        if (card.CanMirror)
            MakeButton(actions, "确认复制", ConfirmMirror, mirrorTarget != null, 200, 56, primary: true);
        MakeButton(actions, "恢复原牌", () =>
        {
            card.ClearOverrides();
            mirrorTarget = null;
            AfterChange();
        }, width: 184, height: 56);
        MakeButton(actions, card.CanMirror ? "返回" : "完成改造", ClosePanel, width: 184, height: 56, primary: !card.CanMirror);
        if (mirrorScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            mirrorScroll.verticalNormalizedPosition = mirrorPosition;
        }
    }

    private void AfterChange()
    {
        var hand = battleManager?.GetHandArea();
        hand?.ClearSelection();
        hand?.SortHand();
        battleManager?.NotifyEnchantmentsChanged();
        Refresh();
    }

    /// <summary>确认复制并退出改造界面</summary>
    private void ConfirmMirror()
    {
        if (card == null || mirrorTarget == null) return;

        card.MirrorCopy(mirrorTarget);
        Debug.Log($"[镜牌] {card.DisplayName} 复制了 {mirrorTarget.DisplayName}");

        var hand = battleManager?.GetHandArea();
        hand?.ClearSelection();
        hand?.SortHand();
        battleManager?.NotifyEnchantmentsChanged();

        ClosePanel();
    }

    private void ClosePanel()
    {
        var cb = onCloseCb;
        onCloseCb = null;
        Hide();
        cb?.Invoke();
    }

    // ===== 镜牌：手牌网格 =====

    private void BuildMirrorGrid()
    {
        var hand = battleManager?.GetHandArea();
        if (hand == null || !hand.HandCards.Any(c => c != null && c != card))
        {
            MakeLabel("没有可以复制的其他手牌");
            return;
        }

        var scrollGo = new GameObject("MirrorScroll", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(controls, false);
        var srt = scrollGo.GetComponent<RectTransform>();
        srt.sizeDelta = new Vector2(820f, card.CanWildcard || card.CanSuitShift ? 280f : 440f);

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero;
        vrt.offsetMax = Vector2.zero;
        viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.004f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var content = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        var crt = content.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0f, 1f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(0.5f, 1f);
        crt.offsetMin = Vector2.zero;
        crt.offsetMax = Vector2.zero;
        var glg = content.GetComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(90f, 126f);
        glg.spacing = new Vector2(10f, 12f);
        glg.padding = new RectOffset(10, 10, 10, 10);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 8;
        glg.childAlignment = TextAnchor.UpperCenter;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollGo.GetComponent<ScrollRect>();
        mirrorScroll = scroll;
        scroll.content = crt;
        scroll.viewport = vrt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        CardViewerTheme.Scrollbar(scroll);

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

        foreach (var c in hand.HandCards)
        {
            if (c == null || c == card) continue;   // 不能复制自己
            var target = c;

            var go = new GameObject("Cell", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(content.transform, false);

            var img = go.GetComponent<Image>();
            var sprite = Res.Load<Sprite>($"Poker/{ResourceName(target.EffectiveRank, target.EffectiveSuit)}");
            if (sprite != null)
            {
                img.sprite = sprite;
                img.preserveAspect = true;
            }
            // 选中高亮
            img.color = Color.white;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                mirrorTarget = target;
                Refresh();   // 重建以刷新高亮与「确认」可用状态
            });

            // 右键：查看这张牌的附魔详情
            var rc = go.AddComponent<RightClickable>();
            rc.OnRightClick = () =>
            {
                if (UIManager.Instance == null) return;
                UIManager.Instance.ShowPanel<CardDetailPanel>()?.Show(target.EffectiveRank, target.EffectiveSuit, null, target.GetEnchantmentNames());
            };

            // 附魔名条
            var names = target.GetEnchantmentNames();
            if (names.Count > 0)
            {
                var strip = new GameObject("Strip", typeof(RectTransform), typeof(Image));
                strip.transform.SetParent(go.transform, false);
                var strt = strip.GetComponent<RectTransform>();
                strt.anchorMin = new Vector2(0f, 0f);
                strt.anchorMax = new Vector2(1f, 0f);
                strt.pivot = new Vector2(0.5f, 0f);
                strt.sizeDelta = new Vector2(0f, names.Count > 2 ? 46f : 30f);
                strt.anchoredPosition = Vector2.zero;
                var simg = strip.GetComponent<Image>();
                simg.color = new Color(0f, 0f, 0f, 0.72f);
                simg.raycastTarget = false;

                string text = string.Join("\n", names.GetRange(0, Mathf.Min(2, names.Count)));
                if (names.Count > 2) text += $"\n+{names.Count - 2}";

                var label = CreateText(strip.transform, "Ench", font, 13, TextAlignmentOptions.Center);
                var lrt = label.rectTransform;
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(1f, 0f);
                lrt.offsetMax = new Vector2(-1f, 0f);
                label.text = text;
                label.color = new Color(1f, 0.92f, 0.55f);
                label.raycastTarget = false;
                label.enableWordWrapping = false;
            }
            CardViewerTheme.Cell(btn, names.Count > 0);
            if (mirrorTarget == target)
            {
                var mark = CreateText(go.transform, "Selected", font, 15, TextAlignmentOptions.Center);
                BattlePanelTheme.Place(mark.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(82, 24));
                mark.text = "<mark=#241E3EF0><color=#FFE5A3>已选中</color></mark>";
            }
        }
    }

    private static string ResourceName(int rank, Suit suit)
    {
        string r;
        switch (rank)
        {
            case 11: r = "J"; break;
            case 12: r = "Q"; break;
            case 13: r = "K"; break;
            case 14: r = "A"; break;
            default: r = rank.ToString(); break;
        }
        string s;
        switch (suit)
        {
            case Suit.Spade: s = "S"; break;
            case Suit.Heart: s = "H"; break;
            case Suit.Club: s = "C"; break;
            default: s = "D"; break;
        }
        return $"{r}-{s}";
    }

    // ===== UI 构建 =====

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

        var overlay = gameObject.GetComponent<Image>();
        if (overlay == null) overlay = gameObject.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0.75f);
        overlay.raycastTarget = true;

        var rootRt = gameObject.GetComponent<RectTransform>();
        if (rootRt != null)
        {
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
        }

        var cardPanel = new GameObject("ModifierCard", typeof(RectTransform), typeof(Image));
        panel = cardPanel;
        cardPanel.transform.SetParent(transform, false);
        var cardRt = cardPanel.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(1280, 900);
        cardRt.anchoredPosition = Vector2.zero;
        cardPanel.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.16f, 0.98f);

        titleText = CreateText(cardPanel.transform, "Title", font, 40, TextAlignmentOptions.Center);
        var trt = titleText.rectTransform;
        trt.anchorMin = new Vector2(0.5f, 1f);
        trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0, -24);
        trt.sizeDelta = new Vector2(860, 56);

        infoText = CreateText(cardPanel.transform, "Info", font, 21, TextAlignmentOptions.Center);
        var irt = infoText.rectTransform;
        irt.anchorMin = new Vector2(0.5f, 1f);
        irt.anchorMax = new Vector2(0.5f, 1f);
        irt.pivot = new Vector2(0.5f, 1f);
        irt.anchoredPosition = new Vector2(0, -88);
        irt.sizeDelta = new Vector2(1120, 40);
        infoText.color = new Color(0.66f, 0.73f, 0.81f);

        var previewWell = BattlePanelTheme.Graphic(cardPanel.transform, "PreviewWell");
        BattlePanelTheme.Surface(previewWell, 2);
        BattlePanelTheme.Place(previewWell.rectTransform, new Vector2(0, 0.5f), new Vector2(178, 24), new Vector2(268, 596));
        previewTitle = CreateText(cardPanel.transform, "PreviewTitle", font, 23, TextAlignmentOptions.Center);
        BattlePanelTheme.Place(previewTitle.rectTransform, new Vector2(0, 0.5f), new Vector2(178, 280), new Vector2(238, 38));
        previewImage = BattlePanelTheme.Graphic(cardPanel.transform, "PreviewCard");
        previewImage.preserveAspect = true;
        BattlePanelTheme.Place(previewImage.rectTransform, new Vector2(0, 0.5f), new Vector2(178, 70), new Vector2(220, 308));
        enchantText = CreateText(cardPanel.transform, "Enchantments", font, 20, TextAlignmentOptions.TopLeft);
        BattlePanelTheme.Place(enchantText.rectTransform, new Vector2(0, 0.5f), new Vector2(178, -184), new Vector2(224, 160));
        enchantText.enableAutoSizing = true; enchantText.fontSizeMin = 15; enchantText.fontSizeMax = 20;
        enchantText.color = new Color(0.85f, 0.79f, 0.64f);

        var container = new GameObject("Controls", typeof(RectTransform), typeof(VerticalLayoutGroup));
        container.transform.SetParent(cardPanel.transform, false);
        controls = container.transform;
        var crt = container.GetComponent<RectTransform>();
        BattlePanelTheme.Place(crt, new Vector2(0.5f, 1), new Vector2(166, -458), new Vector2(820, 610));
        var vlg = container.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 10;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        var actionGo = new GameObject("Actions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        actionGo.transform.SetParent(cardPanel.transform, false);
        actions = actionGo.transform;
        BattlePanelTheme.Place((RectTransform)actions, new Vector2(0.5f, 0), new Vector2(0, 52), new Vector2(1100, 56));
        var actionLayout = actionGo.GetComponent<HorizontalLayoutGroup>();
        actionLayout.spacing = 20;
        actionLayout.childAlignment = TextAnchor.MiddleCenter;
        actionLayout.childControlWidth = actionLayout.childControlHeight = false;
        actionLayout.childForceExpandWidth = actionLayout.childForceExpandHeight = false;
        statusText = CreateText(cardPanel.transform, "Status", font, 18, TextAlignmentOptions.Center);
        BattlePanelTheme.Place(statusText.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 104), new Vector2(1080, 28));
        statusText.color = new Color(0.68f, 0.72f, 0.8f);
    }

    private void MakeLabel(string text)
    {
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var t = CreateText(controls, "SectionLabel", font, 22, TextAlignmentOptions.Left);
        t.rectTransform.sizeDelta = new Vector2(820, 32);
        t.color = BattlePanelTheme.Accent(theme);
        t.fontStyle = FontStyles.Bold;
        t.text = text;
    }

    private Transform MakeRow(float height = 54)
    {
        var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        go.transform.SetParent(controls, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(820, height);
        var hlg = go.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        return go.transform;
    }

    private Button MakeButton(Transform parent, string label, Action onClick, bool interactable = true,
        float width = 72, float height = 48, bool selected = false, bool primary = false)
    {
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, height);

        var img = go.GetComponent<Image>();
        img.color = interactable ? new Color(0.22f, 0.24f, 0.32f, 1f) : new Color(0.16f, 0.16f, 0.2f, 1f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.interactable = interactable;
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.32f, 0.36f, 0.48f, 1f);
        colors.pressedColor = new Color(0.16f, 0.18f, 0.24f, 1f);
        colors.disabledColor = new Color(0.16f, 0.16f, 0.2f, 0.8f);
        btn.colors = colors;
        btn.onClick.AddListener(() => onClick?.Invoke());

        var t = CreateText(go.transform, "Label", font, 22, TextAlignmentOptions.Center);
        var trt = t.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        t.text = label;
        BattlePanelTheme.Button(btn, theme, primary: primary || selected);
        if (selected)
        {
            var rim = go.AddComponent<Outline>();
            rim.effectColor = BattlePanelTheme.Accent(theme);
            rim.effectDistance = new Vector2(1, -1);
            t.color = new Color(1, 0.89f, 0.61f);
        }
        if (!interactable) t.color = new Color(0.5f, 0.5f, 0.55f);
        return btn;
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

    private static string SuitName(Suit s)
    {
        switch (s)
        {
            case Suit.Spade: return "黑桃";
            case Suit.Heart: return "红桃";
            case Suit.Club: return "梅花";
            case Suit.Diamond: return "方块";
            default: return "?";
        }
    }

    private static string RankLabel(int rank)
    {
        switch (rank)
        {
            case 11: return "J";
            case 12: return "Q";
            case 13: return "K";
            case 14: return "A";
            default: return rank.ToString();
        }
    }
}
