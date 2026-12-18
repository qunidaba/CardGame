#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>编辑器里测试手机版用的调试开关。</summary>
public static class MobileTestMenu
{
    private const string MobileKey = "Debug.MobileMode";
    private const string NotchKey = "Debug.FakeNotch";

    [MenuItem("Tools/调试/切换 手机模式（UI/触控）")]
    public static void ToggleMobile()
    {
        bool v = !EditorPrefs.GetBool(MobileKey, false);
        EditorPrefs.SetBool(MobileKey, v);
        Debug.Log($"[MobileTest] 手机模拟模式：{(v ? "开" : "关")}（重新进入 Play 生效）");
    }

    [MenuItem("Tools/调试/切换 模拟刘海安全区")]
    public static void ToggleNotch()
    {
        bool v = !EditorPrefs.GetBool(NotchKey, false);
        EditorPrefs.SetBool(NotchKey, v);
        Debug.Log($"[MobileTest] 模拟刘海：{(v ? "开（左 90 / 下 30）" : "关")}");
    }
}
#endif
