using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>三个战斗操作按钮共用的像素九宫格和交互反馈。</summary>
public sealed class BattleActionButtonStyle : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler, ISubmitHandler
{
    private static readonly Sprite[,] Skins = new Sprite[3, 4];
    private Button button;
    private Image background;
    private TMP_Text[] labels;
    private Vector2[] labelPositions;
    private int palette;
    private bool hovered, pressed, selected;
    private float submitUntil;

    public static void Apply(Button target, int palette)
    {
        if (target == null) return;
        var style = target.GetComponent<BattleActionButtonStyle>();
        if (style == null) style = target.gameObject.AddComponent<BattleActionButtonStyle>();
        style.Initialize(target, palette);
    }

    private void Initialize(Button target, int colorPalette)
    {
        button = target;
        palette = colorPalette;
        background = target.targetGraphic as Image;
        if (background == null) background = target.GetComponent<Image>();
        if (background == null) return;
        button.transition = Selectable.Transition.None;
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 0.5f;
        background.preserveAspect = false;
        // 清除原 Button ColorTint 留在 CanvasRenderer 上的颜色。
        background.CrossFadeColor(Color.white, 0f, true, true);
        if (labels == null)
        {
            labels = target.GetComponentsInChildren<TMP_Text>(true);
            labelPositions = new Vector2[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                labelPositions[i] = labels[i].rectTransform.anchoredPosition;
                labels[i].fontStyle |= FontStyles.Bold;
                labels[i].raycastTarget = false;
                var outline = labels[i].GetComponent<Shadow>();
                if (outline == null) outline = labels[i].gameObject.AddComponent<Shadow>();
                outline.effectColor = new Color(0.06f, 0.04f, 0.09f, 0.9f);
                outline.effectDistance = new Vector2(1f, -2f);
            }
        }
        Refresh();
    }

    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        if (button == null || background == null) return;
        bool enabled = button.IsInteractable();
        bool down = enabled && (pressed || Time.unscaledTime < submitUntil);
        int state = !enabled ? 3 : down ? 2 : hovered || selected ? 1 : 0;
        if (!enabled) pressed = false;
        if (Skins[palette, state] == null) Skins[palette, state] = MakeSkin(palette, state);
        background.sprite = Skins[palette, state];
        // 保留茧缚等状态对禁用按钮的提示色。
        var tint = enabled ? Color.white : button.colors.disabledColor;
        tint.a = 1f;
        background.color = tint;
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] == null) continue;
            labels[i].rectTransform.anchoredPosition = labelPositions[i] + (down ? Vector2.down * 2f : Vector2.zero);
            labels[i].color = enabled ? new Color(1f, 0.95f, 0.83f) : new Color(0.59f, 0.58f, 0.61f);
        }
    }

    private static Sprite MakeSkin(int palette, int state)
    {
        Color32[] fills = { new Color32(91, 35, 52, 255), new Color32(48, 44, 67, 255), new Color32(33, 65, 70, 255) };
        Color32[] rims = { new Color32(184, 139, 70, 255), new Color32(117, 137, 164, 255), new Color32(104, 155, 153, 255) };
        Color fill = fills[palette], rim = rims[palette];
        if (state == 1) { fill = Color.Lerp(fill, Color.white, 0.12f); rim = Color.Lerp(rim, Color.white, 0.3f); }
        if (state == 2) { fill *= 0.78f; rim *= 0.8f; }
        if (state == 3) { fill = new Color(0.16f, 0.15f, 0.19f); rim = new Color(0.36f, 0.34f, 0.39f); }
        fill.a = rim.a = 1f;
        var texture = new Texture2D(32, 16, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[32 * 16];
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 32; x++)
        {
            int edge = Mathf.Min(Mathf.Min(x, 31 - x), Mathf.Min(y, 15 - y));
            bool corner = (x < 2 || x > 29) && (y < 2 || y > 13);
            Color color = fill;
            if (corner) color = Color.clear;
            else if (edge == 0) color = new Color(0.09f, 0.06f, 0.12f);
            else if (edge == 1) color = rim;
            else if (edge == 2) color = y > 7 ? Color.Lerp(fill, rim, state == 2 ? 0.1f : 0.45f) : fill * 0.6f;
            else if (y == 3) color = fill * (state == 2 ? 0.9f : 0.65f);
            if (!corner) color.a = 1f;
            pixels[y * 32 + x] = color;
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, 32, 16), new Vector2(0.5f, 0.5f), 100f,
            0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
        sprite.name = "BattleButton_" + palette + "_" + state;
        return sprite;
    }

    public void OnPointerEnter(PointerEventData e) { hovered = true; }
    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left && button.IsInteractable()) pressed = true; }
    public void OnPointerUp(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = false; }
    public void OnSelect(BaseEventData e) { selected = true; }
    public void OnDeselect(BaseEventData e) { selected = false; }
    public void OnSubmit(BaseEventData e) { if (button.IsInteractable()) submitUntil = Time.unscaledTime + 0.1f; }
    private void OnDisable()
    {
        hovered = pressed = selected = false;
        submitUntil = 0f;
        if (labels == null) return;
        for (int i = 0; i < labels.Length; i++)
            if (labels[i] != null) labels[i].rectTransform.anchoredPosition = labelPositions[i];
    }
}
