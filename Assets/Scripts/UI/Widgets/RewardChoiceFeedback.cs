using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>奖励卡座的抬起、描边与按下反馈，不显示悬停提示。</summary>
public sealed class RewardChoiceFeedback : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    private RectTransform rect;
    private Button button;
    private Outline outline;
    private bool hovered, selected, pressed;

    private void Awake()
    {
        rect = (RectTransform)transform;
        button = GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        outline = gameObject.AddComponent<Outline>();
        outline.effectDistance = new Vector2(2, -2);
        outline.effectColor = new Color(1f, 0.79f, 0.3f, 0f);
        outline.useGraphicAlpha = true;
    }

    private void Update()
    {
        bool active = button.IsInteractable() && (hovered || selected);
        float blend = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        float scale = active ? (pressed ? 0.99f : 1.025f) : 1f;
        rect.localScale = Vector3.Lerp(rect.localScale, Vector3.one * scale, blend);
        rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition,
            new Vector2(0, active && !pressed ? 6f : 0f), blend);
        outline.effectColor = Color.Lerp(outline.effectColor,
            new Color(1f, 0.79f, 0.3f, active ? 0.9f : 0f), blend);
        button.targetGraphic.color = Color.Lerp(button.targetGraphic.color,
            pressed && active ? new Color(0.83f, 0.77f, 0.65f) : Color.white, blend);
    }

    private void OnDisable()
    {
        hovered = selected = pressed = false;
        if (rect != null) { rect.localScale = Vector3.one; rect.anchoredPosition = Vector2.zero; }
        if (outline != null) outline.effectColor = new Color(1f, 0.79f, 0.3f, 0f);
        if (button != null && button.targetGraphic != null) button.targetGraphic.color = Color.white;
    }

    public void OnPointerEnter(PointerEventData data) { hovered = true; }
    public void OnPointerExit(PointerEventData data) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) pressed = true; }
    public void OnPointerUp(PointerEventData data) { pressed = false; }
    public void OnSelect(BaseEventData data) { selected = true; }
    public void OnDeselect(BaseEventData data) { selected = false; pressed = false; }
}
