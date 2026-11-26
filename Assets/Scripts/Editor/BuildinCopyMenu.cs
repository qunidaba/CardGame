#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 内置包检查工具（只读，不做任何拷贝/删除）。
/// 说明：YooAsset 构建时（BundledFileRoot = StreamingAssets 根）会**自动**把完整的
/// 内置包写入 &lt;StreamingAssets&gt;/&lt;YooFolderName&gt;/GameRes（含 BuiltinCatalog.bytes），
/// 所以不需要手动拷贝；手动拷贝反而可能造成缺文件。
/// </summary>
public static class BuildinCopyMenu
{
    private const string PackageName = "GameRes";
    private const string YooFolder = "yoo";   // 与 YooAsset 默认 YooFolderName 一致

    [MenuItem("Tools/检查内置包（StreamingAssets）")]
    public static void Verify()
    {
        string pkg = Path.Combine(Application.dataPath, "StreamingAssets", YooFolder, PackageName);
        if (!Directory.Exists(pkg))
        {
            Debug.LogError("[内置包] 不存在：" + pkg + "\n请在 YooAsset Bundle Builder 里 Build 一次（会自动写入内置包）。");
            return;
        }

        string catalog = Path.Combine(pkg, "BuiltinCatalog.bytes");
        string version = Path.Combine(pkg, PackageName + ".version");
        bool ok = File.Exists(catalog) && File.Exists(version);

        if (ok)
            Debug.Log($"[内置包] OK：{pkg}\n（含 BuiltinCatalog.bytes / {PackageName}.version）");
        else
            Debug.LogError($"[内置包] 关键文件缺失（BuiltinCatalog.bytes / {PackageName}.version）：{pkg}\n请在 YooAsset 里重新 Build 一次。");
    }
}
#endif
