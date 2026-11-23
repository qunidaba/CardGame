using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;

/// <summary>战斗附属窗口的像素金属框、花色徽记和功能按钮。</summary>
public static class BattlePanelTheme
{
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
    private static readonly Color[] Accents = {
        new Color32(198, 162, 96, 255), new Color32(165, 143, 211, 255),
        new Color32(142, 163, 183, 255), new Color32(106, 181, 174, 255)
    };
    public static Color Accent(int theme) => Accents[theme];

    // 九宫格只延展纯色内部；台阶角、金属边和铆钉都保留像素比例。
    private static Sprite Skin(int theme, int kind)
    {
        string key = theme + ":" + kind;
        if (Sprites.TryGetValue(key, out var sprite)) return sprite;
        const int w = 48, h = 32;
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        texture.name = "BattleUI_" + key;
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[w * h];
        Color rim = Accents[theme];
        Color ink = new Color(0.025f, 0.035f, 0.065f);
        Color fill = Color.Lerp(new Color(0.045f, 0.065f, 0.105f), rim, kind == 3 ? 0.25f : 0.07f);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int dx = Mathf.Min(x, w - 1 - x), dy = Mathf.Min(y, h - 1 - y);
            int edge = Mathf.Min(dx, dy);
            Color c = fill;
            if (dx + dy < (kind == 0 ? 5 : 3)) c = Color.clear;
            else if (edge == 0) c = ink;
            else if (edge == 1) c = Color.Lerp(ink, rim, kind == 1 ? 0.4f : 0.85f);
            else if (edge == 2) c = ink;
            else if (edge == 3 && kind == 0) c = Color.Lerp(fill, rim, 0.3f);
            else if (edge == 3 && kind >= 2 && y > h / 2) c = Color.Lerp(fill, rim, 0.5f);
            else if (edge == 3 && kind >= 2 && y < h / 2) c = ink;
            if (kind == 0 && (dx == 5 || dx == 6) && (dy == 5 || dy == 6)) c = rim;
            if (kind == 3 && dx == 5 && dy > 7) c = rim;
            pixels[y * w + x] = c;
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        sprite = Sprite.Create(texture, new Rect(0, 0, w, h), Vector2.one * 0.5f,
            100, 0, SpriteMeshType.FullRect, new Vector4(9, 9, 9, 9));
        Sprites[key] = sprite;
        return sprite;
    }

    private static void Paint(Image image, int theme, int kind, float multiplier)
    {
        image.sprite = Skin(theme, kind);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = multiplier;
        image.color = Color.white;
    }

    public static void Panel(GameObject card, int theme)
    {
        Paint(card.GetComponent<Image>(), theme, 0, 0.5f);
        var overlay = card.transform.parent.GetComponent<Image>();
        if (overlay != null) overlay.color = new Color(0.01f, 0.018f, 0.04f, 0.8f);
        var title = card.transform.Find("Title")?.GetComponent<TMP_Text>();
        if (title != null)
        {
            title.color = Color.Lerp(Accents[theme], Color.white, 0.35f);
            title.fontStyle |= FontStyles.Bold;
            title.characterSpacing = 7;
            title.raycastTarget = false;
            // 两侧独立饰线不参与拉伸，也不会越过标题文字。
            for (int side = -1; side <= 1; side += 2)
            {
                var line = Graphic(card.transform, "TitleOrnament" + side);
                line.color = Color.Lerp(Accents[theme], Color.black, 0.3f);
                Place(line.rectTransform, new Vector2(0.5f, 1), new Vector2(side * 220, title.rectTransform.anchoredPosition.y - 28), new Vector2(90, 2));
                var gem = Graphic(card.transform, "TitleGem" + side);
                gem.color = Accents[theme];
                Place(gem.rectTransform, new Vector2(0.5f, 1), new Vector2(side * 166, title.rectTransform.anchoredPosition.y - 28), Vector2.one * 6);
                gem.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
        }
    }

    public static void Surface(Image image, int theme, bool highlighted = false)
    {
        Paint(image, theme, highlighted ? 3 : 1, 0.75f);
        image.raycastTarget = false;
    }

    public static void SuitBadge(Transform parent, Suit suit, Vector2 anchor, Vector2 position, float size)
    {
        var back = Graphic(parent, "SuitBadge");
        Paint(back, (int)suit == 1 ? 0 : (int)suit == 2 ? 3 : 2, 1, 0.75f);
        Place(back.rectTransform, anchor, position, Vector2.one * size);
        var icon = Graphic(back.transform, "SuitIcon");
        icon.sprite = ResultJourneyIcons.Get(suit.ToString());
        icon.preserveAspect = true;
        Place(icon.rectTransform, Vector2.one * 0.5f, Vector2.zero, Vector2.one * (size - 12));
    }

    public static void Button(Button button, int theme, string symbol = "", bool primary = false)
    {
        if (button == null) return;
        var image = button.targetGraphic as Image;
        if (image == null) return;
        Paint(image, theme, primary ? 3 : 2, 0.75f);
        image.CrossFadeColor(Color.white, 0, true, true);
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.38f, 1.38f, 1.38f);
        colors.selectedColor = new Color(1.22f, 1.22f, 1.22f);
        colors.pressedColor = new Color(0.62f, 0.65f, 0.75f);
        colors.disabledColor = new Color(0.36f, 0.38f, 0.43f, 0.7f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        // 复用面板时 interactable 可能一直为 false，不会重新触发 ColorTint。
        if (!button.IsInteractable()) image.CrossFadeColor(colors.disabledColor, 0f, true, true);
        var label = button.transform.Find("Label")?.GetComponent<TMP_Text>();
        if (label != null)
        {
            label.color = Color.Lerp(Accents[theme], Color.white, primary ? 0.65f : 0.85f);
            label.fontStyle |= FontStyles.Bold;
            label.characterSpacing = 2;
            label.raycastTarget = false;
            label.rectTransform.offsetMin = new Vector2(string.IsNullOrEmpty(symbol) ? 12 : 40, 4);
            label.rectTransform.offsetMax = new Vector2(-12, -4);
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = label.fontSize;
        }
        if (string.IsNullOrEmpty(symbol))
        {
            var existingIcon = button.transform.Find("ActionIcon");
            if (existingIcon != null) existingIcon.gameObject.SetActive(false);
            return;
        }
        var icon = Graphic(button.transform, "ActionIcon");
        icon.gameObject.SetActive(true);
        icon.sprite = Glyph(symbol);
        icon.color = Accents[theme];
        Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(24, 0), Vector2.one * 22);
    }

    private static Sprite Glyph(string kind)
    {
        string key = "Glyph:" + kind;
        if (Sprites.TryGetValue(key, out var sprite)) return sprite;
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[256];
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
        {
            bool on;
            switch (kind)
            {
                case "Pause": on = y >= 3 && y <= 12 && (x >= 4 && x <= 6 || x >= 10 && x <= 12); break;
                case "Play": on = x >= 4 && x <= 11 && Mathf.Abs(y - 8) <= (11 - x) * 0.7f; break;
                case "Skill": on = Mathf.Abs(x - 8) + Mathf.Abs(y - 8) <= 5 && (x == 8 || y == 8 || Mathf.Abs(x - 8) + Mathf.Abs(y - 8) >= 4); break;
                case "Modify": on = x >= 3 && x <= 12 && y >= 2 && y <= 13 && (x == 3 || x == 12 || y == 2 || y == 13 || x + y == 15); break;
                case "Fate": on = Mathf.Abs(x - 8) + Mathf.Abs(y - 8) == 6 || x == 8 && y >= 5 && y <= 11; break;
                default: on = x >= 3 && x <= 12 && y >= 3 && y <= 12 && (x == 3 || x == 12 || y == 3 || y == 12 || x == 7); break;
            }
            pixels[y * 16 + x] = on ? Color.white : Color.clear;
        }
        texture.SetPixels(pixels); texture.Apply(false, true);
        sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * 0.5f, 100);
        Sprites[key] = sprite;
        return sprite;
    }

    public static Image Graphic(Transform parent, string name)
    {
        var existing = parent.Find(name);
        var image = existing != null ? existing.GetComponent<Image>()
            : new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        return image;
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = Vector2.one * 0.5f;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }
}
