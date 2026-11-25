#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 自动生成 Assets/link.xml：把「热更程序集(Roguelike) 直接引用到的所有 AOT 程序集」整体保留。
/// 这样以后热更代码用到新的程序集，也会自动被保留，不会因为裁剪再出 MissingMethodException。
/// 通过 IPreprocessBuildWithReport 在每次 Build 前自动执行。
/// </summary>
public static class GenLinkXml
{
    // 兜底：常见且必须保留的（即使暂时没被引用也保留，避免边角情况）
    private static readonly string[] Always =
    {
        "mscorlib", "System", "System.Core",
        "UnityEngine.CoreModule", "UnityEngine.UIModule", "UnityEngine.IMGUIModule",
        "UnityEngine.TextRenderingModule", "UnityEngine.ImageConversionModule",
        "UnityEngine.UI", "Unity.TextMeshPro",
    };

    [MenuItem("Tools/生成 link.xml（自动保留热更引用的 AOT 程序集）")]
    public static void GenerateMenu() => Generate(true);

    /// <summary>生成 link.xml。refresh=true 时刷新资源数据库（手动菜单用；构建钩子里不用）。</summary>
    public static void Generate(bool refresh)
    {
        System.Reflection.Assembly asm;
        try { asm = typeof(Roguelike.RunDirector).Assembly; }
        catch { Debug.LogWarning("[LinkXml] 找不到 Roguelike 程序集，跳过生成"); return; }

        string selfName = asm.GetName().Name;
        var names = new SortedSet<string>(Always);

        foreach (var r in asm.GetReferencedAssemblies())
        {
            string n = r.Name;
            if (string.IsNullOrEmpty(n) || n == selfName) continue;
            if (n.StartsWith("UnityEditor")) continue;      // 编辑器程序集不进包
            names.Add(n);
        }

        var sb = new StringBuilder();
        sb.AppendLine("<linker>");
        sb.AppendLine("  <!-- 自动生成：保留热更程序集(Roguelike) 直接引用到的所有 AOT 程序集（preserve=all） -->");
        sb.AppendLine("  <!-- 以后用了新的程序集，Build 前会自动追加，无需手改 -->");
        foreach (var n in names)
            sb.AppendLine($"  <assembly fullname=\"{n}\" preserve=\"all\" ignoreIfMissing=\"1\" />");
        sb.AppendLine("</linker>");

        string path = "Assets/link.xml";
        try
        {
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            if (refresh) AssetDatabase.Refresh();
            Debug.Log($"[LinkXml] 已生成 {path}，保留 {names.Count} 个程序集。");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[LinkXml] 写入失败: " + e.Message);
        }
    }
}

/// <summary>每次 Build 客户端前自动重新生成 link.xml。</summary>
public class GenLinkXmlBuildHook : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;   // 尽量早
    public void OnPreprocessBuild(BuildReport report) => GenLinkXml.Generate(false);
}
#endif
