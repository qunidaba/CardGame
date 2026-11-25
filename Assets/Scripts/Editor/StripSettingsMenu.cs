#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 一键把各平台的 Managed Stripping Level 设为 Disabled(0)。
/// 该版本 Player Settings 下拉里可能没有 Disabled 选项，用代码强制设置。
/// 设置后需要重新 Build 才会生效。
/// </summary>
public static class StripSettingsMenu
{
    [MenuItem("Tools/关闭托管代码裁剪 (Managed Stripping = Disabled)")]
    public static void DisableManagedStripping()
    {
        int ok = 0;
        foreach (BuildTargetGroup g in Enum.GetValues(typeof(BuildTargetGroup)))
        {
            if (g == BuildTargetGroup.Unknown) continue;
            try
            {
                // 0 = Disabled（即使下拉里不显示，枚举值 0 也是 Disabled）
                PlayerSettings.SetManagedStrippingLevel(g, (ManagedStrippingLevel)0);
                ok++;
            }
            catch { /* 某些已废弃的平台组会抛异常，忽略 */ }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Strip] 已尝试把 {ok} 个平台组的 Managed Stripping Level 设为 Disabled(0)。请重新 Build 验证。");
    }

    [MenuItem("Tools/查看当前托管裁剪级别")]
    public static void LogCurrent()
    {
        foreach (BuildTargetGroup g in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.WebGL, BuildTargetGroup.Android, BuildTargetGroup.iOS })
        {
            try { Debug.Log($"[Strip] {g} = {PlayerSettings.GetManagedStrippingLevel(g)} ({(int)PlayerSettings.GetManagedStrippingLevel(g)})"); }
            catch { }
        }
    }
}
#endif
