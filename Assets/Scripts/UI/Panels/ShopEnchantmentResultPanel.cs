using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>商店附魔购买凭证；关闭后回到原商店，不参与事件结算。</summary>
public sealed class ShopEnchantmentResultPanel : BasePanel
{
    private Image cardImage;
    private TMP_Text cardName, enchantmentName, description;
    private bool built;

    public void ShowResult(int enchantmentId, int rank, Suit suit, InventoryBar inventoryBar)
    {
        EnsureBuilt();
        var data = ConfigLoader.GetEnchantment(enchantmentId);
        enchantmentName.text = data != null ? data.name : $"附魔 #{enchantmentId}";
        description.text = data != null ? data.description : "";
        string suitName = suit == Suit.Spade ? "黑桃" : suit == Suit.Heart ? "红桃" : suit == Suit.Club ? "梅花" : "方块";
        cardName.text = $"{suitName} {CardData.RankLabel(rank)}";
        string letter = suit == Suit.Spade ? "S" : suit == Suit.Heart ? "H" : suit == Suit.Club ? "C" : "D";
        cardImage.sprite = Res.Load<Sprite>($"Poker/{CardData.RankLabel(rank)}-{letter}");
        cardImage.enabled = cardImage.sprite != null;
        EnchantedCardShimmer.Apply(cardImage, true);
        Show();
        inventoryBar?.TrackOverlay((RectTransform)transform.Find("PurchaseCard"), matchPanel: false);
        transform.SetAsLastSibling();
    }

    public override void Init() { base.Init(); EnsureBuilt(); }

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;
        var root = (RectTransform)transform;
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var overlay = gameObject.AddComponent<Image>();
        overlay.color = new Color(.015f, .01f, .035f, .82f);
        var card = new GameObject("PurchaseCard", typeof(RectTransform));
        card.transform.SetParent(transform, false);
        Place((RectTransform)card.transform, Vector2.zero, new Vector2(1100, 700));
        var body = Picture(card.transform, "Body", Vector2.zero, new Vector2(1052, 652));
        body.color = new Color32(23, 22, 42, 255);
        var frame = Picture(card.transform, "WorkshopFrame", Vector2.zero, new Vector2(1100, 700));
        frame.sprite = Res.Load<Sprite>("Battle/ShopEnchantmentFrame");
        frame.enabled = frame.sprite != null;
        frame.type = Image.Type.Sliced;
        frame.pixelsPerUnitMultiplier = 4;

        Text(card.transform, "Title", "附魔完成", new Vector2(0, 263), new Vector2(750, 62), 42).color = new Color32(238, 210, 158, 255);
        Text(card.transform, "Subtitle", "附魔已刻印在这张牌上", new Vector2(0, 204), new Vector2(850, 36), 21);
        cardImage = Picture(card.transform, "EnchantedCard", new Vector2(-280, -16), new Vector2(230, 326));
        cardImage.preserveAspect = true;
        cardName = Text(card.transform, "CardName", "", new Vector2(-280, -205), new Vector2(300, 38), 24);
        Text(card.transform, "Label", "获得附魔", new Vector2(145, 114), new Vector2(440, 36), 22).color = new Color32(174, 158, 199, 255);
        enchantmentName = Text(card.transform, "EnchantmentName", "", new Vector2(145, 57), new Vector2(460, 62), 34);
        enchantmentName.color = new Color32(214, 177, 255, 255);
        enchantmentName.enableAutoSizing = true; enchantmentName.fontSizeMin = 24; enchantmentName.fontSizeMax = 34;
        description = Text(card.transform, "Description", "", new Vector2(145, -80), new Vector2(440, 200), 25);
        description.alignment = TextAlignmentOptions.TopLeft;
        description.enableWordWrapping = true;
        description.enableAutoSizing = true; description.fontSizeMin = 18; description.fontSizeMax = 25;

        var go = new GameObject("ReturnToShop", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(card.transform, false);
        Place((RectTransform)go.transform, new Vector2(0, -277), new Vector2(300, 62));
        var button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        var label = Text(go.transform, "Label", "返回商店", Vector2.zero, new Vector2(300, 62), 26);
        label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        BattlePanelTheme.Button(button, 1, primary: true);
        button.onClick.AddListener(() => UIManager.Instance.Hide<ShopEnchantmentResultPanel>());
    }

    private static Image Picture(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, position, size);
        var image = go.GetComponent<Image>(); image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Text(Transform parent, string name, string text, Vector2 position, Vector2 size, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<TextMeshProUGUI>();
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        if (font != null) label.font = font;
        label.text = text; label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(222, 214, 233, 255);
        label.raycastTarget = false; label.enableWordWrapping = false;
        Place(label.rectTransform, position, size);
        return label;
    }

    private static void Place(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one * .5f;
        rt.anchoredPosition = position; rt.sizeDelta = size;
    }
}
