using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>
/// 单个药水槽：显示药水名/图标，点击使用，悬停显示说明（显示在上方）。
/// </summary>
public class PotionSlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public Image iconImage;
    public TextMeshProUGUI nameText;
    public System.Action OnClick;
    public float tooltipDelay = 0.3f;
    public float mobileLongPressSeconds = 0.45f;

    private PotionData potion;
    private float hoverTimer;
    private bool hovering;
    private bool pressing;
    private float pressTime;
    private bool longPress;

    private void Start()
    {
        if (Application.isMobilePlatform) tooltipDelay = 0f;
        InventorySlotFrame.Apply(transform, "Battle/PotionSlotFrame");
    }

    public bool IsEmpty => potion == null;
    public PotionData Potion => potion;

    public void SetPotion(PotionData p)
    {
        potion = p;
        var sprite = p != null && !string.IsNullOrEmpty(p.icon)
            ? Res.Load<Sprite>(p.icon) : null;

        if (nameText != null)
        {
            nameText.text = p != null ? p.name : "";
            nameText.enabled = p != null && (sprite == null || iconImage == null);
        }
        if (iconImage != null)
        {
            // 只显示图标本身；无图标时隐藏（保留背景框，不用色块盖住框）
            iconImage.sprite = sprite;
            iconImage.enabled = sprite != null;
            iconImage.preserveAspect = true;
            iconImage.color = Color.white;
        }
    }

    public void Clear() => SetPotion(null);

    public void OnPointerClick(PointerEventData eventData)
    {
        // 长按看提示后松开：不触发使用/丢弃，避免误触
        if (longPress)
        {
            longPress = false;
            return;
        }
        if (potion != null)
            OnClick?.Invoke();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        pressing = true;
        pressTime = 0f;
        longPress = false;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (longPress) eventData.eligibleForClick = false;
        pressing = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovering = true;
        hoverTimer = 0f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        pressing = false;
        TooltipManager.Instance?.Hide();
    }

    private void Update()
    {
        if (pressing && potion != null && Application.isMobilePlatform)
        {
            pressTime += Time.unscaledDeltaTime;
            if (pressTime >= mobileLongPressSeconds) longPress = true;
        }

        if (!hovering || potion == null) return;

        hoverTimer += Time.unscaledDeltaTime;
        if (hoverTimer >= tooltipDelay)
        {
            TooltipManager.Instance?.Show(potion.name, potion.description, GetComponent<RectTransform>(), true);
        }
    }
}
