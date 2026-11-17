using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>
/// 战绩查看面板：主菜单右侧入口。列出历史每局（缩略一条），点击查看详情（战斗轨迹）。
/// 运行时构建 UI。
/// </summary>
public class RunHistoryPanel : BasePanel
{
    private bool built;
    private TMP_FontAsset font;

    private RectTransform cardRt;
    private TextMeshProUGUI titleText;

    private GameObject listRoot;
    private Transform listContent;

    private GameObject detailRoot;
    private TextMeshProUGUI detailText;

    private GameObject backButton;
    private GameObject clearButton;
    private GameObject deckButton;
    private Dictionary<string, List<string>> _currentDeckMap;

    private void OnEnable()
    {
        if (!built) return;
        ShowList();
        MenuPanelTheme.Apply(transform);
    }

    public override void Init()
    {
        base.Init();
        EnsureBuilt();
        ShowList();
        MenuPanelTheme.Apply(transform);
        Show();
    }

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;

        font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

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

        var card = new GameObject("HistoryCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(transform, false);
        cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.06f, 0.06f);
        cardRt.anchorMax = new Vector2(0.94f, 0.94f);
        cardRt.offsetMin = Vector2.zero;
        cardRt.offsetMax = Vector2.zero;
        card.GetComponent<Image>().color = new Color(0.10f, 0.11f, 0.15f, 0.98f);

        titleText = CreateText(cardRt, "Title", 40, TextAlignmentOptions.Center);
        titleText.text = "战绩查看";
        Anchor(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -16));
        titleText.rectTransform.sizeDelta = new Vector2(1400, 54);

        // 列表（可滚动）
        var listContentRt = CreateScroll(cardRt, "ListScroll",
            new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.90f), out listRoot);
        var vlg = listContentRt.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 10f;
        vlg.padding = new RectOffset(10, 10, 10, 10);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        var lfitter = listContentRt.gameObject.AddComponent<ContentSizeFitter>();
        lfitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        lfitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        listContent = listContentRt;

        // 详情（可滚动文本）
        CreateScroll(cardRt, "DetailScroll",
            new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.90f), out detailRoot);
        var dscroll = detailRoot.GetComponent<ScrollRect>();
        detailText = CreateText(dscroll.viewport, "DetailText", 23, TextAlignmentOptions.TopLeft);
        detailText.color = new Color(0.90f, 0.90f, 0.94f);
        detailText.enableWordWrapping = true;
        var drt = detailText.rectTransform;
        drt.anchorMin = new Vector2(0f, 1f);
        drt.anchorMax = new Vector2(1f, 1f);
        drt.pivot = new Vector2(0.5f, 1f);
        drt.offsetMin = new Vector2(10f, 0f);
        drt.offsetMax = new Vector2(-10f, 0f);
        drt.sizeDelta = new Vector2(0f, 100f);
        var dfitter = detailText.gameObject.AddComponent<ContentSizeFitter>();
        dfitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        dfitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        dscroll.content = drt;
        detailRoot.SetActive(false);

        // 返回列表（仅详情时显示）
        backButton = CreateButton(cardRt, "返回列表", "返回列表", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(170, 52),
            () => ShowList(), new Vector2(60, 24));
        backButton.SetActive(false);

        // 关闭
        CreateButton(cardRt, "CloseButton", "关闭", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(200, 52),
            () => Hide(), new Vector2(0, 24));

        // 清空战绩（仅列表时显示）
        clearButton = CreateButton(cardRt, "ClearButton", "清空战绩", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(170, 52),
            () => { RunHistory.Clear(); ShowList(); }, new Vector2(-60, 24));

        // 牌组附魔（仅详情时显示；打开牌组面板查看该局牌组附魔）
        deckButton = CreateButton(cardRt, "DeckButton", "牌组附魔", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(170, 52),
            () =>
            {
                if (UIManager.Instance == null) return;
                var v = UIManager.Instance.ShowPanel<CardPickerPanel>();
                v?.ShowViewerMap("牌组附魔", _currentDeckMap, () => UIManager.Instance.Hide<CardPickerPanel>());
            }, new Vector2(-60, 24));
        deckButton.SetActive(false);
    }

    private void ShowList()
    {
        if (titleText != null) titleText.text = "战绩查看";
        if (detailRoot != null) detailRoot.SetActive(false);
        if (backButton != null) backButton.SetActive(false);
        if (clearButton != null) clearButton.SetActive(true);
        if (deckButton != null) deckButton.SetActive(false);
        if (listRoot != null) listRoot.SetActive(true);

        for (int i = listContent.childCount - 1; i >= 0; i--)
            Destroy(listContent.GetChild(i).gameObject);

        int n = RunHistory.Count;
        if (n <= 0)
        {
            var empty = CreateText(listContent, "Empty", 24, TextAlignmentOptions.Center);
            empty.text = "暂无战绩";
            empty.color = new Color(0.7f, 0.7f, 0.75f);
            var le = empty.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 60f;
            return;
        }

        // 最新在前
        for (int idx = n - 1; idx >= 0; idx--)
        {
            int captured = idx;
            var rec = RunHistory.Get(idx);
            string label = $"{rec.result}   ·   第 {rec.actId} 章   ·   胜 {rec.battlesWon} 场   ·   {FormatTime(rec.timeUnix)}";
            AddRow(label, () => ShowDetail(captured));
        }
    }

    private void ShowDetail(int index)
    {
        var rec = RunHistory.Get(index);
        if (titleText != null) titleText.text = "战绩详情";
        if (listRoot != null) listRoot.SetActive(false);
        if (backButton != null) backButton.SetActive(true);
        if (clearButton != null) clearButton.SetActive(false);
        if (deckButton != null) deckButton.SetActive(true);
        if (detailRoot != null) detailRoot.SetActive(true);
        _currentDeckMap = ParseDeck(rec.deck);
        if (detailText != null) detailText.text = BuildDetail(rec);
    }

    private static string BuildDetail(RunHistory.Record r)
    {
        var sb = new StringBuilder();

        // 一局回顾摘要（与结算面板一致）
        if (!string.IsNullOrEmpty(r.summary))
        {
            sb.Append(r.summary);
        }
        else
        {
            // 旧记录：没有摘要时退回最基本信息
            sb.AppendLine($"结果：{r.result}");
            sb.AppendLine($"章节：第 {r.actId} 章    到达：第 {r.battleIndex} 场    胜场：{r.battlesWon}");
            sb.AppendLine($"金币：{r.gold}    时间：{FormatTime(r.timeUnix)}");
        }

        sb.AppendLine();
        sb.AppendLine("<color=#FFD700>──────────── 战斗轨迹 ────────────</color>");
        AppendTrajectory(sb, r.log);
        return sb.ToString();
    }

    /// <summary>把持久化的牌组（cardKey|名1,名2 每行一条）解析成 cardKey → 附魔名列表</summary>
    private static Dictionary<string, List<string>> ParseDeck(string deck)
    {
        var map = new Dictionary<string, List<string>>();
        if (string.IsNullOrEmpty(deck)) return map;

        foreach (var line in deck.Split('\n'))
        {
            if (line.Length == 0) continue;
            int bar = line.IndexOf('|');
            if (bar <= 0) continue;   // 旧格式/无数据
            string key = line.Substring(0, bar);
            var names = new List<string>();
            foreach (var nm in line.Substring(bar + 1).Split(','))
                if (nm.Length > 0) names.Add(nm);
            if (names.Count > 0) map[key] = names;
        }
        return map;
    }

    private static void AppendTrajectory(StringBuilder sb, string log)
    {
        if (string.IsNullOrEmpty(log)) { sb.AppendLine("（无记录）"); return; }

        foreach (var line in log.Split('\n'))
        {
            if (line.Length == 0) continue;
            bool groupStart = line.StartsWith("遭遇：") || line.StartsWith("进入事件");
            sb.AppendLine(groupStart ? ("· " + line) : ("    " + line));
        }
    }

    private static string FormatTime(long unix)
    {
        if (unix <= 0) return "-";
        var dt = new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc).AddSeconds(unix).ToLocalTime();
        return dt.ToString("yyyy-MM-dd HH:mm");
    }

    // ===== 构建辅助 =====

    /// <summary>创建可滚动区域，返回内容 RectTransform；scrollRoot 输出滚动根物体</summary>
    private RectTransform CreateScroll(Transform parent, string name, Vector2 aMin, Vector2 aMax, out GameObject scrollRoot)
    {
        var scrollGo = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(parent, false);
        var srt = scrollGo.GetComponent<RectTransform>();
        srt.anchorMin = aMin;
        srt.anchorMax = aMax;
        srt.offsetMin = Vector2.zero;
        srt.offsetMax = Vector2.zero;
        scrollRoot = scrollGo;

        var vp = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        vp.transform.SetParent(scrollGo.transform, false);
        var vrt = vp.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero;
        vrt.offsetMax = Vector2.zero;
        var vimg = vp.GetComponent<Image>();
        vimg.color = new Color(0f, 0f, 0f, 0f);
        vimg.raycastTarget = true;

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(vp.transform, false);
        var crt = content.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0f, 1f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(0.5f, 1f);
        crt.offsetMin = new Vector2(10f, 0f);
        crt.offsetMax = new Vector2(-10f, 0f);
        crt.sizeDelta = new Vector2(0f, 0f);

        var scroll = scrollGo.GetComponent<ScrollRect>();
        scroll.viewport = vrt;
        scroll.content = crt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        return crt;
    }

    private void AddRow(string label, Action onClick)
    {
        var go = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(listContent, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 62f;
        le.minHeight = 62f;

        var img = go.GetComponent<Image>();
        img.color = new Color(0.17f, 0.18f, 0.24f, 1f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.28f, 0.32f, 0.42f, 1f);
        colors.pressedColor = new Color(0.14f, 0.16f, 0.22f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(() => { AudioManager.Instance?.Play(Sfx.Click); onClick?.Invoke(); });

        var t = CreateText(go.transform, "Label", 22, TextAlignmentOptions.Left);
        t.text = label;
        var trt = t.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(18f, 0f);
        trt.offsetMax = new Vector2(-18f, 0f);
        MenuPanelTheme.Button(btn);
    }

    private GameObject CreateButton(Transform parent, string name, string text, Vector2 anchor, Vector2 pivot, Vector2 size, Action onClick, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = go.GetComponent<Image>();
        img.color = new Color(0.22f, 0.24f, 0.32f, 1f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.32f, 0.36f, 0.48f, 1f);
        colors.pressedColor = new Color(0.16f, 0.18f, 0.24f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(() => { AudioManager.Instance?.Play(Sfx.Click); onClick?.Invoke(); });

        var label = CreateText(go.transform, "Label", 26, TextAlignmentOptions.Center);
        label.text = text;
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        return go;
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

    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
    }
}
