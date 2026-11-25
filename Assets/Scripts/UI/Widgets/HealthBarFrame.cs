using UnityEngine;
using UnityEngine.UI;

/// <summary>生成的九宫格外框，以及血量变化的显示插值。</summary>
public sealed class HealthBarFrame : MonoBehaviour
{
    private Image source;
    private Image damageImage;
    private Image emptyImage;
    private bool initialized;
    private float target, start, elapsed, duration;
    private const float DamageHold = 0.3f;
    private static Sprite frameSprite;
    public bool IsAnimating => initialized && source != null && !Mathf.Approximately(source.fillAmount, target);

    public static void Apply(Image bar, bool isEnemy)
    {
        if (bar == null) return;
        var child = bar.transform.Find("HealthBarFrame");
        var frame = child != null ? child.GetComponent<HealthBarFrame>() : null;
        if (frame == null)
        {
            var go = new GameObject("HealthBarFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(HealthBarFrame));
            go.transform.SetParent(bar.transform, false);
            frame = go.GetComponent<HealthBarFrame>();
        }
        frame.source = bar;
        frame.initialized = false;
        var rt = (RectTransform)frame.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        frame.damageImage = Layer(frame.transform, "DamageSegment");
        frame.emptyImage = Layer(frame.transform, "EmptySegment");
        frame.damageImage.color = isEnemy ? (Color)new Color32(255, 197, 112, 255) : new Color32(255, 224, 151, 255);
        frame.emptyImage.color = isEnemy ? (Color)new Color32(51, 24, 33, 255) : new Color32(19, 37, 47, 255);
        if (frameSprite == null)
        {
            var texture = Res.Load<Texture2D>("Battle/HealthBarOutline");
            if (texture == null) texture = Resources.Load<Texture2D>("UI/HealthBarOutline");
            if (texture != null)
                frameSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, new Vector4(64, 44, 64, 44));
        }
        var outlineTransform = frame.transform.Find("Outline");
        Image outline;
        if (outlineTransform == null)
        {
            var go = new GameObject("Outline", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(frame.transform, false);
            outline = go.GetComponent<Image>();
        }
        else outline = outlineTransform.GetComponent<Image>();
        outline.sprite = frameSprite;
        outline.enabled = frameSprite != null;
        outline.type = Image.Type.Sliced;
        outline.fillCenter = false;
        outline.pixelsPerUnitMultiplier = 8.8f;
        outline.raycastTarget = false;
        outline.color = isEnemy ? (Color)new Color32(224, 110, 103, 255) : new Color32(125, 217, 204, 255);
        outline.rectTransform.anchorMin = Vector2.zero;
        outline.rectTransform.anchorMax = Vector2.one;
        outline.rectTransform.offsetMin = new Vector2(-5, -5);
        outline.rectTransform.offsetMax = new Vector2(5, 5);
        frame.RefreshLayers();
    }

    public static void SetValue(Image bar, float value)
    {
        if (bar == null) return;
        var child = bar.transform.Find("HealthBarFrame");
        var frame = child != null ? child.GetComponent<HealthBarFrame>() : null;
        if (frame == null) { bar.fillAmount = Mathf.Clamp01(value); return; }
        frame.SetTarget(value);
    }

    private void SetTarget(float value)
    {
        value = Mathf.Clamp01(value);
        if (!initialized || !isActiveAndEnabled || value > target)
        {
            initialized = true;
            target = value;
            source.fillAmount = value;
            RefreshLayers();
            return;
        }
        // 重复刷新不能重启动画；连击从当前显示位置继续下降。
        if (Mathf.Approximately(value, target)) return;
        start = source.fillAmount;
        target = value;
        elapsed = 0;
        duration = Mathf.Lerp(0.25f, 0.55f, Mathf.Clamp01(start - target));
        RefreshLayers();
    }

    private void LateUpdate()
    {
        Advance(Time.deltaTime);
    }

    private void Advance(float deltaTime)
    {
        if (!IsAnimating) return;
        elapsed += deltaTime;
        float t = duration > 0 ? Mathf.Clamp01((elapsed - DamageHold) / duration) : 1;
        source.fillAmount = Mathf.Lerp(start, target, 1 - (1 - t) * (1 - t));
        RefreshLayers();
    }

    private void RefreshLayers()
    {
        if (source == null) return;
        SetRange(damageImage, initialized ? target : source.fillAmount, source.fillAmount);
        SetRange(emptyImage, source.fillAmount, 1);
    }

    private static Image Layer(Transform parent, string name)
    {
        var child = parent.Find(name);
        Image image;
        if (child != null) image = child.GetComponent<Image>();
        else
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            image = go.GetComponent<Image>();
        }
        image.raycastTarget = false;
        return image;
    }

    private static void SetRange(Image image, float left, float right)
    {
        if (image == null) return;
        image.enabled = right > left;
        var rt = image.rectTransform;
        rt.anchorMin = new Vector2(left, 0);
        rt.anchorMax = new Vector2(right, 1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
