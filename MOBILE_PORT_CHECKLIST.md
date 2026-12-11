# 手机版移植改动清单（保留电脑版）

> 目标：在不破坏电脑版出包的前提下，增加 Android（优先）/ iOS（后置）支持。
> 原则：**能用平台判断就不要分叉工程**；默认分支保持电脑版行为不变，手机路径用 `Application.isMobilePlatform` 或 `#if UNITY_ANDROID || UNITY_IOS` 隔离。
> 当前分支建议：`desktop-baseline` 打标签，手机开发在 `feature/mobile` 分支。

---

## 完成状态核对（2026-12-11）

- ✅ P0：存档路径、YooAsset 沙盒/内置包读取、热更 dll 读取、横屏、包名/IL2CPP/ARM64/INTERNET 已完成（真机已能启动）。
- ⚠️ 部分：MinSdk 仍是 22；手牌拖选改为手机“移动才拖选 / 按住看提示”，需真机验证；Windows 尚未按 `/cdn/windows` 上传；热更升级未完整回归。
- ✅ 触屏/布局：右键长按替代、提示按住即显、药水/遗物对齐与间距、事件栏置顶不遮挡、设置隐藏桌面项、作弊手机默认关闭（设置标题连点 7 次打开）。
- ⚠️ 部分：安全区只覆盖 BattlePanel 顶部/底部 HUD（其它面板待）。\n- ❌ 未做：字体图集/贴图压缩、完整安全区（其它面板）、iOS。
- 注：以下勾选只代表“代码/配置已改”，真机验收见第 7 节。

---

- ✅ 最新：药水/遗物栏用实际 RectTransform 对齐、间距加大；事件卡整体下移；牌堆/弃牌堆查看器改为纯点击（移除长按）；手牌按下即选、滑动切牌并显示该牌详情；药水长按不误触；设置标题连点 7 次开作弊（并先关暂停恢复 timeScale）。

## 0. 当前工程事实（核对用）

- Unity **2021.3.56f1**，Built-in 渲染管线（无 SRP），UGUI + TextMeshPro，旧 Input（`activeInputHandler: 0`），Standalone 用 IL2CPP。
- 热更/资源：YooAsset 3.0.6 + HybridCLR 8.15.0；`Assets/link.xml` 整程序集保留；`GenLinkXml` 构建前自动生成。
- 关键平台设置（`ProjectSettings/ProjectSettings.asset`）：
  - `defaultScreenOrientation: 4`（AutoRotation），横竖屏全部允许 → **需锁横屏**。
  - `AndroidTargetArchitectures: 1` → **仅 ARMv7，需要 ARM64**。
  - `scriptingBackend` 只配了 `Standalone: 1`（IL2CPP），Android 未显式配置。
  - `applicationIdentifier` 为空；`companyName: DefaultCompany`；`productName: My project` → 上架前必须改。
  - `activeInputHandler: 0`（旧 Input）；`apiCompatibilityLevel: 3`；Gamma 色彩空间。
- 工作区当前干净；`.gitignore` 已忽略 `/Bundles/`、`/Saves/`、`Assets/StreamingAssets/yoo/`、`*.dll.bytes`、`hotfix_stamp.txt`。

---

## 1. P0 · 必须修，否则手机上跑不通

### 1.1 存档目录不可写
- [x] `Assets/Scripts/Run/RunSaveSystem.cs:67`：`SaveDir` 用 `Path.GetDirectoryName(Application.dataPath)`（Android 上在 APK 内只读）。
  - 改法：手机用 `Application.persistentDataPath`，电脑保持 exe 旁：
    ```csharp
    string root = Application.isMobilePlatform
        ? Application.persistentDataPath
        : Path.GetDirectoryName(Application.dataPath);
    return Path.Combine(root, "Saves");
    ```
- [x] `SavesStore` 复用 `RunSaveSystem.SaveDir`（`Assets/Scripts/Run/SavesStore.cs:18`），改完自动生效。
- [x] `RunHistory`/`CodexData`/`GameSettings` 走 `SavesStore` 或 PlayerPrefs，无需单独改（PlayerPrefs 在 Android 可用）。
- 验收：Android 上开始一局 → 退出 → 继续游戏能读到；`userdata.json` 写在 `persistentDataPath/Saves/`。

### 1.2 YooAsset 沙盒清单目录不可写
- [x] `Assets/Boot/Res.cs:217-218`：`SandboxManifestDir()` 用 `Application.dataPath`。
  - 改法：改为 YooAsset 沙盒根（手机 `Application.persistentDataPath`；电脑保持现状或统一 `persistentDataPath`）。
  - 注意：必须与 YooAsset 3.0.6 默认 Sandbox 根路径一致，改完在 PC 和 Android 各验证一次「内置包 → 沙盒 → LoadPackageManifest」。

### 1.3 StreamingAssets 上的 File IO（Android 读不到）
- [x] `Assets/Boot/Res.cs:221-250`：`ReadBuiltinVersion()` / `SeedBuiltinManifest()` 对 `Application.streamingAssetsPath` 用 `File.Exists/ReadAllText/Copy`。
  - Android 的 StreamingAssets 在 APK 内（`jar:file://...!/assets`），**File API 无效**。
  - 改法：手机用 `UnityWebRequest` 读取 version/hash/manifest（内置文件可能被压缩，需 `DownloadHandlerBuffer`），再写入沙盒；或直接使用 YooAsset Builtin 文件系统 API。
- [x] `Assets/Boot/HotfixLoader.cs:39`、`:125`：对 StreamingAssets 的 `hotfix_stamp.txt` / `*.dll.bytes` 也用 File 读取。
  - 改法：Android 用 `UnityWebRequest` 读；写 `persistentDataPath` 的逻辑（`:101`、`:111`）保持不变。
- [x] iOS 上 StreamingAssets 是普通路径、File 可用，但建议统一用 `UnityWebRequest` 省分支。

### 1.4 屏幕方向
- [x] `ProjectSettings/ProjectSettings.asset`：`defaultScreenOrientation: 4`（AutoRotation），且横竖屏全部允许。
  - 改法：锁定横屏（`LandscapeLeft`）或 AutoRotation 仅勾选 Landscape Left/Right，关闭 Portrait / PortraitUpsideDown。
- 验收：手机上任意旋转都不会变竖屏；桌面版不受影响。

### 1.5 Android 构建配置
- [x] `AndroidTargetArchitectures: 1` → 改为 **ARMv7 + ARM64**（Google Play 强制 64 位）。
- [x] Android `Scripting Backend` 显式设为 **IL2CPP**（HybridCLR 必须）。
- [x] `applicationIdentifier` 设为正式包名（如 `com.yourstudio.game`）；`productName` / `companyName` 改成正式名。
- [x] 核对 `AndroidMinSdkVersion`（22 可用，建议 23+）与 `targetSdkVersion`（自动/最新）。
- [x] 确认 Unity 自动加入 `INTERNET` 权限（在线热更需要）。

### 1.6 安全区（刘海/挖孔）
- [x] 安全区：已加 `SafeAreaUtil`；BattlePanel 顶部遗物/金币、底部 HUD/手牌已避让（其它面板待）。
  - 改法：加一个 `SafeAreaFitter`（UGUI），挂在主 Canvas 的内容根上；`OnEnable/Update` 时按 `Screen.safeArea` 调整 `anchorMin/anchorMax`。
  - 重点覆盖：`BattlePanel`、`MainMenuPanel`、`EventPanel`、`ShopPanel`、`RewardPanel`、`ResultPanel`。
- 验收：带刘海机型上顶部生命/金币、底部按钮不被挡。

---

## 2. P1 · 触屏交互适配

### 2.1 悬停提示（hover → 触屏）
涉及文件：
- [x] `Assets/Scripts/UI/Widgets/CardUI.cs:183-205`（手牌附魔提示，手机按下即显示）
- [x] `Assets/Scripts/UI/Widgets/StatusEffectIcon.cs:83`
- [x] `Assets/Scripts/UI/Widgets/RelicSlotUI.cs:76`
- [x] `Assets/Scripts/UI/Widgets/PotionSlotUI.cs:59`
- [x] `Assets/Scripts/UI/Widgets/HoverTooltip.cs`
- [ ] `Assets/Scripts/UI/Widgets/RewardChoiceFeedback.cs:48`（仅按下视觉反馈，未改）
- [ ] `Assets/Scripts/UI/Widgets/CardViewerTheme.cs:136`（仅按下视觉反馈，未改）

改法建议（二选一或组合）：
- 保留 `OnPointerEnter/Exit`：触屏上等价于「按下显示、抬起隐藏」，需要**长按/按住**才能看清 → 提示玩家"长按查看"。
- 或改成「点击切换固定显示」：第一次点显示，点空白/再点关闭（更适合手机）。
- 动作按钮的 hover 视觉（`BattleActionButtonStyle` 等）可保留，触屏按下也有反馈。

### 2.2 右键交互（手机上不存在）
- [x] `RightClickable` 手机长按替代右键（长按后抑制点击）。
使用处：
- [x] `Assets/Scripts/UI/Panels/CardPickerPanel.cs:234`
- [x] `Assets/Scripts/UI/Panels/DiscardPickerPanel.cs:255`
- [x] `Assets/Scripts/UI/Panels/CardModifierPanel.cs:254`
改法：手机改为**长按**（新增 LongPress 检测）或在这些条目上加一个「详情」小按钮；桌面保留右键。

### 2.3 手牌拖选
- [ ] `Assets/Scripts/UI/Panels/BattlePanel.cs:2769-2811`：用 `Input.GetMouseButton(0)` + `Input.mousePosition` 做拖选涂色。
  - 旧 Input 下单指会映射到鼠标，**大概率可用**；需真机验证按下/移动/抬起是否正常，避免与滚动/点击冲突。
  - 若有问题，改为 `Input.GetTouch(0)` 或基于 `PointerEventData` 的拖拽。

### 2.4 键盘/调试入口
- [x] `Assets/Scripts/Core/PauseController.cs`：Esc 暂停；手机用界面暂停按钮（已存在 `EnsurePauseButton`），保留 Esc 即可。
- [x] `Assets/Scripts/UI/CheatToggle.cs` + `UIManager.enableCheatPanel`：发布包关闭作弊面板（`enableCheatPanel = false`）。
- [ ] Android 返回键：建议处理为「返回/暂停」而不是直接退出（可选）。

### 2.5 设置面板
- [x] `Assets/Scripts/UI/Panels/SettingsPanel.cs`：全屏/分辨率两行在手机上无意义。
  - 手机隐藏这两行（只保留音量/返回）。
- [x] `Assets/Scripts/Core/GameSettings.cs:43-49`：`Apply()` 中 `Screen.SetResolution` 在手机跳过（`if (Application.isMobilePlatform) return;`）。

---

## 3. P1 · 性能与包体

### 3.1 字体
- [ ] `Assets/GameRes/Fonts/simhei SDF.asset`：当前图集 **8192×8192 动态**（约 64MB 显存风险）。
  - 改法：降到 **2048/4096**；常用字做静态图集（`Atlas Population Mode = Static`），或拆分字体。
- [ ] 检查所有 TMP 文本是否有动态生成大量生僻字。

### 3.2 贴图
- [ ] 敌人图很大（如 `Enemies/PoisonBatDeath.png` 2560×1920、`Enemies/7.png` 1536×1024）。
  - 移动端导入设置：**ASTC/ETC2 压缩**、限制 Max Size（如 1024/2048）、关闭 Mipmap、关闭 Read/Write。
- [ ] 卡牌/图标打图集；UI 图按需压缩。
- [ ] 内存粗测：低端机（4GB RAM）战斗场景峰值。

### 3.3 其它
- [ ] `EnchantedCardShimmer` 自定义 shader（`Assets/Resources/EnchantedCardShimmer.shader`）验证 GLES3；已有 try/catch 降级。
- [ ] `ShopPanel` 的 `RenderTexture` 合成（`ShopPanel.cs:610+`）验证 GLES3/低端机。
- [ ] 音频按平台压缩；BGM 不塞内置包。

### 3.4 资源包
- [x] 为 **Android** 构建 YooAsset Bundle，勾选内置包拷贝到 StreamingAssets（或纯 CDN）。
- [ ] 注意内置包会进 APK，控制体积；建议 CDN 为主。
- [ ] `Bundles/`、`Assets/StreamingAssets/yoo/` 已被 git 忽略：发布产物要单独归档，不靠 Git。

---

## 4. P1 · 热更链路（Android）

- [x] HybridCLR：切换 Android 平台后重新 `工具/热更：① 生成全部（Generate/All）`。
- [x] 重新生成 `Assets/link.xml`（`GenLinkXml` 会自动跑；构建前确认）。
- [x] `工具/热更：② 编译DLL并发布到GameRes`：确认 `HotfixBuildMenu.cs:38` 用 `activeBuildTarget` 找到的 DLL 是 Android 目标的产物。
- [x] YooAsset 用 Android 包构建并上传 OSS（`Bundles/CDN`）。
- [ ] 验证：安装旧包 → 远端发新版本 → 启动提示更新 → 下载 → 热更 DLL 生效。
- [ ] iOS：Apple 对逻辑热更审核严格；建议 iOS 走整包更新，热更仅资源（见 P2）。

---

## 5. P2 · 可选 / 平台差异

- [ ] iOS：HybridCLR 需解释器 + 签名，且有审核风险；若要上 iOS，建议一期只做资源热更/整包更新。
- [ ] 云存档/备份（可选）。
- [ ] 隐私政策、权限说明、年龄分级、应用图标/启动图。
- [ ] `Application.targetFrameRate = 60`（可选）；`Screen.sleepTimeout = NeverSleep`（可选）。

---

## 6. 构建配置检查表（出包前逐项勾）

- [x] 包名 `applicationIdentifier` 已设置且正确
- [x] 公司名/产品名已改
- [x] Android：IL2CPP + ARMv7+ARM64
- [ ] 横屏锁定 + 安全区生效
- [x] 存档在 `persistentDataPath` 可读写
- [x] 资源沙盒/内置包在 Android 可读（Host/Offline 各测一次）
- [ ] 字体图集/贴图压缩已处理
- [x] 作弊面板/调试入口关闭
- [ ] 桌面版回归：出一次 Windows 包，确认存档/资源/交互未变

---

## 7. 测试用例（真机）

- [ ] 16:9 与 19.5:9 各一台；带刘海一台；低端 GLES3 一台
- [ ] 新开局 → 战斗 → 存档 → 杀进程 → 继续游戏
- [ ] 手牌拖选/点选 + 出牌 + 手牌满提示
- [ ] 卡牌/状态/遗物/药水提示（长按或点击）
- [ ] 选牌面板的右键替代（长按/详情）
- [ ] 事件/商店/奖励/结算界面不被安全区/比例裁切
- [ ] 资源更新（Host）与离线启动（Offline）
- [ ] 热更 DLL 升级一次 + 回滚一次
- [ ] 长时间战斗（内存/发热/帧率）

---

## 8. 建议顺序与估算

1. P0（存档/资源路径、横屏、ARM64/包名、安全区）→ 出第一个可装 APK（2–4 天）
2. P1 交互（提示/右键/设置/调试关闭）（3–5 天）
3. 性能与包体（字体/贴图/音频）（3–7 天）
4. Android 热更（HybridCLR/YooAsset）（3–5 天）
5. 回归桌面版 + 上架材料

Android 离线 MVP：约 **1.5–2.5 周**；Android + 完整热更：约 **3–4 周**（1 人、熟悉 Unity 的前提下）。

---

## 9. 基线与回滚

```powershell
# 打桌面基线
git tag -a desktop-baseline -m "mobile port baseline (desktop usable)"

# 手机开发分支
git switch -c feature/mobile
```

冷备份（Git 里没有的产物）：`Bundles/`、`Assets/StreamingAssets/`、必要时的 `Saves/` 单独压缩归档。
注意：`.git` 约 1.3GB，且部分美术/资源历史很大，备份时别把 `Library/Temp/obj/Logs` 带进去。

---

## 10. 文件索引（本清单涉及）

| 文件 | 作用 | 优先级 |
|---|---|---|
| `Assets/Scripts/Run/RunSaveSystem.cs` | 存档目录 | P0 |
| `Assets/Scripts/Run/SavesStore.cs` | 用户数据存储 | P0 |
| `Assets/Boot/Res.cs` | YooAsset 沙盒/内置包/版本 | P0 |
| `Assets/Boot/HotfixLoader.cs` | 热更 DLL 读取/暂存 | P0 |
| `ProjectSettings/ProjectSettings.asset` | 横屏/ARM64/包名/IL2CPP | P0 |
| `Assets/Scripts/UI/Widgets/CardUI.cs` | 手牌提示/点选 | P1 |
| `Assets/Scripts/UI/Widgets/HoverTooltip.cs` | 悬停提示 | P1 |
| `Assets/Scripts/UI/Widgets/RightClickable.cs` | 右键详情 | P1 |
| `Assets/Scripts/UI/Panels/CardPickerPanel.cs` | 右键详情 | P1 |
| `Assets/Scripts/UI/Panels/DiscardPickerPanel.cs` | 右键详情 | P1 |
| `Assets/Scripts/UI/Panels/CardModifierPanel.cs` | 右键详情 | P1 |
| `Assets/Scripts/UI/Panels/BattlePanel.cs` | 拖选/安全区/布局 | P0/P1 |
| `Assets/Scripts/UI/Panels/SettingsPanel.cs` | 隐藏分辨率/全屏 | P1 |
| `Assets/Scripts/Core/GameSettings.cs` | 跳过 SetResolution | P1 |
| `Assets/GameRes/Fonts/simhei SDF.asset` | 字体图集 | P1 |
| `Assets/Scripts/Editor/HotfixBuildMenu.cs` | 热更 DLL 构建 | P1 |
| `Assets/Scripts/Editor/GenLinkXml.cs` / `Assets/link.xml` | AOT 保留 | P1 |
