using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>
/// 奖励面板：战斗胜利后显示遗物 + 附魔三选一（同时显示）
/// </summary>
public class RewardPanel : BasePanel
{
    [Header("奖励容器")]
    public Transform rewardContainer;
    public GameObject rewardButtonPrefab;      // 附魔选项按钮预制体
    public GameObject relicRewardPrefab;       // 遗物奖励预制体（可选）

    [Header("标题/金币")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI goldText;

    private System.Action<CombatReward> onRewardConfirmed;
    private CombatReward currentReward;
    private List<EnchantmentRewardOption> selectedEnchantments = new List<EnchantmentRewardOption>();
    private int enchantmentSelectionCount = 0;
    private int maxEnchantmentSelections = 1;

    // 奖励面板出现时：挡住对下层战斗面板的所有点击
    private GameObject rewardBlocker;

    private void OnEnable() { EnsureRewardBlocker(); }
    private void OnDisable()
    {
        if (rewardBlocker != null) { Destroy(rewardBlocker); rewardBlocker = null; }
    }

    /// <summary>在画布上、奖励面板之下放一个全屏透明拦截层（拦截对战斗面板的点击）</summary>
    private void EnsureRewardBlocker()
    {
        if (rewardBlocker != null) return;
        var parent = transform.parent as RectTransform;
        if (parent == null) return;

        var go = new GameObject("RewardBlocker", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.SetAsLastSibling();

        var img = go.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);   // 透明，但拦截点击
        img.raycastTarget = true;

        // 奖励面板本身要盖在拦截层之上，才能正常点它的按钮
        transform.SetAsLastSibling();
        rewardBlocker = go;
    }

    // 自适应高度参数
    private const float ContentWidth = 900f;
    private float contentWidth = ContentWidth;
    private const float TopAreaHeight = 240f;
    private const float BottomPadding = 64f;
    private const float MinPanelHeight = 500f;
    private const float FallbackRowHeight = 150f;
    private const float RowSpacing = 18f;
    private ScrollRect rewardScroll;
    private Button collectButton;
    private static Sprite panelSkin, choiceSkin, lootSkin;
    private static Sprite[] framePieces;
    private const float FrameTopHeight = 150f;
    private const float FrameEmblemWidth = 345f;
    private const float FrameCornerWidth = 160f * 5f / 6f;

    private void EnsureTheme()
    {
        if (rewardScroll != null) return;
        panelSkin = Res.Load<Sprite>("Battle/RewardFrame");
        var choiceSprites = Res.LoadAll<Sprite>("Battle/RewardChoice");
        choiceSkin = choiceSprites != null && choiceSprites.Length > 0 ? choiceSprites[0] : null;
        lootSkin = Res.Load<Sprite>("Battle/RewardLoot");
        var rootImage = GetComponent<Image>();
        rootImage.sprite = null;
        rootImage.color = Color.clear;

        var interior = new GameObject("Interior", typeof(RectTransform), typeof(Image));
        interior.transform.SetParent(transform, false);
        var interiorRt = interior.GetComponent<RectTransform>();
        Stretch(interiorRt, new Vector2(48, 48), new Vector2(-48, -80));
        interior.GetComponent<Image>().color = new Color32(20, 30, 48, 255);
        interior.GetComponent<Image>().raycastTarget = false;
        interior.transform.SetAsFirstSibling();
        var frame = new GameObject("RewardFrame", typeof(RectTransform));
        frame.transform.SetParent(transform, false);
        Stretch(frame.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);
        BuildFrameSprites();
        frame.transform.SetSiblingIndex(1);
        // 只绘制边框切片，底色始终在外框下方；四角与徽记使用统一比例。
        float corner = FrameCornerWidth;
        AddFramePiece(frame.transform, "TopLeftCorner", 0, Vector2.up, Vector2.up,
            new Vector2(0, -FrameTopHeight), new Vector2(corner, 0));
        AddFramePiece(frame.transform, "TopRightCorner", 1, Vector2.one, Vector2.one,
            new Vector2(-corner, -FrameTopHeight), Vector2.zero);
        AddFramePiece(frame.transform, "BottomLeftCorner", 2, Vector2.zero, Vector2.zero,
            Vector2.zero, new Vector2(corner, corner));
        AddFramePiece(frame.transform, "BottomRightCorner", 3, Vector2.right, Vector2.right,
            new Vector2(-corner, 0), new Vector2(0, corner));
        AddFramePiece(frame.transform, "LeftEdge", 4, Vector2.zero, Vector2.up,
            new Vector2(0, corner), new Vector2(75, -FrameTopHeight));
        AddFramePiece(frame.transform, "RightEdge", 5, Vector2.right, Vector2.one,
            new Vector2(-75, corner), new Vector2(0, -FrameTopHeight));
        AddFramePiece(frame.transform, "BottomEdge", 6, Vector2.zero, Vector2.right,
            new Vector2(corner, 0), new Vector2(-corner, 100f * 5f / 6f));
        AddFramePiece(frame.transform, "TopLeftEdge", 7, Vector2.up, new Vector2(0.5f, 1),
            new Vector2(corner, -FrameTopHeight), new Vector2(-FrameEmblemWidth / 2, 0));
        AddFramePiece(frame.transform, "TopRightEdge", 8, new Vector2(0.5f, 1), Vector2.one,
            new Vector2(FrameEmblemWidth / 2, -FrameTopHeight), new Vector2(-corner, 0));
        AddFramePiece(frame.transform, "TopEmblem", 9, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
            new Vector2(-FrameEmblemWidth / 2, -FrameTopHeight), new Vector2(FrameEmblemWidth / 2, 0));

        Place(titleText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(700, 56));
        titleText.fontSize = 38;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.fontStyle = FontStyles.Bold;
        titleText.characterSpacing = 5;
        titleText.color = new Color32(246, 219, 157, 255);
        Place(goldText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(460, 44));
        goldText.fontSize = 36;
        goldText.enableAutoSizing = false;
        goldText.alignment = TextAlignmentOptions.Center;

        var scroll = new GameObject("RewardScroll", typeof(RectTransform), typeof(ScrollRect));
        scroll.transform.SetParent(transform, false);
        Stretch(scroll.GetComponent<RectTransform>(), new Vector2(54, BottomPadding), new Vector2(-54, -TopAreaHeight));
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scroll.transform, false);
        Stretch(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);
        viewport.GetComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        rewardContainer.SetParent(viewport.transform, false);
        rewardScroll = scroll.GetComponent<ScrollRect>();
        rewardScroll.viewport = viewport.GetComponent<RectTransform>();
        rewardScroll.content = (RectTransform)rewardContainer;
        rewardScroll.horizontal = false;
        rewardScroll.movementType = ScrollRect.MovementType.Clamped;
        rewardScroll.scrollSensitivity = 35;
        var contentFitter = rewardContainer.GetComponent<ContentSizeFitter>();
        if (contentFitter == null) contentFitter = rewardContainer.gameObject.AddComponent<ContentSizeFitter>();
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var collect = new GameObject("Collect", typeof(RectTransform), typeof(Image), typeof(Button));
        collect.transform.SetParent(transform, false);
        Place(collect.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0, 47), new Vector2(260, 48));
        var footerSkins = Res.LoadAll<Sprite>("Battle/ShopFooterButton");
        Skin(collect.GetComponent<Image>(), footerSkins != null && footerSkins.Length > 0 ? footerSkins[0] : lootSkin);
        collect.GetComponent<Image>().pixelsPerUnitMultiplier = 12f;
        collectButton = collect.GetComponent<Button>();
        collectButton.onClick.AddListener(ConfirmReward);
        var label = MakeLabel(collect.transform, "收下战利品", 23);
        Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
    }

    private static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = min; rt.offsetMax = max;
    }

    private static void BuildFrameSprites()
    {
        if (panelSkin == null || framePieces != null) return;
        var rect = panelSkin.rect;
        float unitX = rect.width / 1254f, unitY = rect.height / 1254f;
        framePieces = new[]
        {
            FrameSlice(rect, 0, 1074, 160, 180, unitX, unitY),
            FrameSlice(rect, 1094, 1074, 160, 180, unitX, unitY),
            FrameSlice(rect, 0, 0, 160, 160, unitX, unitY),
            FrameSlice(rect, 1094, 0, 160, 160, unitX, unitY),
            FrameSlice(rect, 0, 160, 90, 914, unitX, unitY),
            FrameSlice(rect, 1164, 160, 90, 914, unitX, unitY),
            FrameSlice(rect, 160, 0, 934, 100, unitX, unitY),
            FrameSlice(rect, 160, 1074, 260, 180, unitX, unitY),
            FrameSlice(rect, 834, 1074, 260, 180, unitX, unitY),
            FrameSlice(rect, 420, 1074, 414, 180, unitX, unitY)
        };
    }

    private static Sprite FrameSlice(Rect source, float x, float y, float width, float height, float unitX, float unitY)
    {
        return Sprite.Create(panelSkin.texture,
            new Rect(source.x + x * unitX, source.y + y * unitY, width * unitX, height * unitY),
            new Vector2(0.5f, 0.5f), panelSkin.pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }

    private static void AddFramePiece(Transform parent, string name, int index, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        var image = go.GetComponent<Image>();
        image.sprite = framePieces != null ? framePieces[index] : null;
        image.raycastTarget = false;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    private static TextMeshProUGUI MakeLabel(Transform parent, string text, float size)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<TextMeshProUGUI>();
        label.font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        label.text = text; label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
        return label;
    }

    private static void Skin(Image image, Sprite sprite)
    {
        image.sprite = sprite; image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 4f; image.color = Color.white;
    }

    private void StyleLoot(GameObject go)
    {
        ((RectTransform)go.transform).sizeDelta = new Vector2(ContentWidth, 110);
        var image = go.GetComponent<Image>() ?? go.AddComponent<Image>();
        Skin(image, lootSkin);
        var icon = go.transform.Find("IconImage") as RectTransform;
        if (icon != null) Place(icon, new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(58, 58));
        var name = go.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        if (name != null)
        {
            Place(name.rectTransform, new Vector2(0, 0.5f), new Vector2(484, 28), new Vector2(680, 32));
            name.fontSize = 25; name.alignment = TextAlignmentOptions.Left;
        }
        var desc = go.transform.Find("DescriptionText")?.GetComponent<TextMeshProUGUI>();
        if (desc != null)
        {
            Place(desc.rectTransform, new Vector2(0, 0.5f), new Vector2(484, -17), new Vector2(680, 54));
            desc.enableAutoSizing = true; desc.fontSizeMin = 16; desc.fontSizeMax = 21;
            desc.alignment = TextAlignmentOptions.Left;
            desc.color = new Color32(210, 220, 228, 255);
        }
    }

    public override void Init()
    {
        base.Init();

        // 标题 / 金币改成顶部对齐，这样面板高度变化时它们跟着顶部走
        SetTopAnchored(titleText != null ? titleText.rectTransform : null, new Vector2(0f, -26f));
        SetTopAnchored(goldText != null ? goldText.rectTransform : null, new Vector2(350f, -30f));
    }

    private static void SetTopAnchored(RectTransform rt, Vector2 pos)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(rt.anchorMin.x, 1f);
        rt.anchorMax = new Vector2(rt.anchorMax.x, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
    }

    /// <summary>
    /// 显示战斗奖励（遗物 + 附魔三选一，同时显示）
    /// </summary>
    public void ShowCombatReward(CombatReward reward, System.Action<CombatReward> callback)
    {
        EnsureTheme();
        currentReward = reward;
        int optionCount = reward.enchantmentOptions.Count;
        contentWidth = Mathf.Max(ContentWidth, optionCount * 276f + Mathf.Max(0, optionCount - 1) * 24f + 24f);
        onRewardConfirmed = callback;
        selectedEnchantments.Clear();

        titleText.text = "战斗胜利!";
        CurrencyUI.Set(goldText, $"金币：<color=#FFD700>+{reward.gold}</color>");
        bool hasOptions = reward.enchantmentOptions.Count > 0;
        collectButton.gameObject.SetActive(!hasOptions);

        // 清空旧按钮：先脱离父级再销毁，否则 Destroy 延迟到帧末，
        // 本次高度统计会把上一批还没销毁的子物体也算进去（面板会越来越长）
        for (int i = rewardContainer.childCount - 1; i >= 0; i--)
        {
            var child = rewardContainer.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }

        // 1. 如果有遗物，显示遗物（只读展示，不可选）
        if (reward.relicId > 0)
        {
            ShowRelicDisplay(reward.relicId);
        }

        // 1.5 如果有药水，显示药水（只读展示，不可选）
        if (reward.potionId > 0)
        {
            ShowPotionDisplay(reward.potionId);
        }

        // 2. 显示附魔三选一（可选）
        if (reward.enchantmentOptions.Count > 0)
        {
            ShowEnchantmentOptions(reward.enchantmentOptions);
        }

        // 3. 按内容量调整面板高度
        UpdatePanelHeight();

        Show();
        Canvas.ForceUpdateCanvases();
        rewardScroll.verticalNormalizedPosition = 1f;
    }

    /// <summary>按奖励内容量调整面板高度（遗物 / 药水 / 附魔 各自占用不同高度）</summary>
    private void UpdatePanelHeight()
    {
        var box = GetComponent<RectTransform>();
        var containerRt = rewardContainer as RectTransform;
        if (box == null || containerRt == null) return;

        // 内容容器随单行选项加宽，高度由内容决定。
        containerRt.anchorMin = new Vector2(0.5f, 1f);
        containerRt.anchorMax = new Vector2(0.5f, 1f);
        containerRt.pivot = new Vector2(0.5f, 1f);
        containerRt.anchoredPosition = Vector2.zero;
        containerRt.sizeDelta = new Vector2(contentWidth, 0f);

        var vlg = rewardContainer.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.spacing = RowSpacing;   // 预制体默认 50，标题与卡牌之间空隙太大
        }

        float contentH = MeasureContentHeight(vlg != null ? vlg.spacing : 50f);
        float bottomPadding = collectButton.gameObject.activeSelf ? 92f : BottomPadding;
        ((RectTransform)rewardScroll.transform).offsetMin = new Vector2(54, bottomPadding);
        float totalH = Mathf.Max(MinPanelHeight, TopAreaHeight + contentH + bottomPadding);

        var parent = box.parent as RectTransform;
        float panelWidth = contentWidth > ContentWidth ? contentWidth + 180f : 1040f;
        float scale = parent != null ? Mathf.Clamp(parent.rect.width / (panelWidth + 80f), 0.1f, 1f) : 1f;
        box.localScale = Vector3.one * scale;
        float maxHeight = parent != null ? Mathf.Max(300f, (parent.rect.height - 24f) / scale) : totalH;
        box.sizeDelta = new Vector2(panelWidth, Mathf.Min(totalH, maxHeight));
    }

    /// <summary>累加内容区子物体的高度（含间距）</summary>
    private float MeasureContentHeight(float spacing)
    {
        float h = 0f;
        int n = 0;

        foreach (Transform child in rewardContainer)
        {
            var rt = child as RectTransform;
            if (rt == null) continue;

            float ch = rt.sizeDelta.y;
            if (ch <= 0f) ch = rt.rect.height;
            if (ch <= 0f) ch = FallbackRowHeight;

            h += ch;
            n++;
        }

        if (n > 1) h += (n - 1) * spacing;
        return h;
    }

    private void ShowRelicDisplay(int relicId)
    {
        var relic = ConfigLoader.GetRelic(relicId);
        if (relic == null) return;

        GameObject prefab = relicRewardPrefab != null ? relicRewardPrefab : rewardButtonPrefab;
        var btnObj = Instantiate(prefab, rewardContainer);
        StyleLoot(btnObj);

        // 设置遗物图标
        var iconImage = btnObj.transform.Find("IconImage")?.GetComponent<Image>();
        if (iconImage != null)
        {
            var sprite = !string.IsNullOrEmpty(relic.iconPath)
                ? Res.Load<Sprite>(relic.iconPath) : null;
            iconImage.sprite = sprite;
            iconImage.enabled = sprite != null;
            iconImage.preserveAspect = true;
        }

        // 稀有度颜色（普通/稀有/史诗）
        string color = RarityUtil.ColorHex(relic.rarity);

        // 设置遗物名字（稀有度颜色）
        var nameText = btnObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        if (nameText != null)
        {
            nameText.text = $"<color={color}>{relic.name}</color>";
        }

        // 设置遗物描述
        var descText = btnObj.transform.Find("DescriptionText")?.GetComponent<TextMeshProUGUI>();
        if (descText != null)
        {
            descText.text = relic.description;
        }

        // 移除按钮组件，只做展示（或禁用交互）
        var btn = btnObj.GetComponent<Button>();
        if (btn != null) Destroy(btn);
    }

    /// <summary>药水奖励展示（只读，不可选）</summary>
    private void ShowPotionDisplay(int potionId)
    {
        var potion = ConfigLoader.GetPotion(potionId);
        if (potion == null) return;

        GameObject prefab = relicRewardPrefab != null ? relicRewardPrefab : rewardButtonPrefab;
        var btnObj = Instantiate(prefab, rewardContainer);
        StyleLoot(btnObj);

        var iconImage = btnObj.transform.Find("IconImage")?.GetComponent<Image>();
        if (iconImage != null)
        {
            Sprite sprite = !string.IsNullOrEmpty(potion.icon) ? Res.Load<Sprite>(potion.icon) : null;
            iconImage.sprite = sprite;
            iconImage.enabled = sprite != null;
            iconImage.preserveAspect = true;
        }

        var nameText = btnObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        if (nameText != null)
            nameText.text = $"<color=#7FE3A0>{potion.name}</color>";

        var descText = btnObj.transform.Find("DescriptionText")?.GetComponent<TextMeshProUGUI>();
        if (descText != null)
            descText.text = potion.description;

        var btn = btnObj.GetComponent<Button>();
        if (btn != null) Destroy(btn);
    }

    private void ShowEnchantmentOptions(List<EnchantmentRewardOption> options)    {
        maxEnchantmentSelections = 1;
        enchantmentSelectionCount = 0;

        // 添加分隔标题
        var sepObj = new GameObject("EnchantmentHeader", typeof(RectTransform));
        sepObj.transform.SetParent(rewardContainer, false);
        sepObj.GetComponent<RectTransform>().sizeDelta = new Vector2(ContentWidth, 32f);
        var sepText = sepObj.AddComponent<TextMeshProUGUI>();
        sepText.font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        sepText.text = "选择一项附魔";
        sepText.fontSize = 24;
        sepText.color = new Color32(222, 200, 149, 255);
        sepText.alignment = TextAlignmentOptions.Center;
        sepText.margin = Vector4.zero;

        // 所有选项保持单行，面板随选项数量加宽。
        var horizObj = new GameObject("EnchantmentHorizontalContainer", typeof(RectTransform));
        horizObj.transform.SetParent(rewardContainer, false);
        var hRt = horizObj.GetComponent<RectTransform>();
        float rowHeight = 422f;
        int columns = Mathf.Max(1, options.Count);
        hRt.sizeDelta = new Vector2(contentWidth, rowHeight + 24f);
        var grid = horizObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(276, rowHeight);
        grid.spacing = new Vector2(24, 24);
        grid.padding = new RectOffset(12, 12, 12, 12);
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;

        foreach (var opt in options)
        {
            var cell = new GameObject("ChoiceCell", typeof(RectTransform));
            cell.transform.SetParent(horizObj.transform, false);
            var btnObj = Instantiate(rewardButtonPrefab, cell.transform);
            var btn = btnObj.GetComponent<Button>();
            Place((RectTransform)btnObj.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(276, rowHeight));
            var mount = btnObj.GetComponent<Image>() ?? btnObj.AddComponent<Image>();
            Skin(mount, choiceSkin);
            btn.targetGraphic = mount;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.pressedColor = new Color(0.75f, 0.72f, 0.65f);
            btn.colors = colors;
            btnObj.AddComponent<RewardChoiceFeedback>();

            // 设置卡牌图片
            var artworkImage = btnObj.transform.Find("ArtworkImage")?.GetComponent<Image>();
            if (artworkImage != null)
            {
                Place(artworkImage.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(138, 184));
                artworkImage.preserveAspect = true;
                var card = ParseCardKey(opt.cardKey);
                if (card.HasValue)
                {
                    string resourcePath = GetResourcePath(card.Value.rank, card.Value.suit);
                    Sprite sprite = Res.Load<Sprite>($"Poker/{resourcePath}");
                    if (sprite != null)
                    {
                        artworkImage.sprite = sprite;
                        artworkImage.enabled = true;
                    }
                }
            }

            // 牌面上叠一条「已有附魔」（和牌堆/弃牌堆预览一致）
            AddExistingEnchantmentStrip(btnObj, artworkImage, opt.cardKey);

            // 设置新附魔信息
            var ench = ConfigLoader.GetEnchantment(opt.enchantmentId);
            var enchantmentText = btnObj.transform.Find("EnchantmentText")?.GetComponent<TextMeshProUGUI>();
            if (enchantmentText != null && ench != null)
            {
                Place(enchantmentText.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 106), new Vector2(212, 148));
                enchantmentText.text = $"<b>{ench.name}</b>\n<size=80%>{ench.description}</size>";
                enchantmentText.color = new Color32(58, 43, 40, 255);
                enchantmentText.enableAutoSizing = true;
                enchantmentText.fontSizeMin = 17;
                enchantmentText.fontSizeMax = 25;
                enchantmentText.alignment = TextAlignmentOptions.Top;
                enchantmentText.overflowMode = TextOverflowModes.Ellipsis;
                enchantmentText.raycastTarget = false;
            }

            var optData = opt;
            btn.onClick.AddListener(() => OnEnchantmentSelected(optData));
        }
    }

    private void OnEnchantmentSelected(EnchantmentRewardOption option)
    {
        selectedEnchantments.Add(option);
        enchantmentSelectionCount++;

        // 禁用所有附魔按钮，显示已选标记
        foreach (Transform child in rewardContainer)
        {
            var btn = child.GetComponent<Button>();
            if (btn != null)
            {
                btn.interactable = false;
                // 可选：改变颜色表示已选
                var colors = btn.colors;
                colors.normalColor = Color.gray;
                btn.colors = colors;
            }
        }

        if (enchantmentSelectionCount >= maxEnchantmentSelections)
        {
            ConfirmReward();
        }
    }

    private void ConfirmReward()
    {
        // 将选中的附魔加入奖励
        currentReward.enchantmentOptions = selectedEnchantments;
        TooltipManager.Instance?.Hide();
        Hide();
        onRewardConfirmed?.Invoke(currentReward);
    }

    /// <summary>在牌面上叠一条「已有附魔」名条（和牌堆预览一致）</summary>
    private void AddExistingEnchantmentStrip(GameObject btnObj, Image artworkImage, string cardKey)
    {
        var existing = GetCardEnchantmentNames(cardKey);
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var parent = artworkImage != null ? artworkImage.transform : btnObj.transform;

        var strip = new GameObject("ExistingEnchantStrip", typeof(RectTransform), typeof(Image));
        strip.transform.SetParent(parent, false);
        var srt = strip.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.sizeDelta = new Vector2(0f, existing.Count > 2 ? 50f : 34f);
        srt.anchoredPosition = Vector2.zero;
        var simg = strip.GetComponent<Image>();
        simg.color = new Color(0f, 0f, 0f, 0.72f);
        simg.raycastTarget = false;

        string text = existing.Count > 0
            ? string.Join("\n", existing.GetRange(0, Mathf.Min(2, existing.Count)))
            : "无附魔";
        if (existing.Count > 2) text += $"\n+{existing.Count - 2}";

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(strip.transform, false);
        var t = textGo.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = 16;
        t.alignment = TextAlignmentOptions.Center;
        t.color = existing.Count > 0 ? new Color(1f, 0.92f, 0.55f) : new Color(0.62f, 0.62f, 0.68f);
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        t.text = text;
        var trt = t.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(2f, 0f);
        trt.offsetMax = new Vector2(-2f, 0f);
    }

    /// <summary>目标牌当前已有的附魔名（含本场临时附魔，临时加「（临）」）</summary>
    private static List<string> GetCardEnchantmentNames(string cardKey)
    {
        var names = new List<string>();
        var runData = RunDirector.Instance?.RunData;
        if (runData == null || string.IsNullOrEmpty(cardKey)) return names;

        var parts = cardKey.Split('_');
        if (parts.Length != 2) return names;
        if (!System.Enum.TryParse(parts[0], out Suit suit)) return names;
        if (!int.TryParse(parts[1], out int rank)) return names;

        var temp = runData.GetTempEnchantments(rank, suit);
        foreach (var id in runData.GetCardEnchantments(rank, suit))
        {
            if (temp != null && temp.Contains(id)) continue;   // 临时附魔不显示在奖励面板
            var e = ConfigLoader.GetEnchantment(id);
            if (e == null) continue;
            names.Add(e.name);
        }
        return names;
    }

    private (int rank, Suit suit)? ParseCardKey(string cardKey)
    {
        var parts = cardKey.Split('_');
        if (parts.Length == 2 && 
            System.Enum.TryParse(parts[0], out Suit suit) && 
            int.TryParse(parts[1], out int rank))
        {
            return (rank, suit);
        }
        return null;
    }

    private string GetResourcePath(int rank, Suit suit)
    {
        string rankStr = rank switch
        {
            11 => "J",
            12 => "Q",
            13 => "K",
            14 => "A",
            _ => rank.ToString()
        };

        string suitLetter = suit switch
        {
            Suit.Spade => "S",
            Suit.Heart => "H",
            Suit.Club => "C",
            Suit.Diamond => "D",
            _ => ""
        };

        return $"{rankStr}-{suitLetter}";
    }
}
