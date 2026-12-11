using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>牌册的行列标尺、附魔签条及卡牌反馈。</summary>
public static class CardViewerTheme
{
    public static void Board(GameObject card, int theme, bool clickForDetail = false)
    {
        BattlePanelTheme.Panel(card, theme);
        var title = card.transform.Find("Title").GetComponent<TMP_Text>();
        title.enableAutoSizing = true;
        title.fontSizeMin = 22; title.fontSizeMax = 34;
        title.characterSpacing = 3;
        for (int side = -1; side <= 1; side += 2)
        {
            card.transform.Find("TitleOrnament" + side).GetComponent<RectTransform>().anchoredPosition = new Vector2(side * 580, -50);
            card.transform.Find("TitleGem" + side).GetComponent<RectTransform>().anchoredPosition = new Vector2(side * 526, -50);
        }
        var hint = Text(card.transform, "ReadingHint", 19, TextAlignmentOptions.Center);
        BattlePanelTheme.Place(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(26, -95), new Vector2(1200, 30));
        if (Application.isMobilePlatform)
            hint.text = clickForDetail
                ? "按花色与点数排列  ·  点击查看附魔详情"
                : "按花色与点数排列  ·  长按查看附魔详情";
        else
            hint.text = "按花色与点数排列  ·  右键查看附魔详情";
        hint.color = new Color(0.62f, 0.68f, 0.76f);
        var well = BattlePanelTheme.Graphic(card.transform, "CardWell");
        BattlePanelTheme.Surface(well, theme);
        BattlePanelTheme.Place(well.rectTransform, new Vector2(0.5f, 1), new Vector2(26, -444), new Vector2(1340, 604));
        well.transform.SetSiblingIndex(0);
        for (int rank = 2; rank <= 14; rank++)
        {
            var label = Text(card.transform, "Rank" + rank, 19, TextAlignmentOptions.Center);
            BattlePanelTheme.Place(label.rectTransform, new Vector2(0.5f, 1), new Vector2(-586 + (rank - 2) * 102, -128), new Vector2(92, 28));
            label.text = rank == 11 ? "J" : rank == 12 ? "Q" : rank == 13 ? "K" : rank == 14 ? "A" : rank.ToString();
            label.color = BattlePanelTheme.Accent(theme);
        }
        var suits = new[] { Suit.Spade, Suit.Heart, Suit.Club, Suit.Diamond };
        for (int i = 0; i < suits.Length; i++)
        {
            var rail = new GameObject("SuitRow" + i, typeof(RectTransform));
            rail.transform.SetParent(card.transform, false);
            BattlePanelTheme.Place((RectTransform)rail.transform, new Vector2(0.5f, 1), new Vector2(-682, -222 - i * 148), new Vector2(48, 48));
            BattlePanelTheme.SuitBadge(rail.transform, suits[i], Vector2.one * 0.5f, Vector2.zero, 44);
        }
    }

    public static TextMeshProUGUI Text(Transform parent, string name, float size, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        if (font != null) text.font = font;
        text.fontSize = size; text.alignment = alignment;
        text.color = new Color(0.88f, 0.89f, 0.94f);
        text.raycastTarget = false;
        return text;
    }

    public static void Cell(Button button, bool enchanted)
    {
        var image = button.targetGraphic as Image;
        EnchantedCardShimmer.Apply(image, enchanted);
        if (image != null && image.sprite != null) image.color = Color.white;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.13f, 1.13f, 1.13f);
        colors.selectedColor = new Color(1.08f, 1.08f, 1.08f);
        colors.pressedColor = new Color(0.67f, 0.72f, 0.84f);
        colors.disabledColor = new Color(0.32f, 0.34f, 0.4f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        var feedback = button.gameObject.AddComponent<CardViewerFeedback>();
        feedback.Initialize(button, enchanted);
        var strip = button.transform.Find("Strip");
        if (strip != null)
        {
            BattlePanelTheme.Surface(strip.GetComponent<Image>(), 1, true);
            var text = strip.GetComponentInChildren<TMP_Text>();
            text.color = button.interactable ? new Color(0.96f, 0.86f, 0.56f) : new Color(0.48f, 0.48f, 0.53f);
            text.enableAutoSizing = true; text.fontSizeMin = 11; text.fontSizeMax = 14;
        }
    }

    public static void EmptySlot(Transform parent)
    {
        var go = new GameObject("Empty", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        BattlePanelTheme.Surface(go.GetComponent<Image>(), 2);
        go.GetComponent<Image>().color = new Color(0.52f, 0.58f, 0.7f, 0.28f);
    }

    public static void Scrollbar(ScrollRect scroll)
    {
        var track = BattlePanelTheme.Graphic(scroll.transform, "ScrollTrack");
        track.rectTransform.anchorMin = new Vector2(1, 0);
        track.rectTransform.anchorMax = Vector2.one;
        track.rectTransform.pivot = new Vector2(0, 0.5f);
        track.rectTransform.sizeDelta = new Vector2(6, 0);
        track.rectTransform.anchoredPosition = new Vector2(10, 0);
        track.color = new Color(0.035f, 0.045f, 0.075f);
        var handle = BattlePanelTheme.Graphic(track.transform, "Handle");
        handle.rectTransform.anchorMin = Vector2.zero; handle.rectTransform.anchorMax = Vector2.one;
        handle.rectTransform.offsetMin = handle.rectTransform.offsetMax = Vector2.zero;
        handle.color = new Color(0.54f, 0.63f, 0.72f);
        track.raycastTarget = handle.raycastTarget = true;
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
        bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }
}

public sealed class CardViewerFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    private Button button;
    private Outline rim;
    private bool hovered, selected, pressed;
    private Color resting;
    public void Initialize(Button target, bool enchanted)
    {
        button = target;
        rim = gameObject.AddComponent<Outline>();
        rim.effectDistance = new Vector2(1, -1);
        resting = enchanted ? new Color(0.78f, 0.61f, 0.29f, 0.8f) : new Color(0, 0, 0, 0.5f);
        Refresh();
    }
    private void Refresh()
    {
        if (button == null || rim == null) return;
        bool active = button.IsInteractable() && (hovered || selected);
        transform.localScale = Vector3.one * (active ? pressed ? 0.98f : 1.035f : 1f);
        rim.effectColor = active ? new Color(0.93f, 0.79f, 0.42f) : resting;
    }
    public void OnPointerEnter(PointerEventData e) { hovered = true; Refresh(); }
    public void OnPointerExit(PointerEventData e) { hovered = pressed = false; Refresh(); }
    public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) { pressed = true; Refresh(); } }
    public void OnPointerUp(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) { pressed = false; Refresh(); } }
    public void OnSelect(BaseEventData e) { selected = true; Refresh(); }
    public void OnDeselect(BaseEventData e) { selected = false; Refresh(); }
    private void OnDisable() { hovered = selected = pressed = false; Refresh(); }
}
