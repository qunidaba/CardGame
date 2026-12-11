using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>连续点击 N 次的隐藏手势（手机打开作弊面板等）。</summary>
public class MultiTapTrigger : MonoBehaviour, IPointerClickHandler
{
    public int requiredTaps = 7;
    public float resetSeconds = 1.5f;
    public Action OnTriggered;

    private int taps;
    private float lastTime;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        float now = Time.unscaledTime;
        if (taps > 0 && now - lastTime > resetSeconds) taps = 0;
        taps++;
        lastTime = now;

        if (taps >= Mathf.Max(1, requiredTaps))
        {
            taps = 0;
            OnTriggered?.Invoke();
        }
    }
}
