using UnityEngine;
using Roguelike;

/// <summary>
/// 游戏设置：背景音乐音量 / 音效音量 / 全屏 / 分辨率。用 SavesStore/PlayerPrefs 持久化，启动时 Load+Apply。
/// </summary>
public static class GameSettings
{
    private const string KeyLegacyVolume = "settings.volume";
    private const string KeyBgmVolume = "settings.bgmVolume";
    private const string KeySfxVolume = "settings.sfxVolume";
    private const string KeyFullscreen = "settings.fullscreen";
    private const string KeyResolution = "settings.resolution";

    /// <summary>可选分辨率（按从小到大）</summary>
    public static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1440),
    };

    public static float BgmVolume { get; private set; } = 1f;
    public static float SfxVolume { get; private set; } = 1f;
    public static bool Fullscreen { get; private set; } = true;
    public static int ResolutionIndex { get; private set; } = 2; // 默认 1920x1080

    private static bool loaded;

    public static void Load()
    {
        // 优先读 Saves/userdata.json；没有则从旧 PlayerPrefs 迁移（首次写入文件）。
        // 旧版只有主音量：首次升级时背景音乐/音效都沿用旧音量。
        float legacy = Mathf.Clamp01(SavesStore.Has(KeyLegacyVolume)
            ? SavesStore.GetFloat(KeyLegacyVolume, 1f)
            : PlayerPrefs.GetFloat(KeyLegacyVolume, 1f));
        BgmVolume = Mathf.Clamp01(SavesStore.Has(KeyBgmVolume) ? SavesStore.GetFloat(KeyBgmVolume, legacy) : legacy);
        SfxVolume = Mathf.Clamp01(SavesStore.Has(KeySfxVolume) ? SavesStore.GetFloat(KeySfxVolume, legacy) : legacy);
        Fullscreen = (SavesStore.Has(KeyFullscreen)
            ? SavesStore.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0)
            : PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0)) != 0;
        ResolutionIndex = Mathf.Clamp(SavesStore.Has(KeyResolution)
            ? SavesStore.GetInt(KeyResolution, DefaultIndex())
            : PlayerPrefs.GetInt(KeyResolution, DefaultIndex()), 0, Resolutions.Length - 1);
        loaded = true;
        Save();
    }

    /// <summary>把当前设置应用到运行时（音量 / 分辨率 / 全屏）</summary>
    public static void Apply()
    {
        // 主音量恒为 1，背景音乐与音效各自用独立系数控制
        AudioListener.volume = 1f;
        AudioManager.Instance?.ApplyVolumes();

        // 手机固定跟随系统分辨率/全屏；编辑器里不要改分辨率，否则会覆盖 Device Simulator / Game 视图的尺寸
        if (Application.isMobilePlatform || Application.isEditor) return;

        var r = Resolutions[ResolutionIndex];
        Screen.SetResolution(r.x, r.y, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    private static void Save()
    {
        SavesStore.SetFloat(KeyBgmVolume, BgmVolume);
        SavesStore.SetFloat(KeySfxVolume, SfxVolume);
        SavesStore.SetInt(KeyFullscreen, Fullscreen ? 1 : 0);
        SavesStore.SetInt(KeyResolution, ResolutionIndex);
        SavesStore.Save();
    }

    // ===== 修改（立即应用 + 保存）=====

    public static void SetBgmVolume(float v)
    {
        BgmVolume = Mathf.Clamp01(v);
        Apply();
        Save();
    }

    public static void SetSfxVolume(float v)
    {
        SfxVolume = Mathf.Clamp01(v);
        Apply();
        Save();
    }

    public static void SetFullscreen(bool fullscreen)
    {
        Fullscreen = fullscreen;
        Apply();
        Save();
    }

    public static void SetResolutionIndex(int index)
    {
        ResolutionIndex = Mathf.Clamp(index, 0, Resolutions.Length - 1);
        Apply();
        Save();
    }

    public static void CycleResolution(int delta)
    {
        int count = Resolutions.Length;
        ResolutionIndex = ((ResolutionIndex + delta) % count + count) % count;
        Apply();
        Save();
    }

    public static void ResetToDefault()
    {
        BgmVolume = 1f;
        SfxVolume = 1f;
        Fullscreen = true;
        ResolutionIndex = 2;
        Apply();
        Save();
    }

    public static string ResolutionLabel()
    {
        var r = Resolutions[ResolutionIndex];
        return $"{r.x} × {r.y}";
    }

    /// <summary>默认分辨率：不超过当前屏幕的最大预设</summary>
    private static int DefaultIndex()
    {
        int w = Screen.currentResolution.width;
        int h = Screen.currentResolution.height;
        for (int i = Resolutions.Length - 1; i >= 0; i--)
            if (Resolutions[i].x <= w && Resolutions[i].y <= h) return i;
        return 0;
    }
}
