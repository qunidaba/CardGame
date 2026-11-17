using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>主菜单附属面板共用的牌匾、阅读底板及控件配色。</summary>
public static class MenuPanelTheme
{
    private static Sprite panel, inset;
    private static readonly Sprite[] Controls = new Sprite[2];
    private static readonly Color Ink = new Color(0.055f, 0.06f, 0.12f);
    private static readonly Color Paper = new Color(0.87f, 0.89f, 0.95f);

    private static Sprite Load(string path)
    {
        var all = Res.LoadAll<Sprite>(path);
        return all != null && all.Length > 0 ? all[0] : null;
    }

    public static void Apply(Transform root)
    {
        if (panel == null) panel = Load("Battle/MenuPanel");
        var overlay = root.GetComponent<Image>();
        if (overlay != null) overlay.color = new Color(0.015f, 0.02f, 0.055f, 0.82f);
        foreach (var image in root.GetComponentsInChildren<Image>(true))
        {
            if (!image.name.EndsWith("Card") && image.name != "Box") continue;
            image.sprite = panel;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 5f;
            image.color = Color.white;
            var title = image.transform.Find("Title");
            if (title != null)
            {
                var text = title.GetComponent<TMP_Text>();
                if (text != null)
                {
                    text.color = new Color(0.96f, 0.85f, 0.62f);
                    text.characterSpacing = 6f;
                    text.fontStyle |= FontStyles.Bold;
                }
                if (image.transform.Find("TitleRule") == null)
                {
                    var rule = new GameObject("TitleRule", typeof(RectTransform), typeof(Image));
                    rule.transform.SetParent(image.transform, false);
                    var rt = rule.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.12f, 1f);
                    rt.anchorMax = new Vector2(0.88f, 1f);
                    var titleRt = (RectTransform)title;
                    rt.sizeDelta = new Vector2(0, 1);
                    rt.anchoredPosition = new Vector2(0, titleRt.anchoredPosition.y - titleRt.sizeDelta.y - 8f);
                    var line = rule.GetComponent<Image>();
                    line.color = new Color(0.62f, 0.53f, 0.35f, 0.65f);
                    line.raycastTarget = false;
                }
            }
            // 底板归属各自的滚动页面，切换列表/详情时一起显隐。
            foreach (var scroll in image.GetComponentsInChildren<ScrollRect>(true))
            {
                if (scroll.transform.parent != image.transform) continue;
                string name = scroll.name + "Well";
                var existing = scroll.transform.Find(name);
                if (existing == null) existing = image.transform.Find(name);
                var well = existing != null ? existing.gameObject
                    : new GameObject(name, typeof(RectTransform), typeof(Image));
                well.transform.SetParent(scroll.transform, false);
                well.transform.SetAsFirstSibling();
                var rt = well.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(-6, -6);
                rt.offsetMax = new Vector2(6, 6);
                Tile(well.GetComponent<Image>());
                well.GetComponent<Image>().raycastTarget = false;
            }
        }
        foreach (var button in root.GetComponentsInChildren<Button>(true))
        {
            if (button.name.StartsWith("Tab_") || button.name.StartsWith("Filter_")) continue;
            Button(button);
        }
        foreach (var bar in root.GetComponentsInChildren<Scrollbar>(true))
        {
            var track = bar.GetComponent<Image>();
            if (track != null) track.color = Ink;
            if (bar.targetGraphic != null) bar.targetGraphic.color = new Color(0.57f, 0.62f, 0.77f);
        }
        var settings = root.Find("SettingsCard/Content");
        if (settings != null)
            foreach (Transform row in settings)
            {
                var background = row.GetComponent<Image>();
                if (background == null) background = row.gameObject.AddComponent<Image>();
                Tile(background);
                background.raycastTarget = false;
            }
    }

    public static void Button(Button button, bool selected = false)
    {
        if (button == null) return;
        var image = button.targetGraphic as Image;
        if (image == null) return;
        bool tile = button.name == "Row" || button.name == "Cell";
        if (tile) Tile(image);
        else
        {
            image.sprite = ControlSkin(selected);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.5f;
            image.color = Color.white;
        }
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f);
        colors.selectedColor = new Color(1.1f, 1.1f, 1.1f);
        colors.pressedColor = new Color(0.66f, 0.7f, 0.85f);
        colors.disabledColor = new Color(0.4f, 0.4f, 0.48f, 0.8f);
        colors.fadeDuration = 0.1f;
        button.colors = colors;
        var label = button.transform.Find("Label");
        if (label != null)
        {
            var text = label.GetComponent<TMP_Text>();
            if (text != null)
            {
                text.color = selected ? new Color(1f, 0.89f, 0.65f) : Paper;
                text.raycastTarget = false;
            }
        }
    }

    private static Sprite ControlSkin(bool selected)
    {
        int state = selected ? 1 : 0;
        if (Controls[state] != null) return Controls[state];
        var texture = new Texture2D(24, 16, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[24 * 16];
        var fill = selected ? new Color(0.21f, 0.19f, 0.20f) : new Color(0.10f, 0.13f, 0.21f);
        var rim = selected ? new Color(0.66f, 0.53f, 0.31f) : new Color(0.35f, 0.42f, 0.58f);
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 24; x++)
        {
            bool corner = (x == 0 || x == 23) && (y == 0 || y == 15);
            bool edge = x == 0 || x == 23 || y == 0 || y == 15;
            pixels[y * 24 + x] = corner ? Color.clear
                : selected && y == 1 ? new Color(0.91f, 0.73f, 0.42f)
                : edge ? rim : fill;
        }
        texture.SetPixels(pixels); texture.Apply(false, true);
        Controls[state] = Sprite.Create(texture, new Rect(0, 0, 24, 16), Vector2.one * 0.5f,
            100f, 0, SpriteMeshType.FullRect, new Vector4(3, 3, 3, 3));
        return Controls[state];
    }

    public static void Tile(Image image)
    {
        if (inset == null)
        {
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[256];
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                pixels[y * 16 + x] = x == 0 || y == 0 || x == 15 || y == 15
                    ? new Color(0.23f, 0.27f, 0.39f) : Ink;
            texture.SetPixels(pixels); texture.Apply(false, true);
            inset = Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * 0.5f,
                100f, 0, SpriteMeshType.FullRect, new Vector4(2, 2, 2, 2));
        }
        image.sprite = inset; image.type = Image.Type.Sliced;
        image.color = Color.white;
    }
}
