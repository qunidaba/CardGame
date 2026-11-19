using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>
/// 商店界面：附魔区（随机/自定义）、遗物区、药水区。运行时构建 UI。
/// </summary>
public class ShopPanel : BasePanel
{
    private ShopSystem shopSystem;
    private ShopInventory inventory;
    private RunData runData;
    private RelicSystem relicSystem;
    private Action onCloseCb;
    private Action onChangedCb;

    private TextMeshProUGUI goldText;
    private Transform content;

    private bool built;
    private InventoryBar inventoryBar;
    private ScrollRect productScroll;
    private static Sprite panelSkin, rowSkin, buttonSkin, slotSkin;
    private static Sprite priceSkin, footerSkin;
    private static readonly Dictionary<Sprite, Sprite> grayIcons = new Dictionary<Sprite, Sprite>();

    public void ShowShop(ShopInventory inv, RunData rd, RelicSystem rs, Action onClose, Action onChanged = null)
    {
        inventory = inv;
        runData = rd;
        relicSystem = rs;
        onCloseCb = onClose;
        onChangedCb = onChanged;
        shopSystem = new ShopSystem();

        EnsureBuilt();
        ChapterBackgroundUI.Apply(transform, runData?.actId ?? 1);
        Refresh();
        Show();
        Canvas.ForceUpdateCanvases();
        productScroll.verticalNormalizedPosition = 1f;
    }

    private void Refresh()
    {
        if (runData == null || inventory == null) return;

        CurrencyUI.Set(goldText, $"金币：{runData.Gold}");
        inventoryBar?.Refresh();

        for (int i = content.childCount - 1; i >= 0; i--)
        {
            content.GetChild(i).gameObject.SetActive(false);
            Destroy(content.GetChild(i).gameObject);
        }

        // ===== 附魔区 =====
        MakeHeader("附魔区");
        foreach (var e in inventory.enchantments)
        {
            var entry = e;
            var ench = ConfigLoader.GetEnchantment(entry.enchantmentId);
            if (ench == null) continue;

            var row = MakeRow();
            var description = MakeText(row, $"<b><color=#E5C17F>{ench.name}</color></b>\n<size=85%>{ench.description}</size>", 22, TextAlignmentOptions.Left, 500);
            description.GetComponent<LayoutElement>().flexibleWidth = 1;
            description.enableAutoSizing = true;
            description.fontSizeMin = 17; description.fontSizeMax = 22;

            var btnRandom = MakeButton(row, entry.sold ? "已售出" : $"随机附魔\n{entry.priceRandom} 金", 150, () =>
            {
                if (shopSystem.BuyEnchant(entry, runData, false, 0, Suit.Spade, out int rr, out Suit rs))
                {
                    // 随机牌：弹面板告诉玩家附魔到了哪张牌
                    ShowEnchantResult(entry.enchantmentId, rr, rs);
                    Refresh();
                    onChangedCb?.Invoke();
                }
            });
            btnRandom.interactable = !entry.sold && runData.Gold >= entry.priceRandom;

            var btnCustom = MakeButton(row, entry.sold ? "已售出" : $"指定牌附魔\n{entry.priceCustom} 金", 150, () =>
            {
                // 指定牌：显示全部 52 张牌让玩家挑（和事件选牌一致）
                if (UIManager.Instance == null) return;
                UIManager.Instance.ShowPanel<CardPickerPanel>()?.ShowPicker(
                    $"选择要附魔的牌（{ench.name}）",
                    (rank, suit) =>
                    {
                        if (shopSystem.BuyEnchant(entry, runData, true, rank, suit, out _, out _))
                        {
                            Refresh();
                            onChangedCb?.Invoke();
                        }
                    },
                    () => { });
            });
            btnCustom.interactable = !entry.sold && runData.Gold >= entry.priceCustom;
        }

        // ===== 遗物区（横向，图标优先）=====
        MakeHeader("遗物区");
        var relicBar = MakeItemBar();
        foreach (var e in inventory.relics)
            MakeShopItemSlot(relicBar, e);

        // ===== 药水区（横向，图标优先）=====
        MakeHeader("药水区");
        var potionBar = MakeItemBar();
        foreach (var e in inventory.potions)
            MakeShopItemSlot(potionBar, e);

    }

    /// <summary>随机牌附魔结果：用事件结算面板展示「哪张牌获得了什么附魔」</summary>
    private void ShowEnchantResult(int enchantmentId, int rank, Suit suit)
    {
        if (UIManager.Instance == null) return;

        var outcome = new EventOutcome();
        outcome.enchantments.Add(new GrantedEnchantment
        {
            cardKey = RunData.GetCardKey(rank, suit),
            cardDisplayName = $"{RankLabel(rank)}{SuitSymbol(suit)}",
            enchantmentId = enchantmentId
        });

        UIManager.Instance.ShowPanel<EventResultPanel>()?.ShowOutcome(outcome, null);
    }

    // ===== 行构建 =====

    // ===== 横向物品栏（遗物 / 药水）=====

    private Transform MakeItemBar()
    {
        var go = new GameObject("ItemBar", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        go.transform.SetParent(content, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(960, 204);
        go.GetComponent<LayoutElement>().preferredHeight = 204;
        var hlg = go.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 22;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        return go.transform;
    }

    /// <summary>
    /// 单个商店物品：100×100 的格子（有图标显示图标，没图标把名字居中），
    /// 金币价格显示在格子正下方；悬停显示具体效果。
    /// </summary>
    private void MakeShopItemSlot(Transform parent, ShopEntry e)
    {
        // 整个条目 = 格子 + 下方价格
        var item = new GameObject("Item", typeof(RectTransform));
        item.transform.SetParent(parent, false);
        item.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, 196f);

        // ===== 100×100 格子 =====
        var slot = new GameObject("Slot", typeof(RectTransform), typeof(Image), typeof(Button));
        slot.transform.SetParent(item.transform, false);
        var srt = slot.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.5f, 1f);
        srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.anchoredPosition = Vector2.zero;
        srt.sizeDelta = new Vector2(136f, 136f);

        var img = slot.GetComponent<Image>();
        img.sprite = slotSkin;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 10f;
        img.color = Color.white;

        bool canBuy = !e.sold && runData.Gold >= e.price;
        var btn = slot.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.interactable = canBuy;
        var colors = btn.colors;
        colors.highlightedColor = new Color(1.3f, 1.2f, 1.05f);
        colors.pressedColor = new Color(0.65f, 0.6f, 0.55f);
        colors.disabledColor = e.sold ? new Color(0.4f, 0.4f, 0.42f) : new Color(0.72f, 0.58f, 0.58f);
        btn.colors = colors;

        var entry = e;
        btn.onClick.AddListener(() => OnBuyItem(entry));

        // 图标优先；没有图标就把名字居中显示
        string iconPath = GetEntryIconPath(e);
        Sprite sprite = !string.IsNullOrEmpty(iconPath) ? Res.Load<Sprite>(iconPath) : null;

        if (sprite != null)
        {
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(slot.transform, false);
            var irt = iconGo.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.5f, 0.5f);
            irt.anchorMax = new Vector2(0.5f, 0.5f);
            irt.pivot = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = Vector2.zero;
            irt.sizeDelta = new Vector2(92f, 92f);
            var iimg = iconGo.GetComponent<Image>();
            iimg.sprite = canBuy ? sprite : GrayscaleIcon(sprite);
            iimg.preserveAspect = true;
            iimg.raycastTarget = false;
            iimg.color = new Color(1, 1, 1, e.sold ? 0.45f : 1f);
        }
        else
        {
            var nameText = MakeText(slot.transform, e.label, 17f, TextAlignmentOptions.Center, 96f);
            var nrt = nameText.rectTransform;
            nrt.anchorMin = Vector2.zero;
            nrt.anchorMax = Vector2.one;
            nrt.offsetMin = new Vector2(4f, 4f);
            nrt.offsetMax = new Vector2(-4f, -4f);
            nameText.enableWordWrapping = true;
        }

        // ===== 价格（格子正下方）=====
        var nameLabel = MakeText(item.transform, e.label, 18, TextAlignmentOptions.Center, 160);
        var nrtLabel = nameLabel.rectTransform;
        nrtLabel.anchorMin = nrtLabel.anchorMax = new Vector2(0.5f, 0);
        nrtLabel.pivot = new Vector2(0.5f, 0);
        nrtLabel.anchoredPosition = new Vector2(0, 34);
        nrtLabel.sizeDelta = new Vector2(160, 26);
        nameLabel.enableAutoSizing = true; nameLabel.fontSizeMin = 14; nameLabel.fontSizeMax = 18;
        var priceTag = new GameObject("PriceTag", typeof(RectTransform), typeof(Image));
        priceTag.transform.SetParent(item.transform, false);
        var tagRt = priceTag.GetComponent<RectTransform>();
        tagRt.anchorMin = tagRt.anchorMax = new Vector2(0.5f, 0);
        tagRt.pivot = new Vector2(0.5f, 0);
        tagRt.anchoredPosition = Vector2.zero; tagRt.sizeDelta = new Vector2(160, 28);
        var tagImage = priceTag.GetComponent<Image>();
        tagImage.sprite = priceSkin; tagImage.type = Image.Type.Sliced;
        tagImage.pixelsPerUnitMultiplier = 20f; tagImage.raycastTarget = false;
        var priceText = MakeText(item.transform, e.sold ? "已售出" : canBuy ? $"{e.price} 金" : $"{e.price} 金 · 不足", 17f, TextAlignmentOptions.Center, 160f);
        CurrencyUI.Set(priceText, priceText.text);
        var prt = priceText.rectTransform;
        prt.anchorMin = new Vector2(0.5f, 0f);
        prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = Vector2.zero;
        prt.sizeDelta = new Vector2(160f, 28f);
        priceText.color = e.sold ? new Color(0.58f, 0.55f, 0.48f) : canBuy ? new Color(1f, 0.85f, 0.51f) : new Color(1f, 0.61f, 0.52f);
        if (e.sold)
        {
            var sold = MakeText(slot.transform, "已售出", 22, TextAlignmentOptions.Center, 130);
            sold.rectTransform.anchorMin = sold.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sold.rectTransform.anchoredPosition = Vector2.zero;
            sold.color = new Color(0.88f, 0.81f, 0.68f);
        }

        // 悬停显示具体效果
        var tip = slot.AddComponent<HoverTooltip>();
        tip.Setup(e.label, GetEntryDescription(e) ?? "");
    }

    private void OnBuyItem(ShopEntry e)
    {
        if (e == null || runData == null || e.sold) return;

        if (e.kind == "potion")
        {
            // 药水槽没满直接买；满了让玩家选一个替换掉
            if (runData.PotionIds.Count < runData.PotionSlotCap)
            {
                if (shopSystem.BuyPotion(e, runData)) { Refresh(); onChangedCb?.Invoke(); }
                return;
            }

            var potion = ConfigLoader.GetPotion(e.id);
            if (potion == null || UIManager.Instance == null) return;

            var potionPanel = UIManager.Instance.ShowPanel<ReplacePickerPanel>();
            if (potionPanel == null) return;

            var pEntry = e;
            potionPanel.Show("药水槽已满",
                potion.name, potion.description, "#7FE3A0",
                ReplacePickerPanel.BuildPotionEntries(runData),
                replacedId =>
                {
                    if (shopSystem.BuyPotion(pEntry, runData, replacedId)) { Refresh(); onChangedCb?.Invoke(); }
                },
                () => { },
                "取消购买", newItemIcon: potion.icon, potion: true);
            return;
        }

        // 遗物：槽位没满直接买；满了让玩家选一个替换掉
        if (runData.RelicIds.Count < RelicSystem.MaxSlots)
        {
            if (shopSystem.BuyRelic(e, runData, relicSystem)) { Refresh(); onChangedCb?.Invoke(); }
            return;
        }

        var relic = ConfigLoader.GetRelic(e.id);
        if (relic == null || UIManager.Instance == null) return;

        var panel = UIManager.Instance.ShowPanel<ReplacePickerPanel>();
        if (panel == null) return;

        var entry = e;
        panel.Show("遗物槽已满",
            relic.name, relic.description, RarityUtil.ColorHex(relic.rarity),
            ReplacePickerPanel.BuildRelicEntries(runData),
            replacedId =>
            {
                if (shopSystem.BuyRelic(entry, runData, relicSystem, replacedId)) { Refresh(); onChangedCb?.Invoke(); }
            },
            () => { },
            "取消购买", newItemIcon: relic.iconPath);
    }

    /// <summary>商店条目的效果说明（遗物 / 药水）</summary>
    private static string GetEntryDescription(ShopEntry e)
    {
        if (e == null) return null;
        if (e.kind == "relic") return ConfigLoader.GetRelic(e.id)?.description;
        if (e.kind == "potion") return ConfigLoader.GetPotion(e.id)?.description;
        return null;
    }

    /// <summary>商店条目的图标路径（遗物 iconPath / 药水 icon）</summary>
    private static string GetEntryIconPath(ShopEntry e)
    {
        if (e == null) return null;
        if (e.kind == "relic") return ConfigLoader.GetRelic(e.id)?.iconPath;
        if (e.kind == "potion") return ConfigLoader.GetPotion(e.id)?.icon;
        return null;
    }

    private void MakeHeader(string text)
    {
        var t = MakeText(content, text, 26, TextAlignmentOptions.Left, 700);
        t.color = new Color(1f, 0.85f, 0.4f);
        t.rectTransform.sizeDelta = new Vector2(720, 40);
        t.fontStyle = FontStyles.Bold;
        t.characterSpacing = 4;
        t.GetComponent<LayoutElement>().preferredHeight = 44;
    }

    private Transform MakeRow()
    {
        var go = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        go.transform.SetParent(content, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(960, 94);
        go.GetComponent<LayoutElement>().preferredHeight = 94;
        var background = go.GetComponent<Image>();
        background.sprite = rowSkin; background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 10f; background.raycastTarget = false;
        var hlg = go.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12;
        hlg.padding = new RectOffset(16, 16, 8, 8);
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        return go.transform;
    }

    private TextMeshProUGUI MakeText(Transform parent, string text, float size, TextAlignmentOptions align, float width)
    {
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.text = text;
        t.raycastTarget = false;
        t.enableWordWrapping = true;
        t.color = new Color(0.9f, 0.87f, 0.81f);
        t.rectTransform.sizeDelta = new Vector2(width, 72);
        var layout = go.AddComponent<LayoutElement>();
        layout.preferredWidth = width; layout.preferredHeight = 72;
        return t;
    }

    private Button MakeButton(Transform parent, string label, float width, Action onClick, int style = 0)
    {
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 64);
        var layout = go.AddComponent<LayoutElement>();
        layout.preferredWidth = width; layout.preferredHeight = 64;

        var img = go.GetComponent<Image>();
        img.sprite = style == 0 ? buttonSkin : footerSkin;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = style == 0 ? 12f : 10f;
        img.color = Color.white;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.highlightedColor = new Color(1.3f, 1.2f, 1.05f);
        colors.selectedColor = new Color(1.2f, 1.15f, 1.05f);
        colors.pressedColor = new Color(0.68f, 0.62f, 0.53f);
        colors.disabledColor = new Color(0.48f, 0.44f, 0.44f, 0.9f);
        colors.fadeDuration = 0.1f;
        btn.colors = colors;
        btn.onClick.AddListener(() => onClick?.Invoke());

        var t = MakeText(go.transform, label, 20, TextAlignmentOptions.Center, width - 8);
        CurrencyUI.Set(t, label);
        var trt = t.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(style == 0 ? 44 : 18, 5);
        trt.offsetMax = new Vector2(style == 0 ? -25 : -18, -5);
        t.fontStyle = FontStyles.Bold;
        t.color = style == 0 ? new Color(0.24f, 0.14f, 0.1f) : new Color(1f, 0.9f, 0.7f);
        t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 20;
        return btn;
    }

    // ===== 基础 UI =====

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;
        EnsureSkins();

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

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

        var card = new GameObject("ShopCard", typeof(RectTransform));
        card.transform.SetParent(transform, false);
        var crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(1060, 840);
        crt.anchoredPosition = new Vector2(180f, -20f);
        // 底色铺到木框内侧，框架素材中的透明区域也不会透出章节背景。
        var backing = new GameObject("Interior", typeof(RectTransform), typeof(Image));
        backing.transform.SetParent(card.transform, false);
        var backingRt = backing.GetComponent<RectTransform>();
        backingRt.anchorMin = Vector2.zero;
        backingRt.anchorMax = Vector2.one;
        backingRt.offsetMin = new Vector2(24f, 24f);
        backingRt.offsetMax = new Vector2(-24f, -24f);
        var backingImage = backing.GetComponent<Image>();
        backingImage.color = new Color32(22, 30, 29, 255);
        backingImage.raycastTarget = false;

        var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(card.transform, false);
        var frameRt = frame.GetComponent<RectTransform>();
        frameRt.anchorMin = Vector2.zero;
        frameRt.anchorMax = Vector2.one;
        frameRt.offsetMin = frameRt.offsetMax = Vector2.zero;
        var cardImage = frame.GetComponent<Image>();
        cardImage.sprite = panelSkin; cardImage.type = Image.Type.Sliced;
        cardImage.pixelsPerUnitMultiplier = 4f; cardImage.color = Color.white;

        var title = MakeText(card.transform, "旅途商行", 40, TextAlignmentOptions.Left, 700);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0, 1);
        title.rectTransform.pivot = new Vector2(0, 1);
        title.rectTransform.anchoredPosition = new Vector2(64, -68);
        title.rectTransform.sizeDelta = new Vector2(600, 54);
        title.fontStyle = FontStyles.Bold; title.characterSpacing = 5;
        title.color = new Color(0.96f, 0.82f, 0.55f);
        var subtitle = MakeText(card.transform, "附魔工坊  /  遗物珍藏  /  随身药剂", 19, TextAlignmentOptions.Left, 600);
        subtitle.rectTransform.anchorMin = subtitle.rectTransform.anchorMax = new Vector2(0, 1);
        subtitle.rectTransform.pivot = new Vector2(0, 1);
        subtitle.rectTransform.anchoredPosition = new Vector2(67, -124);
        subtitle.rectTransform.sizeDelta = new Vector2(600, 30);
        subtitle.color = new Color(0.65f, 0.59f, 0.48f);

        goldText = MakeText(card.transform, "", 26, TextAlignmentOptions.Center, 700);
        goldText.rectTransform.anchorMin = goldText.rectTransform.anchorMax = new Vector2(1, 1);
        goldText.rectTransform.pivot = new Vector2(1, 1);
        goldText.rectTransform.anchoredPosition = new Vector2(-64, -80);
        goldText.rectTransform.sizeDelta = new Vector2(260, 54);
        goldText.color = new Color(1f, 0.85f, 0.49f);

        var scrollGo = new GameObject("Products", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(card.transform, false);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero; scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(60, 126); scrollRt.offsetMax = new Vector2(-60, -184);
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vpRt = viewport.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero; vpRt.offsetMax = new Vector2(-20, 0);
        viewport.GetComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        var container = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        container.transform.SetParent(viewport.transform, false);
        content = container.transform;
        var vrt = container.GetComponent<RectTransform>();
        vrt.anchorMin = new Vector2(0, 1f);
        vrt.anchorMax = new Vector2(1, 1f);
        vrt.pivot = new Vector2(0.5f, 1f);
        vrt.sizeDelta = Vector2.zero;
        vrt.anchoredPosition = Vector2.zero;
        container.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        productScroll = scrollGo.GetComponent<ScrollRect>();
        productScroll.viewport = vpRt; productScroll.content = vrt;
        productScroll.horizontal = false; productScroll.vertical = true;
        productScroll.scrollSensitivity = 45;
        productScroll.movementType = ScrollRect.MovementType.Clamped;
        var track = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        track.transform.SetParent(scrollGo.transform, false);
        var trackRt = track.GetComponent<RectTransform>();
        trackRt.anchorMin = new Vector2(1, 0); trackRt.anchorMax = Vector2.one;
        trackRt.pivot = new Vector2(1, 0.5f);
        trackRt.sizeDelta = new Vector2(10, 0); trackRt.anchoredPosition = Vector2.zero;
        track.GetComponent<Image>().color = new Color(0.08f, 0.065f, 0.07f);
        var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(track.transform, false);
        var handleRt = handle.GetComponent<RectTransform>();
        handleRt.anchorMin = Vector2.zero; handleRt.anchorMax = Vector2.one;
        handleRt.offsetMin = Vector2.zero; handleRt.offsetMax = Vector2.zero;
        var handleImage = handle.GetComponent<Image>();
        handleImage.color = new Color(0.64f, 0.48f, 0.27f);
        var scrollbar = track.GetComponent<Scrollbar>();
        scrollbar.handleRect = handleRt; scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        productScroll.verticalScrollbar = scrollbar;
        productScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        var vlg = container.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8;
        vlg.padding = new RectOffset(8, 8, 4, 4);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var footer = new GameObject("Footer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        footer.transform.SetParent(card.transform, false);
        var footerRt = footer.GetComponent<RectTransform>();
        footerRt.anchorMin = footerRt.anchorMax = new Vector2(0.5f, 0);
        footerRt.pivot = new Vector2(0.5f, 0);
        footerRt.anchoredPosition = new Vector2(0, 40);
        footerRt.sizeDelta = new Vector2(920, 60);
        var footerLayout = footer.GetComponent<HorizontalLayoutGroup>();
        footerLayout.spacing = 18; footerLayout.childAlignment = TextAnchor.MiddleRight;
        footerLayout.childControlWidth = false; footerLayout.childControlHeight = true;
        footerLayout.childForceExpandWidth = footerLayout.childForceExpandHeight = false;
        MakeButton(footer.transform, "查看牌组附魔", 210, () => UIManager.Instance?.ShowPanel<CardPickerPanel>()?.ShowViewer("牌组附魔", null), 1);
        MakeButton(footer.transform, "离开商店", 190, () =>
        {
            var cb = onCloseCb; onCloseCb = null; Hide(); cb?.Invoke();
        }, 1);
        var hint = MakeText(card.transform, "滚动浏览商品 · 悬停图标查看详情", 17, TextAlignmentOptions.Left, 500);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0, 0);
        hint.rectTransform.pivot = new Vector2(0, 0);
        hint.rectTransform.anchoredPosition = new Vector2(64, 54);
        hint.rectTransform.sizeDelta = new Vector2(480, 30);
        hint.color = new Color(0.65f, 0.59f, 0.48f);

        // 左上角：只读遗物栏 + 药水栏（同战斗面板）
        inventoryBar = InventoryBar.Build(transform);
    }

    private static void EnsureSkins()
    {
        if (panelSkin != null) return;
        panelSkin = LoadShopSkin("ShopCabinet");
        rowSkin = LoadShopSkin("ShopClothRow");
        buttonSkin = LoadShopSkin("ShopPriceTag");
        slotSkin = LoadShopSkin("ShopTray");
        priceSkin = LoadShopSkin("ShopBronzePrice");
        footerSkin = LoadShopSkin("ShopFooterButton");
    }

    private static Sprite LoadShopSkin(string name)
    {
        var all = Res.LoadAll<Sprite>("Battle/" + name);
        return all != null && all.Length > 0 ? all[0] : null;
    }

    // 单独缓存灰度缩略图，不修改原素材；兼容未开启 Read/Write 的图标。
    private static Sprite GrayscaleIcon(Sprite source)
    {
        if (grayIcons.TryGetValue(source, out var cached)) return cached;
        var rect = source.textureRect;
        float scale = Mathf.Min(1f, 128f / Mathf.Max(rect.width, rect.height));
        int width = Mathf.Max(1, Mathf.RoundToInt(rect.width * scale));
        int height = Mathf.Max(1, Mathf.RoundToInt(rect.height * scale));
        var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        target.filterMode = FilterMode.Point;
        var previous = RenderTexture.active;
        Texture2D texture = null;
        try
        {
            Graphics.Blit(source.texture, target,
                new Vector2(rect.width / source.texture.width, rect.height / source.texture.height),
                new Vector2(rect.x / source.texture.width, rect.y / source.texture.height));
            RenderTexture.active = target;
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            var pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                byte gray = (byte)((pixels[i].r * 77 + pixels[i].g * 150 + pixels[i].b * 29) >> 8);
                pixels[i] = new Color32(gray, gray, gray, pixels[i].a);
            }
            texture.SetPixels32(pixels);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * 0.5f, 100f);
            sprite.name = source.name + "_Unavailable";
            grayIcons[source] = sprite;
            return sprite;
        }
        catch
        {
            if (texture != null) Destroy(texture);
            throw;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }
    }

    private static string SuitSymbol(Suit s)
    {
        switch (s)
        {
            case Suit.Spade: return "♠";
            case Suit.Heart: return "♥";
            case Suit.Club: return "♣";
            case Suit.Diamond: return "♦";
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
