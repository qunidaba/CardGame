using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>
/// 牌的详情窗口：左边显示牌面，右边列出该牌所有附魔的具体效果，底部「返回」。
/// 运行时构建 UI。
/// </summary>
public class CardDetailPanel : BasePanel
{
    private Image cardImage;
    private Transform enchantList;
    private Action onBack;
    private bool built;
    private ScrollRect detailScroll;
    private TextMeshProUGUI enchantTitle;

    public void Show(int rank, Suit suit, Action back, List<string> recordedEnchantments = null)
        => ShowCard(new CardData { rank = rank, suit = suit }, back, recordedEnchantments);

    public void Show(CardData card) => ShowCard(card, null, null);

    private void ShowCard(CardData card, Action back, List<string> recordedEnchantments)
    {
        onBack = back;
        EnsureBuilt();
        Refresh(card, recordedEnchantments);
        Show();
        Canvas.ForceUpdateCanvases();
        detailScroll.verticalNormalizedPosition = 1f;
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

        var card = new GameObject("DetailCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(transform, false);
        var crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(1080f, 740f);
        card.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.16f, 0.99f);
        var heading = CardViewerTheme.Text(card.transform, "Title", 34, TextAlignmentOptions.Center);
        BattlePanelTheme.Place(heading.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(700, 50));
        heading.text = "卡牌详情";

        // ===== 左侧：牌面 =====
        var imgGo = new GameObject("CardImage", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(card.transform, false);
        var irt = imgGo.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0f, 0.5f);
        irt.anchorMax = new Vector2(0f, 0.5f);
        irt.pivot = new Vector2(0f, 0.5f);
        irt.anchoredPosition = new Vector2(66f, 0f);
        irt.sizeDelta = new Vector2(280f, 392f);
        cardImage = imgGo.GetComponent<Image>();
        cardImage.preserveAspect = true;
        cardImage.raycastTarget = false;

        // ===== 右侧：附魔列表 =====
        var title = CreateText(card.transform, "EnchTitle", font, 26, TextAlignmentOptions.Left, new Vector2(570f, 40f));
        enchantTitle = title;
        title.color = BattlePanelTheme.Accent(1);
        var trt = title.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(0f, 1f);
        trt.pivot = new Vector2(0f, 1f);
        trt.anchoredPosition = new Vector2(420f, -104f);
        title.text = "附魔";

        var scrollGo = new GameObject("EnchantScroll", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(card.transform, false);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = scrollRt.anchorMax = new Vector2(0, 1);
        scrollRt.pivot = new Vector2(0, 1);
        scrollRt.anchoredPosition = new Vector2(420, -156);
        scrollRt.sizeDelta = new Vector2(600, 450);
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one;
        vrt.offsetMin = vrt.offsetMax = Vector2.zero;
        viewport.GetComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        var listGo = new GameObject("EnchantList", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        listGo.transform.SetParent(viewport.transform, false);
        enchantList = listGo.transform;
        var lrt = listGo.GetComponent<RectTransform>();
        lrt.anchorMin = new Vector2(0f, 1f);
        lrt.anchorMax = Vector2.one;
        lrt.pivot = new Vector2(0.5f, 1f);
        lrt.anchoredPosition = Vector2.zero;
        lrt.sizeDelta = Vector2.zero;
        listGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        detailScroll = scrollGo.GetComponent<ScrollRect>();
        detailScroll.viewport = vrt; detailScroll.content = lrt;
        detailScroll.horizontal = false;
        detailScroll.movementType = ScrollRect.MovementType.Clamped;
        detailScroll.scrollSensitivity = 32;
        CardViewerTheme.Scrollbar(detailScroll);
        var vlg = listGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // ===== 返回 =====
        var backGo = new GameObject("Back", typeof(RectTransform), typeof(Image), typeof(Button));
        backGo.transform.SetParent(card.transform, false);
        var brt = backGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0f);
        brt.anchorMax = new Vector2(0.5f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.anchoredPosition = new Vector2(0f, 22f);
        brt.sizeDelta = new Vector2(200f, 52f);
        var bimg = backGo.GetComponent<Image>();
        bimg.color = new Color(0.22f, 0.24f, 0.32f, 1f);
        var btn = backGo.GetComponent<Button>();
        btn.targetGraphic = bimg;
        btn.onClick.AddListener(() =>
        {
            Hide();
            onBack?.Invoke();
        });
        var blabel = CreateText(backGo.transform, "Label", font, 24, TextAlignmentOptions.Center, new Vector2(200f, 52f));
        var blrt = blabel.rectTransform;
        blrt.anchorMin = Vector2.zero;
        blrt.anchorMax = Vector2.one;
        blrt.offsetMin = Vector2.zero;
        blrt.offsetMax = Vector2.zero;
        blabel.text = "返回";
        BattlePanelTheme.Panel(card, 1);
        BattlePanelTheme.Button(btn, 1);
    }

    private void Refresh(CardData card, List<string> recordedEnchantments)
    {
        var sprite = Res.Load<Sprite>($"Poker/{ResourceName(card.EffectiveRank, card.EffectiveSuit)}");
        if (cardImage != null)
        {
            cardImage.sprite = sprite;
            cardImage.enabled = sprite != null;
        }

        for (int i = enchantList.childCount - 1; i >= 0; i--)
        {
            enchantList.GetChild(i).gameObject.SetActive(false);
            Destroy(enchantList.GetChild(i).gameObject);
        }

        bool polluted = recordedEnchantments == null && card.IsPolluted;
        var entries = ResolveEnchantments(card, recordedEnchantments);
        CardViewerTheme.ApplyCardEffects(cardImage, entries.Count > 0, polluted);
        enchantTitle.text = $"附魔  ·  {entries.Count}";

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

        if (polluted)
        {
            var info = CreateText(enchantList, "Pollution", font, 21, TextAlignmentOptions.TopLeft, new Vector2(560, 80));
            info.text = CardViewerTheme.PollutionInfo;
            info.rectTransform.sizeDelta = new Vector2(560, Mathf.Ceil(info.GetPreferredValues(info.text, 560, Mathf.Infinity).y) + 8);
        }

        if (entries.Count == 0)
        {
            var none = CreateText(enchantList, "None", font, 22, TextAlignmentOptions.Left, new Vector2(560f, 40f));
            none.text = "无附魔";
            none.color = new Color(0.7f, 0.7f, 0.75f);
            return;
        }

        foreach (var e in entries)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(Image));
            row.transform.SetParent(enchantList, false);
            BattlePanelTheme.Surface(row.GetComponent<Image>(), 1);

            var rowText = CreateText(row.transform, "Text", font, 21, TextAlignmentOptions.TopLeft, new Vector2(550f, 60f));
            var rrt = rowText.rectTransform;
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(12f, 8f);
            rrt.offsetMax = new Vector2(-12f, -8f);
            string rarity = string.IsNullOrEmpty(e.rarity) ? "" : $"（{RarityUtil.Name(e.rarity)}）";
            rowText.text = $"<color=#FFD700>{e.name}</color>{rarity}\n{e.description}";
            rowText.raycastTarget = false;

            // 在固定阅读宽度下按实际文字计算高度，附魔多时滚动查看。
            float rowHeight = Mathf.Ceil(rowText.GetPreferredValues(rowText.text, 568, Mathf.Infinity).y) + 16;
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(592, rowHeight);
        }
    }

    private static List<EnchantmentData> ResolveEnchantments(CardData card, List<string> recordedEnchantments)
    {
        var result = new List<EnchantmentData>();
        if (recordedEnchantments != null)
        {
            // 空列表也代表明确的历史状态，不能回退到当前对局。
            var config = ConfigLoader.Config;
            foreach (string name in recordedEnchantments)
            {
                var entry = config?.enchantments?.Find(e => e.name == name);
                result.Add(entry ?? new EnchantmentData
                {
                    name = name,
                    description = "此附魔已不在当前配置中，仅保留战绩记录的名称。"
                });
            }
            return result;
        }
        var ids = card.GetDisplayEnchantmentIds();
        if (ids != null)
        {
            foreach (int id in ids)
            {
                var entry = ConfigLoader.GetEnchantment(id);
                if (entry != null) result.Add(entry);
            }
        }
        return result;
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
