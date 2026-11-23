using UnityEngine;
using UnityEngine.UI;

/// <summary>生成的九宫格外框，以及血量变化的显示插值。</summary>
public sealed class HealthBarFrame : MaskableGraphic
{
    private Image source;
    private bool enemy;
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
        frame.enemy = isEnemy;
        frame.initialized = false;
        frame.raycastTarget = false;
        var rt = frame.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        if (frameSprite == null)
        {
            var texture = Resources.Load<Texture2D>("UI/HealthBarOutline");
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
        outline.type = Image.Type.Sliced;
        outline.fillCenter = false;
        outline.pixelsPerUnitMultiplier = 8.8f;
        outline.raycastTarget = false;
        outline.color = isEnemy ? (Color)new Color32(224, 110, 103, 255) : new Color32(125, 217, 204, 255);
        outline.rectTransform.anchorMin = Vector2.zero;
        outline.rectTransform.anchorMax = Vector2.one;
        outline.rectTransform.offsetMin = new Vector2(-5, -5);
        outline.rectTransform.offsetMax = new Vector2(5, 5);
        frame.SetVerticesDirty();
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
            SetVerticesDirty();
            return;
        }
        // 重复刷新不能重启动画；连击从当前显示位置继续下降。
        if (Mathf.Approximately(value, target)) return;
        start = source.fillAmount;
        target = value;
        elapsed = 0;
        duration = Mathf.Lerp(0.25f, 0.55f, Mathf.Clamp01(start - target));
        SetVerticesDirty();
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
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (source == null) return;
        Rect r = rectTransform.rect;
        float left = Mathf.Lerp(r.xMin, r.xMax, source.fillAmount);
        // 实际血量到当前显示血量之间，是本次待扣除的浅金色伤害段。
        // 它与填充同步收缩，数字和实际战斗血量仍即时更新。
        if (initialized && source.fillAmount > target)
        {
            Color damage = enemy ? (Color)new Color32(255, 197, 112, 255) : new Color32(255, 224, 151, 255);
            Quad(mesh, Mathf.Lerp(r.xMin, r.xMax, target), r.yMin, left, r.yMax, damage);
        }
        Color shade = enemy ? (Color)new Color32(51, 24, 33, 255) : new Color32(19, 37, 47, 255);
        Quad(mesh, left, r.yMin, r.xMax, r.yMax, shade);
    }

    private static void Quad(VertexHelper mesh, float left, float bottom, float right, float top, Color tint)
    {
        if (right <= left) return;
        int offset = mesh.currentVertCount;
        mesh.AddVert(new Vector3(left, bottom), tint, Vector2.zero);
        mesh.AddVert(new Vector3(left, top), tint, Vector2.zero);
        mesh.AddVert(new Vector3(right, top), tint, Vector2.zero);
        mesh.AddVert(new Vector3(right, bottom), tint, Vector2.zero);
        mesh.AddTriangle(offset, offset + 1, offset + 2);
        mesh.AddTriangle(offset, offset + 2, offset + 3);
    }
}
