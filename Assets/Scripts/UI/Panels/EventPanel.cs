using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>
/// 事件面板：显示事件标题/描述/选项，右上角可查看牌组附魔。
/// 完全在运行时构建 UI，无需预制体。
/// </summary>
public class EventPanel : BasePanel
{
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI descText;
    private TextMeshProUGUI infoText;
    private Transform optionContainer;
    private Action<int> onOptionChosen;
    private bool built;
    private InventoryBar inventoryBar;
    private GameObject potionMenu;
    private RectTransform potionMenuOwner;
    private Image frameImage;
    private Button deckButton;
    private ScrollRect optionsScroll;
    private readonly System.Collections.Generic.Dictionary<string, Sprite> skins = new System.Collections.Generic.Dictionary<string, Sprite>();
    private Color accent;
    private string suitGlyph;
    private TextMeshProUGUI optionHint;
    private int optionCount;

    /// <summary>
    /// 显示一个事件。onChosen 返回被点击的选项索引。
    /// </summary>
    public void ShowEvent(EventData ev, Action<int> onChosen)
    {
        onOptionChosen = onChosen;
        EnsureBuilt();
        ClosePotionMenu();
        frameImage.gameObject.SetActive(true);
        ChapterBackgroundUI.Apply(transform, RunDirector.Instance?.RunData?.actId ?? 1);
        ApplyEventTheme(ev != null ? ev.theme : null);
        inventoryBar?.Refresh();
        inventoryBar?.transform.SetAsLastSibling();

        titleText.text = ev != null ? ev.title : "事件";
        descText.text = ev != null ? ev.description : "";
        LayoutDescription();
        optionCount = 0;

        // 清空旧选项
        for (int i = optionContainer.childCount - 1; i >= 0; i--)
        {
            optionContainer.GetChild(i).gameObject.SetActive(false);
            Destroy(optionContainer.GetChild(i).gameObject);
        }

        var runData = RunDirector.Instance != null ? RunDirector.Instance.RunData : null;

        if (ev != null)
        {
            int enchantedCount = runData != null ? runData.GetEnchantedCardKeys().Count : 0;

            for (int i = 0; i < ev.options.Count; i++)
            {
                int idx = i;
                var opt = ev.options[i];

                // 多阶段事件：非当前阶段的选项直接不显示
                if (EventSystem.IsOptionHidden(opt, runData)) continue;

                // 需要「清空若干张牌的附魔」但附魔牌数量不够时，禁用该选项
                int needEnchanted = EventSystem.GetRequiredEnchantedCardCount(opt);
                bool enchantedOk = enchantedCount >= needEnchanted;

                // 选牌限制（需拥有指定附魔 / 某稀有度附魔 / 任意附魔）：一张都没有时禁用该选项
                string cardRequire = EventSystem.GetCardRequire(opt);
                bool requiredOk = EventSystem.HasAnyCardMatching(runData, cardRequire);

                // 需要丢弃遗物但没有遗物时，禁用该选项
                bool relicOk = !EventSystem.NeedsRelicPick(opt) || (runData != null && runData.RelicIds.Count > 0);

                // 选项条件（如需要某件遗物）
                bool conditionOk = EventSystem.MeetsOptionCondition(opt, runData);

                // 需要花钱但金币不足时，禁用该选项
                int cost = EventSystem.GetGoldCost(opt);
                bool goldOk = runData == null || runData.Gold >= cost;

                // 选项文本（可能附上预抽到的具体拍品，如拍卖会）
                string display = RunDirector.Instance != null && RunDirector.Instance.Events != null
                    ? RunDirector.Instance.Events.GetOptionDisplayText(opt)
                    : opt.text;

                CreateOptionButton(display, () => OnOptionClicked(idx), enchantedOk && conditionOk && goldOk && requiredOk && relicOk);
            }
        }

        // 生命 / 金币
        if (infoText != null)
            CurrencyUI.Set(infoText, runData != null
                ? $"生命 {runData.CurrentHp}/{runData.MaxHp}\n金币 {runData.Gold}"
                : "");

        Show();
        Canvas.ForceUpdateCanvases();
        optionHint.enabled = optionCount > 0 && optionsScroll.content.rect.height > optionsScroll.viewport.rect.height + 1f;
        optionsScroll.verticalNormalizedPosition = 1f;
    }

    private void LayoutDescription()
    {
        var descRt = descText.rectTransform;
        float height = string.IsNullOrWhiteSpace(descText.text) ? 0f
            : Mathf.Ceil(descText.GetPreferredValues(descText.text, descRt.rect.width, Mathf.Infinity).y);
        descRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        // 选项紧跟正文，空描述不保留占位，剩余高度全部交给选项列表。
        var scrollRt = (RectTransform)optionsScroll.transform;
        var offset = scrollRt.offsetMax;
        offset.y = descRt.anchoredPosition.y - height - (height > 0 ? 16f : 0f);
        scrollRt.offsetMax = offset;
    }

    private void OnOptionClicked(int idx)
    {
        var cb = onOptionChosen;
        onOptionChosen = null;
        if (cb != null) HideEventCard();
        cb?.Invoke(idx);
    }

    /// <summary>只隐藏中间事件卡，背景和原有槽位保持原位。</summary>
    public void HideEventCard()
    {
        ClosePotionMenu();
        if (frameImage != null) frameImage.gameObject.SetActive(false);
    }

    public void PrepareOutcome(EventData ev)
    {
        bool needsBackdrop = !built || !gameObject.activeSelf;
        EnsureBuilt();
        if (needsBackdrop)
            ChapterBackgroundUI.Apply(transform, RunDirector.Instance?.RunData?.actId ?? 1);
        if (needsBackdrop || frameImage.sprite == null) ApplyEventTheme(ev?.theme);
        HideEventCard();
        Show();
        inventoryBar?.Refresh();
        inventoryBar?.transform.SetAsLastSibling();
    }

    public Color OutcomeAccent => accent;

    public void StyleOutcome(RectTransform card, Image frame, TMP_Text heading, Button confirm)
    {
        var source = frameImage.rectTransform;
        card.anchorMin = source.anchorMin; card.anchorMax = source.anchorMax;
        card.pivot = source.pivot; card.sizeDelta = source.sizeDelta;
        card.anchoredPosition = source.anchoredPosition;
        card.localScale = source.localScale;
        card.localRotation = source.localRotation;
        inventoryBar.TrackOverlay(card, matchPanel: true);
        frame.sprite = frameImage.sprite;
        frame.type = frameImage.type;
        frame.color = Color.white;
        heading.color = accent;
        EventUtilityButtonStyle.Apply(confirm, accent, true);
    }

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

        // 全屏遮罩（拦截点击）
        var overlay = gameObject.GetComponent<Image>();
        if (overlay == null) overlay = gameObject.AddComponent<Image>();
        overlay.sprite = null;
        overlay.color = Color.black;
        overlay.raycastTarget = true;

        var rootRt = gameObject.GetComponent<RectTransform>();
        if (rootRt != null)
        {
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
        }

        // 中央卡片
        var card = new GameObject("EventCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(transform, false);
        var cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(920f, 800f);
        cardRt.anchoredPosition = PlatformUtil.IsMobile ? new Vector2(0f, -60f) : Vector2.zero;
        frameImage = card.GetComponent<Image>();
        frameImage.color = Color.white;
        // 框架素材的内部已经填满纯色，正文直接绘制在素材上。

        // 标题
        titleText = CreateText(card.transform, "Title", font, 40, TextAlignmentOptions.Center, new Vector2(700, 62));
        titleText.enableAutoSizing = true;
        titleText.fontSizeMin = 28; titleText.fontSizeMax = 40;
        titleText.fontStyle = FontStyles.Bold;
        var titleRt = titleText.rectTransform;
        titleRt.anchorMin = new Vector2(0.5f, 1f);
        titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0, -90);

        // 生命 / 金币（左上角）
        infoText = CreateText(card.transform, "Info", font, 22, TextAlignmentOptions.TopLeft, new Vector2(340f, 58f));
        var infoRt = infoText.rectTransform;
        infoRt.anchorMin = new Vector2(0f, 1f);
        infoRt.anchorMax = new Vector2(0f, 1f);
        infoRt.pivot = new Vector2(0f, 1f);
        infoRt.anchoredPosition = new Vector2(110f, -164f);
        infoText.color = new Color(0.95f, 0.9f, 0.7f);

        // 「牌组附魔」按钮（右上角）
        var deckBtnGo = new GameObject("DeckButton", typeof(RectTransform), typeof(Image), typeof(Button));
        deckBtnGo.transform.SetParent(card.transform, false);
        var dbrt = deckBtnGo.GetComponent<RectTransform>();
        dbrt.anchorMin = new Vector2(1f, 1f);
        dbrt.anchorMax = new Vector2(1f, 1f);
        dbrt.pivot = new Vector2(1f, 1f);
        dbrt.anchoredPosition = new Vector2(-110f, -160f);
        dbrt.sizeDelta = new Vector2(190f, 65f);
        var dbimg = deckBtnGo.GetComponent<Image>();
        dbimg.color = new Color(0.22f, 0.24f, 0.32f, 1f);
        var dbbtn = deckBtnGo.GetComponent<Button>();
        deckButton = dbbtn;
        dbbtn.targetGraphic = dbimg;
        var dbcolors = dbbtn.colors;
        dbcolors.highlightedColor = new Color(0.32f, 0.36f, 0.48f, 1f);
        dbcolors.pressedColor = new Color(0.16f, 0.18f, 0.24f, 1f);
        dbbtn.colors = dbcolors;
        dbbtn.onClick.AddListener(() =>
        {
            if (UIManager.Instance == null) return;
            var viewer = UIManager.Instance.ShowPanel<CardPickerPanel>();
            viewer?.ShowViewer("牌组附魔", null);
        });
        var dblabel = CreateText(deckBtnGo.transform, "Label", font, 22, TextAlignmentOptions.Center, Vector2.zero);
        var dblrt = dblabel.rectTransform;
        dblrt.anchorMin = Vector2.zero;
        dblrt.anchorMax = Vector2.one;
        dblrt.offsetMin = Vector2.zero;
        dblrt.offsetMax = Vector2.zero;
        dblabel.text = "牌组附魔";

        // 描述
        descText = CreateText(card.transform, "Desc", font, 25, TextAlignmentOptions.TopLeft, new Vector2(700, 0));
        descText.enableWordWrapping = true;
        descText.enableAutoSizing = false;
        descText.lineSpacing = 8f;
        var descRt = descText.rectTransform;
        descRt.anchorMin = new Vector2(0.5f, 1f);
        descRt.anchorMax = new Vector2(0.5f, 1f);
        descRt.pivot = new Vector2(0.5f, 1f);
        descRt.anchoredPosition = new Vector2(0, -234);

        // 选项容器
        var scrollGo = new GameObject("ChoiceScroll", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(card.transform, false);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero; scrollRt.anchorMax = Vector2.one;
        // 向下扩展 40px，四个 84px 按钮连同间距可完整显示。
        scrollRt.offsetMin = new Vector2(106, 90); scrollRt.offsetMax = new Vector2(-106, -386);
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;
        viewport.GetComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        var container = new GameObject("Options", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        container.transform.SetParent(viewport.transform, false);
        optionContainer = container.transform;
        var cRt = container.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0, 1);
        cRt.anchorMax = new Vector2(1, 1);
        cRt.pivot = new Vector2(0.5f, 1);
        cRt.sizeDelta = Vector2.zero;
        cRt.anchoredPosition = Vector2.zero;
        container.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        optionsScroll = scrollGo.GetComponent<ScrollRect>();
        optionsScroll.viewport = vrt; optionsScroll.content = cRt;
        optionsScroll.horizontal = false; optionsScroll.vertical = true;
        optionsScroll.movementType = ScrollRect.MovementType.Clamped;
        optionsScroll.scrollSensitivity = 35;
        var vlg = container.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 12;
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        optionHint = CreateText(card.transform, "ScrollHint", font, 18, TextAlignmentOptions.Center, new Vector2(500, 28));
        optionHint.rectTransform.anchorMin = optionHint.rectTransform.anchorMax = new Vector2(0.5f, 0);
        optionHint.rectTransform.anchoredPosition = new Vector2(0, 64);
        optionHint.text = "滚动查看更多选项";

        // 左上角：只读遗物栏 + 药水栏（布局同战斗面板）
        inventoryBar = InventoryBar.Build(transform, cardRt);
        // 事件中药水可点击：治疗药水可使用，其它药水可丢弃
        inventoryBar.onPotionClicked = OnEventPotionClicked;
        inventoryBar.transform.SetAsLastSibling();   // 盖在事件卡上方，避免遮住遗物/药水槽
    }

    private void OnEventPotionClicked(PotionData p, RectTransform slot)
    {
        if (p == null || slot == null) return;
        var run = RunDirector.Instance != null ? RunDirector.Instance.RunData : null;
        if (run == null) return;

        // 同一个槽再次点击 → 收起
        if (potionMenu != null && potionMenuOwner == slot)
        {
            ClosePotionMenu();
            return;
        }
        ClosePotionMenu();

        bool canUse = p.effect != null && p.effect.type == "HealPercent";

        var menu = new GameObject("PotionQuickMenu", typeof(RectTransform));
        menu.transform.SetParent(slot, false);
        var rt = menu.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -6f);
        potionMenu = menu;
        potionMenuOwner = slot;

        var items = new System.Collections.Generic.List<(string label, Action action)>();
        if (canUse) items.Add(("使用", () => UseHealPotionInEvent(run, p)));
        items.Add(("丢弃", () => DiscardPotionInEvent(run, p)));
        items.Add(("×", null));

        const float h = 34f;
        const float gap = 6f;
        var widths = new float[items.Count];
        float total = 0f;
        for (int i = 0; i < items.Count; i++)
        {
            widths[i] = items[i].label == "×" ? 30f : 76f;
            total += widths[i];
        }
        total += gap * (items.Count - 1);
        rt.sizeDelta = new Vector2(total, h);

        float x = -total / 2f;
        for (int i = 0; i < items.Count; i++)
        {
            float cx = x + widths[i] / 2f;
            CreateMenuButton(menu.transform, items[i].label, widths[i], h, cx, items[i].action);
            x += widths[i] + gap;
        }
    }

    private void CreateMenuButton(Transform parent, string label, float width, float height, float x, Action onClick)
    {
        var go = new GameObject("MenuBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(x, 0f);

        var img = go.GetComponent<Image>();
        img.color = new Color(0.24f, 0.26f, 0.33f, 0.98f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.36f, 0.4f, 0.5f, 1f);
        colors.pressedColor = new Color(0.18f, 0.2f, 0.26f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(() =>
        {
            if (onClick != null) onClick();
            else ClosePotionMenu();
        });

        var t = CreateText(go.transform, "Label", Res.Load<TMP_FontAsset>("Fonts/simhei SDF"), 18, TextAlignmentOptions.Center, new Vector2(width, height));
        t.text = label;
        t.enableWordWrapping = false;
        var lrt = t.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
    }

    private void UseHealPotionInEvent(RunData run, PotionData p)
    {
        if (run == null || p == null) return;
        float pct = ToFloat(p.effect != null ? p.effect.value : null);
        int heal = Mathf.Max(1, Mathf.RoundToInt(run.MaxHp * pct));
        run.CurrentHp = Mathf.Min(run.MaxHp, run.CurrentHp + heal);
        run.TryRemovePotion(p.id);
        ClosePotionMenu();
        RefreshEventVitals();
    }

    private void DiscardPotionInEvent(RunData run, PotionData p)
    {
        if (run == null || p == null) return;
        run.TryRemovePotion(p.id);
        ClosePotionMenu();
        RefreshEventVitals();
    }

    private void ClosePotionMenu()
    {
        if (potionMenu != null) Destroy(potionMenu);
        potionMenu = null;
        potionMenuOwner = null;
    }

    private void RefreshEventVitals()
    {
        inventoryBar?.Refresh();
        if (infoText == null) return;

        var run = RunDirector.Instance != null ? RunDirector.Instance.RunData : null;
        CurrencyUI.Set(infoText, run != null ? $"生命 {run.CurrentHp}/{run.MaxHp}\n金币 {run.Gold}" : "");
    }

    private static float ToFloat(object value)
    {
        if (value == null) return 0f;
        if (value is float f) return f;
        if (value is double d) return (float)d;
        if (value is int i) return i;
        if (value is long l) return l;
        if (float.TryParse(value.ToString(), out var parsed)) return parsed;
        return 0f;
    }

    private void CreateOptionButton(string text, Action onClick, bool interactable = true)
    {
        optionCount++;
        var go = new GameObject("OptionButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(optionContainer, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(720, 84);
        var layout = go.AddComponent<LayoutElement>();
        layout.preferredHeight = 84; layout.minHeight = 84;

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
        StyleEventButton(btn);
        btn.onClick.AddListener(() => onClick?.Invoke());

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var label = CreateText(go.transform, "Label", font, 22, TextAlignmentOptions.Center, Vector2.zero);
        var lRt = label.rectTransform;
        lRt.anchorMin = Vector2.zero;
        lRt.anchorMax = Vector2.one;
        lRt.offsetMin = new Vector2(70, 10);
        lRt.offsetMax = new Vector2(-26, -10);
        label.text = text;
        label.enableWordWrapping = true;
        if (!interactable) label.color = new Color(0.5f, 0.5f, 0.55f);
        var seal = CreateText(go.transform, "SuitSeal", font, 27, TextAlignmentOptions.Center, new Vector2(40, 40));
        seal.rectTransform.anchorMin = seal.rectTransform.anchorMax = new Vector2(0, 0.5f);
        seal.rectTransform.anchoredPosition = new Vector2(26, 0);
        seal.text = suitGlyph;
        seal.color = interactable ? accent : Color.gray;
    }

    private Sprite Skin(string name)
    {
        if (!skins.TryGetValue(name, out var sprite))
        {
            var all = Res.LoadAll<Sprite>("Battle/" + name);
            sprite = all != null && all.Length > 0 ? all[0] : null;
            if (sprite != null) skins[name] = sprite;
        }
        return sprite;
    }

    private void ApplyEventTheme(string theme)
    {
        switch (theme)
        {
            case "Heart": suitGlyph = "♥"; accent = new Color(1f, 0.65f, 0.71f); break;
            case "Club": suitGlyph = "♣"; accent = new Color(0.65f, 0.91f, 0.68f); break;
            case "Diamond": suitGlyph = "♦"; accent = new Color(1f, 0.8f, 0.43f); break;
            default: theme = "Spade"; suitGlyph = "♠"; accent = new Color(0.7f, 0.84f, 1f); break;
        }
        frameImage.sprite = Skin("Event" + theme);
        frameImage.type = Image.Type.Simple;
        titleText.color = accent;
        optionHint.color = accent;
        EventUtilityButtonStyle.Apply(deckButton, accent, false);
    }

    private void StyleEventButton(Button button)
    {
        var image = button.targetGraphic as Image;
        image.sprite = Skin("EventChoice");
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 5f;
        image.color = Color.white;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.Lerp(Color.white, accent, 0.3f) * 1.15f;
        colors.pressedColor = new Color(0.7f, 0.7f, 0.75f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.4f, 0.4f, 0.43f, 0.85f);
        colors.fadeDuration = 0.1f;
        button.colors = colors;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions align, Vector2 sizeDelta)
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
