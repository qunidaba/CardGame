using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>整张附魔牌面的双层紫色像素辉光，由 UI 渲染时钟驱动。</summary>
public sealed class EnchantedCardShimmer : MaskableGraphic
{
    private static readonly Dictionary<Sprite, Material> Materials = new Dictionary<Sprite, Material>();
    private static readonly int ClockId = Shader.PropertyToID("_EnchantedCardSweepPhase");
    private static bool clockRegistered;
    [SerializeField] private Image source;
    private Sprite currentSprite;
    private Color previousTint;

    public override Texture mainTexture => source != null && source.mainTexture != null
        ? source.mainTexture : Texture2D.whiteTexture;

    public static void Apply(Image image, bool enchanted)
    {
        if (image == null) return;
        var child = image.transform.Find("EnchantmentShimmer");
        var effect = child != null ? child.GetComponent<EnchantedCardShimmer>() : null;
        if (!enchanted)
        {
            if (effect != null) effect.gameObject.SetActive(false);
            return;
        }
        if (effect == null)
        {
            var go = new GameObject("EnchantmentShimmer", typeof(RectTransform), typeof(CanvasRenderer), typeof(EnchantedCardShimmer));
            go.transform.SetParent(image.transform, false);
            effect = go.GetComponent<EnchantedCardShimmer>();
            effect.rectTransform.anchorMin = Vector2.zero;
            effect.rectTransform.anchorMax = Vector2.one;
            effect.rectTransform.offsetMin = effect.rectTransform.offsetMax = Vector2.zero;
        }
        effect.source = image;
        effect.raycastTarget = false;
        effect.transform.SetAsFirstSibling();
        effect.gameObject.SetActive(true);
        effect.BindMaterial();
        effect.SetAllDirty();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!clockRegistered)
        {
            Canvas.preWillRenderCanvases += UpdateClock;
            clockRegistered = true;
        }
        UpdateClock();
    }

    private static bool clockBroken;
    private static void UpdateClock()
    {
        if (clockBroken) return;
        try { Shader.SetGlobalFloat(ClockId, Mathf.Repeat(Time.realtimeSinceStartup, 12f) / 12f); }
        catch
        {
            clockBroken = true;
            Debug.LogWarning("[EnchantedCardShimmer] Shader.SetGlobalFloat 不可用（AOT 裁剪），跳过附魔流光。");
        }
    }

    private bool materialFailedLogged;
    private void BindMaterial()
    {
        if (source == null || source.sprite == null) return;
        try
        {
            currentSprite = source.sprite;
            if (!Materials.TryGetValue(currentSprite, out var skin) || skin == null)
            {
                var shader = Resources.Load<Shader>("EnchantedCardShimmer");
                if (shader == null)
                {
                    if (!materialFailedLogged) { materialFailedLogged = true; Debug.LogWarning("[EnchantedCardShimmer] 缺少流光 shader，跳过。"); }
                    return;
                }
                skin = new Material(shader) { name = "CardShimmer_" + currentSprite.name, hideFlags = HideFlags.HideAndDontSave };
                skin.SetVector("_SpriteUVRect", DataUtility.GetOuterUV(currentSprite));
                Materials[currentSprite] = skin;
            }
            material = skin;
        }
        catch (System.Exception)
        {
            if (!materialFailedLogged) { materialFailedLogged = true; Debug.LogWarning("[EnchantedCardShimmer] Material 初始化失败（AOT 缺方法），跳过附魔流光。"); }
        }
    }

    private void LateUpdate()
    {
        if (source == null) return;
        if (currentSprite != source.sprite) { BindMaterial(); SetAllDirty(); }
        Color tint = source.color * source.canvasRenderer.GetColor();
        if (tint != previousTint)
        {
            previousTint = tint;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (source == null || !source.enabled || source.sprite == null) return;
        Rect bounds = source.GetPixelAdjustedRect();
        if (bounds.width <= 0 || bounds.height <= 0) return;
        if (source.preserveAspect)
        {
            Vector2 size = source.sprite.rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            float ratio = size.x / size.y;
            float width = bounds.width, height = bounds.height;
            if (ratio > width / height)
            {
                bounds.height = width / ratio;
                bounds.y += (height - bounds.height) * source.rectTransform.pivot.y;
            }
            else
            {
                bounds.width = height * ratio;
                bounds.x += (width - bounds.width) * source.rectTransform.pivot.x;
            }
        }
        Vector3 center = rectTransform.InverseTransformPoint(source.rectTransform.TransformPoint(bounds.center));
        bounds.center = new Vector2(center.x, center.y);
        Color tint = source.color * source.canvasRenderer.GetColor();
        Color vertexColor = new Color(1, 1, 1, tint.a * Mathf.Clamp01(tint.grayscale));
        mesh.AddVert(new Vector2(bounds.xMin, bounds.yMin), vertexColor, new Vector2(0, 0));
        mesh.AddVert(new Vector2(bounds.xMin, bounds.yMax), vertexColor, new Vector2(0, 1));
        mesh.AddVert(new Vector2(bounds.xMax, bounds.yMax), vertexColor, new Vector2(1, 1));
        mesh.AddVert(new Vector2(bounds.xMax, bounds.yMin), vertexColor, new Vector2(1, 0));
        mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(2, 3, 0);
    }
}
