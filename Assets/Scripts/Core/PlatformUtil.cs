using UnityEngine;

/// <summary>
/// 平台判断：真机用 Application.isMobilePlatform；编辑器里可用菜单「Tools/调试/切换 手机模式」强制模拟手机分支。
/// </summary>
public static class PlatformUtil
{
    public const string EditorMobileKey = "Debug.MobileMode";

    /// <summary>正式发布包关闭作弊/调试入口；编辑器与 Development Build 保留。</summary>
    public static bool AllowCheat
    {
        get
        {
#if UNITY_EDITOR
            return true;
#else
            return Debug.isDebugBuild;
#endif
        }
    }

    public static bool IsMobile
    {
        get
        {
            if (Application.isMobilePlatform) return true;
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(EditorMobileKey, false);
#else
            return false;
#endif
        }
    }
}
