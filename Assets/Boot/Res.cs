using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using YooAsset;
using Object = UnityEngine.Object;

/// <summary>
/// 资源门面：把原先的 Res.Load 统一走 YooAsset。
/// key 与旧的 Resources 路径一致（如 "Fonts/simhei SDF"、"Poker/A-S"），
/// 内部映射到 "Assets/GameRes/{key}"（采集器开了 Support Extensionless，不用写扩展名）。
/// </summary>
public static class Res
{
    public const string PackageName = "GameRes";
    public const string Root = "Assets/GameRes/";

    /// <summary>远端资源服务器地址（按平台分目录：电脑 /cdn/windows，安卓 /cdn/android，iOS /cdn/ios）。</summary>
    public static string[] RemoteHosts = BuildRemoteHosts();

    private static string[] BuildRemoteHosts()
    {
        const string Base = "https://mygame-res1.oss-cn-shanghai.aliyuncs.com";
#if UNITY_ANDROID && !UNITY_EDITOR
        return new[] { Base + "/cdn/android" };
#elif UNITY_IOS && !UNITY_EDITOR
        return new[] { Base + "/cdn/ios" };
#else
        return new[] { Base + "/cdn/windows" };
#endif
    }

    public enum PlayMode { EditorSimulate, Offline, Host }

    /// <summary>
    /// 运行模式：
    /// - 编辑器默认 EditorSimulate（直接读工程，不下载）；
    /// - 想测"资源热更"，把编辑器分支改成 Host（从 RemoteHosts 下载资源包）；
    /// - 真机默认 Host（也可改 Offline 做出"内置资源、不联网"的包）。
    /// </summary>
    public static PlayMode Mode =
#if UNITY_EDITOR
        PlayMode.EditorSimulate;
#else
        PlayMode.Host;
#endif

#if UNITY_EDITOR
    /// <summary>
    /// 删除模拟构建残留（偶发文件被映射/占用导致 Win32 1224 写失败）。被占用时忽略，交给重试/下次启动。
    /// </summary>
    private static void TryDeleteSimulateOutput()
    {
        try
        {
            string target = UnityEditor.EditorUserBuildSettings.activeBuildTarget.ToString();
            string dir = System.IO.Path.Combine("Bundles", target, PackageName, "Simulate");
            if (System.IO.Directory.Exists(dir))
                System.IO.Directory.Delete(dir, true);
        }
        catch { /* 忽略：文件被占用时删不掉，重试或重启 Unity 即可 */ }
    }
#endif

    // ===== 更新进度（供 UpdatePanel 读取）=====
    public static string Phase = "";                 // 当前阶段文字
    public static bool Downloading;                  // 是否正在下载资源
    public static bool HasUpdate;                    // 是否发现了需要下载的资源
    public static float DownloadProgress;            // 0..1
    public static int DownloadCurrent;               // 已下载文件数
    public static int DownloadTotal;                 // 需下载文件总数
    public static long DownloadCurrentBytes;         // 已下载字节
    public static long DownloadTotalBytes;            // 需下载总字节

    // ===== 可选更新 =====
    public static bool FirstRun;                      // 首次运行（本地没有已安装版本 → 强制下载）
    public static string InstalledVersion = "";       // 本地已安装版本
    public static string RemoteVersion = "";          // 远端最新版本
    public static string LoadedVersion = "";          // 本次实际加载的版本（跳过更新时 = 已安装版本）
    public static bool UpdateAccepted;                // 玩家是否同意更新

    /// <summary>最近一次初始化失败的原因（供 UI 提示；成功时为空）。</summary>
    public static string LastError = "";

    /// <summary>发现新版本时调用（由 UI 层提供）：显示"是否更新"并等玩家选择，把结果写进 UpdateAccepted。</summary>
    public static System.Func<string, IEnumerator> AskUpdate;

    private const string InstalledVersionKey = "GameRes.InstalledVersion";

    private static ResourcePackage _package;
    private static bool _ready;
    public static bool Ready => _ready;

    private static readonly Dictionary<string, AssetHandle> _handles = new Dictionary<string, AssetHandle>();
    private static readonly Dictionary<string, SubAssetsHandle> _subHandles = new Dictionary<string, SubAssetsHandle>();

    private static string Loc(string key) => Root + key;

    private static bool _initializing;

    /// <summary>初始化 YooAsset 并加载清单（在进入游戏逻辑前 await 完）。</summary>
    public static IEnumerator Init()
    {
        Debug.Log($"[Res] Init 请求 ready={_ready} initializing={_initializing} frame={Time.frameCount}");
        if (_ready) yield break;

        // 防止并发/重复初始化（例如场景重载时两个入口同时调用），否则阶段文字会来回跳
        if (_initializing)
        {
            while (_initializing && !_ready) yield return null;
            yield break;
        }

        _initializing = true;
        try { yield return InitInternal(); }
        finally
        {
            _initializing = false;
            Debug.Log($"[Res] Init 结束 ready={_ready} frame={Time.frameCount}");
        }
    }

    private static IEnumerator InitInternal()
    {
        if (_ready) yield break;

        LastError = "";
        _ready = false;

        // 包初始化（幂等）：若包已初始化（例如失败后重试），直接采用，不再重复初始化
        ResourcePackage existing = null;
        bool packageReady = YooAssets.IsInitialized
            && YooAssets.TryGetPackage(PackageName, out existing)
            && existing.InitializeStatus == EOperationStatus.Succeeded;
        if (packageReady)
        {
            _package = existing;
            Debug.Log("[Res] 包已初始化，直接进入更新阶段");
            yield return UpdatePhase();
            yield break;
        }

        _package = null;
        _handles.Clear();
        _subHandles.Clear();

        Phase = "初始化资源系统";
        Downloading = false;
        HasUpdate = false;
        DownloadProgress = 0f;
        DownloadCurrent = 0;
        DownloadTotal = 0;
        DownloadCurrentBytes = 0;
        DownloadTotalBytes = 0;

        if (!YooAssets.IsInitialized)
            YooAssets.Initialize();

        if (!YooAssets.TryGetPackage(PackageName, out _package))
            _package = YooAssets.CreatePackage(PackageName);

        InitializePackageOperation initOp = null;
        switch (Mode)
        {
            case PlayMode.EditorSimulate:
#if UNITY_EDITOR
                // 编辑器模拟：直接读工程里的 Assets/GameRes，不用构建资源包。
                // 偶发写 GameRes_Simulate.bytes 时文件被占用（Win32 1224），这里重试几次并清理残留。
                {
                    System.Exception lastEx = null;
                    for (int attempt = 0; attempt < 3 && initOp == null; attempt++)
                    {
                        bool failed = false;
                        try
                        {
                            var buildResult = EditorSimulateBuildInvoker.Build(PackageName, (int)EBundleType.VirtualAssetBundle);
                            var simOpt = new EditorSimulateModeOptions();
                            simOpt.EditorFileSystemParameters = FileSystemParameters.CreateDefaultEditorFileSystemParameters(buildResult.PackageRootDirectory);
                            initOp = _package.InitializePackageAsync(simOpt);
                            lastEx = null;
                        }
                        catch (System.Exception ex)
                        {
                            lastEx = ex;
                            failed = true;
                            Debug.LogWarning($"[Res] 编辑器模拟资源构建失败（第 {attempt + 1}/3 次，文件被占用？），清理后重试…\n{ex.Message}");
                            TryDeleteSimulateOutput();
                        }

                        if (failed) yield return null;   // 等一帧再重试（yield 不能写在 catch 里）
                    }

                    if (initOp == null)
                    {
                        LastError = "编辑器模拟资源构建失败（Win32 1224：文件被占用）。请重试；若仍失败，关闭 Unity 后删除 "
                                  + "Bundles/<平台>/GameRes/Simulate 目录再打开工程。";
                        Debug.LogError("[Res] " + LastError + (lastEx != null ? "\n" + lastEx : ""));
                        yield break;
                    }
                }
#endif
                break;

            case PlayMode.Offline:
                // 离线：只读打进包体里的资源包，不联网
                {
                    var offlineOpt = new OfflinePlayModeOptions();
                    offlineOpt.BuiltinFileSystemParameters = FileSystemParameters.CreateDefaultBuiltinFileSystemParameters();
                    initOp = _package.InitializePackageAsync(offlineOpt);
                }
                break;

            case PlayMode.Host:
                // 联机：沙盒缓存 + 远端下载（支持资源热更）
                // 注：不使用"内置包"（Builtin），首次运行全部从服务器下载——
                //     这样不用构建内置包，StreamingAssets 也不会被资源包撑大。
                {
                    var remote = new RemoteService(RemoteHosts);
                    var hostOpt = new HostPlayModeOptions();
                    // 随包内置资源：离线也能启动；在线时可在此基础上热更
                    hostOpt.BuiltinFileSystemParameters = FileSystemParameters.CreateDefaultBuiltinFileSystemParameters();
                    hostOpt.CacheFileSystemParameters = FileSystemParameters.CreateDefaultSandboxFileSystemParameters(remote);
                    hostOpt.CacheFileSystemParameters.AddParameter(EFileSystemParameter.DownloadMaxConcurrency, 10);
                    hostOpt.CacheFileSystemParameters.AddParameter(EFileSystemParameter.DownloadMaxRequestPerFrame, 5);
                    hostOpt.CacheFileSystemParameters.AddParameter(EFileSystemParameter.DownloadWatchdogTimeout, 10);
                    initOp = _package.InitializePackageAsync(hostOpt);
                }
                break;
        }

        if (initOp == null)
        {
            LastError = $"当前模式 {Mode} 无法初始化（编辑器模拟模式仅编辑器可用）";
            Debug.LogError("[Res] " + LastError);
            yield break;
        }

        yield return initOp;
        if (initOp.Status != EOperationStatus.Succeeded)
        {
            LastError = $"YooAsset 初始化失败：{initOp.Error}";
            Debug.LogError("[Res] " + LastError);
            yield break;
        }

        yield return UpdatePhase();
    }

    private static string BuiltinPackageDir()
        => Path.Combine(Application.streamingAssetsPath, YooAssetConfiguration.GetYooFolderName(), PackageName);

    /// <summary>沙盒根目录：电脑 = dataPath（与 YooAsset 默认一致），手机 = persistentDataPath（可写）。</summary>
    private static string CacheRootDir()
        => Application.isMobilePlatform ? Application.persistentDataPath : Application.dataPath;

    private static string SandboxManifestDir()
        => Path.Combine(CacheRootDir(), YooAssetConfiguration.GetYooFolderName(), PackageName, "ManifestFiles");

    /// <summary>读取内置包版本号（没有内置包返回 null）。手机端 StreamingAssets 需走 UnityWebRequest。</summary>
    private static IEnumerator ReadBuiltinVersionAsync(Action<string> done)
    {
        string verFile = Path.Combine(BuiltinPackageDir(), YooAssetConfiguration.GetPackageVersionFileName(PackageName));
        string text = null;
        yield return ReadStreamingText(verFile, v => text = v);
        done(string.IsNullOrEmpty(text) ? null : text.Trim());
    }

    /// <summary>把内置的清单/哈希写入沙盒（供 LoadPackageManifest 读取该版本）。</summary>
    private static IEnumerator SeedBuiltinManifestAsync(string ver)
    {
        if (string.IsNullOrEmpty(ver)) yield break;

        string pkg = BuiltinPackageDir();
        string dest = SandboxManifestDir();
        try { Directory.CreateDirectory(dest); }
        catch (Exception e) { Debug.LogWarning("[Res] 创建沙盒目录失败：" + e.Message); yield break; }

        string hashName = YooAssetConfiguration.GetPackageHashFileName(PackageName, ver);
        string manifestName = YooAssetConfiguration.GetManifestBinaryFileName(PackageName, ver);

        byte[] hashBytes = null, manifestBytes = null;
        yield return ReadStreamingBytes(Path.Combine(pkg, hashName), b => hashBytes = b);
        yield return ReadStreamingBytes(Path.Combine(pkg, manifestName), b => manifestBytes = b);

        try
        {
            if (hashBytes != null) File.WriteAllBytes(Path.Combine(dest, hashName), hashBytes);
            if (manifestBytes != null) File.WriteAllBytes(Path.Combine(dest, manifestName), manifestBytes);
        }
        catch (Exception e) { Debug.LogWarning("[Res] 写入内置清单失败：" + e.Message); }
    }

    // 手机端 StreamingAssets 在 APK 内，必须用 UnityWebRequest；电脑/编辑器仍走 File。
    private static IEnumerator ReadStreamingBytes(string path, Action<byte[]> done)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var req = UnityWebRequest.Get(path))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) done(req.downloadHandler.data);
            else { Debug.LogWarning($"[Res] 读取内置文件失败：{path}（{req.error}）"); done(null); }
        }
#else
        byte[] bytes = null;
        try { if (File.Exists(path)) bytes = File.ReadAllBytes(path); }
        catch (Exception e) { Debug.LogWarning($"[Res] 读取内置文件失败：{path}（{e.Message}）"); }
        done(bytes);
        yield break;
#endif
    }

    private static IEnumerator ReadStreamingText(string path, Action<string> done)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var req = UnityWebRequest.Get(path))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) done(req.downloadHandler.text);
            else { Debug.LogWarning($"[Res] 读取内置文本失败：{path}（{req.error}）"); done(null); }
        }
#else
        string text = null;
        try { if (File.Exists(path)) text = File.ReadAllText(path); }
        catch (Exception e) { Debug.LogWarning($"[Res] 读取内置文本失败：{path}（{e.Message}）"); }
        done(text);
        yield break;
#endif
    }

    /// <summary>版本比较：remote 是否比 local 新（local 为空视为需要更新）。</summary>
    private static bool IsVersionNewer(string remote, string local)
    {
        remote = remote?.Trim();
        local = local?.Trim();
        if (string.IsNullOrEmpty(local)) return true;
        if (string.IsNullOrEmpty(remote)) return false;
        if (System.Version.TryParse(remote, out var rv) && System.Version.TryParse(local, out var lv))
            return rv > lv;
        return string.CompareOrdinal(remote, local) > 0;
    }

    /// <summary>版本 → 清单 → 下载 → 清理（可重复调用：初始化失败后重试会走这里）。</summary>
    private static IEnumerator UpdatePhase()
    {
        Debug.Log($"[Res] UpdatePhase 开始 frame={Time.frameCount}");
        Phase = "检查资源版本";
        HasUpdate = false;
        Downloading = false;

        InstalledVersion = PlayerPrefs.GetString(InstalledVersionKey, "");
        FirstRun = string.IsNullOrEmpty(InstalledVersion);

        bool skipDownload = false;   // 不下载：网络不可用回退旧版 / 玩家选择跳过

        var versionOp = _package.RequestPackageVersionAsync();
        yield return versionOp;

        if (versionOp.Status != EOperationStatus.Succeeded)
        {
            // 首次运行：请求不到远端版本时，尝试用内置资源离线启动
            if (FirstRun)
            {
                string builtinVer = null;
                yield return ReadBuiltinVersionAsync(v => builtinVer = v);
                if (!string.IsNullOrEmpty(builtinVer)) yield return SeedBuiltinManifestAsync(builtinVer);
                if (!string.IsNullOrEmpty(builtinVer))
                {
                    RemoteVersion = builtinVer;
                    LoadedVersion = builtinVer;
                    skipDownload = true;
                    Debug.LogWarning($"[Res] 请求版本失败，改用内置资源版本 {builtinVer} 离线启动：{versionOp.Error}");
                }
                else
                {
                    LastError = $"请求资源版本失败：{versionOp.Error}";
                    Debug.LogError("[Res] " + LastError);
                    yield break;
                }
            }
            else
            {
                // 已经装过资源 → 网络不好就用已安装的旧版本直接进游戏
                skipDownload = true;
                RemoteVersion = InstalledVersion;
                LoadedVersion = InstalledVersion;
                Debug.LogWarning($"[Res] 网络异常，改用已安装版本 {InstalledVersion} 继续：{versionOp.Error}");
            }
        }
        else
        {
            RemoteVersion = versionOp.PackageVersion;

            // 内置版本也作为本地基线：取「已安装 / 内置」中较新的那个
            string builtinVer = null;
            yield return ReadBuiltinVersionAsync(v => builtinVer = v);
            bool useBuiltinAsLocal = !string.IsNullOrEmpty(builtinVer) &&
                (string.IsNullOrEmpty(InstalledVersion) || IsVersionNewer(builtinVer, InstalledVersion));
            if (useBuiltinAsLocal) yield return SeedBuiltinManifestAsync(builtinVer);
            string localVersion = useBuiltinAsLocal ? builtinVer : InstalledVersion;

            bool remoteNewer = IsVersionNewer(RemoteVersion, localVersion);

            if (!string.IsNullOrEmpty(localVersion) && !remoteNewer)
            {
                // 远端不比本地新：直接用本地（内置/已装），不提示、不降级
                LoadedVersion = localVersion;
                skipDownload = true;
                Debug.Log($"[Res] 远端版本 {RemoteVersion} 不高于本地 {localVersion}，直接用本地，不更新");
            }
            else
            {
                // 远端更新（或本地没有版本）：采用远端；非首次且已有已装版本时询问玩家
                bool ask = !FirstRun && !string.IsNullOrEmpty(InstalledVersion);
                bool accepted = true;
                if (ask)
                {
                    UpdateAccepted = false;
                    if (AskUpdate != null)
                    {
                        yield return AskUpdate(RemoteVersion);
                        accepted = UpdateAccepted;
                    }
                    Debug.Log($"[Res] 发现新版本 {RemoteVersion}（当前 {InstalledVersion}）：玩家{(accepted ? "选择更新" : "跳过")}");
                }
                LoadedVersion = accepted ? RemoteVersion : localVersion;
                skipDownload = !accepted;
            }
        }

        Phase = "更新资源清单";
        var manifestOp = _package.LoadPackageManifestAsync(new LoadPackageManifestOptions(LoadedVersion, 60));
        yield return manifestOp;
        if (manifestOp.Status != EOperationStatus.Succeeded)
        {
            LastError = $"加载资源清单失败：{manifestOp.Error}";
            Debug.LogError("[Res] " + LastError);
            yield break;
        }

        // 下载资源包：首次强制；已最新为 0；玩家同意则下差异；跳过/离线则不下
        if (!skipDownload)
        {
            Phase = "检查资源更新";
            var downloader = _package.CreateResourceDownloader(new ResourceDownloaderOptions(10, 3));
            if (downloader != null && downloader.TotalDownloadCount > 0)
            {
                HasUpdate = true;
                Downloading = true;
                Phase = "正在下载资源";
                DownloadTotal = downloader.TotalDownloadCount;
                DownloadTotalBytes = downloader.TotalDownloadBytes;
                DownloadCurrent = 0;
                DownloadCurrentBytes = 0;
                DownloadProgress = 0f;
                downloader.DownloadProgressChanged += (d) =>
                {
                    DownloadProgress = d.Progress;
                    DownloadCurrent = d.CurrentDownloadCount;
                    DownloadCurrentBytes = d.CurrentDownloadBytes;
                };

                Debug.Log($"[Res] 需要下载 {DownloadTotal} 个资源包（{DownloadTotalBytes / 1024} KB），开始下载…");
                downloader.StartDownload();
                yield return downloader;
                Downloading = false;

                if (downloader.Status != EOperationStatus.Succeeded)
                {
                    // 下载中途断网：已装过资源就回退旧版继续进游戏
                    if (!FirstRun)
                    {
                        Debug.LogWarning($"[Res] 下载失败，回退到已安装版本 {InstalledVersion}：{downloader.Error}");
                        HasUpdate = false;
                        LoadedVersion = InstalledVersion;
                        RemoteVersion = InstalledVersion;

                        var fallbackOp = _package.LoadPackageManifestAsync(new LoadPackageManifestOptions(LoadedVersion, 60));
                        yield return fallbackOp;
                        if (fallbackOp.Status != EOperationStatus.Succeeded)
                        {
                            LastError = $"资源下载失败且无法回退：{downloader.Error}";
                            Debug.LogError("[Res] " + LastError);
                            yield break;
                        }
                    }
                    else
                    {
                        LastError = $"资源下载失败：{downloader.Error}";
                        Debug.LogError("[Res] " + LastError);
                        yield break;
                    }
                }
                else
                {
                    Debug.Log("[Res] 资源下载完成");
                }
            }
        }

        // 记录已安装版本（回退时 LoadedVersion == InstalledVersion，写入无变化）
        PlayerPrefs.SetString(InstalledVersionKey, LoadedVersion);
        PlayerPrefs.Save();

        // 清理不再使用的缓存包（被删除的资源 / 旧版本残留），回收客户端空间
        if (Mode != PlayMode.EditorSimulate)
        {
            Phase = "清理旧资源";
            var clearOp = _package.ClearCacheAsync(new ClearCacheOptions(ClearCacheMethods.ClearUnusedBundleFiles));
            yield return clearOp;
            if (clearOp.Status != EOperationStatus.Succeeded)
                Debug.LogWarning($"[Res] 清理未使用缓存失败（忽略，不影响启动）：{clearOp.Error}");
            else
                Debug.Log("[Res] 已清理不再使用的缓存包");
        }

        _ready = true;
        Debug.Log($"[Res] YooAsset 就绪（版本 {LoadedVersion}{(skipDownload ? "，未更新/离线" : "")}）");
    }

    /// <summary>同步加载单个资源（等价于原来的 Res.Load&lt;T&gt;）。</summary>
    public static T Load<T>(string key) where T : Object
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (!_ready || _package == null)
        {
            Debug.LogWarning($"[Res] 尚未就绪，无法加载 '{key}'");
            return null;
        }

        // 资源包可能已被销毁/未初始化（如编辑器退出 Play 后），此时 IsLocationValid 会抛异常
        if (_package.InitializeStatus != EOperationStatus.Succeeded)
            return null;

        // 地址不存在（如未提供的可选图标）：静默返回，避免 YooAsset 对无效地址报错
        if (!_package.IsLocationValid(Loc(key)))
            return null;

        if (_handles.TryGetValue(key, out var cached) && cached != null)
            return cached.AssetObject as T;

        var handle = _package.LoadAssetSync<T>(Loc(key));
        if (handle.Status != EOperationStatus.Succeeded)
        {
            Debug.LogWarning($"[Res] 加载失败 '{key}'：{handle.Error}");
            return null;
        }

        _handles[key] = handle;
        return handle.AssetObject as T;
    }

    /// <summary>同步加载一个资源上的全部子资源（等价于原来的 Res.LoadAll&lt;T&gt;，用于切片/多帧）。</summary>
    public static T[] LoadAll<T>(string key) where T : Object
    {
        if (string.IsNullOrEmpty(key)) return System.Array.Empty<T>();
        if (!_ready || _package == null) return System.Array.Empty<T>();
        if (_package.InitializeStatus != EOperationStatus.Succeeded) return System.Array.Empty<T>();
        if (!_package.IsLocationValid(Loc(key))) return System.Array.Empty<T>();

        if (_subHandles.TryGetValue(key, out var cached) && cached != null)
            return Collect<T>(cached.SubAssetObjects);

        var handle = _package.LoadSubAssetsSync<T>(Loc(key));
        if (handle.Status == EOperationStatus.Succeeded)
        {
            _subHandles[key] = handle;
            var arr = Collect<T>(handle.SubAssetObjects);
            if (arr.Length > 0) return arr;
        }

        // 回退：把该路径当单资源处理
        var one = Load<T>(key);
        return one != null ? new[] { one } : System.Array.Empty<T>();
    }

    /// <summary>从 YooAsset 加载场景（key 相对 GameRes，如 "Scenes/Scene"）。热更脚本挂的场景必须走 AB 加载。</summary>
    public static SceneHandle LoadSceneAsync(string key)
    {
        return _package.LoadSceneAsync(Loc(key), LoadSceneMode.Single);
    }

    private static T[] Collect<T>(IReadOnlyList<Object> objs) where T : Object
    {
        var list = new List<T>();
        if (objs != null)
            foreach (var o in objs)
                if (o is T t) list.Add(t);
        return list.ToArray();
    }
}
