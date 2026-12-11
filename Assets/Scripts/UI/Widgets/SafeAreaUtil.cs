using UnityEngine;

/// <summary>
/// 安全区工具：把 Screen.safeArea 换算成 1920x1080 参考分辨率下的四边内缩。
/// 电脑端/编辑器返回 0，不影响原有布局。
/// </summary>
public static class SafeAreaUtil
{
    private const float RefW = 1920f;
    private const float RefH = 1080f;

    public static bool Enabled => Application.isMobilePlatform;

    public static float Left => Enabled ? Screen.safeArea.xMin / Mathf.Max(1f, Screen.width) * RefW : 0f;
    public static float Right => Enabled ? (Screen.width - Screen.safeArea.xMax) / Mathf.Max(1f, Screen.width) * RefW : 0f;
    public static float Top => Enabled ? (Screen.height - Screen.safeArea.yMax) / Mathf.Max(1f, Screen.height) * RefH : 0f;
    public static float Bottom => Enabled ? Screen.safeArea.yMin / Mathf.Max(1f, Screen.height) * RefH : 0f;
}
