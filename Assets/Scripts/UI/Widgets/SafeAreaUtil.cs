using UnityEngine;

/// <summary>
/// 安全区工具：把 Screen.safeArea 换算成 1920x1080 参考分辨率下的四边内缩。
/// 电脑端/编辑器返回 0，不影响原有布局；编辑器可用菜单「Tools/调试/切换 模拟刘海安全区」强制假刘海。
/// </summary>
public static class SafeAreaUtil
{
    private const float RefW = 1920f;
    private const float RefH = 1080f;

    public static bool Enabled => PlatformUtil.IsMobile;

#if UNITY_EDITOR
    private const string FakeNotchKey = "Debug.FakeNotch";
    private static bool UseFakeNotch => UnityEditor.EditorPrefs.GetBool(FakeNotchKey, false);
#endif

    public static float Left
    {
        get
        {
#if UNITY_EDITOR
            if (UseFakeNotch) return 90f;
#endif
            return Enabled ? Screen.safeArea.xMin / Mathf.Max(1f, Screen.width) * RefW : 0f;
        }
    }

    public static float Right
    {
        get
        {
#if UNITY_EDITOR
            if (UseFakeNotch) return 0f;
#endif
            return Enabled ? (Screen.width - Screen.safeArea.xMax) / Mathf.Max(1f, Screen.width) * RefW : 0f;
        }
    }

    public static float Top
    {
        get
        {
#if UNITY_EDITOR
            if (UseFakeNotch) return 0f;
#endif
            return Enabled ? (Screen.height - Screen.safeArea.yMax) / Mathf.Max(1f, Screen.height) * RefH : 0f;
        }
    }

    public static float Bottom
    {
        get
        {
#if UNITY_EDITOR
            if (UseFakeNotch) return 30f;
#endif
            return Enabled ? Screen.safeArea.yMin / Mathf.Max(1f, Screen.height) * RefH : 0f;
        }
    }
}
