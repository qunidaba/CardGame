#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 内置包工具：把最近一次 YooAsset 构建产物（Bundles/&lt;平台&gt;/GameRes/&lt;版本&gt;）
/// 拷贝到 StreamingAssets 下的内置目录（YooAsset 默认 &lt;StreamingAssets&gt;/&lt;YooFolderName&gt;/GameRes）。
/// 供 Offline 或 Host+内置 使用。
/// </summary>
public static class BuildinCopyMenu
{
    private const string PackageName = "GameRes";

    [MenuItem("Tools/内置包：把最新构建拷入 StreamingAssets(Builtin)")]
    public static void CopyLatest()
    {
        string projectRoot = Path.GetDirectoryName(Application.dataPath);
        string platform = EditorUserBuildSettings.activeBuildTarget.ToString();
        string srcRoot = Path.Combine(projectRoot, "Bundles", platform, PackageName);
        if (!Directory.Exists(srcRoot))
        {
            Debug.LogError("[内置包] 找不到构建输出目录：" + srcRoot + "（先在 YooAsset 里构建）");
            return;
        }

        string versionFile = PackageName + ".version";
        var dirs = Directory.GetDirectories(srcRoot)
            .Where(d => File.Exists(Path.Combine(d, versionFile)))
            .OrderByDescending(d => Directory.GetLastWriteTime(d))
            .ToList();
        if (dirs.Count == 0)
        {
            Debug.LogError("[内置包] 没找到含 " + versionFile + " 的版本目录：" + srcRoot);
            return;
        }

        string src = dirs[0];
        string yooFolder = YooAsset.YooAssetConfiguration.GetYooFolderName();
        string builtinPkg = Path.Combine(Application.dataPath, "StreamingAssets", yooFolder, PackageName);

        if (Directory.Exists(builtinPkg)) Directory.Delete(builtinPkg, true);
        Directory.CreateDirectory(builtinPkg);
        int copied = 0;
        foreach (var f in Directory.GetFiles(src))
        {
            string ext = Path.GetExtension(f).ToLowerInvariant();
            if (ext != ".bundle" && ext != ".version" && ext != ".hash" && ext != ".bytes") continue;
            File.Copy(f, Path.Combine(builtinPkg, Path.GetFileName(f)), true);
            copied++;
        }

        AssetDatabase.Refresh();
        Debug.Log($"[内置包] 已拷贝版本「{Path.GetFileName(src)}」共 {copied} 个文件 → {builtinPkg}");
    }
}
#endif
