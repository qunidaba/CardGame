using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>事件的牌册入口与旅途行动按钮，区别于纸张事件选项。</summary>
public static class EventUtilityButtonStyle
{
    private static readonly Dictionary<string, Sprite> Skins = new Dictionary<string, Sprite>();
    private static Sprite book, arrow;
    private static Sprite enchantmentButton;

    public static void Apply(Button button, Color accent, bool primary)
    {
        if (button == null) return;
        var image = button.targetGraphic as Image;
        if (image == null) return;
        if (!primary && enchantmentButton == null)
        {
            var sprites = Res.LoadAll<Sprite>("Battle/EventEnchantmentButton");
            enchantmentButton = sprites != null && sprites.Length > 0 ? sprites[0] : null;
        }
        bool generated = !primary && enchantmentButton != null;
        image.sprite = generated ? enchantmentButton : Skin(accent, primary);
        // 牌册与底板画在同一张图中，点击区域与图片一起按原比例显示。
        image.preserveAspect = generated;
        if (generated)
            image.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                image.rectTransform.rect.height * enchantmentButton.rect.width / enchantmentButton.rect.height);
        image.type = image.preserveAspect ? Image.Type.Simple : Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = generated
            ? enchantmentButton.rect.height / Mathf.Max(1f, ((RectTransform)button.transform).rect.height)
            : primary ? 0.35f : 0.5f;
        image.color = Color.white;
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f);
        colors.selectedColor = new Color(1.15f, 1.15f, 1.15f);
        colors.pressedColor = new Color(0.66f, 0.65f, 0.7f);
        colors.disabledColor = new Color(0.4f, 0.4f, 0.43f, 0.8f);
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        var label = button.transform.Find("Label")?.GetComponent<TMP_Text>();
        if (label != null)
        {
            label.color = primary ? new Color(1f, 0.9f, 0.65f) : Color.Lerp(Color.white, accent, 0.25f);
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = primary ? 4f : 1f;
            label.rectTransform.offsetMin = new Vector2(primary ? 32 : generated ? 56 : 42, 4);
            label.rectTransform.offsetMax = new Vector2(primary ? -56 : generated ? -18 : -10, -4);
            var shadow = label.GetComponent<Shadow>() ?? label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.75f);
            shadow.effectDistance = new Vector2(1, -2);
        }

        var existing = button.transform.Find("UtilityIcon");
        if (generated)
        {
            if (existing != null) existing.gameObject.SetActive(false);
            return; // 牌册与符文已绘制在独立素材中。
        }
        var icon = existing != null ? existing.GetComponent<Image>()
            : new GameObject("UtilityIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        icon.transform.SetParent(button.transform, false);
        icon.gameObject.SetActive(true);
        icon.sprite = Icon(primary);
        icon.color = primary ? new Color(1f, 0.84f, 0.48f) : accent;
        icon.raycastTarget = false;
        var rt = icon.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(primary ? 1 : 0, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(primary ? -30 : 23, 0);
        rt.sizeDelta = Vector2.one * (primary ? 24 : 26);
    }

    private static char HexDigit(int v) => v < 10 ? (char)('0' + v) : (char)('A' + (v - 10));
    private static string ColorHex(Color c)
    {
        int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255);
        int g = Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255);
        int b = Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255);
        var ch = new char[6]
        {
            HexDigit(r >> 4), HexDigit(r & 15),
            HexDigit(g >> 4), HexDigit(g & 15),
            HexDigit(b >> 4), HexDigit(b & 15)
        };
        return new string(ch);
    }

    private static Sprite Skin(Color accent, bool primary)
    {
        string key = (primary ? "Journey" : "Book") + ColorHex(accent);
        if (Skins.TryGetValue(key, out var sprite)) return sprite;
        int width = primary ? 64 : 48, height = 24;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Event" + key;
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color ink = new Color(0.06f, 0.075f, 0.12f);
        Color fill = Color.Lerp(ink, accent, primary ? 0.2f : 0.1f);
        Color metal = primary ? new Color(0.68f, 0.48f, 0.22f) : Color.Lerp(new Color(0.38f, 0.42f, 0.5f), accent, 0.3f);
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int edge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(y, height - 1 - y));
            bool cut = (x < 2 || x >= width - 2) && (y < 2 || y >= height - 2);
            Color color = cut ? Color.clear : edge == 0 ? ink : edge == 1 ? metal : fill;
            if (!cut && edge > 1)
            {
                if (y == height - 3) color = Color.Lerp(metal, Color.white, 0.3f);
                else if (y == 2) color = Color.Lerp(fill, Color.black, 0.45f);
                else if (!primary && (x == 4 || x == 7)) color = metal;
                else if (primary && (x == 4 || x == width - 5) && y >= 6 && y < height - 6) color = metal;
            }
            pixels[y * width + x] = color;
        }
        texture.SetPixels(pixels); texture.Apply(false, true);
        sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * 0.5f,
            100, 0, SpriteMeshType.FullRect, new Vector4(10, 5, 10, 5));
        Skins[key] = sprite;
        return sprite;
    }

    private static Sprite Icon(bool primary)
    {
        if (primary && arrow != null) return arrow;
        if (!primary && book != null) return book;
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[256];
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
        {
            bool on = primary
                ? (x >= 2 && x <= 12 && (y == 7 || y == 8)) || (x >= 8 && x <= 13 && (y == x - 5 || y == 20 - x))
                : (x == 2 || x == 13 || x == 7 || x == 8) && y >= 3 && y <= 12
                    || (y == 3 || y == 12) && x >= 2 && x <= 13
                    || (y == 6 || y == 9) && (x >= 4 && x <= 5 || x >= 10 && x <= 11);
            pixels[y * 16 + x] = on ? Color.white : Color.clear;
        }
        texture.SetPixels(pixels); texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        if (primary) arrow = sprite; else book = sprite;
        return sprite;
    }
}
