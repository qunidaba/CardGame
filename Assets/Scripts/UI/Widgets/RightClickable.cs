using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 右键回调；手机端用长按替代右键（长按触发后抑制本次点击）。
/// </summary>
public class RightClickable : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public Action OnRightClick;
    public float mobileLongPressSeconds = 0.5f;

    private bool pressing;
    private float pressTime;
    private bool longPressFired;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        pressing = true;
        pressTime = 0f;
        longPressFired = false;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (longPressFired)
            eventData.eligibleForClick = false;   // 长按触发后，不再触发条目自身的点击
        pressing = false;
    }

    public void OnPointerExit(PointerEventData eventData) => pressing = false;

    private void Update()
    {
        if (!pressing || longPressFired || !Application.isMobilePlatform) return;
        pressTime += Time.unscaledDeltaTime;
        if (pressTime >= mobileLongPressSeconds)
        {
            longPressFired = true;
            OnRightClick?.Invoke();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
            OnRightClick?.Invoke();
    }
}
