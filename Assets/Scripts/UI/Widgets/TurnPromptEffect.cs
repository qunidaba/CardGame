using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>回合切换的短横幅；由战斗面板驱动，暂停时与战斗计时一起冻结。</summary>
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public sealed class TurnPromptEffect : MonoBehaviour
{
    public const float Duration = 1.5f;
    private static readonly Sprite[] Skins = new Sprite[2];
    private RectTransform root, plate;
    private CanvasGroup opacity;
    private TextMeshProUGUI heading, caption;
    private Image upperRule, lowerRule, progress, glint;
    private readonly Image[] sparks = new Image[8];
    private readonly Image[] chevrons = new Image[4];
    private Color accent;
    private float direction;
    private bool built;

    public void Prepare(bool playerTurnEnded)
    {
        if (!built || root == null || opacity == null || plate == null) Build();
        direction = playerTurnEnded ? 1f : -1f;
        accent = playerTurnEnded ? new Color32(233, 155, 117, 255) : new Color32(137, 216, 205, 255);
        plate.GetComponent<Image>().sprite = Skin(playerTurnEnded ? 0 : 1);
        heading.text = playerTurnEnded ? "回合结束" : "敌方回合结束";
        caption.text = playerTurnEnded ? "敌方即将行动" : "即将轮到你行动";
        heading.color = Color.Lerp(accent, Color.white, 0.5f);
        caption.color = Color.Lerp(accent, Color.white, 0.15f);
        upperRule.color = lowerRule.color = progress.color = glint.color = accent;
        foreach (var spark in sparks) spark.color = accent;
        foreach (var chevron in chevrons) chevron.color = accent;
        transform.SetAsLastSibling();
        Sample(0);
    }

    private void Build()
    {
        // 保留池对象本身，替换旧预制体的黑底和文字子节点。
        foreach (Transform child in transform) child.gameObject.SetActive(false);
        foreach (var graphic in GetComponents<Graphic>()) graphic.enabled = false;
        root = (RectTransform)transform;
        BattlePanelTheme.Place(root, Vector2.one * 0.5f, new Vector2(0, 40), new Vector2(1000, 180));
        root.localScale = Vector3.one;
        root.localRotation = Quaternion.identity;
        // Unity 的缺失组件引用必须使用 Unity 的 == null 判断，不能使用 ??。
        opacity = GetComponent<CanvasGroup>();
        if (opacity == null) opacity = gameObject.AddComponent<CanvasGroup>();
        opacity.interactable = opacity.blocksRaycasts = false;

        var background = Graphic("Banner", Vector2.zero, new Vector2(620, 112));
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 0.5f;
        plate = background.rectTransform;
        upperRule = Graphic("UpperRule", new Vector2(0, 63), new Vector2(660, 2));
        lowerRule = Graphic("LowerRule", new Vector2(0, -63), new Vector2(660, 2));
        progress = Graphic("TimeRule", new Vector2(0, -42), new Vector2(164, 2));
        glint = Graphic("Glint", new Vector2(-270, 55), new Vector2(36, 2));
        heading = Label("Heading", 36, new Vector2(0, 14), new Vector2(550, 52));
        heading.fontStyle = FontStyles.Bold;
        heading.enableWordWrapping = false;
        var shadow = heading.GetComponent<Shadow>();
        if (shadow == null) shadow = heading.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(1, -2);
        shadow.effectColor = new Color(0.015f, 0.02f, 0.04f, 0.9f);
        caption = Label("Caption", 18, new Vector2(0, -23), new Vector2(520, 30));
        caption.characterSpacing = 3;
        for (int i = 0; i < chevrons.Length; i++)
        {
            float side = i < 2 ? -1 : 1;
            chevrons[i] = Graphic("SideDiamond" + i, new Vector2(side * (340 + i % 2 * 26), 0), Vector2.one * (i % 2 == 0 ? 8 : 5));
            chevrons[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        for (int i = 0; i < sparks.Length; i++)
            sparks[i] = Graphic("Pixel" + i, Vector2.zero, Vector2.one * (i % 3 == 0 ? 4 : 2));
        built = true;
    }

    public void Sample(float elapsed)
    {
        float enter = Mathf.Clamp01(elapsed / 0.24f);
        float leave = Mathf.Clamp01((elapsed - 1.14f) / 0.36f);
        float ease = 1f - Mathf.Pow(1f - enter, 3f);
        float exitEase = leave * leave;
        opacity.alpha = Mathf.SmoothStep(0, 1, enter) * (1f - Mathf.SmoothStep(0, 1, leave));
        root.anchoredPosition = new Vector2(direction * (64f * (1f - ease) - 38f * exitEase), 40 + 8f * exitEase);
        heading.characterSpacing = Mathf.Lerp(10, 5, ease);
        float ruleWidth = 240f + 420f * ease;
        upperRule.rectTransform.sizeDelta = lowerRule.rectTransform.sizeDelta = new Vector2(ruleWidth, 2);
        float remaining = 1f - Mathf.Clamp01((elapsed - 0.24f) / 0.9f);
        progress.rectTransform.sizeDelta = new Vector2(164f * remaining, 2);
        glint.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-274, 274, Mathf.Clamp01((elapsed - 0.06f) / 0.7f)), 55);
        TintAlpha(glint, Mathf.Sin(Mathf.Clamp01((elapsed - 0.06f) / 0.7f) * Mathf.PI) * 0.9f);
        for (int i = 0; i < chevrons.Length; i++)
        {
            float side = i < 2 ? -1 : 1;
            chevrons[i].rectTransform.anchoredPosition = new Vector2(side * (340 + i % 2 * 26 + (1 - ease) * 24), 0);
            TintAlpha(chevrons[i], i % 2 == 0 ? 0.9f : 0.4f);
        }
        for (int i = 0; i < sparks.Length; i++)
        {
            float side = i % 2 == 0 ? -1 : 1;
            float motion = Mathf.Clamp01((elapsed - 0.08f - i * 0.015f) / 0.85f);
            sparks[i].rectTransform.anchoredPosition = new Vector2(side * (230 + (i / 2) * 40 + motion * 26),
                (i < 4 ? 1 : -1) * (50 + i % 2 * 18 + motion * 10));
            TintAlpha(sparks[i], Mathf.Sin(motion * Mathf.PI) * 0.65f);
        }
    }

    private void TintAlpha(Image image, float alpha) => image.color = new Color(accent.r, accent.g, accent.b, alpha);

    private Image Graphic(string name, Vector2 position, Vector2 size)
    {
        var image = BattlePanelTheme.Graphic(transform, name);
        image.gameObject.SetActive(true);
        BattlePanelTheme.Place(image.rectTransform, Vector2.one * 0.5f, position, size);
        return image;
    }

    private TextMeshProUGUI Label(string name, float size, Vector2 position, Vector2 dimensions)
    {
        var child = transform.Find(name);
        var text = child != null ? child.GetComponent<TextMeshProUGUI>() : null;
        if (text == null) text = CardViewerTheme.Text(transform, name, size, TextAlignmentOptions.Center);
        text.gameObject.SetActive(true);
        BattlePanelTheme.Place(text.rectTransform, Vector2.one * 0.5f, position, dimensions);
        return text;
    }

    private static Sprite Skin(int palette)
    {
        if (Skins[palette] != null) return Skins[palette];
        const int w = 80, h = 24;
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        texture.name = "TurnBanner" + palette;
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color rim = palette == 0 ? new Color32(162, 99, 81, 255) : new Color32(84, 140, 143, 255);
        Color fill = new Color32(16, 23, 37, 248);
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int dx = Mathf.Min(x, w - 1 - x), dy = Mathf.Min(y, h - 1 - y);
            int edge = Mathf.Min(dx, dy);
            pixels[y * w + x] = dx + dy < 5 ? Color.clear
                : edge == 0 ? new Color(0.02f, 0.025f, 0.04f)
                : edge == 1 ? rim : edge == 2 ? Color.Lerp(fill, rim, 0.15f) : fill;
        }
        texture.SetPixels(pixels); texture.Apply(false, true);
        return Skins[palette] = Sprite.Create(texture, new Rect(0, 0, w, h), Vector2.one * 0.5f,
            100, 0, SpriteMeshType.FullRect, new Vector4(7, 5, 7, 5));
    }
}
