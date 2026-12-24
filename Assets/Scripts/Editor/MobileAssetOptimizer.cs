#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>发布前资源优化：Android ASTC 贴图压缩 + 字体图集缩小。</summary>
public static class MobileAssetOptimizer
{
    private const string AndroidTarget = "Android";

    [MenuItem("Tools/发布/1. 优化 Android 贴图（ASTC + MaxSize）")]
    public static void OptimizeAndroidTextures()
    {
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/GameRes" });
        var changed = new List<string>();

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/GameRes/")) continue;
                if (path.Contains("/Fonts/")) continue;   // 字体图集单独处理

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                var setting = importer.GetPlatformTextureSettings(AndroidTarget);
                setting.name = AndroidTarget;
                setting.overridden = true;
                setting.maxTextureSize = GetMaxSize(path);
                setting.format = TextureImporterFormat.ASTC_6x6;
                setting.textureCompression = TextureImporterCompression.Compressed;
                setting.compressionQuality = 50;
                importer.SetPlatformTextureSettings(setting);
                importer.mipmapEnabled = false;
                importer.isReadable = false;

                changed.Add(path);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        foreach (var path in changed)
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[发布优化] 已处理 {changed.Count} 张贴图（Android ASTC 6x6）");
    }

    private static int GetMaxSize(string path)
    {
        if (path.Contains("/Enemies/") || path.Contains("/Enemies_/")) return 2048;
        if (path.Contains("/BackGrounds/")) return 2048;
        if (path.Contains("/Poker/")) return 512;
        if (path.Contains("/RelicIcon/") || path.Contains("/PotionIcon/") || path.Contains("/BuffIcon/")) return 256;
        if (path.Contains("/Effect/")) return 512;
        if (path.Contains("/Battle/") || path.Contains("/UI/")) return 1024;
        return 1024;
    }


}
#endif
