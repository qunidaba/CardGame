using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>胜负结算：本局数据、物品图片与可展开详情的图标轨迹。</summary>
public class ResultPanel : BasePanel
{
    private bool built;
    private TMP_FontAsset font;
    private TextMeshProUGUI title;
    private Image crest, frame;
    private RectTransform content, viewport;
    private GameObject journeyDialog;
    private ScrollRect scroll;
    private Color accent;
    private float contentWidth;
    private readonly List<Outline> nodeOutlines = new List<Outline>();
    private bool historyMode;
    private Action returnToHistory;
    private Dictionary<string, List<string>> historyDeck;
    private Button restartButton;

    public override void Init() { base.Init(); EnsureBuilt(); }

    public void ShowResult(bool win)
    {
        historyMode = false;
        returnToHistory = null; historyDeck = null;
        RenderResult(RunResultData.Capture(RunDirector.Instance != null ? RunDirector.Instance.RunData : null, win), win);
    }

    public void ShowHistory(RunHistory.Record record, Dictionary<string, List<string>> deck, Action onBack)
    {
        historyMode = true;
        returnToHistory = onBack;
        historyDeck = deck ?? new Dictionary<string, List<string>>();
        var data = RunResultData.FromHistory(record);
        RenderResult(data, data.win);
    }

    private void RenderResult(RunResultData run, bool win)
    {
        EnsureBuilt();
        CloseJourneyDetail();
        accent = win ? new Color32(239, 201, 118, 255) : new Color32(218, 139, 139, 255);
        title.text = win ? "通关胜利" : "战斗失败";
        title.color = accent;
        crest.sprite = LoadSkin(win ? "ResultVictoryCrest" : "ResultDefeatCrest");
        crest.enabled = crest.sprite != null;
        frame.color = win ? Color.white : new Color(0.88f, 0.78f, 0.83f);
        restartButton.transform.Find("Label").GetComponent<TMP_Text>().text = historyMode ? "返回战绩" : "重新开始";
        Show();
        Canvas.ForceUpdateCanvases();
        contentWidth = Mathf.Max(320, viewport.rect.width - 32);
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            content.GetChild(i).gameObject.SetActive(false);
            Destroy(content.GetChild(i).gameObject);
        }
        nodeOutlines.Clear();
        if (run == null) TextBlock(content, "暂无本局数据", 24, 72);
        else
        {
            BuildStats(run);
            BuildOverview(run);
            if (run.hasItems) BuildInventory(run);
            else TextBlock(content, "这条战绩未记录遗物与药水", 20, 42);
            BuildJourney(run.battleLog);
        }
        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = 1;
    }

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;
        font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            child.SetActive(false); Destroy(child);
        }
        var overlay = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
        overlay.sprite = null; overlay.color = new Color(0.015f, 0.02f, 0.04f, 0.96f);
        overlay.raycastTarget = true;
        Stretch((RectTransform)transform, Vector2.zero, Vector2.zero);
        var card = Rect("ResultCard", transform);
        card.anchorMin = new Vector2(0.04f, 0.04f); card.anchorMax = new Vector2(0.96f, 0.96f);
        card.offsetMin = card.offsetMax = Vector2.zero;
        card.gameObject.AddComponent<Image>().color = new Color32(16, 23, 36, 255);
        var border = Rect("Frame", card);
        Stretch(border, Vector2.zero, Vector2.zero);
        frame = border.gameObject.AddComponent<Image>();
        frame.sprite = LoadSkin("MenuPanel"); frame.type = Image.Type.Sliced;
        frame.fillCenter = false; frame.pixelsPerUnitMultiplier = 5f; frame.raycastTarget = false;
        crest = ImageAt(card, "Crest", null, new Vector2(0.5f, 1), new Vector2(-300, -86), new Vector2(140, 124));
        title = Label(card, "Title", "", 46, TextAlignmentOptions.Center);
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(500, 68));
        title.fontStyle = FontStyles.Bold; title.characterSpacing = 8;

        var scrollRoot = Rect("Scroll", card);
        Stretch(scrollRoot, new Vector2(64, 132), new Vector2(-64, -176));
        scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        viewport = Rect("Viewport", scrollRoot);
        Stretch(viewport, Vector2.zero, new Vector2(-20, 0));
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        content = Rect("Content", viewport);
        content.anchorMin = Vector2.up; content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1); content.sizeDelta = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 4, 12); layout.spacing = 20;
        layout.childControlWidth = true; layout.childControlHeight = false;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = content; scroll.viewport = viewport;
        scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 45;
        AddScrollbar(scrollRoot);

        var footer = Rect("Actions", card);
        Place(footer, new Vector2(0.5f, 0), new Vector2(0, 75), new Vector2(940, 64));
        var row = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 24;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        restartButton = AddAction(footer, "重新开始", "MenuButtonGold", () =>
        {
            TooltipManager.Instance?.Hide();
            Hide();
            if (historyMode) returnToHistory?.Invoke();
            else RunDirector.Instance?.StartNewRun();
        });
        AddAction(footer, "返回主菜单", "MenuButtonSilver", () => RunDirector.Instance?.ReturnToMainMenu());
        var viewer = AddAction(footer, "牌组附魔", null, () =>
        {
            var picker = UIManager.Instance?.ShowPanel<CardPickerPanel>();
            if (historyMode) picker?.ShowViewerMap("该局牌组附魔", historyDeck, () => UIManager.Instance?.Hide<CardPickerPanel>());
            else picker?.ShowViewer("牌组附魔", null);
        });
        EventUtilityButtonStyle.Apply(viewer, new Color(0.7f, 0.84f, 1f), false);
        var viewerLabel = viewer.transform.Find("Label").GetComponent<TMP_Text>();
        viewerLabel.enableAutoSizing = true;
        viewerLabel.fontSizeMin = 18;
        viewerLabel.fontSizeMax = 25;
        viewerLabel.enableWordWrapping = false;
    }

    private void BuildStats(RunResultData run)
    {
        var row = Rect("Stats", content); row.sizeDelta = new Vector2(contentWidth, 98);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 14; layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        Stat(row, "抵达章节", "第 " + run.actId + " 章");
        Stat(row, "累计伤害", run.hasDamage ? run.totalDamageDealt.ToString() : "—");
        Stat(row, "剩余金币", "金币：" + run.Gold, true);
        Stat(row, "累计获得", run.hasTotalGold ? "金币：" + run.totalGoldGained : "—", run.hasTotalGold);
    }

    private void Stat(Transform parent, string caption, string value, bool money = false)
    {
        var box = Rect(caption, parent);
        box.gameObject.AddComponent<Image>().color = new Color32(25, 36, 53, 255);
        var heading = Label(box, "Caption", caption, 18, TextAlignmentOptions.Center);
        Place(heading.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(220, 26));
        heading.color = new Color32(153, 170, 194, 255);
        var number = Label(box, "Value", value, 30, TextAlignmentOptions.Center);
        Place(number.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(220, 38));
        number.color = accent; number.enableAutoSizing = true; number.fontSizeMin = 18; number.fontSizeMax = 30;
        if (money) CurrencyUI.Set(number, value);
    }

    private void BuildOverview(RunResultData run)
    {
        string destiny = run.HasMainDestiny ? DestinyInfo.SuitName((Suit)run.mainDestinySuit) : "尚未确立";
        string points = run.destinyPoints != null && run.destinyPoints.Count >= 4
            ? $"   ♠ {run.destinyPoints[0]}   ♥ {run.destinyPoints[1]}   ♣ {run.destinyPoints[2]}   ♦ {run.destinyPoints[3]}" : "";
        var text = TextBlock(content,
            $"难度 {run.difficulty}   ·   抵达第 {run.battleIndex} 场   ·   主命格：{destiny}" + (run.hasSeed ? $"   ·   种子 {run.seed}" : "")
                + (points.Length > 0 ? "\n命格" + points : ""), 20, 64);
        text.color = new Color32(176, 189, 207, 255);
    }

    private void BuildInventory(RunResultData run)
    {
        var row = Rect("Inventory", content);
        float leftWidth = contentWidth * 0.64f - 12f;
        float rightWidth = contentWidth - leftWidth - 24f;
        var relics = BuildItems(run.RelicIds, false, RelicSystem.MaxSlots, leftWidth);
        var potions = BuildItems(run.PotionIds, true, run.PotionSlotCap, rightWidth);
        float height = Mathf.Max(relics.sizeDelta.y, potions.sizeDelta.y);
        row.sizeDelta = new Vector2(contentWidth, height);
        relics.SetParent(row, false); potions.SetParent(row, false);
        relics.anchorMin = relics.anchorMax = Vector2.up; relics.pivot = Vector2.up;
        potions.anchorMin = potions.anchorMax = Vector2.up; potions.pivot = Vector2.up;
        relics.anchoredPosition = Vector2.zero;
        potions.anchoredPosition = new Vector2(leftWidth + 24f, 0);
    }

    private RectTransform BuildItems(IReadOnlyList<int> ids, bool potion, int capacity, float width)
    {
        int columns = Mathf.Max(1, Mathf.FloorToInt(width / 124f));
        int rows = Mathf.Max(1, Mathf.CeilToInt(ids.Count / (float)columns));
        var section = Section((potion ? "随身药水" : "携带遗物") + $"   {ids.Count}/{capacity}", 40 + rows * 124);
        section.sizeDelta = new Vector2(width, section.sizeDelta.y);
        if (ids.Count == 0)
        {
            var empty = Label(section, "Empty", potion ? "未携带药水" : "未携带遗物", 20, TextAlignmentOptions.Left);
            Place(empty.rectTransform, new Vector2(0, 1), new Vector2(180, -86), new Vector2(340, 44));
            empty.color = new Color32(119, 135, 156, 255); return section;
        }
        var gridRoot = Rect("ItemGrid", section);
        Stretch(gridRoot, Vector2.zero, new Vector2(0, -42));
        var grid = gridRoot.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(112, 116); grid.spacing = new Vector2(12, 8);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = columns;
        foreach (int id in ids)
        {
            string name, desc, path;
            if (potion)
            {
                var data = ConfigLoader.GetPotion(id);
                name = data != null ? data.name : "药水 #" + id;
                desc = data?.description ?? ""; path = data?.icon;
            }
            else
            {
                var data = ConfigLoader.GetRelic(id);
                name = data != null ? data.name : "遗物 #" + id;
                desc = data?.description ?? ""; path = data?.iconPath;
            }
            var tile = Rect("Item_" + id, gridRoot);
            var iconBox = Rect("IconWell", tile);
            Place(iconBox, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(78, 78));
            MenuPanelTheme.Tile(iconBox.gameObject.AddComponent<Image>());
            var sprite = LoadIcon(path) ?? ResultJourneyIcons.Get(potion ? "Potion" : "Relic");
            ImageAt(iconBox, "ItemImage", sprite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62, 62));
            tile.gameObject.AddComponent<Image>().color = Color.clear;
            tile.gameObject.AddComponent<HoverTooltip>().Setup(name, desc);
            var label = Label(tile, "Name", name, 17, TextAlignmentOptions.Center);
            Place(label.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(112, 32));
            label.enableAutoSizing = true; label.fontSizeMin = 13; label.fontSizeMax = 17;
        }
        return section;
    }

    private void BuildJourney(List<string> log)
    {
        var nodes = RunJourney.Build(log);
        int columns = Mathf.Max(1, Mathf.FloorToInt(contentWidth / 164f));
        int rows = Mathf.Max(1, Mathf.CeilToInt(nodes.Count / (float)columns));
        var section = Section("战斗轨迹   ·   点击图标查看详情", 44 + rows * 188);
        if (nodes.Count == 0)
        {
            var empty = Label(section, "Empty", "暂无轨迹记录", 22, TextAlignmentOptions.Left);
            Place(empty.rectTransform, Vector2.up, new Vector2(180, -86), new Vector2(340, 44));
            return;
        }
        var gridRoot = Rect("JourneyGrid", section);
        Stretch(gridRoot, Vector2.zero, new Vector2(0, -44));
        var grid = gridRoot.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(152, 176); grid.spacing = new Vector2(12, 12);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = columns;
        for (int i = 0; i < nodes.Count; i++) BuildNode(gridRoot, nodes[i], i);
    }

    private void BuildNode(Transform parent, RunJourneyNode node, int index)
    {
        var tile = Rect("Journey_" + index, parent);
        var background = tile.gameObject.AddComponent<Image>(); MenuPanelTheme.Tile(background);
        var button = tile.gameObject.AddComponent<Button>(); button.targetGraphic = background;
        var outline = tile.gameObject.AddComponent<Outline>();
        outline.effectColor = accent; outline.effectDistance = new Vector2(2, -2); outline.enabled = false;
        nodeOutlines.Add(outline);
        string kind = node.IsEvent ? "Event" : node.IsBoss ? "Boss" : "Combat";
        var names = node.IsEvent ? new[] { node.Title } : node.Title.Split('、');
        int portraitCount = Mathf.Min(3, names.Length);
        for (int i = 0; i < portraitCount; i++)
        {
            var portrait = node.IsShop ? ResultJourneyIcons.Get("Shop")
                : node.IsEvent ? ResultJourneyIcons.Get(EventTheme(node)) : EnemyPortrait(names[i]);
            var image = ImageAt(tile, "Portrait", portrait ?? ResultJourneyIcons.Get(kind), new Vector2(0.5f, 1),
                new Vector2((i - (portraitCount - 1) / 2f) * 38, -54),
                portraitCount == 1 ? new Vector2(66, 66) : new Vector2(42, 60));
            if (node.IsEvent) StyleEventIcon(image, node);
        }
        var number = Label(tile, "Order", $"{index + 1:00}  {NodeCategory(node)}", 15, TextAlignmentOptions.Center);
        Place(number.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 78), new Vector2(144, 24));
        number.color = accent;
        var name = Label(tile, "Name", NodeTitle(node), 17, TextAlignmentOptions.Center);
        Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 52), new Vector2(136, 28));
        name.enableAutoSizing = true; name.fontSizeMin = 12; name.fontSizeMax = 17;
        var loot = FindJourneyLoot(node);
        float lootSize = Mathf.Min(24, 128f / Mathf.Max(1, loot.Count) - 2);
        for (int i = 0; i < loot.Count; i++)
            ImageAt(tile, "Loot", loot[i].Sprite, new Vector2(0.5f, 0),
                new Vector2((i - (loot.Count - 1) / 2f) * (lootSize + 2), 20), Vector2.one * lootSize);
        button.onClick.AddListener(() => OpenJourneyDetail(node, index));
    }

    private void OpenJourneyDetail(RunJourneyNode node, int index)
    {
        CloseJourneyDetail();
        TooltipManager.Instance?.Hide();
        for (int i = 0; i < nodeOutlines.Count; i++) nodeOutlines[i].enabled = i == index;
        var overlay = Rect("JourneyDialog", transform);
        journeyDialog = overlay.gameObject;
        Stretch(overlay, Vector2.zero, Vector2.zero);
        overlay.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.84f);
        var box = Rect("DetailCard", overlay);
        var parent = (RectTransform)transform;
        float width = Mathf.Min(1040, parent.rect.width - 80);
        float height = Mathf.Min(820, parent.rect.height - 60);
        Place(box, Vector2.one * 0.5f, Vector2.zero, new Vector2(width, height));
        box.gameObject.AddComponent<Image>().color = new Color32(18, 27, 42, 255);
        var rim = Rect("Frame", box);
        Stretch(rim, Vector2.zero, Vector2.zero);
        var border = rim.gameObject.AddComponent<Image>();
        border.sprite = LoadSkin("MenuPanel"); border.type = Image.Type.Sliced;
        border.fillCenter = false; border.pixelsPerUnitMultiplier = 5; border.raycastTarget = false;
        var heading = Label(box, "Title", NodeTitle(node), 32, TextAlignmentOptions.Center);
        Place(heading.rectTransform, Vector2.up + Vector2.right * 0.5f, new Vector2(0, -58), new Vector2(width - 100, 50));
        heading.color = node.IsEvent ? Color.Lerp(EventColor(node), Color.white, 0.55f) : accent;
        heading.enableAutoSizing = true; heading.fontSizeMin = 22; heading.fontSizeMax = 32;
        var category = Label(box, "Category", $"{index + 1:00} · {NodeCategory(node)}", 21, TextAlignmentOptions.Center);
        Place(category.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -102), new Vector2(width - 100, 30));

        var names = node.IsEvent ? new[] { node.Title } : node.Title.Split('、');
        for (int i = 0; i < names.Length; i++)
        {
            var sprite = node.IsShop ? ResultJourneyIcons.Get("Shop")
                : node.IsEvent ? ResultJourneyIcons.Get(EventTheme(node)) : EnemyPortrait(names[i]);
            var image = ImageAt(box, "NodeImage", sprite ?? ResultJourneyIcons.Get("Combat"), new Vector2(0.5f, 1),
                new Vector2((i - (names.Length - 1) / 2f) * 128, -190), new Vector2(108, 108));
            if (node.IsEvent) StyleEventIcon(image, node);
        }

        var scrollRoot = Rect("DetailScroll", box);
        Stretch(scrollRoot, new Vector2(48, 110), new Vector2(-48, -266));
        var view = Rect("Viewport", scrollRoot); Stretch(view, Vector2.zero, Vector2.zero);
        view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        view.gameObject.AddComponent<RectMask2D>();
        var body = Rect("Content", view);
        body.anchorMin = Vector2.up; body.anchorMax = Vector2.one;
        body.pivot = new Vector2(0.5f, 1); body.sizeDelta = Vector2.zero;
        var layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14; layout.padding = new RectOffset(8, 8, 6, 6);
        layout.childControlWidth = true; layout.childControlHeight = false;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var detailScroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        detailScroll.viewport = view; detailScroll.content = body;
        detailScroll.horizontal = false; detailScroll.movementType = ScrollRect.MovementType.Clamped;
        detailScroll.scrollSensitivity = 35;
        var loot = FindJourneyLoot(node);
        var lootHeading = Label(body, "LootHeading", node.IsShop ? "购买清单与支出" : "本节点收获与支出", 24, TextAlignmentOptions.Left);
        lootHeading.color = accent;
        lootHeading.rectTransform.sizeDelta = new Vector2(width - 112, 36);
        foreach (var item in loot) AddJourneyItem(body, item, width - 112);
        if (loot.Count == 0)
        {
            var empty = Label(body, "EmptyLoot", node.IsShop ? "暂无购买记录" : "没有物品或金币变化", 20, TextAlignmentOptions.Left);
            empty.rectTransform.sizeDelta = new Vector2(width - 112, 36);
        }
        string narrative = JourneyNarrative(node);
        if (!string.IsNullOrEmpty(narrative))
        {
            var description = Label(body, "Record", narrative, 20, TextAlignmentOptions.TopLeft);
            description.color = new Color32(163, 177, 198, 255);
            description.rectTransform.sizeDelta = new Vector2(width - 112,
                description.GetPreferredValues(description.text, width - 112, Mathf.Infinity).y + 16);
        }
        var close = AddAction(box, "关闭详情", "MenuButtonSilver", CloseJourneyDetail);
        Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(0, 54), new Vector2(270, 58));
        Canvas.ForceUpdateCanvases();
        detailScroll.verticalNormalizedPosition = 1;
    }

    private void CloseJourneyDetail()
    {
        if (journeyDialog == null) return;
        journeyDialog.SetActive(false); Destroy(journeyDialog); journeyDialog = null;
    }

    public override void Hide()
    {
        CloseJourneyDetail();
        TooltipManager.Instance?.Hide();
        base.Hide();
    }

    private void AddJourneyItem(Transform parent, JourneyItem item, float width)
    {
        var row = Rect("ItemDetail", parent);
        row.gameObject.AddComponent<Image>().color = new Color32(28, 40, 58, 255);
        bool enchantment = item.Kind == "enchantment";
        ImageAt(row, "ItemImage", item.Sprite, new Vector2(0, 0.5f), new Vector2(54, 0),
            enchantment ? new Vector2(78, 104) : new Vector2(76, 76));
        string caption = item.Kind == "gold" ? "" : item.Purchase ? "购入 · " : "获得 · ";
        string name = item.Kind == "gold" ? item.Name + " " + (item.Amount > 0 ? "+" : "") + item.Amount
            : caption + item.Name + (item.Amount > 1 ? " ×" + item.Amount : "");
        var text = Label(row, "Description", $"<b>{name}</b>\n<size=90%>{item.Description}</size>", 22, TextAlignmentOptions.Left);
        float reserve = item.Purchase ? 150 : 16;
        Stretch(text.rectTransform, new Vector2(112, 12), new Vector2(-reserve, -12));
        row.sizeDelta = new Vector2(width, Mathf.Max(enchantment ? 144 : 108,
            text.GetPreferredValues(text.text, width - 112 - reserve, Mathf.Infinity).y + 28));
        if (item.Purchase)
        {
            var price = Label(row, "Price", "", 22, TextAlignmentOptions.Right);
            Place(price.rectTransform, Vector2.one, new Vector2(-80, -28), new Vector2(130, 34));
            CurrencyUI.Set(price, "金币：-" + item.Price);
            price.color = new Color32(240, 204, 126, 255);
        }
    }

    private static string NodeTitle(RunJourneyNode node)
    {
        if (node.IsEvent) return node.Title;
        var names = node.Title.Split('、');
        var counts = new Dictionary<string, int>();
        foreach (string displayName in names)
        {
            string name = RunJourney.EnemyBaseName(displayName);
            counts[name] = counts.TryGetValue(name, out int count) ? count + 1 : 1;
        }
        var config = ConfigLoader.Config;
        if (config != null)
        {
            foreach (var encounter in config.encounters)
            {
                string pool = encounter.pool ?? "";
                if (node.IsBoss ? !pool.Contains("boss") : node.IsElite ? !pool.Contains("elite")
                    : pool.Contains("boss") || pool.Contains("elite")) continue;
                if (encounter.enemies.Count != names.Length) continue;
                var remaining = new Dictionary<string, int>(counts);
                bool matches = true;
                foreach (int id in encounter.enemies)
                {
                    var enemy = config.enemies.Find(e => e.id == id);
                    if (enemy == null || !remaining.TryGetValue(enemy.name, out int count) || count == 0)
                    { matches = false; break; }
                    remaining[enemy.name] = count - 1;
                }
                if (matches && !string.IsNullOrEmpty(encounter.name)) return encounter.name;
            }
        }
        var parts = new List<string>();
        foreach (var entry in counts) parts.Add(entry.Value > 1 ? entry.Key + "×" + entry.Value : entry.Key);
        return string.Join(" + ", parts);
    }

    private static string EventTheme(RunJourneyNode node)
    {
        string theme = ConfigLoader.Config?.events.Find(e => e.title == node.Title)?.theme;
        return theme == "Heart" || theme == "Club" || theme == "Diamond" ? theme : "Spade";
    }

    private static Color EventColor(RunJourneyNode node)
    {
        if (node.IsShop) return new Color32(238, 197, 114, 255);
        switch (EventTheme(node))
        {
            case "Heart": return Color.red;
            case "Club": return new Color32(46, 185, 97, 255);
            case "Diamond": return new Color32(69, 145, 255, 255);
            default: return Color.black;
        }
    }

    private static void StyleEventIcon(Image image, RunJourneyNode node)
    {
        image.color = Color.white; // 花色和商店图标直接使用 PNG 自带的颜色。
        if (!node.IsShop && EventTheme(node) == "Spade")
        {
            // 黑色图形用细浅色描边，保证在深色节点上仍清晰。
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(208, 219, 235, 255);
            outline.effectDistance = new Vector2(1, -1);
        }
    }

    private static string NodeCategory(RunJourneyNode node)
    {
        if (node.IsShop) return "特殊事件";
        if (!node.IsEvent) return node.IsBoss ? "首领战斗" : node.IsElite ? "精英战斗" : "普通战斗";
        switch (EventTheme(node))
        {
            case "Heart": return "红桃事件";
            case "Club": return "梅花事件";
            case "Diamond": return "方块事件";
            default: return "黑桃事件";
        }
    }

    private static Sprite EnemyPortrait(string title)
    {
        string first = RunJourney.EnemyBaseName(title.Split('、')[0]);
        var enemy = ConfigLoader.Config?.enemies.Find(e => e.name == first);
        if (enemy == null) return null;
        string path = string.IsNullOrEmpty(enemy.image) ? "Enemies/" + enemy.id
            : enemy.image.Contains("/") ? enemy.image : "Enemies/" + enemy.image;
        var frames = Res.LoadAll<Sprite>(path);
        if (frames == null || frames.Length == 0) return null;
        Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        return frames[0];
    }

    private sealed class JourneyItem
    {
        public string Name, Description, Kind, CardKey;
        public Sprite Sprite;
        public int Amount = 1, Price;
        public bool Purchase;
    }

    private static List<JourneyItem> FindJourneyLoot(RunJourneyNode node)
    {
        var result = new List<JourneyItem>();
        var config = ConfigLoader.Config;
        if (config == null) return result;
        int gained = 0, spent = 0;
        var goldChanges = new List<int>();
        if (node.Loot.Exists(item => item.Kind == "gold"))
        { foreach (var item in node.Loot) if (item.Kind == "gold") goldChanges.Add(item.Amount); }
        else goldChanges = RunJourney.LegacyGoldChanges(node);
        foreach (int amount in goldChanges) { if (amount > 0) gained += amount; else spent -= amount; }
        foreach (var record in node.Loot)
        {
            if (record.Purchase) spent += record.Price;
            if (record.Kind == "gold" || record.Id <= 0 || record.Amount <= 0) continue;
            var item = FromLootRecord(record);
            if (item != null) result.Add(item);
        }
        if (!node.Loot.Exists(item => item.Kind == "relic"))
            foreach (var relic in config.relics)
                if (RunJourney.HasObtainedItem(node, relic.name, false))
                    result.Add(FromLootRecord(new JourneyLootRecord { Kind = "relic", Id = relic.id, Amount = 1 }));
        if (!node.Loot.Exists(item => item.Kind == "potion"))
            foreach (var potion in config.potions)
                if (RunJourney.HasObtainedItem(node, potion.name, true))
                    result.Add(FromLootRecord(new JourneyLootRecord { Kind = "potion", Id = potion.id, Amount = 1 }));
        if (!node.Loot.Exists(item => item.Kind == "enchantment"))
        {
            string text = string.Join("\n", node.Details);
            foreach (var enchantment in config.enchantments)
                foreach (Match match in Regex.Matches(text, Regex.Escape(enchantment.name) + @"→(?<card>[^、·\r\n]+)"))
                    result.Add(FromLootRecord(new JourneyLootRecord { Kind = "enchantment", Id = enchantment.id,
                        Amount = 1, CardKey = ParseCardKey(match.Groups["card"].Value.Trim()) }));
        }
        if (spent > 0) result.Insert(0, new JourneyItem { Kind = "gold", Name = "花费金币", Amount = -spent,
            Description = "本节点实际支付", Sprite = LoadIcon("Battle/CurrencyCoin") });
        if (gained > 0) result.Insert(0, new JourneyItem { Kind = "gold", Name = "获得金币", Amount = gained,
            Description = "本节点实际获得", Sprite = LoadIcon("Battle/CurrencyCoin") });
        return result;
    }

    private static JourneyItem FromLootRecord(JourneyLootRecord record)
    {
        var item = new JourneyItem { Kind = record.Kind, Amount = record.Amount, Price = record.Price,
            Purchase = record.Purchase, CardKey = record.CardKey };
        if (record.Kind == "relic")
        {
            var data = ConfigLoader.GetRelic(record.Id);
            item.Name = data?.name ?? "遗物 #" + record.Id; item.Description = data?.description ?? "";
            item.Sprite = LoadIcon(data?.iconPath) ?? ResultJourneyIcons.Get("Relic");
            if (record.ReplacedId > 0) item.Description += "\n替换了：" + (ConfigLoader.GetRelic(record.ReplacedId)?.name ?? "原遗物");
        }
        else if (record.Kind == "potion")
        {
            var data = ConfigLoader.GetPotion(record.Id);
            item.Name = data?.name ?? "药水 #" + record.Id; item.Description = data?.description ?? "";
            item.Sprite = LoadIcon(data?.icon) ?? ResultJourneyIcons.Get("Potion");
            if (record.ReplacedId > 0) item.Description += "\n替换了：" + (ConfigLoader.GetPotion(record.ReplacedId)?.name ?? "原药水");
        }
        else if (record.Kind == "enchantment")
        {
            var data = ConfigLoader.GetEnchantment(record.Id);
            item.Name = data?.name ?? "附魔 #" + record.Id; item.Description = data?.description ?? "";
            item.Sprite = CardSprite(record.CardKey) ?? ResultJourneyIcons.Get("Event");
        }
        else return null;
        return item;
    }

    private static string ParseCardKey(string value)
    {
        if (Regex.IsMatch(value ?? "", @"^(Spade|Heart|Club|Diamond)_(?:[2-9]|1[0-4])$")) return value;
        var match = Regex.Match(value ?? "", @"^(10|[2-9JQKA])([♠♥♣♦])$");
        if (!match.Success) return "";
        string rank = match.Groups[1].Value;
        string suit = match.Groups[2].Value;
        rank = rank == "J" ? "11" : rank == "Q" ? "12" : rank == "K" ? "13" : rank == "A" ? "14" : rank;
        return (suit == "♠" ? "Spade" : suit == "♥" ? "Heart" : suit == "♣" ? "Club" : "Diamond") + "_" + rank;
    }

    private static Sprite CardSprite(string key)
    {
        var parts = (key ?? "").Split('_');
        if (parts.Length != 2 || !int.TryParse(parts[1], out int rank) || rank < 2 || rank > 14) return null;
        string suit = parts[0] == "Spade" ? "S" : parts[0] == "Heart" ? "H" : parts[0] == "Club" ? "C" : parts[0] == "Diamond" ? "D" : null;
        if (suit == null) return null;
        string label = rank == 11 ? "J" : rank == 12 ? "Q" : rank == 13 ? "K" : rank == 14 ? "A" : rank.ToString();
        return LoadIcon("Poker/" + label + "-" + suit);
    }

    private static string CardName(string key)
    {
        var parts = (key ?? "").Split('_');
        if (parts.Length != 2 || !int.TryParse(parts[1], out int rank)) return "未记录";
        string rankName = rank == 11 ? "J" : rank == 12 ? "Q" : rank == 13 ? "K" : rank == 14 ? "A" : rank.ToString();
        return rankName + (parts[0] == "Spade" ? "♠" : parts[0] == "Heart" ? "♥" : parts[0] == "Club" ? "♣" : "♦");
    }

    private static string JourneyNarrative(RunJourneyNode node)
    {
        var lines = new List<string>();
        foreach (string line in node.Details)
        {
            if (line.StartsWith("进入事件", StringComparison.Ordinal)
                || line.StartsWith("遭遇：", StringComparison.Ordinal)) continue;
            if (line.StartsWith("获得：", StringComparison.Ordinal)) continue;
            if (!line.StartsWith("事件结果：", StringComparison.Ordinal)) { lines.Add(line); continue; }
            foreach (string part in line.Substring(5).Split('；'))
            {
                if (Regex.IsMatch(part, @"^获得(?:遗物|药水)：|(?:获得|得到|失去|花费|投入)\s*\d+\s*金币")) continue;
                if (!string.IsNullOrWhiteSpace(part)) lines.Add(part);
            }
        }
        return string.Join("\n", lines);
    }

    private RectTransform Section(string heading, float height)
    {
        var root = Rect(heading, content); root.sizeDelta = new Vector2(contentWidth, height);
        var text = Label(root, "Heading", heading, 24, TextAlignmentOptions.Left);
        text.color = accent; text.fontStyle = FontStyles.Bold;
        text.rectTransform.anchorMin = Vector2.up; text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.pivot = new Vector2(0.5f, 1);
        text.rectTransform.sizeDelta = new Vector2(0, 34);
        return root;
    }

    private TextMeshProUGUI TextBlock(Transform parent, string value, int size, float height)
    {
        var text = Label(parent, "Text", value, size, TextAlignmentOptions.TopLeft);
        text.rectTransform.sizeDelta = new Vector2(contentWidth, height);
        return text;
    }

    private Button AddAction(Transform parent, string value, string skin, Action action)
    {
        var rt = Rect("Action", parent);
        rt.sizeDelta = new Vector2(290, 64);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = skin != null ? LoadSkin(skin) : null;
        image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 6;
        var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        button.onClick.AddListener(() => { AudioManager.Instance?.Play(Sfx.Click); action?.Invoke(); });
        var label = Label(rt, "Label", value, 25, TextAlignmentOptions.Center);
        Stretch(label.rectTransform, new Vector2(12, 4), new Vector2(-12, -4));
        return button;
    }

    private void AddScrollbar(Transform parent)
    {
        var track = Rect("Scrollbar", parent);
        track.anchorMin = Vector2.right; track.anchorMax = Vector2.one;
        track.offsetMin = new Vector2(-10, 0); track.offsetMax = Vector2.zero;
        track.gameObject.AddComponent<Image>().color = new Color32(29, 39, 56, 255);
        var handle = Rect("Handle", track); Stretch(handle, Vector2.zero, Vector2.zero);
        var graphic = handle.gameObject.AddComponent<Image>(); graphic.color = new Color32(129, 140, 161, 255);
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle; bar.targetGraphic = graphic; bar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }

    private TextMeshProUGUI Label(Transform parent, string name, string value, float size, TextAlignmentOptions alignment)
    {
        var rt = Rect(name, parent);
        var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.text = value; text.fontSize = size; text.alignment = alignment;
        text.color = new Color32(223, 229, 238, 255); text.raycastTarget = false;
        return text;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static Image ImageAt(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = Rect(name, parent); Place(rt, anchor, pos, size);
        var image = rt.gameObject.AddComponent<Image>(); image.sprite = sprite;
        image.preserveAspect = true; image.raycastTarget = false;
        return image;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = Vector2.one * 0.5f;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    private static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = min; rt.offsetMax = max;
    }

    private static Sprite LoadSkin(string name)
    {
        var all = Res.LoadAll<Sprite>("Battle/" + name);
        return all != null && all.Length > 0 ? all[0] : null;
    }

    private static Sprite LoadIcon(string path) => string.IsNullOrEmpty(path) ? null : Res.Load<Sprite>(path);
}
