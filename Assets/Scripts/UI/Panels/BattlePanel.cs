using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;
using Roguelike.Core;

/// <summary>
/// 战斗界面面板（使用TextMeshPro）
/// 显示血量、防御、牌堆、手牌、牌型预览等
/// 精确事件驱动更新：数据变了直接更新 UI + 飘字
/// </summary>
public partial class BattlePanel : BasePanel
{
    [Header("玩家信息")]
    public TextMeshProUGUI playerHpText;
    public TextMeshProUGUI playerDefenseText;

    [Header("敌人信息")]
    public TextMeshProUGUI enemyHpText;
    public TextMeshProUGUI enemyDefenseText;
    public TextMeshProUGUI enemyNameText;      // 敌人名字
    public TextMeshProUGUI enemyIntentText;    // 敌人意图显示

    [Header("敌人立绘")]
    public Image enemyImage;                       // 旧版单敌人立绘（多敌人槽位启用后会被隐藏）
    public string enemyImageFolder = "Enemies/";   // Resources 下的文件夹
    public bool enemyImageFallbackById = true;     // 未配置 image 时用敌人 id 当文件名
    public UnityEngine.U2D.SpriteAtlas enemyAtlas; // 敌人图集（可选，按名称取图）
    public float enemyFrameRate = 8f;              // 多帧动画默认帧率（敌人可单独覆盖）

    [Header("多敌人布局（以 enemyAnchor 为锚点，像手牌一样向两边展开）")]
    public Vector2 enemyAnchor = new Vector2(0f, 230f);           // 敌人整体的锚点位置
    public float enemyUnitWidth = 240f;                          // 单个敌人占位宽
    public float enemyUnitHeight = 330f;                         // 单个敌人占位高
    public float enemyUnitSpacing = 12f;                         // 敌人之间的间距
    public Vector2 enemyArtSize = new Vector2(120f, 120f);       // 立绘默认尺寸（敌人配置未指定时）

    [Header("血条 / 护盾图标")]
    public Image playerHpFill;          // 玩家血条（Image Type = Filled / Horizontal）
    public Image enemyHpFill;           // 敌人血条
    public Image playerShieldIcon;      // 玩家护盾图标（留空则只显示文字）
    public Image enemyShieldIcon;       // 敌人护盾图标

    [Header("回合数")]
    public TextMeshProUGUI turnCountText;   // 留空则运行时在顶部中央创建

    [Header("图标资源路径（Resources 下，例如 shield/Wood Shield；留空则不改动已赋值的 Sprite）")]
    public string shieldIconPath = "";                  // 留空 = Resources/Battle/DefenseIcon（玩家/敌人共用）
    public string selectionSpritePath = "Battle/EnemySelection";   // 像素风敌人选中提示框（两帧）

    [Header("分辨率自适应")]
    public Image backgroundImage;          // 背景图（留空则自动找子物体 "Background"）
    public bool responsiveLayout = true;   // 关掉就用预制体里写死的位置

    [Header("牌堆信息")]
    public TextMeshProUGUI deckCountText;      // 牌堆数量（点击查看牌堆内容）
    public TextMeshProUGUI discardCountText;   // 弃牌堆数量（点击查看弃牌堆内容；留空则并入 deckCountText）

    [Header("牌型预览")]
    public TextMeshProUGUI handTypeText;
    public TextMeshProUGUI effectPreviewText;

    [Header("手牌容器")]
    public Transform handContainer;
    public GameObject cardPrefab;

    [Header("手牌布局")]
    public float handMaxWidth = 2200f;   // 手牌最大总宽，超出则自动缩小间隔/重叠
    public float handMaxSpacing = 10f;   // 牌少时的最大间隔（调大可让手牌铺得更开）
    public float handShiftDuration = 0.34f;  // 已有手牌挪到新位置的时长（建议≈抽牌飞行总时长，让两边同时结束）
    public float handShiftDelay = 0f;        // 新牌落地后额外等待多久再挪

    [Header("抽牌动画")]
    public RectTransform deckPileAnchor;          // 牌堆位置（留空则用「牌堆: N」文本的位置）
    public RectTransform discardPileAnchor;       // 弃牌堆位置（留空则用「弃牌: M」文本的位置；搜寻回手从此飞出）
    public float drawFlyUpHeight = 160f;          // 起飞阶段向上飞的高度（像素）
    public float drawFlyUpDuration = 0.12f;       // 起飞阶段时长（秒）
    public float drawFlyToHandDuration = 0.22f;   // 飞向手牌阶段时长（秒）
    public float drawArrivePopScale = 1.15f;      // 到达手牌时弹出缩放
    public float drawAnimStagger = 0.06f;         // 一次新增多张时，每张起飞错开的间隔
    public float drawPauseDuration = 0f;       // 「向上抽出」到「飞向手牌」之间的停顿（秒）

    [Header("附魔特效")]
    public float enchantFxPopScale = 1.18f;       // 获得附魔时牌放大的倍数
    public float enchantFxDuration = 0.5f;        // 获得附魔特效时长（秒）

    [Header("药水栏布局")]
    public Vector2 potionBarStart = new Vector2(-800f, 300f);  // 第一个药水槽位置（遗物栏下方最左）
    public float potionSlotSpacing = 150f;

    [Header("按钮")]
    public Button playButton;
    public Button endTurnButton;
    public Button mulliganButton;
    public TextMeshProUGUI mulliganButtonText;
    private ColorBlock mulliganButtonColors = ColorBlock.defaultColorBlock;
    private bool mulliganColorsCached;
    private readonly List<Image> mulliganDots = new List<Image>();   // 重抽按钮下方的剩余次数绿点

    [Header("金币与遗物")]
    public TextMeshProUGUI goldText;
    public RelicSlotUI[] relicSlots = new RelicSlotUI[6]; // 固定6个槽位

    [Header("花色命运")]
    public TextMeshProUGUI suitHudText;   // 显示本场四花色计数 + 事件预告（为空时运行时自动创建）

    [Header("战斗反馈")]
    public GameObject damageTextPrefab;      // 伤害/治疗/防御飘字预制体
    public Transform damageTextContainer;    // 飘字容器
    public GameObject turnEndPromptPrefab;   // 回合结束提示预制体
    public Transform promptContainer;        // 提示容器

    [Header("伤害飘字")]
    public float floatingTextDuration = 0.9f;      // 显示时长
    public float floatingTextRise = 90f;           // 上浮像素
    public float floatingTextMinFontSize = 34f;    // 最小字号（预制体字号低于此值则抬高）
    public float floatingTextPopScale = 1.35f;     // 弹出时的最大缩放
    public bool floatingTextOutline = true;        // 是否加描边（背景再花也看得清）

    [Header("屏震（受击震动幅度）")]
    public float shakePlayerHitMagnitude = 9f;     // 玩家受击震动幅度（像素）
    public float shakePlayerHitDuration = 0.18f;   // 玩家受击震动时长（秒）
    public float shakeEnemyHitMagnitude = 5f;      // 敌人受击震动幅度（像素）
    public float shakeEnemyHitDuration = 0.12f;    // 敌人受击震动时长（秒）

    [Header("伤害飘字分档（数值越大越醒目）")]
    public int damageTier2Threshold = 15;          // 达到该伤害进入第 2 档
    public int damageTier3Threshold = 30;          // 达到该伤害进入第 3 档
    public float damageTier2FontSize = 44f;
    public float damageTier3FontSize = 58f;
    public float damageTier2PopScale = 1.5f;
    public float damageTier3PopScale = 1.75f;
    public Color damageTier1Color = new Color(1f, 0.38f, 0.32f);
    public Color damageTier2Color = new Color(1f, 0.62f, 0.18f);
    public Color damageTier3Color = new Color(1f, 0.85f, 0.2f);

    [Header("出牌飞行演出")]
    public float cardFlyDuration = 0.34f;    // 单张牌飞行时长
    public float cardFlyStagger = 0.05f;     // 多张牌依次起飞的间隔
    public float cardFlyArc = 220f;          // 弧线高度基准（调大弧度更弯）
    public float cardFlyArcPerWidth = 0.35f; // 横向距离每像素追加的弧高
    public bool cardFlyTrail = true;         // 是否显示拖尾
    public bool cardFlyImpact = true;        // 命中时是否闪光
    public Sprite cardTrailSprite;           // 单张拖尾贴图（横向渐变条；留空则退回用牌面图）
    public string cardTrailSpritePath = "";  // 单张拖尾贴图 Resources 路径（cardTrailSprite 为空时用）

    [Header("出牌拖尾（跟随式 ribbon）")]
    public Sprite[] cardTrailFrames;                // 可选序列帧，循环播放作为拖尾贴图
    public string cardTrailFramesPath = "";         // Resources 文件夹路径，例如 fx/trail（按文件名排序加载）
    public float cardTrailFrameRate = 16f;          // 序列帧播放帧率
    public Vector2 cardTrailSize = new Vector2(170f, 90f); // 拖尾厚度参考（宽度随速度自动拉伸）

    [Header("出牌投射物（牌打出后变成的效果，朝敌人飞）")]
    public Sprite cardProjectileSprite;             // 投射物贴图；留空则依次用 序列帧[0] / 拖尾贴图 / 运行时圆光
    public string cardProjectileSpritePath = "";    // Resources 路径
    public Vector2 cardProjectileSize = new Vector2(90f, 90f);
    public bool cardProjectileSpin = true;          // 是否随飞行方向旋转（横向特效开，放射类关）

    [Header("命中特效（投射物击中敌人时）")]
    public GameObject hitEffectPrefab;              // 命中时实例化的预制体（优先；UI 特效或 UIParticle）
    public bool hitEffectWorldSpace = false;        // 预制体是否用世界空间（3D 粒子用，不挂到 UI 容器）
    public float hitEffectLifetime = 2f;            // 预制体自动销毁时间
    public Sprite[] hitEffectFrames;                // 命中序列帧（无预制体时用）
    public string hitEffectFramesPath = "";         // 序列帧 Resources 文件夹路径（按文件名排序）
    public float hitEffectFrameRate = 20f;          // 序列帧帧率
    public Vector2 hitEffectSize = new Vector2(160f, 160f);
    public bool hitEffectRandomRotation = true;     // 每次随机旋转，避免重复感

    [Header("状态效果")]
    public StatusEffectBar playerStatusBar;
    public StatusEffectBar enemyStatusBar;

    private BattleManager battleManager;
    private int lastHandVersion = -1;
    private Button fateButton;
    private Button modifyButton;
    private Button pauseButton;
    private Button destinyButton;
    private Button activeSkillButton;
    private TextMeshProUGUI destinyHudText;
    private FatePowerDisplay fatePowerDisplay;

    private PotionSlotUI[] potionSlots = new PotionSlotUI[3];   // 药水槽（运行时创建在遗物栏下方）
    private float lastRelicBaseX = -900f, lastRelicBaseY = 450f, lastSafeL = 0f, lastSafeT = 0f;

    // 教学用：命格相关 UI 引用
    public RectTransform DestinyHudRect => destinyHudText != null ? destinyHudText.rectTransform : null;
    public Button ActiveSkillButton => activeSkillButton;
    public Button DestinyButton => destinyButton;
    public Button FateButton => fateButton;
    public Button PauseButton => pauseButton;

    /// <summary>手牌是否还在动画中（抽牌批次 / 落位 / 平滑移动 / 移动驱动）</summary>
    public bool IsHandBusy =>
        drawBatchesRunning > 0 || pendingDrawAnims.Count > 0 || pendingLanding.Count > 0
        || handDriver != null || handMoves.Count > 0;

    private string tutorialProgress;
    /// <summary>教学：自定义顶部进度文本（如「新手教程 1/2」）。</summary>
    public void SetTutorialProgress(string text) { tutorialProgress = text; UpdateTurnCount(); }

    /// <summary>
    /// 注入BattleManager引用，绑定按钮事件和订阅事件
    /// </summary>
    public void SetBattleManager(BattleManager manager)
    {
        // 先取消订阅旧的（防止重复绑定）
        if (battleManager != null)
        {
            UnsubscribeEvents();
        }

        battleManager = manager;
        ApplyChapterBackground();
        BattleActionButtonStyle.Apply(playButton, 0);
        BattleActionButtonStyle.Apply(mulliganButton, 1);
        BattleActionButtonStyle.Apply(endTurnButton, 2);

        playButton.onClick.RemoveAllListeners();
        endTurnButton.onClick.RemoveAllListeners();
        mulliganButton.onClick.RemoveAllListeners();

        playButton.onClick.AddListener(OnPlayClicked);

        endTurnButton.onClick.AddListener(() =>
        {
            AudioManager.Instance?.Play(Sfx.Click);
            battleManager.EndPlayerTurn();
        });

        mulliganButton.onClick.AddListener(() =>
        {
            AudioManager.Instance?.Play(Sfx.Click);
            battleManager.TryMulligan();
        });

        // 自动创建容器（如果未指定）
        EnsureContainers();

        // 注册对象池
        RegisterPools();

        // 清掉上一场可能残留的表现层（面板被隐藏时协程中断，飘字/特效/手牌会卡住）
        ResetBattleVisuals();

        // 构建多敌人槽位（会隐藏预制体里的旧单敌人 UI）
        BuildEnemySlots();

        EnsureSuitHud();
        EnsureModifyButton();
        EnsurePauseButton();
        EnsureDestinyHud();
        BattlePanelTheme.Button(fateButton, 0);
        BattleActionButtonStyle.Apply(modifyButton, 2);
        var modifyLabel = modifyButton.GetComponentInChildren<TMP_Text>();
        var endTurnLabel = endTurnButton.GetComponentInChildren<TMP_Text>();
        if (modifyLabel != null && endTurnLabel != null)
        {
            modifyLabel.fontSize = endTurnLabel.fontSize;
            modifyLabel.characterSpacing = endTurnLabel.characterSpacing;
        }
        BattlePanelTheme.Button(pauseButton, 2, "Pause");
        BattlePanelTheme.Button(destinyButton, 1);
        BattlePanelTheme.Button(activeSkillButton, 1, primary: true);
        EnsurePileTextClicks();
        EnsurePotionBar();
        ApplyShieldIcon();
        SetupHpBar(playerHpFill, new Color(0.85f, 0.30f, 0.30f));
        SetupHpBar(enemyHpFill, new Color(0.90f, 0.40f, 0.25f));
        EnsureTurnCount();

        // 分辨率自适应：把写死的位置改成贴边（只做一次）
        ApplyResponsiveLayout();
        LayoutBattleControls();

        // 玩家状态栏图标：从中间向两边排开（与敌人状态栏一致）
        CenterStatusBar(playerStatusBar);
        LayoutHandPreview();

// 订阅精确事件（携带 delta）
        SubscribeEvents();

        // 初始化UI
        RefreshAll();
        
        // 战斗开始时隐藏敌人意图
        if (enemyIntentText != null)
            enemyIntentText.text = "";
    }

    /// <summary>
    /// 重置战斗表现层。上一场战斗面板被隐藏（SetActive(false)）时协程会中断，
    /// 导致飘字 / 投射物 / 命中特效 / 手牌移动卡在半途，换场时必须统一清掉。
    /// </summary>
    private void ResetBattleVisuals()
    {
        HideTurnPrompt();
        // 停掉可能还在跑的协程
        if (handDriver != null) { StopCoroutine(handDriver); handDriver = null; }
        if (enemyAnimRoutine != null) { StopCoroutine(enemyAnimRoutine); enemyAnimRoutine = null; }
        if (shakeRoutine != null) { StopCoroutine(shakeRoutine); shakeRoutine = null; }

        activeProjectiles = 0;
        deferredEnemyVisuals.Clear();
        pendingDrawAnims.Clear();
        deferredOldShift.Clear();

        // 清空飘字 / 投射物 / 命中特效 / 抽牌幻影容器
        ClearChildren(damageTextContainer);
        ClearChildren(promptContainer);

        // 清空手牌 UI 与布局缓存
        foreach (var kv in cardUis)
        {
            if (kv.Value == null) continue;
            kv.Value.transform.SetParent(null, false);
            Destroy(kv.Value.gameObject);
        }
        cardUis.Clear();
        handTargets.Clear();
        handMoves.Clear();
        handPainting = false;
        CardUI.GlobalPainting = false;

        if (handContainer != null)
        {
            for (int i = handContainer.childCount - 1; i >= 0; i--)
            {
                var child = handContainer.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        lastHandVersion = -1;
    }

    /// <summary>立刻清空容器（先脱离父级，避免延迟销毁影响本帧统计）</summary>
    private static void ClearChildren(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            var child = t.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }

    private void EnsureContainers()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        // 飘字容器
        if (damageTextContainer == null)
        {
            var go = new GameObject("FloatingTextContainer");
            go.transform.SetParent(canvas.transform, false);
            damageTextContainer = go.transform;
        }

        // 提示容器
        if (promptContainer == null)
        {
            var go = new GameObject("PromptContainer");
            go.transform.SetParent(canvas.transform, false);
            promptContainer = go.transform;
        }

        // 这两个容器是 Canvas 下的独立节点，必须盖在战斗面板之上
        // （战斗面板每次 ShowPanel 都会被提到最前，所以这里重新提到最后）
        damageTextContainer.SetAsLastSibling();
        promptContainer.SetAsLastSibling();
    }

    private void SubscribeEvents()
    {
        if (battleManager == null) return;

        // 精确数值变化事件（携带 delta：+治疗/得盾，-伤害/失盾）
        battleManager.OnPlayerHpChanged += OnPlayerHpChanged;
        battleManager.OnPlayerMaxHpChanged += OnPlayerMaxHpChanged;
        battleManager.OnPlayerDefenseChanged += OnPlayerDefenseChanged;
        battleManager.OnEnemyHpChanged += OnEnemyHpChanged;
        battleManager.OnEnemyMaxHpChanged += OnEnemyMaxHpChanged;
        battleManager.OnEnemyDefenseChanged += OnEnemyDefenseChanged;
        battleManager.OnPlayerDamageTaken += OnPlayerDamageTaken;
        battleManager.OnEnemyDamageTaken += OnEnemyDamageTaken;

        // 状态效果事件
        battleManager.OnPlayerStatusAdded += OnPlayerStatusChanged;
        battleManager.OnPlayerStatusRemoved += OnPlayerStatusChanged;
        battleManager.OnPlayerStatusChanged += OnPlayerStatusChanged;
        battleManager.OnEnemyStatusAdded += OnEnemyStatusChanged;
        battleManager.OnEnemyStatusRemoved += OnEnemyStatusChanged;
        battleManager.OnEnemyStatusChanged += OnEnemyStatusChanged;
        battleManager.OnEnemyListChanged += OnEnemyListChanged;

        battleManager.OnDeckCountChanged += count => RefreshPileCounts();
        battleManager.OnDiscardCountChanged += count => RefreshPileCounts();
        battleManager.OnHandChanged += OnHandChanged;
        battleManager.OnCocoonBindingChanged += RefreshCocoonBorders;
        battleManager.OnHandFull += OnHandFull;

        battleManager.OnGoldChanged += gold => { CurrencyUI.Set(goldText, $"金币: {gold}"); AudioManager.Instance?.Play(Sfx.Coin); };
        battleManager.OnRelicsChanged += RefreshRelics;
        battleManager.OnPotionsChanged += RefreshPotions;

        // 流程事件
        battleManager.OnPlayerTurnStart += OnPlayerTurnStart;
        battleManager.OnPlayerTurnEnd += OnPlayerTurnEnd;
        battleManager.OnEnemyTurnStart += OnEnemyTurnStart;
        battleManager.OnEnemyTurnEnd += OnEnemyTurnEnd;
        battleManager.OnSelectionChanged += OnSelectionChanged;
        battleManager.OnPreviewChanged += OnPreviewChanged;
        battleManager.OnBattleOver += OnBattleOver;
        battleManager.VictoryVisualsFinished = AreVictoryVisualsFinished;
        battleManager.OnTurnEndPrompt += OnTurnEndPrompt;
        battleManager.OnRequestEnemyActionDelay += OnRequestEnemyActionDelay;
        battleManager.OnCanPlayerActChanged += OnCanPlayerActChanged;
        battleManager.OnEnemyIntentReady += OnEnemyIntentReady;
        battleManager.OnTargetChanged += OnTargetChanged;
        battleManager.OnEnemyIntentHidden += OnEnemyIntentHidden;
        battleManager.OnEnemyActing += OnEnemyActing;
        battleManager.OnPolluted += OnPolluted;
        battleManager.OnSuitTallyChanged += OnSuitTallyChanged;
        battleManager.OnCardEnchantmentsChanged += ForceRefreshHand;
        battleManager.OnDestinyChanged += RefreshDestinyHud;
        battleManager.OnRequestDrawWait += OnRequestDrawWait;
    }

    private void UnsubscribeEvents()
    {
        if (battleManager == null) return;

        battleManager.OnPlayerHpChanged -= OnPlayerHpChanged;
        battleManager.OnPlayerMaxHpChanged -= OnPlayerMaxHpChanged;
        battleManager.OnPlayerDefenseChanged -= OnPlayerDefenseChanged;
        battleManager.OnEnemyHpChanged -= OnEnemyHpChanged;
        battleManager.OnEnemyMaxHpChanged -= OnEnemyMaxHpChanged;
        battleManager.OnEnemyDefenseChanged -= OnEnemyDefenseChanged;
        battleManager.OnPlayerDamageTaken -= OnPlayerDamageTaken;
        battleManager.OnEnemyDamageTaken -= OnEnemyDamageTaken;

        // 状态效果事件
        battleManager.OnPlayerStatusAdded -= OnPlayerStatusChanged;
        battleManager.OnPlayerStatusRemoved -= OnPlayerStatusChanged;
        battleManager.OnPlayerStatusChanged -= OnPlayerStatusChanged;
        battleManager.OnEnemyStatusAdded -= OnEnemyStatusChanged;
        battleManager.OnEnemyStatusRemoved -= OnEnemyStatusChanged;
        battleManager.OnEnemyStatusChanged -= OnEnemyStatusChanged;
        battleManager.OnEnemyListChanged -= OnEnemyListChanged;

        battleManager.OnDeckCountChanged -= count => RefreshPileCounts();
        battleManager.OnDiscardCountChanged -= count => RefreshPileCounts();
        battleManager.OnHandChanged -= OnHandChanged;
        battleManager.OnCocoonBindingChanged -= RefreshCocoonBorders;
        battleManager.OnHandFull -= OnHandFull;

        battleManager.OnGoldChanged -= gold => goldText.text = $"金币: {gold}";
        battleManager.OnRelicsChanged -= RefreshRelics;
        battleManager.OnPotionsChanged -= RefreshPotions;

        battleManager.OnPlayerTurnStart -= OnPlayerTurnStart;
        battleManager.OnPlayerTurnEnd -= OnPlayerTurnEnd;
        battleManager.OnEnemyTurnStart -= OnEnemyTurnStart;
        battleManager.OnEnemyTurnEnd -= OnEnemyTurnEnd;
        battleManager.OnSelectionChanged -= OnSelectionChanged;
        battleManager.OnPreviewChanged -= OnPreviewChanged;
        battleManager.OnBattleOver -= OnBattleOver;
        if (battleManager.VictoryVisualsFinished == AreVictoryVisualsFinished)
            battleManager.VictoryVisualsFinished = null;
        battleManager.OnTurnEndPrompt -= OnTurnEndPrompt;
        battleManager.OnRequestEnemyActionDelay -= OnRequestEnemyActionDelay;
        battleManager.OnCanPlayerActChanged -= OnCanPlayerActChanged;
        battleManager.OnEnemyIntentReady -= OnEnemyIntentReady;
        battleManager.OnTargetChanged -= OnTargetChanged;
        battleManager.OnEnemyIntentHidden -= OnEnemyIntentHidden;
        battleManager.OnEnemyActing -= OnEnemyActing;
        battleManager.OnPolluted -= OnPolluted;
        battleManager.OnSuitTallyChanged -= OnSuitTallyChanged;
        battleManager.OnCardEnchantmentsChanged -= ForceRefreshHand;
        battleManager.OnDestinyChanged -= RefreshDestinyHud;
        battleManager.OnRequestDrawWait -= OnRequestDrawWait;
    }

    // --- 事件处理：数据变化 = 即时刷新 UI + 飘字 ---

    private void OnPlayerHpChanged(BattleUnit unit, int delta)
    {
        if (delta == 0) return;
        var player = battleManager.GetPlayer();
        playerHpText.text = $"{player.CurrentHp}/{player.MaxHp}";
        UpdateHpBars();

        // 挑战状态图标要实时反映「已失去血量」
        if (playerStatusBar != null) playerStatusBar.Refresh(player);

        if (delta > 0)
        {
            AudioManager.Instance?.Play(Sfx.Heal);
            ShowFloatingText(GetUnitWorldPosition(unit, false), $"+{delta}", Color.green);
        }
        // 掉血飘字改由 OnPlayerDamageTaken 负责（显示本次实际伤害）
    }

    private void OnPlayerMaxHpChanged(BattleUnit unit, int maxHp)
    {
        if (battleManager == null) return;
        var player = battleManager.GetPlayer();
        if (player == null) return;
        playerHpText.text = $"HP: {player.CurrentHp}/{maxHp}";
        UpdateHpBars();
    }

    private void OnEnemyMaxHpChanged(BattleUnit unit, int maxHp)
    {
        FindSlot(unit)?.RefreshHp();
    }

    private void OnPlayerDamageTaken(BattleUnit unit, int damage)
    {
        if (damage <= 0) return;
        AudioManager.Instance?.Play(Sfx.HitHeavy);
        var tier = GetDamageTier(damage);
        ShowFloatingText(GetUnitWorldPosition(unit, false), damage.ToString(), tier.color, tier.fontSize, tier.popScale);
        FlashText(playerHpText, Color.red);
        ShakeScreen(shakePlayerHitMagnitude, shakePlayerHitDuration);
    }

    private void OnEnemyHpChanged(BattleUnit unit, int delta)
    {
        if (delta == 0) return;

        var slot = FindSlot(unit);
        if (slot == null) return;

        if (delta > 0)
        {
            slot.RefreshHp();
            ShowFloatingText(slot.ArtworkWorld, $"+{delta}", Color.green);
            return;
        }

        // 掉血：血条等投射物命中后再刷新。
        // 注意：这里不要删槽位！TakeDamage 里 OnHpChanged 先于 OnDamageTaken 触发，
        // 如果这里先删了，紧接着的 OnEnemyDamageTaken 就找不到槽位，飘字/震动会被吞掉。
        // 阵亡删除统一交给 OnEnemyDamageTaken（那里才有飘字和震屏）。
        QueueOrRunEnemyVisual(() =>
        {
            if (slot == null) return;
            slot.RefreshHp();
        }, refreshEnemyUi: false);
    }

    private void OnEnemyActing(BattleUnit unit, Roguelike.Data.IntentData intent)
    {
        FindSlot(unit)?.PlayWindup();   // 出手前摇：放大 + 变红 + 意图闪烁
    }

    private void OnPolluted(int count)
    {
        ShowToast($"深渊污染了 {count} 张牌");   // Boss「污染」
    }

    private void OnEnemyDamageTaken(BattleUnit unit, int damage)
    {
        if (damage <= 0) return;

        var slot = FindSlot(unit);
        if (slot == null) return;

        Vector3 pos = slot.ArtworkWorld;
        QueueOrRunEnemyVisual(() =>
        {
            var tier = GetDamageTier(damage);
            ShowFloatingText(pos, damage.ToString(), tier.color, tier.fontSize, tier.popScale);
            ShakeScreen(shakeEnemyHitMagnitude, shakeEnemyHitDuration);
            AudioManager.Instance?.Play(Sfx.Hit);

            if (slot == null) return;
            if (unit != null && unit.IsDead) RemoveEnemySlot(slot);   // 阵亡：删掉整个槽位
            else slot.RefreshHp();
        }, refreshEnemyUi: false);
    }

    /// <summary>敌人阵亡：删掉整个显示槽位，剩下的重新居中</summary>
    private void RemoveEnemySlot(EnemySlotUI slot)
    {
        if (slot == null) return;

        if (drainingEnemySlots.Contains(slot)) return;
        slot.RefreshHp();
        if (isActiveAndEnabled && (slot.IsHealthAnimating || (slot.HasDeathAnimation && !slot.DeathAnimationPlayed)))
        {
            drainingEnemySlots.Add(slot);
            StartCoroutine(RemoveEnemyAfterHealthDrain(slot));
            return;
        }

        enemySlots.Remove(slot);
        slot.transform.SetParent(null, false);
        Destroy(slot.gameObject);
        LayoutEnemySlots();

        Debug.Log($"[BattlePanel] 敌人阵亡，移除显示槽位（剩 {enemySlots.Count} 个）");
    }

    private readonly HashSet<EnemySlotUI> drainingEnemySlots = new HashSet<EnemySlotUI>();

    private IEnumerator RemoveEnemyAfterHealthDrain(EnemySlotUI slot)
    {
        while (slot != null && slot.IsHealthAnimating) yield return null;
        if (slot != null && slot.isActiveAndEnabled && slot.HasDeathAnimation)
            yield return slot.PlayDeathAnimation();
        drainingEnemySlots.Remove(slot);
        if (slot != null) RemoveEnemySlot(slot);
    }

    /// <summary>按当前槽位数量重新居中排布（有敌人阵亡后调用）</summary>
    private void LayoutEnemySlots()
    {
        int n = enemySlots.Count;
        float totalWidth = Mathf.Max(0, n - 1) * enemyUnitSpacing;
        foreach (var slot in enemySlots)
            if (slot != null) totalWidth += ((RectTransform)slot.transform).rect.width;
        float left = -totalWidth * 0.5f;

        for (int i = 0; i < n; i++)
        {
            var s = enemySlots[i];
            if (s == null) continue;
            if (s.transform is RectTransform rt)
            {
                rt.anchoredPosition = enemyAnchor + new Vector2(left + rt.rect.width * 0.5f, 0f);
                left += rt.rect.width + enemyUnitSpacing;
            }
        }
    }

    // 防御：只显示「获得防御」；失去防御并入伤害飘字，不再单独显示
    private void OnPlayerDefenseChanged(BattleUnit unit, int delta)
    {
        if (delta == 0) return;
        var player = battleManager.GetPlayer();
        UpdateShield(playerDefenseText, playerShieldIcon, player.Defense);
        if (delta > 0)
        {
            AudioManager.Instance?.Play(Sfx.Shield);
            ShowFloatingText(GetUnitWorldPosition(unit, true), $"+{delta}", Color.cyan);
        }
    }

    private void OnEnemyDefenseChanged(BattleUnit unit, int delta)
    {
        if (delta == 0) return;

        var slot = FindSlot(unit);
        if (slot == null) return;

        if (delta > 0)
        {
            slot.RefreshShield();
            ShowFloatingText(slot.ShieldWorld, $"+{delta}", Color.cyan);
            return;
        }

        // 失去防御（多为被打掉）：等投射物命中后再刷新
        QueueOrRunEnemyVisual(() => { if (slot != null) slot.RefreshShield(); }, refreshEnemyUi: false);
    }

    // ===== 敌人受击表现（血条/飘字/闪红/屏震）延迟到投射物命中 =====

    private int activeProjectiles;

    /// <summary>本次出牌投射物全部命中后触发（教学等外部等待"真正命中"用）</summary>
    public event System.Action OnPlayVfxDone;
    public bool IsPlayVfxActive => activeProjectiles > 0;
    private bool enemyUiRefreshQueued;
    private readonly List<System.Action> deferredEnemyVisuals = new List<System.Action>();

    private void QueueOrRunEnemyVisual(System.Action visual, bool refreshEnemyUi)
    {
        if (activeProjectiles > 0)
        {
            if (refreshEnemyUi) enemyUiRefreshQueued = true;
            if (visual != null) deferredEnemyVisuals.Add(visual);
        }
        else
        {
            if (refreshEnemyUi) RefreshEnemyUi();
            visual?.Invoke();
        }
    }

    private void RefreshEnemyUi()
    {
        if (battleManager == null) return;
        var enemy = battleManager.GetEnemy();
        if (enemy == null) return;

        if (enemyHpText != null) enemyHpText.text = $"{enemy.CurrentHp}/{enemy.MaxHp}";
        UpdateHpBars();
        RefreshEnemySlots();
    }

    // ===== 敌人立绘 / 帧动画 =====

    private Sprite[] enemyFrames;
    private int enemyFrameIndex;
    private Coroutine enemyAnimRoutine;
    private Vector2 enemyImageBaseSize;
    private Vector2 enemyImageBasePos;
    private bool enemyImageBaseCaptured;

    private void RefreshEnemyImage()
    {
        StopEnemyAnim();
        enemyFrames = null;

        // 多敌人显示已接管：不再驱动隐藏的旧立绘（省一次动画协程 + 贴图加载）
        if (enemySlots.Count > 0) return;

        if (enemyImage == null || battleManager == null) return;

        ApplyEnemyImageLayout();

        enemyFrames = ResolveEnemyFrames();
        if (enemyFrames == null || enemyFrames.Length == 0)
        {
            enemyImage.enabled = false;
            return;
        }

        enemyImage.enabled = true;
        enemyFrameIndex = 0;
        enemyImage.sprite = enemyFrames[0];

        if (enemyFrames.Length > 1 && isActiveAndEnabled)
            enemyAnimRoutine = StartCoroutine(EnemyAnimRoutine());
    }

    /// <summary>按配置里的宽/高/缩放/偏移调整立绘（0 表示用预制体默认）</summary>
    private void ApplyEnemyImageLayout()
    {
        var cfg = battleManager != null ? battleManager.CurrentEnemyData : null;
        if (cfg == null) return;

        var rt = enemyImage.rectTransform;
        if (!enemyImageBaseCaptured)
        {
            enemyImageBaseCaptured = true;
            enemyImageBaseSize = rt.sizeDelta;
            enemyImageBasePos = rt.anchoredPosition;
        }

        float scale = cfg.imageScale > 0f ? cfg.imageScale : 1f;
        float w = (cfg.imageWidth > 0f ? cfg.imageWidth : enemyImageBaseSize.x) * scale;
        float h = (cfg.imageHeight > 0f ? cfg.imageHeight : enemyImageBaseSize.y) * scale;
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = enemyImageBasePos + new Vector2(cfg.imageOffsetX, cfg.imageOffsetY);
    }

    private void StopEnemyAnim()
    {
        if (enemyAnimRoutine != null)
        {
            StopCoroutine(enemyAnimRoutine);
            enemyAnimRoutine = null;
        }
    }

    private System.Collections.IEnumerator EnemyAnimRoutine()
    {
        var cfg = battleManager != null ? battleManager.CurrentEnemyData : null;
        float rate = (cfg != null && cfg.frameRate > 0f) ? cfg.frameRate : enemyFrameRate;
        var wait = new WaitForSeconds(1f / Mathf.Max(1f, rate));

        while (true)
        {
            yield return wait;
            if (enemyImage == null || enemyFrames == null || enemyFrames.Length == 0) yield break;
            enemyFrameIndex = (enemyFrameIndex + 1) % enemyFrames.Length;
            enemyImage.sprite = enemyFrames[enemyFrameIndex];
        }
    }

    /// <summary>
    /// 取敌人的帧序列，优先级：
    /// 1) cfg.frames 显式帧名（图集/切片）
    /// 2) cfg.image 指定路径：Res.LoadAll 取全部子图（多帧）或单图
    /// 3) 图集里按名称取单张
    /// </summary>
    private Sprite[] ResolveEnemyFrames()
        => ResolveEnemyFrames(battleManager != null ? battleManager.CurrentEnemyData : null);

    private Sprite[] ResolveEnemyFrames(Roguelike.Data.EnemyData cfg)
    {
        if (cfg == null) return null;

        // 1) 显式帧列表
        if (cfg.frames != null && cfg.frames.Count > 0)
        {
            var list = new List<Sprite>();
            foreach (var n in cfg.frames)
            {
                if (string.IsNullOrEmpty(n)) continue;
                Sprite s = null;
                if (enemyAtlas != null) s = enemyAtlas.GetSprite(n);
                if (s == null) s = Res.Load<Sprite>(n);
                if (s != null) list.Add(s);
            }
            if (list.Count > 0) return list.ToArray();
        }

        string name = !string.IsNullOrEmpty(cfg.image) ? GetLastSegment(cfg.image) : cfg.id.ToString();
        string path = ResolveEnemyImagePath(cfg);

        // 2) Resources：文件夹里的多张图 / 多切片贴图
        if (!string.IsNullOrEmpty(path))
        {
            var all = Res.LoadAll<Sprite>(path);
            if (all != null && all.Length > 0)
            {
                System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
                return all;
            }
        }

        // 3) 图集单张
        if (enemyAtlas != null)
        {
            var s = enemyAtlas.GetSprite(name);
            if (s != null) return new[] { s };
        }

        Debug.LogWarning($"[BattlePanel] 找不到敌人图片: 名称='{name}' 路径='{path}'");
        return null;
    }

    /// <summary>
    /// 取某个状态动画（遁地/出来）的帧序列：显式帧名优先，其次按文件夹路径 LoadAll。
    /// 没配就返回 null（该状态没有动画）。
    /// </summary>
    private Sprite[] ResolveStateFrames(string imagePath, List<string> frameNames)
    {
        if (string.IsNullOrEmpty(imagePath) && (frameNames == null || frameNames.Count == 0))
            return null;

        // 1) 显式帧名（图集/切片）
        if (frameNames != null && frameNames.Count > 0)
        {
            var list = new List<Sprite>();
            foreach (var n in frameNames)
            {
                if (string.IsNullOrEmpty(n)) continue;
                Sprite s = null;
                if (enemyAtlas != null) s = enemyAtlas.GetSprite(n);
                if (s == null) s = Res.Load<Sprite>(n);
                if (s != null) list.Add(s);
            }
            if (list.Count > 0) return list.ToArray();
        }

        // 2) Resources 文件夹
        if (!string.IsNullOrEmpty(imagePath))
        {
            string path = imagePath.Contains("/") ? imagePath : enemyImageFolder + imagePath;
            var all = Res.LoadAll<Sprite>(path);
            if (all != null && all.Length > 0)
            {
                System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
                return all;
            }

            if (enemyAtlas != null)
            {
                var s = enemyAtlas.GetSprite(GetLastSegment(imagePath));
                if (s != null) return new[] { s };
            }

            Debug.LogWarning($"[BattlePanel] 找不到敌人状态动画: 路径='{path}'");
        }

        return null;
    }

    /// <summary>敌人图片路径：优先配置里的 image，其次（可选）用敌人 id 当文件名</summary>
    private string ResolveEnemyImagePath(Roguelike.Data.EnemyData cfg)
    {
        if (cfg == null) return null;

        if (!string.IsNullOrEmpty(cfg.image))
            return cfg.image.Contains("/") ? cfg.image : enemyImageFolder + cfg.image;

        return enemyImageFallbackById ? enemyImageFolder + cfg.id : null;
    }

    private static string GetLastSegment(string path)
    {
        if (string.IsNullOrEmpty(path)) return path;
        int i = path.LastIndexOf('/');
        return i >= 0 ? path.Substring(i + 1) : path;
    }

    // ===== 多敌人槽位 =====

    private readonly List<EnemySlotUI> enemySlots = new List<EnemySlotUI>();

    /// <summary>教学等外部使用：当前敌人显示槽位</summary>
    public IReadOnlyList<EnemySlotUI> EnemySlots => enemySlots;

    /// <summary>
    /// 构建敌人显示：不用容器/布局组，直接以 enemyAnchor 为锚点，
    /// 像手牌一样把每个敌人向两边居中展开。
    /// </summary>
    private void BuildEnemySlots()
    {
        if (battleManager == null) return;

        // 清掉旧的
        for (int i = 0; i < enemySlots.Count; i++)
        {
            if (enemySlots[i] == null) continue;
            enemySlots[i].transform.SetParent(null, false);
            Destroy(enemySlots[i].gameObject);
        }
        enemySlots.Clear();
        drainingEnemySlots.Clear();

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var template = enemyStatusBar;   // 旧状态栏作为模板（图标预制体/图标尺寸）

        var units = battleManager.GetEnemies();
        var datas = battleManager.GetEnemyDatas();
        var shieldSprite = GetShieldIconSprite();
        var selectionFrames = GetSelectionFrames();

        for (int i = 0; i < units.Count; i++)
        {
            var unit = units[i];
            var data = (i < datas.Count) ? datas[i] : null;

            var slotGo = new GameObject($"Enemy{i}", typeof(RectTransform));
            slotGo.transform.SetParent(transform, false);
            var rt = slotGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float slotWidth = Mathf.Max(enemyUnitWidth, data?.slotWidth ?? 0f);
            rt.sizeDelta = new Vector2(slotWidth, enemyUnitHeight);

            var slot = slotGo.AddComponent<EnemySlotUI>();
            slot.Build(font, shieldSprite, template, slotWidth, enemyUnitHeight, enemyArtSize, selectionFrames);

            int idx = i;
            slot.OnClicked = index => { if (battleManager != null) battleManager.SetTarget(index); };
            slot.SetUnit(idx, unit, data,
                ResolveEnemyFrames(data),
                ResolveStateFrames(data != null ? data.burrowImage : null, data != null ? data.burrowFrames : null),
                ResolveStateFrames(data != null ? data.emergeImage : null, data != null ? data.emergeFrames : null),
                enemyFrameRate);
            slot.SetDeathAnimation(ResolveStateFrames(data != null ? data.deathImage : null, null),
                data != null ? data.deathFrameRate : 8f);

            enemySlots.Add(slot);
        }

        // 像手牌一样居中展开（阵亡移除后也会复用同一套排布）
        LayoutEnemySlots();

        // 诊断：把锚点 / 槽位实际坐标 / 世界坐标打出来，方便核对位置
        var panelRt = transform as RectTransform;
        string slotInfo = "-";
        if (enemySlots.Count > 0 && enemySlots[0] != null)
        {
            var srt = enemySlots[0].transform as RectTransform;
            slotInfo = $"槽位0 anchoredPos={srt.anchoredPosition} 世界坐标={srt.position}";
        }
        Debug.Log($"[BattlePanel][BUILD-5] 敌人={enemySlots.Count} 锚点={enemyAnchor} 单元={enemyUnitWidth}x{enemyUnitHeight} 立绘={enemyArtSize} 面板={panelRt.rect.size} {slotInfo}");

        // 旧的单敌人 UI 隐藏（新显示接管）
        DisableLegacyEnemyUi();
        RefreshEnemySlots();
    }

    /// <summary>隐藏预制体里的旧单敌人 UI（多敌人槽位启用后不再使用）</summary>
    private void DisableLegacyEnemyUi()
    {
        // 只隐藏旧 UI，不置空引用：
        // enemyStatusBar / enemyShieldIcon 等还要作为新敌人显示的模板复用，
        // 置空会导致第二场战斗起状态栏图标/护盾图标丢失。
        HideGo(enemyImage != null ? enemyImage.gameObject : null);
        HideGo(enemyHpText != null ? enemyHpText.gameObject : null);
        HideGo(enemyHpFill != null ? enemyHpFill.gameObject : null);
        HideGo(enemyDefenseText != null ? enemyDefenseText.gameObject : null);
        HideGo(enemyNameText != null ? enemyNameText.gameObject : null);
        HideGo(enemyIntentText != null ? enemyIntentText.gameObject : null);
        HideGo(enemyShieldIcon != null ? enemyShieldIcon.gameObject : null);
        HideGo(enemyStatusBar != null ? enemyStatusBar.gameObject : null);
    }

    private static void HideGo(GameObject go)
    {
        if (go != null) go.SetActive(false);
    }

    // ===== 分辨率自适应 =====

    // 预制体里所有位置都是按 1920x1080、以屏幕中心为原点写死的
    private const float DesignW = 1920f;
    private const float DesignH = 1080f;

    private bool responsiveApplied;
    private Vector2 lastPanelSize;

    private static RectTransform Rt(Component c) => c != null ? c.transform as RectTransform : null;

    /// <summary>
    /// 把预制体里「按 1920x1080 中心偏移」摆放的元素改成贴到对应边，
    /// 这样换宽高比时它们跟着屏幕边缘走，不会跑出屏幕。
    /// 只在第一次战斗时执行一次（之后锚点会自己跟着分辨率走）。
    /// </summary>
    /// <summary>让状态栏图标从中间向两边排开（与敌人状态栏完全一致）</summary>
    private static void CenterStatusBar(StatusEffectBar bar)
    {
        if (bar == null) return;
        var container = bar.container != null ? bar.container : bar.transform;
        var hlg = container.GetComponent<HorizontalLayoutGroup>();
        if (hlg == null) hlg = container.gameObject.AddComponent<HorizontalLayoutGroup>();

        // 与 EnemySlotUI 里敌人状态栏的配置保持一致，排列方式完全相同
        hlg.spacing = 4f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.padding = new RectOffset(0, 0, 0, 0);

        // HorizontalLayoutGroup 只有在「容器比内容宽」时才做 MiddleCenter 偏移；
        // 容器太窄（预制体里只有 100 宽）时图标一多就会从左侧开始排。
        // 把容器按屏幕宽度撑开，保证始终以锚点为中心居中。
        var rt = container as RectTransform;
        if (rt != null)
        {
            rt.pivot = new Vector2(0.5f, rt.pivot.y);
            rt.anchoredPosition = new Vector2(0f, rt.anchoredPosition.y);
            if (rt.sizeDelta.x < DesignW)
                rt.sizeDelta = new Vector2(DesignW, rt.sizeDelta.y);
        }
    }

    private void ApplyResponsiveLayout()
    {
        if (responsiveApplied || !responsiveLayout) return;
        responsiveApplied = true;

        MakeBackgroundCover();

        // 手机安全区（电脑端为 0）
        float sl = SafeAreaUtil.Left, sr = SafeAreaUtil.Right, st = SafeAreaUtil.Top, sb = SafeAreaUtil.Bottom;

        // 顶部：遗物栏贴左上、金币贴右上（遗物槽 90×90，槽间距 10）
        if (relicSlots != null && relicSlots.Length > 0)
        {
            var firstRt = Rt(relicSlots[0]);
            float baseX = firstRt != null ? firstRt.anchoredPosition.x : 0f;
            float baseY = firstRt != null ? firstRt.anchoredPosition.y : 0f;
            const float slotSize = 90f;
            const float gap = 20f;
            for (int i = 0; i < relicSlots.Length; i++)
            {
                var rrt = Rt(relicSlots[i]);
                if (rrt == null) continue;
                rrt.sizeDelta = new Vector2(slotSize, slotSize);
                rrt.anchoredPosition = new Vector2(baseX + i * (slotSize + gap) + sl, baseY - st);
                SnapToEdge(rrt, 0f, 1f);
            }

            lastRelicBaseX = baseX; lastRelicBaseY = baseY; lastSafeL = sl; lastSafeT = st;
            AlignPotionSlots();
        }
        var goldRt = Rt(goldText);
        if (goldRt != null)
        {
            var gp = goldRt.anchoredPosition;
            gp.x -= sr;
            gp.y -= st;
            goldRt.anchoredPosition = gp;
        }
        SnapToEdge(goldRt, 1f, 1f);

        // 底部按钮（居中贴底）——先摆好，下面要用它们的实际位置算安全边距
        SnapToEdge(Rt(playButton), 0.5f, 0f);
        SnapToEdge(Rt(endTurnButton), 0.5f, 0f);
        SnapToEdge(Rt(mulliganButton), 0.5f, 0f);

        // 底部 HUD / 手牌：避开手机底部安全区
        LiftBottom(Rt(playerHpText), sb);
        LiftBottom(Rt(playerHpFill), sb);
        LiftBottom(Rt(playerDefenseText), sb);
        LiftBottom(Rt(playerShieldIcon), sb);
        LiftBottom(Rt(playerStatusBar), sb);
        LiftBottom(Rt(handContainer), sb);

        SnapToEdge(Rt(playerHpText), 0.5f, 0f);
        SnapToEdge(Rt(playerHpFill), 0.5f, 0f);
        SnapToEdge(Rt(playerDefenseText), 0.5f, 0f);
        SnapToEdge(Rt(playerShieldIcon), 0.5f, 0f);
        SnapToEdge(Rt(playerStatusBar), 0.5f, 0f);
        SnapToEdge(Rt(handContainer), 0.5f, 0f);

        Debug.Log("[BattlePanel] 已应用分辨率自适应布局");
    }

    private static void LiftBottom(RectTransform rt, float amount)
    {
        if (rt == null || amount == 0f) return;
        var p = rt.anchoredPosition;
        p.y += amount;
        rt.anchoredPosition = p;
    }

    /// <summary>
    /// 把元素从「设计画布中心偏移」改成贴到指定边（边距保持不变）。
    /// anchorX: 0=贴左 / 0.5=水平居中 / 1=贴右；anchorY: 0=贴下 / 0.5=垂直居中 / 1=贴上
    /// 因为 pivot 不变、只换锚点，所以在 1920x1080 下位置完全不变。
    /// </summary>
    private static void SnapToEdge(RectTransform rt, float anchorX, float anchorY)
    {
        if (rt == null) return;

        Vector2 d = rt.anchoredPosition;                 // 预制体里的中心偏移（设计坐标）
        float left = DesignW * 0.5f + d.x;
        float right = DesignW * 0.5f - d.x;
        float top = DesignH * 0.5f - d.y;
        float bottom = DesignH * 0.5f + d.y;

        rt.anchorMin = new Vector2(anchorX, anchorY);
        rt.anchorMax = new Vector2(anchorX, anchorY);
        rt.anchoredPosition = new Vector2(
            anchorX <= 0f ? left : (anchorX >= 1f ? -right : d.x),
            anchorY <= 0f ? bottom : (anchorY >= 1f ? -top : d.y));
    }

    /// <summary>生命条两侧镜像排列：牌堆 / 重抽 / 出牌，改造 / 结束 / 弃牌。</summary>
    private void LayoutBattleControls()
    {
        var panel = transform as RectTransform;
        if (panel == null) return;
        float width = panel.rect.width > 1 ? panel.rect.width : DesignW;
        float halfHp = 150f;
        float bottom = 340f;
        var hp = Rt(playerHpFill);
        if (hp != null)
        {
            halfHp = hp.rect.width * Mathf.Abs(hp.lossyScale.x / panel.lossyScale.x) * 0.5f;
            bottom = panel.InverseTransformPoint(hp.TransformPoint(hp.rect.center)).y - panel.rect.yMin;
        }
        const float gap = 20f;
        const float outwardOffset = 50f;
        float itemWidth = Mathf.Clamp((width * 0.5f - halfHp - outwardOffset - 40f - gap * 3f) / 3f, 80f, 150f);
        float inner = halfHp + gap + outwardOffset + itemWidth * 0.5f;
        float middle = inner + itemWidth + gap;
        float outer = middle + itemWidth + gap;
        PlaceBattleControl(Rt(playButton), -inner, bottom, itemWidth);
        PlaceBattleControl(Rt(modifyButton), inner, bottom, itemWidth);
        PlaceBattleControl(Rt(mulliganButton), -middle, bottom, itemWidth);
        PlaceBattleControl(Rt(endTurnButton), middle, bottom, itemWidth);
        PlaceBattleControl(Rt(deckCountText), -outer, bottom, itemWidth);
        PlaceBattleControl(Rt(discardCountText), outer, bottom, itemWidth);
        if (deckCountText != null) deckCountText.alignment = TextAlignmentOptions.Center;
        if (discardCountText != null) discardCountText.alignment = TextAlignmentOptions.Center;
    }

    private static void PlaceBattleControl(RectTransform rt, float x, float bottom, float width)
    {
        if (rt == null) return;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, bottom);
        rt.sizeDelta = new Vector2(width, 48f);
    }

    /// <summary>每场战斗按当前章节切换背景，兼容复用的战斗面板。</summary>
    private void ApplyChapterBackground()
    {
        int actId = battleManager.GetRunData()?.actId ?? 1;
        var sprite = ChapterBackgroundUI.Load(actId);
        if (sprite == null) return;

        if (backgroundImage == null)
        {
            var existing = transform.Find("Background");
            if (existing != null) backgroundImage = existing.GetComponent<Image>();
        }
        if (backgroundImage == null)
        {
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(transform, false);
            backgroundImage = background.GetComponent<Image>();
        }

        backgroundImage.transform.SetAsFirstSibling();
        backgroundImage.sprite = sprite;
        backgroundImage.color = Color.white;
        backgroundImage.type = Image.Type.Simple;
        backgroundImage.preserveAspect = false; // 覆盖尺寸由 MakeBackgroundCover 计算。
        backgroundImage.raycastTarget = false;
        MakeBackgroundCover();
    }

    /// <summary>背景铺满整个面板：保持图片比例放大到覆盖，多出来的部分裁掉（不变形）</summary>
    private void MakeBackgroundCover()
    {
        var bg = backgroundImage;
        if (bg == null)
        {
            var t = transform.Find("Background");
            if (t != null) bg = t.GetComponent<Image>();
            if (bg != null) backgroundImage = bg;   // 缓存
        }
        if (bg == null) return;

        var rt = bg.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var panelRt = transform as RectTransform;
        var sp = bg.sprite;
        if (panelRt == null || sp == null) return;

        float pw = panelRt.rect.width;
        float ph = panelRt.rect.height;
        if (pw <= 1f || ph <= 1f) return;

        float spriteAspect = sp.rect.width / sp.rect.height;
        float panelAspect = pw / ph;

        // 铺满：面板比图宽就加高，否则加宽
        rt.sizeDelta = (panelAspect > spriteAspect)
            ? new Vector2(0f, pw / spriteAspect - ph)
            : new Vector2(ph * spriteAspect - pw, 0f);
    }

    /// <summary>分辨率变化时重新算背景覆盖尺寸（锚点会自己跟着走，不用重算）</summary>
    private void LateUpdate()
    {
        var rt = transform as RectTransform;
        if (rt == null) return;

        Vector2 size = rt.rect.size;
        if (size == lastPanelSize) return;

        lastPanelSize = size;
        MakeBackgroundCover();
        if (responsiveApplied) LayoutBattleControls();
        LayoutHandPreview();
    }

    private EnemySlotUI FindSlot(BattleUnit unit)
    {
        if (unit == null) return null;
        for (int i = 0; i < enemySlots.Count; i++)
            if (enemySlots[i] != null && enemySlots[i].Unit == unit) return enemySlots[i];
        return null;
    }

    /// <summary>刷新所有槽位（血条/护盾/状态/选中高亮）</summary>
    private void RefreshEnemySlots()
    {
        if (battleManager == null) return;

        // 投射物还在飞：逻辑层已经扣血 / 清空目标了，但表现要等命中，
        // 否则血条会在特效打到之前就归零。命中后由 OnProjectileFinished 统一同步。
        if (activeProjectiles > 0) return;

        var current = battleManager.GetEnemy();

        // 兜底：万一某个敌人已阵亡但槽位还在（例如直接改血量的调试操作），这里补删一次
        for (int i = enemySlots.Count - 1; i >= 0; i--)
        {
            var s = enemySlots[i];
            if (s == null) { enemySlots.RemoveAt(i); continue; }
            if (s.Unit != null && s.Unit.IsDead) RemoveEnemySlot(s);
        }

        foreach (var s in enemySlots)
        {
            if (s == null) continue;
            s.RefreshAll();
            s.SetSelected(s.Unit == current);
        }
    }

    private void OnProjectileFinished()
    {
        activeProjectiles--;
        if (activeProjectiles > 0) return;

        activeProjectiles = 0;
        if (enemyUiRefreshQueued)
        {
            enemyUiRefreshQueued = false;
            RefreshEnemyUi();
        }
        foreach (var v in deferredEnemyVisuals) v?.Invoke();
        deferredEnemyVisuals.Clear();

        // 命中后统一同步一次（血条 / 选中高亮 / 阵亡移除后的排布）
        RefreshEnemySlots();

        // 投射物已全部命中：这时才播被推迟的抽牌动画
        FlushDeferredDraws();

        // 告知外部（教学等）：本次出牌命中已完成
        OnPlayVfxDone?.Invoke();

        // 特效都打完了：结算被延迟的胜利（奖励面板）
        if (battleManager != null)
        {
            battleManager.SetDeferBattleEnd(false);
            battleManager.FlushDeferredBattleEnd();
        }
    }

    // --- 状态效果处理 ---
    private void OnPlayerStatusChanged(StatusEffectType type, int amount)
    {
        if (playerStatusBar != null)
            playerStatusBar.Refresh(battleManager.GetPlayer());

        // 玩家 buff/debuff 变化（如暴怒药水）会改变出牌预览，立即刷新
        UpdatePreview();

        // 玩家状态也可能改变敌人意图数值（如护心减伤），立即刷新敌方意图显示
        if (battleManager != null && battleManager.IsPlayerTurn)
            OnEnemyIntentReady();
    }

    private void OnEnemyStatusChanged(BattleUnit unit, StatusEffectType type, int amount)
    {
        var slot = FindSlot(unit);
        if (slot == null) return;

        // 敌人 buff/debuff 变化会改变其意图数值（伤害等），立即刷新该敌人的意图
        if (battleManager != null && battleManager.IsPlayerTurn && !unit.IsDead)
            slot.SetIntent(BuildIntentText(unit, battleManager.GetIntentOf(unit)));

        // 敌方状态变化（被吞/被诅咒/被上 debuff/遁地层数被消耗…）也等投射物命中后再刷新，
        // 否则图标会在特效打到之前就变（遁地 buff 提前消失、debuff 提前出现）。
        QueueOrRunEnemyVisual(() =>
        {
            if (slot == null) return;
            slot.RefreshStatus();
            slot.SyncBurrowVisual();   // 遁地/出来动画也在命中那一刻才切
        }, refreshEnemyUi: false);
    }

    /// <summary>敌人列表变化（召唤）：重建所有槽位并重新居中</summary>
    private void OnEnemyListChanged()
    {
        BuildEnemySlots();
        OnEnemyIntentReady();
    }

    private void OnPlayerTurnStart()
    {
        RefreshAll();
        UpdateButtonStates();
    }

    private void OnPlayerTurnEnd()
    {
        UpdateButtonStates();
    }

private void OnEnemyTurnStart()
    {
        UpdateButtonStates();

        // 显示敌人名字
        if (enemyNameText != null && battleManager != null)
        {
            var enemy = battleManager.GetEnemy();
            if (enemy != null)
            {
                enemyNameText.text = enemy.Name;
            }
        }
    }

    private void OnEnemyTurnEnd()
    {
        UpdateButtonStates();
    }

    private void OnHandChanged()
    {
        UpdatePreview();
        RefreshHandCards();
        RefreshPileCounts();
        UpdateButtonStates();

        // 手牌数变化会影响「抽髓」这类按手牌数算伤害的意图数值，出牌时立即刷新敌人意图显示
        if (battleManager != null && battleManager.IsPlayerTurn)
            OnEnemyIntentReady();
    }

    private void OnHandFull()
    {
        ShowToast("手牌已满");
    }

    private void OnSelectionChanged()
    {
        UpdateSelectionVisuals();
        UpdatePreview();
        UpdateButtonStates();
    }

    private void OnPreviewChanged(HandTypeResult preview)
    {
        UpdatePreview(preview);
    }

    private void OnBattleOver(bool isWin)
    {
        RefreshCocoonBorders();
        HideTurnPrompt();
        RefreshDestinyHud();
        AudioManager.Instance?.Play(isWin ? Sfx.Reward : Sfx.Error);
        HideRankShiftOverlay();
        // 战斗结束由 RunDirector 处理面板切换
    }

    private bool AreVictoryVisualsFinished()
    {
        if (this == null || !isActiveAndEnabled) return true;
        if (activeProjectiles > 0 || deferredEnemyVisuals.Count > 0) return false;
        // 主动技能、持续伤害等击杀也走同一套血条扣完后的移除流程。
        RefreshEnemySlots();
        foreach (var slot in enemySlots)
            if (slot != null) return false;
        return drainingEnemySlots.Count == 0;
    }

    // --- 飘字/动画事件处理 ---

    private RectTransform activeTurnPrompt;
    private Coroutine turnPromptRoutine;
    private bool turnPromptFromPool;

    private void OnTurnEndPrompt(bool isPlayerTurnEnd)
    {
        if (!isActiveAndEnabled || promptContainer == null) return;
        HideTurnPrompt();
        if (turnEndPromptPrefab != null)
        {
            activeTurnPrompt = Roguelike.Core.PoolManager.Get<RectTransform>("TurnPrompt");
            turnPromptFromPool = activeTurnPrompt != null;
            if (activeTurnPrompt == null)
                activeTurnPrompt = Instantiate(turnEndPromptPrefab, promptContainer).GetComponent<RectTransform>();
        }
        else
            activeTurnPrompt = new GameObject("TurnBanner", typeof(RectTransform)).GetComponent<RectTransform>();
        if (activeTurnPrompt == null) return;
        activeTurnPrompt.SetParent(promptContainer, false);
        activeTurnPrompt.gameObject.SetActive(true);
        var effect = activeTurnPrompt.GetComponent<TurnPromptEffect>();
        if (effect == null) effect = activeTurnPrompt.gameObject.AddComponent<TurnPromptEffect>();
        effect.Prepare(isPlayerTurnEnd);
        turnPromptRoutine = StartCoroutine(AnimateTurnPrompt(effect));
    }

    private IEnumerator AnimateTurnPrompt(TurnPromptEffect effect)
    {
        float elapsed = 0;
        while (elapsed < TurnPromptEffect.Duration && effect != null)
        {
            effect.Sample(elapsed);
            yield return null;
            elapsed += Time.deltaTime;
        }
        turnPromptRoutine = null;
        HideTurnPrompt();
    }

    private void HideTurnPrompt()
    {
        if (turnPromptRoutine != null) StopCoroutine(turnPromptRoutine);
        turnPromptRoutine = null;
        if (activeTurnPrompt != null)
        {
            if (turnPromptFromPool) Roguelike.Core.PoolManager.Return("TurnPrompt", activeTurnPrompt);
            else Destroy(activeTurnPrompt.gameObject);
        }
        activeTurnPrompt = null;
        turnPromptFromPool = false;
    }

    private void OnRequestEnemyActionDelay(System.Action onComplete)
    {
        StartCoroutine(EnemyActionDelayCoroutine(onComplete));
    }

    private System.Collections.IEnumerator EnemyActionDelayCoroutine(System.Action onComplete)
    {
        // 敌方回合开始前停顿 1.5 秒
        yield return new WaitForSeconds(1.5f);
        onComplete?.Invoke();
    }

    // 面板接管"等抽牌动画播完"：敌方/命格等逻辑需要等牌真正落到手牌后再继续
    private void OnRequestDrawWait(System.Action onComplete)
    {
        if (!isActiveAndEnabled) { onComplete?.Invoke(); return; }
        StartCoroutine(DrawWaitCoroutine(onComplete));
    }

    private System.Collections.IEnumerator DrawWaitCoroutine(System.Action onComplete)
    {
        yield return null;   // 先让 OnHandChanged→PlayDrawBatch 把批次排上
        float timeout = 4f;
        while ((drawBatchesRunning > 0 || pendingDrawAnims.Count > 0 || pendingLanding.Count > 0) && timeout > 0f)
        {
            timeout -= Time.unscaledDeltaTime;
            yield return null;
        }
        onComplete?.Invoke();
    }

    private Vector3 GetUnitWorldPosition(BattleUnit unit, bool isDefense)
    {
        if (unit == battleManager?.GetPlayer())
        {
            return isDefense ? playerDefenseText.transform.position : playerHpText.transform.position;
        }

        // 敌人：用对应槽位的位置
        var slot = FindSlot(unit);
        if (slot != null)
            return isDefense ? slot.ShieldWorld : slot.ArtworkWorld;

        if (isDefense && enemyDefenseText != null) return enemyDefenseText.transform.position;
        return GetEnemyAnchorWorld();
    }

    /// <summary>敌人受击锚点：优先用当前目标槽位的立绘</summary>
    private Vector3 GetEnemyAnchorWorld()
    {
        var slot = FindSlot(battleManager != null ? battleManager.GetEnemy() : null);
        if (slot != null) return slot.ArtworkWorld;

        if (enemyImage != null && enemyImage.enabled) return enemyImage.transform.position;
        if (enemyHpText != null) return enemyHpText.transform.position;
        return transform.position;
    }

    // --- 飘字系统 ---

    private const float FloatTextInterval = 0.10f;  // 飘字逐个播放间隔

    private struct FloatTextData { public Vector3 pos; public string text; public Color color; public float fontSize; public float popScale; }
    private readonly Queue<FloatTextData> floatQueue = new Queue<FloatTextData>();
    private bool floatQueueRunning;

    private void ShowFloatingText(Vector3 worldPos, string text, Color color, float fontSize = 0f, float popScale = 0f)
    {
        if (damageTextPrefab == null || damageTextContainer == null) return;
        if (!isActiveAndEnabled) return;   // 面板隐藏时（事件/商店等）不播动画

        floatQueue.Enqueue(new FloatTextData { pos = worldPos, text = text, color = color, fontSize = fontSize, popScale = popScale });
        if (!floatQueueRunning)
            StartCoroutine(ProcessFloatQueue());
    }

    private System.Collections.IEnumerator ProcessFloatQueue()
    {
        floatQueueRunning = true;
        while (floatQueue.Count > 0)
        {
            var f = floatQueue.Dequeue();
            SpawnFloatingText(f.pos, f.text, f.color, f.fontSize, f.popScale);
            yield return new WaitForSeconds(FloatTextInterval);
        }
        floatQueueRunning = false;
    }

    private void SpawnFloatingText(Vector3 worldPos, string text, Color color, float fontSize, float popScale)
    {
        var rectT = Roguelike.Core.PoolManager.Get<RectTransform>("DamageText");
        if (rectT == null)
        {
            // 池未就绪时降级
            GameObject fallback = UnityEngine.Object.Instantiate(damageTextPrefab, damageTextContainer);
            SetupFloatingText(fallback, worldPos, text, color, fontSize, popScale);
            var tmpText = fallback.GetComponentInChildren<TextMeshProUGUI>();
            var rectT2 = fallback.GetComponent<RectTransform>();
            StartCoroutine(FloatingTextAnim(fallback, tmpText, rectT2, popScale));
            return;
        }

        rectT.transform.SetParent(damageTextContainer, false);
        SetupFloatingText(rectT.gameObject, worldPos, text, color, fontSize, popScale);
        var tmp = rectT.GetComponentInChildren<TextMeshProUGUI>();
        StartCoroutine(FloatingTextAnim(rectT.gameObject, tmp, rectT, popScale));
    }

    /// <summary>把飘字文本/颜色/位置等初始化到对象上（从池取出后调用）</summary>
    private void SetupFloatingText(GameObject obj, Vector3 worldPos, string text, Color color, float fontSize, float popScale)
    {
        var tmp = obj.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text = text;
            tmp.color = color;
            tmp.enableWordWrapping = false;
            tmp.fontStyle = FontStyles.Bold;
            tmp.raycastTarget = false;
            float size = fontSize > 0f ? fontSize : floatingTextMinFontSize;
            if (tmp.fontSize < size) tmp.fontSize = size;
            if (floatingTextOutline)
            {
                tmp.outlineWidth = 0.22f;
                tmp.outlineColor = Color.black;
            }
        }

        var rect = obj.GetComponent<RectTransform>();
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null && rect != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvas.transform as RectTransform,
                RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, worldPos),
                canvas.worldCamera,
                out var localPos
            );
            localPos += new Vector2(UnityEngine.Random.Range(-40f, 40f), UnityEngine.Random.Range(-10f, 10f));
            rect.anchoredPosition = localPos;
        }

        if (rect != null) rect.localScale = Vector3.one * 0.5f;
        obj.SetActive(true);
    }

    private System.Collections.IEnumerator FloatingTextAnim(GameObject obj, TextMeshProUGUI tmp, RectTransform rect, float popScale)
    {
        float duration = Mathf.Max(0.2f, floatingTextDuration);
        float elapsed = 0f;
        Vector2 startPos = rect != null ? rect.anchoredPosition : Vector2.zero;
        Color startColor = tmp != null ? tmp.color : Color.white;
        float driftX = UnityEngine.Random.Range(-30f, 30f);

        while (elapsed < duration && obj != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (rect != null)
            {
                // 上浮：先快后慢
                float rise = 1f - Mathf.Pow(1f - t, 3f);
                rect.anchoredPosition = startPos + new Vector2(driftX * t, rise * floatingTextRise);

                // 缩放：前 15% 弹出放大，之后回落到 1
                float scale = t < 0.15f
                    ? Mathf.Lerp(0.5f, popScale, t / 0.15f)
                    : Mathf.Lerp(popScale, 1f, (t - 0.15f) / 0.85f);
                rect.localScale = Vector3.one * scale;
            }

            // 透明度：前 60% 保持不透明，之后淡出
            if (tmp != null)
            {
                float a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                tmp.color = new Color(startColor.r, startColor.g, startColor.b, Mathf.Clamp01(a));
            }

            yield return null;
        }
        if (obj != null)
            Roguelike.Core.PoolManager.Return("DamageText", obj.GetComponent<RectTransform>());
    }

    /// <summary>按伤害值取分档样式（字号 / 弹出缩放 / 颜色）</summary>
    private (float fontSize, float popScale, Color color) GetDamageTier(int damage)
    {
        if (damage >= damageTier3Threshold) return (damageTier3FontSize, damageTier3PopScale, damageTier3Color);
        if (damage >= damageTier2Threshold) return (damageTier2FontSize, damageTier2PopScale, damageTier2Color);
        return (floatingTextMinFontSize, floatingTextPopScale, damageTier1Color);
    }

    // --- 打击感：闪红 / 屏震 ---

    private void FlashText(TextMeshProUGUI text, Color flashColor)
    {
        if (text == null) return;
        if (!isActiveAndEnabled) return;
        StartCoroutine(FlashTextRoutine(text, flashColor));
    }

    private System.Collections.IEnumerator FlashTextRoutine(TextMeshProUGUI text, Color flashColor)
    {
        Color original = text.color;
        text.color = flashColor;
        float elapsed = 0f;
        const float duration = 0.28f;
        while (elapsed < duration && text != null)
        {
            elapsed += Time.unscaledDeltaTime;
            text.color = Color.Lerp(flashColor, original, elapsed / duration);
            yield return null;
        }
        if (text != null) text.color = original;
    }

    private Coroutine shakeRoutine;
    private Vector2 shakeBasePos;

    private void ShakeScreen(float magnitude, float duration)
    {
        if (!gameObject.activeInHierarchy) return;
        if (shakeRoutine != null) return; // 正在震动，忽略新请求，避免基准点漂移

        var rt = transform as RectTransform;
        if (rt == null) return;

        shakeBasePos = rt.anchoredPosition;
        shakeRoutine = StartCoroutine(ShakeRoutine(magnitude, duration));
    }

    private System.Collections.IEnumerator ShakeRoutine(float magnitude, float duration)
    {
        var rt = transform as RectTransform;
        if (rt == null) { shakeRoutine = null; yield break; }

        Vector2 basePos = shakeBasePos;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float damper = 1f - Mathf.Clamp01(elapsed / duration);
            rt.anchoredPosition = basePos + new Vector2(
                UnityEngine.Random.Range(-1f, 1f) * magnitude * damper,
                UnityEngine.Random.Range(-1f, 1f) * magnitude * damper);
            yield return null;
        }
        rt.anchoredPosition = basePos;
        shakeRoutine = null;
    }

    // --- 对象池注册 ---
        private void RegisterPools()
        {
            if (damageTextContainer == null || damageTextPrefab == null) return;

            // 伤害/治疗/防御飘字（池化根节点 RectTransform：TextMeshProUGUI 可能挂在子节点上）
            Roguelike.Core.PoolManager.RegisterPool<RectTransform>("DamageText", damageTextPrefab, 10, 30, damageTextContainer);

            // 命中特效（序列帧动画）：注意用 GetHitEffectFrames()，以支持「路径加载」的情况
            var hitFrames = GetHitEffectFrames();
            if (hitFrames != null && hitFrames.Length > 0)
            {
                // 创建一个临时 GameObject 作为预制体（避免每次 new GameObject + AddComponent<Image>）
                var hitEffectPrefab = CreateHitEffectPrefab();
                Roguelike.Core.PoolManager.RegisterPool<Image>("HitEffect", hitEffectPrefab, 5, 15, damageTextContainer);
            }

            // 投射物（卡牌飞行特效）
            var projPrefab = CreateProjectilePrefab();
            if (projPrefab != null)
                Roguelike.Core.PoolManager.RegisterPool<Image>("Projectile", projPrefab, 8, 20, damageTextContainer);

            // 拖尾特效
            var trailPrefab = CreateTrailPrefab();
            if (trailPrefab != null)
                Roguelike.Core.PoolManager.RegisterPool<Image>("CardTrail", trailPrefab, 6, 12, damageTextContainer);

            // 提示框
            if (turnEndPromptPrefab != null)
                Roguelike.Core.PoolManager.RegisterPool<RectTransform>("TurnPrompt", turnEndPromptPrefab, 1, 3, promptContainer);
        }

        // --- 预制体创建辅助（只执行一次，生成供池使用的预制体对象）---
        private GameObject CreateHitEffectPrefab()
        {
            var frames = GetHitEffectFrames();
            if (frames == null || frames.Length == 0) return null;
            var go = new GameObject("HitEffect_Prefab", typeof(RectTransform), typeof(Image));
            go.SetActive(false);
            var img = go.GetComponent<Image>();
            img.sprite = frames[0];
            img.raycastTarget = false;
            img.color = Color.white;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = hitEffectSize;
            return go;
        }

        private GameObject CreateProjectilePrefab()
        {
            if (damageTextContainer == null) return null;
            var go = new GameObject("PlayProjectile_Prefab", typeof(RectTransform), typeof(Image));
            go.SetActive(false);
            var img = go.GetComponent<Image>();
            img.sprite = GetProjectileSprite();
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0.95f);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = cardProjectileSize;
            rt.localScale = Vector3.one;
            return go;
        }

        private GameObject CreateTrailPrefab()
        {
            if (damageTextContainer == null) return null;
            var go = new GameObject("CardTrail_Prefab", typeof(RectTransform), typeof(Image));
            go.SetActive(false);
            var img = go.GetComponent<Image>();
            var tf = GetTrailFrames();
            img.sprite = (tf != null && tf.Length > 0) ? tf[0] : null;
            img.raycastTarget = false;
            return go;
        }

    private void OnDestroy()
    {
        StopEnemyAnim();
        UnsubscribeEvents();
    }

    private void RefreshAll()
    {
        var player = battleManager.GetPlayer();
        var enemy = battleManager.GetEnemy();
        var runData = battleManager.GetRunData();

        playerHpText.text = $"{player.CurrentHp}/{player.MaxHp}";
        if (enemy != null)
        {
            if (enemyHpText != null) enemyHpText.text = $"{enemy.CurrentHp}/{enemy.MaxHp}";
            if (enemyNameText != null) enemyNameText.text = enemy.Name;
        }

        RefreshPileCounts();

        CurrencyUI.Set(goldText, $"金币: {runData.Gold}");
        RefreshRelics();
        RefreshPotions();
        RefreshHandCards();
        UpdateSelectionVisuals();
        UpdatePreview();
        UpdateButtonStates();

        // 状态效果栏
        if (playerStatusBar != null) playerStatusBar.Refresh(player);
        if (enemyStatusBar != null && enemy != null) enemyStatusBar.Refresh(enemy);

        RefreshSuitHud();
        RefreshDestinyHud();
        UpdateHpBars();
        if (enemySlots.Count > 0) RefreshEnemySlots();
        else RefreshEnemyImage();
        UpdateTurnCount();
    }

    private void RefreshRelics()
    {
        if (battleManager == null) return;

        var runData = battleManager.GetRunData();
        if (runData == null) return;

        // 先清空所有槽位
        foreach (var slot in relicSlots)
        {
            if (slot != null)
                slot.Clear();
        }

        // 填充拥有的遗物
        for (int i = 0; i < runData.RelicIds.Count && i < relicSlots.Length; i++)
        {
            var relicData = ConfigLoader.GetRelic(runData.RelicIds[i]);
            if (relicData != null && relicSlots[i] != null)
                relicSlots[i].SetRelic(relicData);
        }
    }

    private void RefreshPileCounts()
    {
        if (battleManager == null) return;

        int deck = battleManager.GetDeckCount();
        int discard = battleManager.GetDiscardCount();

        if (deckCountText != null)
        {
            // 没单独指定弃牌堆文本时，退化为合并显示
            deckCountText.text = discardCountText != null ? $"牌堆: {deck}" : $"牌堆: {deck}   弃牌: {discard}";
        }
        if (discardCountText != null)
            discardCountText.text = $"弃牌: {discard}";
    }

    // ===== 血条 / 护盾图标 / 回合数 =====

    private Sprite shieldIconSprite;
    private bool shieldIconLoaded;

    private Sprite[] selectionFramesCache;
    private bool selectionFramesLoaded;

    /// <summary>选中提示框的两帧（Battle/EnemySelection）</summary>
    private Sprite[] GetSelectionFrames()
    {
        if (!selectionFramesLoaded)
        {
            selectionFramesLoaded = true;
            var all = Res.LoadAll<Sprite>(selectionSpritePath);
            if (all != null && all.Length > 0)
            {
                // 按名字排序，保证 EnemySelection_0 → EnemySelection_1 的播放顺序
                System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
                selectionFramesCache = all;
            }
            else
            {
                Debug.LogWarning($"[BattlePanel] 没找到选择框图集: Resources/{selectionSpritePath}");
            }
        }
        return selectionFramesCache;
    }

    private Sprite GetShieldIconSprite()
    {
        if (!shieldIconLoaded)
        {
            shieldIconLoaded = true;

            // 留空时用默认图：Resources/Battle/DefenseIcon（玩家和敌人共用）
            string path = string.IsNullOrEmpty(shieldIconPath) ? "Battle/DefenseIcon" : shieldIconPath;
            shieldIconSprite = Res.Load<Sprite>(path);
            if (shieldIconSprite == null)
                Debug.LogWarning($"[BattlePanel] 找不到护盾图标: Resources/{path}");
        }
        return shieldIconSprite;
    }

    private Sprite trailSpriteCache;
    private bool trailSpriteLoaded;

    private Sprite GetTrailSprite()
    {
        if (cardTrailSprite != null) return cardTrailSprite;
        if (!trailSpriteLoaded)
        {
            trailSpriteLoaded = true;
            if (!string.IsNullOrEmpty(cardTrailSpritePath))
                trailSpriteCache = Res.Load<Sprite>(cardTrailSpritePath);
        }
        return trailSpriteCache;
    }

    private Sprite[] trailFramesCache;
    private bool trailFramesLoaded;

    private Sprite[] GetTrailFrames()
    {
        if (cardTrailFrames != null && cardTrailFrames.Length > 0) return cardTrailFrames;

        if (!trailFramesLoaded)
        {
            trailFramesLoaded = true;
            if (!string.IsNullOrEmpty(cardTrailFramesPath))
            {
                var loaded = Res.LoadAll<Sprite>(cardTrailFramesPath);
                if (loaded != null && loaded.Length > 0)
                {
                    System.Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
                    trailFramesCache = loaded;
                }
            }
        }
        return trailFramesCache;
    }

    /// <summary>把 shieldIconPath 指定的 Sprite 应用到两个护盾图标上（Inspector 里也可直接赋值）</summary>
    private void ApplyShieldIcon()
    {
        var sprite = GetShieldIconSprite();
        if (sprite == null) return;
        if (playerShieldIcon != null) playerShieldIcon.sprite = sprite;
        if (enemyShieldIcon != null) enemyShieldIcon.sprite = sprite;
    }

    private static Sprite runtimeWhiteSprite;

    private static Sprite GetRuntimeWhiteSprite()
    {
        if (runtimeWhiteSprite == null)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            runtimeWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
            runtimeWhiteSprite.name = "RuntimeWhite";
        }
        return runtimeWhiteSprite;
    }

    /// <summary>
    /// 配置血条 Image：若 Source Image 留空则用运行时 1x1 白图，并强制 Filled/Horizontal/Left。
    /// （填充条必须用无边框的纯色矩形，带边框/透明的图会显示异常）
    /// </summary>
    private void SetupHpBar(Image bar, Color defaultColor)
    {
        if (bar == null) return;

        if (bar.sprite == null)
        {
            bar.sprite = GetRuntimeWhiteSprite();
            bar.color = defaultColor;
        }

        bar.type = Image.Type.Filled;
        bar.fillMethod = Image.FillMethod.Horizontal;
        bar.fillOrigin = (int)Image.OriginHorizontal.Left;
        HealthBarFrame.Apply(bar, bar == enemyHpFill);
    }

    private void EnsureTurnCount()
    {
        if (turnCountText != null) return;

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var go = new GameObject("TurnCountText", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        turnCountText = go.AddComponent<TextMeshProUGUI>();
        if (font != null) turnCountText.font = font;
        turnCountText.fontSize = 24;
        turnCountText.alignment = TextAlignmentOptions.Center;
        turnCountText.color = Color.white;
        var rt = turnCountText.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, 0f);
        rt.sizeDelta = new Vector2(900f, 40f);
    }

    private void UpdateHpBars()
    {
        if (battleManager == null) return;
        var player = battleManager.GetPlayer();
        if (player == null) return;

        if (playerHpFill != null)
            HealthBarFrame.SetValue(playerHpFill, player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 0f);

        UpdateShield(playerDefenseText, playerShieldIcon, player.Defense);

        // 敌方：开局没选中目标时也要把旧显示清成 0，
        // 否则上一场战斗的防御数值会残留在图标/文字上（看起来像防御延续了）
        var enemy = battleManager.GetEnemy();
        if (enemy != null)
        {
            if (enemyHpFill != null)
                HealthBarFrame.SetValue(enemyHpFill, enemy.MaxHp > 0 ? (float)enemy.CurrentHp / enemy.MaxHp : 0f);
            UpdateShield(enemyDefenseText, enemyShieldIcon, enemy.Defense);
        }
        else
        {
            HealthBarFrame.SetValue(enemyHpFill, 0f);
            UpdateShield(enemyDefenseText, enemyShieldIcon, 0);
        }
    }

    /// <summary>护盾显示：防御 > 0 时才显示图标与数字；为 0 时两者都隐藏</summary>
    private void UpdateShield(TextMeshProUGUI text, Image icon, int defense)
    {
        bool show = defense > 0;

        if (icon != null)
        {
            var sprite = GetShieldIconSprite();
            if (sprite != null) icon.sprite = sprite;
            icon.enabled = show;
        }

        if (text != null)
        {
            text.enabled = show;
            if (show)
                text.text = icon != null ? defense.ToString() : $"防御: {defense}";
        }
    }

    private void UpdateTurnCount()
    {
        if (turnCountText == null || battleManager == null) return;
        if (!string.IsNullOrEmpty(tutorialProgress)) { turnCountText.text = tutorialProgress; return; }

        var rd = battleManager.GetRunData();
        int act = rd != null ? rd.actId : 1;
        int battleNo = rd != null ? rd.battleIndex : 0;
        int total = RunDirector.Instance != null ? RunDirector.Instance.GetActTotalBattles() : 7;

        // Boss：RunData.isBossBattle，或敌方里有 Boss
        bool boss = rd != null && rd.isBossBattle;
        if (!boss && battleManager.GetEnemyDatas() != null)
        {
            foreach (var e in battleManager.GetEnemyDatas())
                if (e != null && e.isBoss) { boss = true; break; }
        }

        // 第X章  进度：1/7  普通/精英  第R回合；Boss 时进度显示 Boss
        string progress = boss ? "Boss" : $"{battleNo}/{total}";
        string type = boss ? "" : (battleManager.IsElite ? "  精英" : "  普通");
        turnCountText.text = $"第{CnNumber(act)}章  进度：{progress}{type}  第{battleManager.TurnsElapsed}回合";
    }

    /// <summary>章节用的中文数字（1~10，其余回退阿拉伯数字）</summary>
    private static string CnNumber(int n)
    {
        string[] d = { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九", "十" };
        if (n >= 0 && n <= 10) return d[n];
        return n.ToString();
    }

    private readonly Dictionary<CardData, CardUI> cardUis = new Dictionary<CardData, CardUI>();

    // 正在播放"落地"动画、但还没创建真实牌的牌（防止刷新把同一张牌重复批处理）
    private readonly HashSet<CardData> pendingLanding = new HashSet<CardData>();

    // 每张手牌上一次的附魔 ID 快照（用于检测"新增附魔"→播放特效）
    private readonly Dictionary<CardData, HashSet<int>> enchantSnapshot = new Dictionary<CardData, HashSet<int>>();

    // 正在运行的抽牌批次数量（供「等抽牌动画播完」使用）
    private int drawBatchesRunning;

    private void RefreshCocoonBorders()
    {
        foreach (var pair in cardUis)
            if (pair.Value != null) pair.Value.SetCocoonBound(ShowCocoonBorder(pair.Key));
    }

    private bool ShowCocoonBorder(CardData card) =>
        battleManager != null && !battleManager.IsBattleOver &&
        battleManager.CocoonBindingActive && battleManager.IsCocoonMarked(card);

    private void RefreshHandCards()
    {
        var handArea = battleManager.GetHandArea();
        // 保留的手牌和临时变色都可能不改变手牌版本号。
        if (battleManager.CocoonBindingActive) RefreshCocoonBorders();

        // 版本号检测，避免重复刷新
        if (handArea.Version == lastHandVersion) return;
        lastHandVersion = handArea.Version;

        var current = new HashSet<CardData>(handArea.HandCards);

        // 1) 移除已不在手牌里的卡（先脱离父级再销毁，避免延迟销毁被计入 childCount）
        var removed = new List<CardData>();
        foreach (var kv in cardUis)
            if (!current.Contains(kv.Key)) removed.Add(kv.Key);
        foreach (var card in removed)
        {
            var ui = cardUis[card];
            cardUis.Remove(card);
            enchantSnapshot.Remove(card);
            if (ui != null)
            {
                handTargets.Remove(ui);
                handMoves.Remove(ui);
                ui.transform.SetParent(null, false);
                Destroy(ui.gameObject);
            }
        }

        // 记录当前（可能正在动画中的）位置，作为挪动起点
        var beforePos = new Dictionary<CardUI, Vector2>();
        foreach (var kv in cardUis)
            if (kv.Value != null) beforePos[kv.Value] = ((RectTransform)kv.Value.transform).anchoredPosition;

        // 2) 新增的牌：先不创建 UI（落地时才创建），只按抽牌顺序记下来
        var ordered = new List<CardData>();
        var handSet = new HashSet<CardData>(handArea.HandCards);
        var drawOrder = battleManager != null ? battleManager.LastDrawOrder : null;
        if (drawOrder != null)
            foreach (var c in drawOrder)
                if (c != null && handSet.Contains(c) && !cardUis.ContainsKey(c) && !pendingLanding.Contains(c) && !ordered.Contains(c))
                    ordered.Add(c);
        foreach (var card in handArea.HandCards)
            if (!cardUis.ContainsKey(card) && !pendingLanding.Contains(card) && !ordered.Contains(card))
                ordered.Add(card);

        var newCards = new List<CardData>(ordered);

        // 3) 按手牌顺序排列
        for (int i = 0; i < handArea.HandCards.Count; i++)
        {
            if (cardUis.TryGetValue(handArea.HandCards[i], out var ui) && ui != null)
                ui.transform.SetSiblingIndex(i);
        }

        // 4) 手动算出目标位置（居中向两边展开）
        UpdateHandLayoutTargets();

        // 出牌后的抽牌：等投射物命中后再播抽牌动画
        bool deferDraws = activeProjectiles > 0;

        // 5) 新牌：不预创建 UI，交给批量动画（落地时创建并实时定位）
        if (newCards.Count > 0)
        {
            var drawReqs = new List<DrawReq>();
            foreach (var card in newCards) { drawReqs.Add(new DrawReq { card = card }); pendingLanding.Add(card); }

            if (deferDraws)
            {
                var reqsCap = drawReqs;
                pendingDrawAnims.Add(() => PlayDrawBatch(reqsCap));
            }
            else
            {
                PlayDrawBatch(drawReqs);
            }
        }

        // 6) 已有牌：先按住原位；抽牌动画一开始，就和新牌同步缓慢挪到目标位置
        foreach (var kv in cardUis)
        {
            var ui = kv.Value;
            if (ui == null) continue;
            if (newCards.Contains(kv.Key)) continue;

            var rt = (RectTransform)ui.transform;
            if (beforePos.TryGetValue(ui, out var bp))
                rt.anchoredPosition = bp;   // 先按回原位

            handMoves.Remove(ui);   // 取消正在进行的移动，重新排队

            if (deferDraws)
                deferredOldShift.Add(ui);            // 等投射物命中后再和新牌一起挪
            else
                QueueHandMove(ui, handShiftDelay);   // 立即和新牌一起挪
        }

        StartHandDriver();
    }

    /// <summary>投射物命中后，执行被推迟的抽牌动画与手牌挪位</summary>
    private void FlushDeferredDraws()
    {
        foreach (var ui in deferredOldShift)
            if (ui != null) QueueHandMove(ui, handShiftDelay);
        deferredOldShift.Clear();

        foreach (var a in pendingDrawAnims) a?.Invoke();
        pendingDrawAnims.Clear();

        StartHandDriver();
    }

    /// <summary>把某张牌排入移动队列：从当前位置平滑移动到 handTargets 里的目标位置</summary>
    private void QueueHandMove(CardUI ui, float delay)
    {
        if (ui == null || !handTargets.TryGetValue(ui, out var target)) return;
        var rt = (RectTransform)ui.transform;
        handMoves[ui] = new HandMove
        {
            from = rt.anchoredPosition,
            to = target,
            startTime = Time.time + Mathf.Max(0f, delay),
            duration = Mathf.Max(0.05f, handShiftDuration)
        };
    }

    // ===== 手牌位置驱动（不再让 LayoutGroup 瞬间拍回，自己平滑移动）=====

    private struct HandMove
    {
        public Vector2 from;
        public Vector2 to;
        public float startTime;
        public float duration;
    }

    private readonly Dictionary<CardUI, Vector2> handTargets = new Dictionary<CardUI, Vector2>();
    private readonly Dictionary<CardUI, HandMove> handMoves = new Dictionary<CardUI, HandMove>();
    private Coroutine handDriver;

    // 出牌后的抽牌：等投射物命中再播
    private readonly List<System.Action> pendingDrawAnims = new List<System.Action>();
    private readonly List<CardUI> deferredOldShift = new List<CardUI>();

    /// <summary>手牌单张宽度（取现有牌或预制体宽度，默认 150）</summary>
    private float HandCardWidth()
    {
        var handRt = handContainer as RectTransform;
        if (handRt != null && handRt.childCount > 0 && handRt.GetChild(0) is RectTransform rt0 && rt0.rect.width > 1f)
            return rt0.rect.width;
        if (cardPrefab != null && cardPrefab.transform is RectTransform prt && prt.rect.width > 1f)
            return prt.rect.width;
        return 150f;
    }

    /// <summary>手牌第 index 张（共 total 张）的目标锚点位置</summary>
    private Vector2 ComputeHandSlot(int index, int total)
    {
        float cardWidth = HandCardWidth();
        float maxWidth = handMaxWidth;
        if (transform is RectTransform panelRt && panelRt.rect.width > 1f)
            maxWidth = Mathf.Min(maxWidth, panelRt.rect.width - 80f);

        float spacing = total <= 1 ? 0f : Mathf.Min(handMaxSpacing, (maxWidth - total * cardWidth) / (total - 1));
        float totalWidth = total * cardWidth + (total - 1) * spacing;
        float startX = -totalWidth * 0.5f + cardWidth * 0.5f;
        return new Vector2(startX + index * (cardWidth + spacing), 0f);
    }

    private int HandIndexOf(CardData card)
    {
        var hand = battleManager != null ? battleManager.GetHandArea() : null;
        if (hand == null || card == null) return 0;
        var list = hand.HandCards;
        for (int i = 0; i < list.Count; i++) if (list[i] == card) return i;
        return 0;
    }

    /// <summary>某张牌在手牌里的目标世界坐标（按当前手牌实时算）</summary>
    private Vector3 SlotWorld(CardData card)
    {
        var handRt = handContainer as RectTransform;
        int total = battleManager != null ? battleManager.GetHandArea().HandCards.Count : 1;
        Vector2 slot = ComputeHandSlot(HandIndexOf(card), Mathf.Max(1, total));
        return handRt != null ? handRt.TransformPoint(new Vector3(slot.x, slot.y, 0f)) : handContainer.position;
    }

    /// <summary>落地时创建一张真实手牌（含点击回调）</summary>
    private CardUI CreateHandCardUi(CardData card)
    {
        if (cardPrefab == null || handContainer == null) return null;
        var cardObj = Instantiate(cardPrefab, handContainer);
        var cardUI = cardObj.GetComponent<CardUI>();
        cardUI.Init(card);
        cardUI.SetCocoonBound(ShowCocoonBorder(card));

        var cardData = card;
        cardUI.OnPress = () => BeginHandPaint(cardData);

        cardUis[card] = cardUI;
        enchantSnapshot[card] = new HashSet<int>(card.GetDisplayEnchantmentIds());
        return cardUI;
    }

    /// <summary>
    /// 手动计算手牌目标位置：以 handContainer 中心为基准，向两边展开。
    /// 基于「完整手牌」（含尚未创建 UI 的牌）计算，这样已有牌会为新牌让位。
    /// </summary>
    private void UpdateHandLayoutTargets()
    {
        var layout = handContainer.GetComponent<HorizontalLayoutGroup>();
        if (layout != null) layout.enabled = false;

        var handRt = handContainer as RectTransform;
        if (handRt == null) return;

        var hand = battleManager != null ? battleManager.GetHandArea() : null;
        if (hand == null) return;

        int n = hand.HandCards.Count;
        if (n == 0) { handTargets.Clear(); return; }

        for (int i = 0; i < n; i++)
        {
            if (!cardUis.TryGetValue(hand.HandCards[i], out var ui) || ui == null) continue;
            handTargets[ui] = ComputeHandSlot(i, n);
        }
    }

    private void StartHandDriver()
    {
        if (!isActiveAndEnabled) return;
        if (handDriver == null)
            handDriver = StartCoroutine(HandMoveRoutine());
    }

    private System.Collections.IEnumerator HandMoveRoutine()
    {
        var finished = new List<CardUI>();

        while (true)
        {
            yield return null;

            bool anyPending = false;
            finished.Clear();

            foreach (var kv in handMoves)
            {
                var ui = kv.Key;
                if (ui == null) { finished.Add(ui); continue; }

                var m = kv.Value;
                if (Time.time < m.startTime) { anyPending = true; continue; }

                var rt = (RectTransform)ui.transform;
                float t = m.duration > 0f ? Mathf.Clamp01((Time.time - m.startTime) / m.duration) : 1f;
                float e = t * t * (3f - 2f * t);
                rt.anchoredPosition = Vector2.Lerp(m.from, m.to, e);

                if (t >= 1f) finished.Add(ui);
                else anyPending = true;
            }

            foreach (var ui in finished) handMoves.Remove(ui);

            if (!anyPending)
            {
                handDriver = null;
                yield break;
            }
        }
    }

    // ===== 抽牌动画：牌堆 → 上飞 → 手牌 =====

    private void HideCard(GameObject cardObj)
    {
        if (cardObj == null) return;
        var cg = cardObj.GetComponent<CanvasGroup>();
        if (cg == null) cg = cardObj.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
    }

    /// <summary>一批要抽的牌（按抽牌顺序；落地时才创建真实牌）</summary>
    private class DrawReq { public CardData card; }

    /// <summary>批量抽牌动画：先逐张从牌堆抽到上方，全部到位并停顿后，再逐张飞进手牌。</summary>
    private void PlayDrawBatch(List<DrawReq> reqs)
    {
        if (reqs == null || reqs.Count == 0) return;
        StartCoroutine(DrawBatchTracked(reqs));
    }

    // 包裹抽牌批次：统计运行中的批次数，供「等抽牌动画播完」判断
    private System.Collections.IEnumerator DrawBatchTracked(List<DrawReq> reqs)
    {
        drawBatchesRunning++;
        yield return DrawBatchRoutine(reqs);
        drawBatchesRunning--;
    }

    private System.Collections.IEnumerator DrawBatchRoutine(List<DrawReq> reqs)
    {
        if (reqs == null || reqs.Count == 0) yield break;

        // 兜底：没有牌堆锚点就直接落地
        if (!isActiveAndEnabled || cardPrefab == null || damageTextContainer == null ||
            !TryGetDeckWorldPosition(out var deckWorld))
        {
            foreach (var r in reqs) LandCard(r.card);
            SyncHandSiblingOrder();
            UpdateHandLayoutTargets();
            StartHandDriver();
            yield break;
        }

        int n = reqs.Count;
        float stagger = Mathf.Max(0f, drawAnimStagger);
        var ghosts = new RectTransform[n];

        // ===== 阶段 1：逐张「生成」并从各自来源（牌堆 / 弃牌堆）抽到上方 =====
        int createdA = 0, arrivedA = 0;
        for (int i = 0; i < n; i++)
        {
            var r = reqs[i];
            bool fromDiscard = battleManager != null && battleManager.ConsumeFromDiscard(r.card);
            Vector3 startWorld = (fromDiscard && TryGetDiscardWorldPosition(out var dw)) ? dw : deckWorld;
            Vector3 stage = startWorld + new Vector3(0f, drawFlyUpHeight, 0f);   // 按各自来源的上方（同类会叠在一起）

            var ghost = CreateGhost(r.card);   // 这一张现在才生成
            if (ghost != null)
            {
                ghosts[i] = ghost;
                ghost.position = startWorld;
                createdA++;
                StartCoroutine(MoveGhost(ghost, startWorld, stage, drawFlyUpDuration, false, () => arrivedA++));
                AudioManager.Instance?.Play(Sfx.Draw, 1f, 1f + i * 0.03f);   // 每张抽出时播放
            }

            if (i < n - 1 && stagger > 0f) yield return new WaitForSeconds(stagger);   // 下一张稍后再生成
        }

        while (arrivedA < createdA) yield return null;

        // 本次抽牌全部抽出后，停顿一下再飞进手牌
        if (drawPauseDuration > 0f) yield return new WaitForSeconds(drawPauseDuration);

        // ===== 阶段 2：逐张从上方飞进手牌（落地时创建真实牌并实时定位）=====
        int createdB = 0, arrivedB = 0;
        for (int i = 0; i < n; i++)
        {
            var ghost = ghosts[i];
            if (ghost == null) continue;

            var r = reqs[i];
            int idxB = i;
            Vector3 from = ghost.position;
            Vector3 target = SlotWorld(r.card);
            createdB++;
            StartCoroutine(MoveGhost(ghost, from, target, drawFlyToHandDuration, true, () =>
            {
                if (ghost != null) Destroy(ghost.gameObject);
                LandCard(r.card);   // 落地时才创建真实牌
                AudioManager.Instance?.Play(Sfx.CardLand, 1f, 1f + idxB * 0.03f);
                arrivedB++;
            }));

            if (i < n - 1 && stagger > 0f) yield return new WaitForSeconds(stagger);
        }

        while (arrivedB < createdB) yield return null;

        SyncHandSiblingOrder();
        UpdateHandLayoutTargets();
        StartHandDriver();
    }

    /// <summary>某张牌「落地」：即时创建真实手牌、按当前手牌实时算位置并弹一下</summary>
    private void LandCard(CardData card)
    {
        if (card == null) return;
        pendingLanding.Remove(card);
        if (cardUis.ContainsKey(card)) return;   // 已在手牌：防止重复创建

        var ui = CreateHandCardUi(card);
        if (ui == null) return;

        var rt = (RectTransform)ui.transform;
        int total = battleManager != null ? battleManager.GetHandArea().HandCards.Count : 1;
        rt.anchoredPosition = ComputeHandSlot(HandIndexOf(card), Mathf.Max(1, total));   // 落地实时算位置
        // 逐张落地时如果各自 SetSiblingIndex(手牌下标)，因还有牌未落地、childCount 不足会被 clamp，
        // 造成层序错乱（右边的牌被左边的牌压住）。改为按完整手牌顺序统一同步层级。
        SyncHandSiblingOrder();
        handTargets[ui] = rt.anchoredPosition;

        StartCoroutine(PopRoutine(rt));
        UpdateHandLayoutTargets();   // 让已有牌重新为它让位/归位
    }

    /// <summary>按手牌顺序统一同步所有已创建手牌的层级（sibling index），从底到顶依次设置。</summary>
    private void SyncHandSiblingOrder()
    {
        if (handContainer == null) return;
        var hand = battleManager != null ? battleManager.GetHandArea() : null;
        if (hand == null) return;
        var list = hand.HandCards;
        for (int i = 0; i < list.Count; i++)
        {
            if (cardUis.TryGetValue(list[i], out var ui) && ui != null)
                ui.transform.SetSiblingIndex(i);
        }
    }

    private RectTransform CreateGhost(CardData card)
    {
        if (cardPrefab == null || damageTextContainer == null) return null;
        var ghost = Instantiate(cardPrefab, damageTextContainer);
        ghost.name = "DrawGhost";
        ghost.transform.SetAsLastSibling();
        var ui = ghost.GetComponent<CardUI>();
        if (ui != null) { ui.Init(card); ui.enabled = false; }
        foreach (var g in ghost.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        var rt = ghost.GetComponent<RectTransform>();
        if (rt != null) rt.localScale = Vector3.one;
        return rt;
    }

    private void RevealCard(CardUI ui)
    {
        if (ui == null) return;
        var cg = ui.GetComponent<CanvasGroup>();
        if (cg == null) cg = ui.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 1f;
        cg.blocksRaycasts = true;
    }

    private System.Collections.IEnumerator MoveGhost(RectTransform ghost, Vector3 from, Vector3 to, float duration, bool smoothStep, System.Action onArrive)
    {
        if (ghost == null) { onArrive?.Invoke(); yield break; }

        float dur = Mathf.Max(0.01f, duration);
        float e = 0f;
        while (e < dur && ghost != null)
        {
            e += Time.deltaTime;
            float t = Mathf.Clamp01(e / dur);
            float s = smoothStep ? (t * t * (3f - 2f * t)) : (1f - Mathf.Pow(1f - t, 2f));   // 上飞=原版缓动；进手牌=smoothstep
            ghost.position = Vector3.Lerp(from, to, s);
            yield return null;
        }
        if (ghost != null) ghost.position = to;
        onArrive?.Invoke();
    }

    private bool TryGetDeckWorldPosition(out Vector3 world)
    {
        world = Vector3.zero;
        if (deckPileAnchor != null) { world = deckPileAnchor.position; return true; }
        if (deckCountText != null) { world = deckCountText.transform.position; return true; }
        return false;
    }

    private bool TryGetDiscardWorldPosition(out Vector3 world)
    {
        world = Vector3.zero;
        if (discardPileAnchor != null) { world = discardPileAnchor.position; return true; }
        if (discardCountText != null) { world = discardCountText.transform.position; return true; }
        return TryGetDeckWorldPosition(out world);
    }

    // （旧的单张抽牌动画 SimpleFadeIn / DrawFlyRoutine 已由批量两段式 DrawBatchRoutine 取代）

    private System.Collections.IEnumerator PopRoutine(RectTransform rt)
    {
        Vector3 baseScale = rt.localScale;
        const float duration = 0.12f;
        float elapsed = 0f;
        while (elapsed < duration && rt != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float s = t < 0.5f
                ? Mathf.Lerp(1f, drawArrivePopScale, t / 0.5f)
                : Mathf.Lerp(drawArrivePopScale, 1f, (t - 0.5f) / 0.5f);
            rt.localScale = baseScale * s;
            yield return null;
        }
        if (rt != null) rt.localScale = baseScale;
    }

    // --- 出牌飞行演出 ---

    private void OnPlayClicked()
    {
        if (battleManager == null) return;

        // 正在用升/降格药水选牌：先选牌，别出牌
        if (battleManager.Potions.HasPendingRankShift) return;

        // 不能出牌（牌型无效 / 被禁锢 / 割裂 / 封禁花色）时不做任何事
        if (!battleManager.CanPlaySelection(out var reason))
        {
            Debug.Log($"[出牌失败] {reason}");
            AudioManager.Instance?.Play(Sfx.Error);
            return;
        }

        AudioManager.Instance?.Play(Sfx.CardPlay);

        var selected = battleManager.GetHandArea().GetSelectedCards();
        if (selected != null && selected.Count > 0)
            SpawnPlayProjectiles(selected);

        // 有特效飞出去时，等它打到敌人再结算胜利
        battleManager.SetDeferBattleEnd(activeProjectiles > 0);

        // 「搜寻」只能取「出牌之前」就在弃牌堆里的牌，所以先做快照
        var discardBeforePlay = battleManager.GetDiscardCards();

        if (battleManager.TryPlayCards()) ResetHandPreview();

        // 附魔「搜寻」：从弃牌堆选一张牌回手（已经击杀敌人就不再弹）
        if (battleManager.PendingSearchCount > 0 && !battleManager.IsBattleOver)
            OpenDiscardPicker(discardBeforePlay);
    }

    private void OpenDiscardPicker(List<CardData> pool)
    {
        if (battleManager == null || UIManager.Instance == null) return;

        // 只显示出牌前就在弃牌堆、且现在仍在弃牌堆里的牌
        var available = pool != null
            ? pool.FindAll(c => battleManager.IsInDiscard(c))
            : battleManager.GetDiscardCards();
        if (available.Count == 0) return;

        var panel = UIManager.Instance.ShowPanel<DiscardPickerPanel>();
        panel?.ShowPicker("从弃牌堆选一张牌回到手牌", available, card =>
        {
            battleManager.MoveDiscardToHand(card);
            if (battleManager.PendingSearchCount > 0) OpenDiscardPicker(pool);
        });
    }

    private CardUI FindCardUI(CardData card)
    {
        if (handContainer == null) return null;
        for (int i = 0; i < handContainer.childCount; i++)
        {
            var ui = handContainer.GetChild(i).GetComponent<CardUI>();
            if (ui != null && ui.GetCardData() == card) return ui;
        }
        return null;
    }

    /// <summary>强制刷新手牌 UI（作弊/改造/外部修改附魔后用）</summary>
    public void ForceRefreshHand()
    {
        // 检测本帧「新增附魔」的手牌 → 播放紫光 + 放大缩小特效
        foreach (var kv in cardUis)
        {
            var card = kv.Key;
            var ui = kv.Value;
            if (card == null || ui == null) continue;

            var current = new HashSet<int>(card.GetDisplayEnchantmentIds());
            if (enchantSnapshot.TryGetValue(card, out var prev))
            {
                bool gained = false;
                foreach (var id in current)
                    if (!prev.Contains(id)) { gained = true; break; }
                if (gained && !card.IsPolluted) StartCoroutine(EnchantFxRoutine(ui));
            }
            enchantSnapshot[card] = current;
        }

        // 现有牌的附魔/花色可能变了，逐个刷新显示（不重建对象，避免打断动画）
        foreach (var kv in cardUis)
        {
            if (kv.Value != null)
            {
                kv.Value.RefreshArtwork();
                kv.Value.RefreshEnchantmentDisplay();
            }
        }
        lastHandVersion = -1;
        RefreshHandCards();
        UpdateSelectionVisuals();
        UpdateButtonStates();
    }

    /// <summary>获得附魔时：牌闪一下紫光 + 放大再缩小</summary>
    private System.Collections.IEnumerator EnchantFxRoutine(CardUI ui)
    {
        if (ui == null) yield break;
        var rt = ui.transform as RectTransform;
        if (rt == null) yield break;

        // 紫色覆盖层（放在最上层，随牌缩放）
        var glowGo = new GameObject("EnchantGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var grt = (RectTransform)glowGo.transform;
        grt.SetParent(rt, false);
        grt.anchorMin = Vector2.zero;
        grt.anchorMax = Vector2.one;
        grt.offsetMin = Vector2.zero;
        grt.offsetMax = Vector2.zero;
        grt.SetAsLastSibling();
        var glow = glowGo.GetComponent<Image>();
        glow.raycastTarget = false;
        glow.color = new Color(0.65f, 0.35f, 1f, 0f);

        Vector3 baseScale = rt.localScale;
        float duration = Mathf.Max(0.05f, enchantFxDuration);
        float elapsed = 0f;
        while (elapsed < duration && rt != null && !ui.GetCardData().IsPolluted)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // 放大再缩小
            float s = t < 0.5f
                ? Mathf.Lerp(1f, enchantFxPopScale, t / 0.5f)
                : Mathf.Lerp(enchantFxPopScale, 1f, (t - 0.5f) / 0.5f);
            rt.localScale = baseScale * s;

            // 紫光快速亮起再淡出
            var c = glow.color;
            c.a = Mathf.Sin(t * Mathf.PI) * 0.7f;
            glow.color = c;

            yield return null;
        }

        if (rt != null) rt.localScale = baseScale;
        if (glowGo != null) Destroy(glowGo);
    }

    // ===== 手牌拖选：按下即选，按住时扫过的牌一起选 / 一起取消 =====
    private bool handPainting;
    private bool handPaintTarget;
    private CardData lastPaintCard;

    private void BeginHandPaint(CardData card)
    {
        if (battleManager == null || card == null) return;

        // 药水改造待选：按下即应用，不进入拖选
        if (battleManager.Potions.HasPendingRankShift)
        {
            battleManager.Potions.ApplyPendingRankShift(card);
            HideRankShiftOverlay();
            return;
        }

        var hand = battleManager.GetHandArea();
        bool wasSelected = hand.GetSelectedCards().Contains(card);

        handPaintTarget = !wasSelected;   // 按未选的 → 选；按已选的 → 取消
        handPainting = true;

        // 桌面拖选时抑制 tooltip；手机需要边拖边看详情，所以不抑制
        if (!PlatformUtil.IsMobile)
            CardUI.GlobalPainting = true;

        ApplyPaintToCard(card);

        if (PlatformUtil.IsMobile)
        {
            lastPaintCard = card;
            FindCardUI(card)?.ShowTooltipNow();
        }
    }

    private void ApplyPaintToCard(CardData card)
    {
        if (battleManager == null || card == null) return;
        var hand = battleManager.GetHandArea();
        bool selected = hand.GetSelectedCards().Contains(card);
        if (selected == handPaintTarget) return;
        hand.ToggleSelect(card);
        battleManager.OnCardSelectionChanged();
    }

    private void Update()
    {
        if (!handPainting) return;

        if (!Input.GetMouseButton(0))
        {
            handPainting = false;
            CardUI.GlobalPainting = false;
            if (PlatformUtil.IsMobile)
            {
                lastPaintCard = null;
                TooltipManager.Instance?.Hide();
            }
            return;
        }

        // 按住移动：把指针当前扫到的牌设成这次拖选的目标状态
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return;
        var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = Input.mousePosition };
        var results = new List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(ped, results);
        foreach (var r in results)
        {
            var card = r.gameObject.GetComponentInParent<CardUI>();
            if (card != null)
            {
                var cd = card.GetCardData();
                ApplyPaintToCard(cd);
                if (PlatformUtil.IsMobile && cd != lastPaintCard)
                {
                    lastPaintCard = cd;
                    card.ShowTooltipNow();
                }
                break;
            }
        }
    }

    private void OnDisable()
    {
        HideTurnPrompt();
        handPainting = false;
        lastPaintCard = null;
        CardUI.GlobalPainting = false;
    }

    /// <summary>在重抽按钮下方显示剩余次数的小绿点（用掉一次就少一个）。</summary>
    private void UpdateMulliganDots(int remaining)
    {
        if (mulliganButton == null) return;

        const float dotSize = 14f;
        const float gap = 10f;
        int show = Mathf.Max(0, remaining);
        float totalWidth = show > 0 ? show * dotSize + (show - 1) * gap : 0f;

        // 需要更多点就补
        while (mulliganDots.Count < show)
        {
            var go = new GameObject("MulliganDot", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(mulliganButton.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(dotSize, dotSize);
            var img = go.GetComponent<Image>();
            img.sprite = GetRuntimeCircleSprite();
            img.color = new Color(0.4f, 0.95f, 0.45f, 1f);
            img.raycastTarget = false;
            mulliganDots.Add(img);
        }

        for (int i = 0; i < mulliganDots.Count; i++)
        {
            var dot = mulliganDots[i];
            if (dot == null) continue;
            bool active = i < show;
            dot.gameObject.SetActive(active);
            if (!active) continue;

            var rt = (RectTransform)dot.transform;
            float x = -totalWidth * 0.5f + dotSize * 0.5f + i * (dotSize + gap);
            rt.anchoredPosition = new Vector2(x, -6f);
        }
    }

    private void UpdateSelectionVisuals()
    {
        if (battleManager == null) return;

        var selectedCards = battleManager.GetHandArea().GetSelectedCards();
        var selectedSet = new HashSet<CardData>(selectedCards);

        for (int i = 0; i < handContainer.childCount; i++)
        {
            var cardUI = handContainer.GetChild(i).GetComponent<CardUI>();
            if (cardUI != null)
            {
                bool selected = selectedSet.Contains(cardUI.GetCardData());
                cardUI.SetSelected(selected);
            }
        }
    }

    private string previewContent = "";

    private void LayoutHandPreview()
    {
        if (effectPreviewText == null || handTypeText == null) return;
        var panel = (RectTransform)transform;
        // 敌人槽位下沿到玩家状态图标上沿，后者会随底部安全区上移。
        float top = enemyAnchor.y - enemyUnitHeight * 0.5f;
        float bottom = playerStatusBar != null ? Rt(playerStatusBar).localPosition.y + 36f : -89f;
        float height = Mathf.Max(1f, top - bottom);
        float centerY = (top + bottom) * 0.5f;

        // 两侧各为命格和花色命运保留 380，牌型占左列，效果使用余下宽度。
        float halfWidth = Mathf.Min(640f, panel.rect.width * 0.5f - 392f);
        halfWidth = Mathf.Max(160f, halfWidth);
        float typeWidth = Mathf.Min(240f, halfWidth * 0.55f);
        var typeRect = handTypeText.rectTransform;
        typeRect.sizeDelta = new Vector2(typeWidth, Mathf.Min(50f, height));
        typeRect.anchoredPosition = new Vector2(-halfWidth + typeWidth * 0.5f, centerY);
        float left = -halfWidth + typeWidth + 20f;
        var effectRect = effectPreviewText.rectTransform;
        effectRect.sizeDelta = new Vector2(halfWidth - left, height);
        effectRect.anchoredPosition = new Vector2((left + halfWidth) * 0.5f, centerY);
        foreach (var label in new[] { handTypeText, effectPreviewText })
        {
            label.enableAutoSizing = true;
            label.fontSizeMax = 35f;
            label.fontSizeMin = 10f;
            label.enableWordWrapping = false;
            label.alignment = TextAlignmentOptions.Center;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
        }
        SetEffectPreview(previewContent);
    }

    private void SetEffectPreview(string content)
    {
        if (effectPreviewText == null) return;
        previewContent = content.TrimEnd('\n', '\r');
        var lines = previewContent.Split('\n');
        var area = effectPreviewText.rectTransform.rect;
        if (lines.Length * 32f <= area.height || lines.Length == 1)
        {
            effectPreviewText.text = previewContent;
            return;
        }

        // 空间不足时先并排放置完整的短效果，再由 TMP 对整块文字等比缩小。
        const string separator = "  ·  ";
        // 试排不同的字号，找出能同时容纳所有完整效果的最大字号。
        var widths = new float[lines.Length];
        for (int i = 0; i < lines.Length; i++)
            widths[i] = effectPreviewText.GetPreferredValues(lines[i]).x;
        float gap = effectPreviewText.GetPreferredValues(separator).x;
        float limit;
        for (float size = effectPreviewText.fontSizeMax; ; size -= 1f)
        {
            limit = area.width * effectPreviewText.fontSizeMax / size;
            int rows = 1;
            float row = 0f;
            foreach (float width in widths)
            {
                if (width > limit) { rows = int.MaxValue; break; }
                if (row + width > limit) { rows++; row = 0f; }
                row += width + gap;
            }
            if (rows * 1.15f * size <= area.height || size <= effectPreviewText.fontSizeMin) break;
        }
        var result = new System.Text.StringBuilder();
        float used = 0f;
        for (int i = 0; i < lines.Length; i++)
        {
            float width = widths[i];
            if (used > 0f && used + gap + width > limit)
            {
                result.Append('\n');
                used = 0f;
            }
            if (used > 0f) { result.Append(separator); used += gap; }
            result.Append(lines[i]);
            used += width;
        }
        effectPreviewText.text = result.ToString();
    }

    private void ResetHandPreview()
    {
        if (handTypeText != null) handTypeText.text = "无有效牌型";
        SetEffectPreview("未选择手牌");
    }

    private void UpdatePreview(HandTypeResult preview = null)
    {
        if (battleManager == null) return;

        bool hasSel = battleManager.GetHandArea().GetSelectedCards().Count > 0;
        if (!hasSel)
        {
            ResetHandPreview();
            return;
        }

        if (preview == null)
            preview = battleManager.GetHandArea().PreviewHandType();

        // 有选牌但被诅咒/封禁拦住时，直接提示原因
        if (hasSel && !battleManager.CanPlaySelection(out var blockReason))
        {
            handTypeText.text = preview.IsValid ? HandTypeNames.Full(preview.type) : "无有效牌型";
            SetEffectPreview(string.IsNullOrEmpty(blockReason) ? "" : $"<color=#FF6B6B>{blockReason}</color>");
            return;
        }

        if (preview.IsValid)
        {
            handTypeText.text = HandTypeNames.Full(preview.type);

            int predictedDamage = battleManager.PreviewSelectedDamage();
            string effectStr = "";
            if (predictedDamage > 0)
                effectStr += $"<color=#FF0000>预计伤害 {predictedDamage}</color>\n";

            // 用完整预览（含出牌加成与纯数值附魔），这样额外抽牌/防御/治疗也会体现
            var effects = battleManager.PreviewSelectedEffects();
            if (effects != null)
            {
                foreach (var e in effects)
                {
                    // 基础伤害已被「预计伤害」（含各种加成）取代，避免两个数字打架
                    if (e.effectType == HandEffectTable.EffectType.Damage && predictedDamage > 0)
                        continue;
                    effectStr += e.description + "\n";
                }
            }
            SetEffectPreview(effectStr);
        }
        else
        {
            handTypeText.text = "无有效牌型";
            SetEffectPreview("");
        }
    }

    private void UpdateButtonStates()
    {
        if (battleManager == null) return;

        var handArea = battleManager.GetHandArea();
        bool hasSelected = handArea.GetSelectedCards().Count > 0;
        bool inMulliganPhase = battleManager.IsPlayerTurn && !battleManager.IsBattleOver && !battleManager.HasUsedMulligan;
        bool canAct = battleManager.CanPlayerAct; // 新增：是否可操作

        // 出牌按钮：牌型有效，且不受诅咒（禁锢/割裂）或封禁花色限制
        bool canPlay = battleManager.CanPlaySelection(out _);
        playButton.interactable = canPlay && battleManager.IsPlayerTurn && canAct;

        // 结束回合按钮：玩家回合且游戏未结束且可操作
        endTurnButton.interactable = battleManager.IsPlayerTurn && !battleManager.IsBattleOver && canAct;

        // 重抽按钮：重抽阶段且选中了牌，且选中的牌里没有被茧缚标记的花色
        var selectedForMulligan = handArea.GetSelectedCards();
        bool hasMarkedSelected = selectedForMulligan.Exists(c => battleManager.IsCocoonMarked(c));
        bool tooManyForMulligan = selectedForMulligan.Count > battleManager.MaxMulliganCards;
        bool canMulligan = inMulliganPhase && hasSelected && !hasMarkedSelected && !tooManyForMulligan;
        mulliganButton.interactable = canMulligan;
        if (mulliganButtonText != null)
        {
            if (battleManager.MulligansRemaining <= 0) mulliganButtonText.text = "次数耗尽";
            else if (hasMarkedSelected) mulliganButtonText.text = "茧缚";
            else if (tooManyForMulligan) mulliganButtonText.text = $"最多{battleManager.MaxMulliganCards}张";
            else mulliganButtonText.text = "弃牌重抽";
        }

        UpdateMulliganDots(battleManager.MulligansRemaining);

        // 选中被茧缚标记的花色时，重抽按钮整体略微变红
        if (mulliganButton != null)
        {
            if (!mulliganColorsCached) { mulliganButtonColors = mulliganButton.colors; mulliganColorsCached = true; }

            var cb = mulliganButtonColors;
            if (hasMarkedSelected)
            {
                var dc = mulliganButtonColors.disabledColor;
                cb.disabledColor = new Color(0.95f, 0.45f, 0.45f, dc.a);
            }
            mulliganButton.colors = cb;
        }

        // 改造按钮：恰好选中 1 张且可改造（万能牌/变色/镜牌）
        if (modifyButton != null)
        {
            var selectedCards = handArea.GetSelectedCards();
            bool canModify = selectedCards.Count == 1 &&
                             (selectedCards[0].CanWildcard || selectedCards[0].CanSuitShift || selectedCards[0].CanMirror);
            modifyButton.interactable = canModify && battleManager.IsPlayerTurn && canAct;
        }

        RefreshDestinyHud();
    }

    private void OnCanPlayerActChanged(bool canAct)
    {
        UpdateButtonStates();
    }

    /// <summary>构建某个敌人意图的显示文本（供各槽位使用）</summary>
    private string BuildIntentText(BattleUnit unit, Roguelike.Data.IntentData intent)
    {
        if (intent == null || battleManager == null) return "";

        int value = (intent.type == "Attack" || intent.type == "MultiAttack" || intent.type == "Sunder" || intent.type == "HandSizeAttack")
            ? battleManager.GetIntentPreviewDamage(intent, unit)
            : intent.value;

        // 蓄力中：数值已经翻倍（GetIntentPreviewDamage 里算进去了），额外标一下让玩家看得出来
        string chargeTag = IsCharged(unit) ? " <color=#FFD24D>(蓄力×2)</color>" : "";

        switch (intent.type)
        {
            case "Attack":
                return $"<color=#FF6B6B>攻击 {value}</color>{chargeTag}";
            case "Defense":
                return $"<color=#6BCBFF>防御 {value}</color>";
            case "Buff":
            {
                string body;
                if (!string.IsNullOrEmpty(intent.description)) body = intent.description;
                else if (!string.IsNullOrEmpty(intent.status)) body = $"{StatusLabel(intent.status, value, intent.duration)}";
                else body = $"强化 {value}";
                return $"<color=#8FE388>{body}</color>";
            }
            case "MultiAttack":
                return $"<color=#FF6B6B>多重攻击 {value} x{intent.hitCount}</color>{chargeTag}";
            case "HandSizeAttack":
            {
                int hand = battleManager.GetHandArea() != null ? battleManager.GetHandArea().Count : 0;
                int hits = Mathf.Max(1, intent.hitCount);
                return $"<color=#FF6B6B>抽髓 {value} x{hits}</color> <size=78%><color=#C9B8FF>（基础{intent.value}+手牌{hand}）</color></size>{chargeTag}";
            }
            case "Debuff":
            {
                // 和 Buff 一致：填了 description 就用它
                string body = !string.IsNullOrEmpty(intent.description)
                    ? intent.description
                    : StatusLabel(intent.status, value, intent.duration);
                return $"<color=#C08CFF>{body}</color>";
            }
            case "Multi":
                return FormatMultiIntent(unit, intent);
            case "Taunt":
                return "<color=#FFD24D>嘲讽（本回合只能攻击它）</color>";
            case "Charge":
                return "<color=#FFD24D>蓄力（下次攻击伤害翻倍）</color>";
            case "Sunder":
                return $"<color=#FF9A5B>破防攻击 {value}</color>{chargeTag}";
            case "Curse":
            {
                // value = 诅咒附魔 id，hitCount = 张数
                string body = intent.description;
                if (string.IsNullOrEmpty(body))
                {
                    var curse = Roguelike.Data.ConfigLoader.GetEnchantment(intent.value);
                    string curseName = curse != null ? curse.name : $"诅咒#{intent.value}";
                    body = $"临时诅咒 {Mathf.Max(1, intent.hitCount)} 张牌（{curseName}）";
                }
                return $"<color=#C08CFF>{body}</color>";
            }
            case "Swallow":
            {
                // value = 张数
                string body = !string.IsNullOrEmpty(intent.description)
                    ? intent.description
                    : $"吞噬 {Mathf.Max(1, intent.value)} 张牌";
                return $"<color=#C08CFF>{body}</color>";
            }
            case "Burrow":
            {
                // value = 还需被攻击的次数
                string body = !string.IsNullOrEmpty(intent.description)
                    ? intent.description
                    : $"遁地（受击固定 1 点，{Mathf.Max(1, intent.value)} 次后出来）";
                return $"<color=#FFD24D>{body}</color>";
            }
            case "Summon":
            {
                // value = 敌人 id，hitCount = 数量
                string body = intent.description;
                if (string.IsNullOrEmpty(body))
                {
                    var summonData = Roguelike.Data.ConfigLoader.GetEnemy(intent.value);
                    string summonName = summonData != null ? summonData.name : $"敌人#{intent.value}";
                    body = $"召唤 {Mathf.Max(1, intent.hitCount)} 个 {summonName}";
                }
                return $"<color=#8FE388>{body}</color>";
            }
            case "HealAllies":
            {
                string body = !string.IsNullOrEmpty(intent.description)
                    ? intent.description
                    : $"全体回复 {intent.value} 生命";
                return $"<color=#8FE388>{body}</color>";
            }
            case "Special":
                return "<color=#FFD700>特殊技能</color>";
            default:
                return $"{intent.type} {value}";
        }
    }

    /// <summary>该敌人是否处于蓄力状态（下次攻击伤害翻倍）</summary>
    private static bool IsCharged(BattleUnit unit)
        => unit != null && unit.GetStatusAmount(StatusEffectType.Charge) > 0;

    /// <summary>状态名 + 层数 + 回合数（敌人意图显示用；回合数 &lt;= 0 表示无限持续，不显示）</summary>
    private static string StatusLabel(string status, int value, int duration = -1)
    {
        string name;
        if (!string.IsNullOrEmpty(status) &&
            System.Enum.TryParse(status, true, out StatusEffectType type) &&
            type != StatusEffectType.None)
        {
            name = Roguelike.StatusEffectRegistry.Name(type);
        }
        else
        {
            name = string.IsNullOrEmpty(status) ? "异常状态" : status;
        }

        string text = value > 1 ? $"{name} {value}" : name;
        if (duration > 0) text += $"（{duration}回合）";   // 无限持续不显示回合数
        return text;
    }

    /// <summary>type=Multi 的意图文本：填了 description 就用它，否则把子行动拼成「攻击 8 + 虚弱」</summary>
    private string FormatMultiIntent(BattleUnit unit, Roguelike.Data.IntentData intent)
    {
        if (intent == null) return "多重行动";

        // 描述优先（和其他意图类型一致）
        if (!string.IsNullOrEmpty(intent.description))
            return intent.description;

        if (intent.actions == null || intent.actions.Count == 0) return "多重行动";

        var parts = new List<string>();
        foreach (var a in intent.actions)
        {
            switch (a.type)
            {
                case "HandSizeAttack":
                {
                    int dmg = battleManager != null ? battleManager.GetIntentPreviewDamage(a, unit) : a.value;
                    string suffix = a.hitCount > 1 ? $" x{a.hitCount}" : "";
                    string tag = IsCharged(unit) ? " <color=#FFD24D>(蓄力×2)</color>" : "";
                    int hand = battleManager != null && battleManager.GetHandArea() != null ? battleManager.GetHandArea().Count : 0;
                    parts.Add($"<color=#FF6B6B>抽髓 {dmg}{suffix}（基础{a.value}+手牌{hand}）</color>{tag}");
                    break;
                }
                case "Attack":
                case "MultiAttack":
                {
                    int dmg = battleManager != null ? battleManager.GetIntentPreviewDamage(a, unit) : a.value;
                    string suffix = (a.type != "Attack" && a.hitCount > 1) ? $" x{a.hitCount}" : "";
                    string tag = IsCharged(unit) ? " <color=#FFD24D>(蓄力×2)</color>" : "";
                    parts.Add($"<color=#FF6B6B>攻击 {dmg}{suffix}</color>{tag}");
                    break;
                }
                case "Defense":
                    parts.Add($"<color=#6BCBFF>防御 {a.value}</color>");
                    break;
                case "Buff":
                    parts.Add($"<color=#8FE388>{StatusLabel(a.status, a.value, a.duration)}</color>");
                    break;
                case "Debuff":
                    parts.Add($"<color=#C08CFF>{StatusLabel(a.status, a.value, a.duration)}</color>");
                    break;
                case "Taunt":
                    parts.Add("<color=#FFD24D>嘲讽</color>");
                    break;
                case "Charge":
                    parts.Add("<color=#FFD24D>蓄力</color>");
                    break;
                case "Sunder":
                {
                    int sd = battleManager != null ? battleManager.GetIntentPreviewDamage(a, unit) : a.value;
                    parts.Add($"<color=#FF9A5B>破防 {sd}</color>");
                    break;
                }
                case "Curse":
                {
                    var curse = Roguelike.Data.ConfigLoader.GetEnchantment(a.value);
                    string curseName = curse != null ? curse.name : $"诅咒#{a.value}";
                    parts.Add($"<color=#C08CFF>临时诅咒 {Mathf.Max(1, a.hitCount)} 张（{curseName}）</color>");
                    break;
                }
                case "Swallow":
                    parts.Add($"<color=#C08CFF>吞噬 {Mathf.Max(1, a.value)} 张</color>");
                    break;
                case "Burrow":
                    parts.Add($"<color=#FFD24D>遁地 {Mathf.Max(1, a.value)} 次</color>");
                    break;
                case "Summon":
                {
                    var sd = Roguelike.Data.ConfigLoader.GetEnemy(a.value);
                    parts.Add($"<color=#8FE388>召唤 {Mathf.Max(1, a.hitCount)} 个 {(sd != null ? sd.name : "敌人")}</color>");
                    break;
                }
                case "HealAllies":
                    parts.Add($"<color=#8FE388>全体回复 {a.value}</color>");
                    break;
                default:
                    parts.Add(string.IsNullOrEmpty(a.type)
                        ? "<color=#FF8888>（未设置类型）</color>"
                        : (string.IsNullOrEmpty(a.description) ? a.type : a.description));
                    break;
            }
        }
        return string.Join(" + ", parts);
    }

    private void OnEnemyIntentReady()
    {
        if (battleManager == null) return;

        // 每个敌人各自显示自己的意图
        foreach (var unit in battleManager.GetEnemies())
        {
            if (unit == null || unit.IsDead) continue;
            var slot = FindSlot(unit);
            if (slot == null) continue;
            slot.SetIntent(BuildIntentText(unit, battleManager.GetIntentOf(unit)));
        }
    }

    /// <summary>当前目标变化：刷新槽位高亮 + 预览/出牌按钮（"没有选中对象"提示依赖它）</summary>
    private void OnTargetChanged()
    {
        RefreshEnemySlots();
        UpdatePreview();
        UpdateButtonStates();
    }

    /// <summary>敌人行动完毕：隐藏意图，等下次刷新再出现</summary>
    private void OnEnemyIntentHidden()
    {
        foreach (var slot in enemySlots)
            slot?.SetIntent("");
    }

    // ===== 花色命运 HUD =====

    private void EnsureSuitHud()
    {
        if (suitHudText != null) return;

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

        // 屏幕正右侧（垂直居中）的花色计数文本
        var go = new GameObject("SuitHudText", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        suitHudText = go.AddComponent<TextMeshProUGUI>();
        if (font != null) suitHudText.font = font;
        suitHudText.fontSize = 22;
        suitHudText.alignment = TextAlignmentOptions.TopRight;
        suitHudText.color = Color.white;
        var rt = suitHudText.rectTransform;
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-20f, 60f);
        rt.sizeDelta = new Vector2(360f, 140f);

        // 「命运一览」按钮
        var btnGo = new GameObject("FateButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(transform, false);
        var brt = btnGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(1f, 0.5f);
        brt.anchorMax = new Vector2(1f, 0.5f);
        brt.pivot = new Vector2(1f, 0.5f);
        brt.anchoredPosition = new Vector2(-20f, -60f);
        brt.sizeDelta = new Vector2(180f, 48f);

        var bimg = btnGo.GetComponent<Image>();
        bimg.color = new Color(0.22f, 0.24f, 0.32f, 1f);

        fateButton = btnGo.GetComponent<Button>();
        fateButton.targetGraphic = bimg;
        var colors = fateButton.colors;
        colors.highlightedColor = new Color(0.32f, 0.36f, 0.48f, 1f);
        colors.pressedColor = new Color(0.16f, 0.18f, 0.24f, 1f);
        fateButton.colors = colors;
        fateButton.onClick.AddListener(OpenFatePanel);

        var label = new GameObject("Label", typeof(RectTransform));
        label.transform.SetParent(btnGo.transform, false);
        var ltmp = label.AddComponent<TextMeshProUGUI>();
        if (font != null) ltmp.font = font;
        ltmp.text = "命运一览";
        ltmp.fontSize = 24;
        ltmp.alignment = TextAlignmentOptions.Center;
        ltmp.color = Color.white;
        var lrt = ltmp.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
    }

    private void OpenFatePanel()
    {
        if (UIManager.Instance == null || battleManager == null) return;
        var panel = UIManager.Instance.ShowPanel<FatePanel>();
        panel?.ShowFate(battleManager.GetRunData(), () => UIManager.Instance.Hide<FatePanel>());
    }

    private void EnsureModifyButton()
    {
        if (modifyButton != null) return;

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var go = new GameObject("ModifyButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-20f, -140f);
        rt.sizeDelta = new Vector2(180f, 48f);

        var img = go.GetComponent<Image>();
        img.color = new Color(0.22f, 0.24f, 0.32f, 1f);

        modifyButton = go.GetComponent<Button>();
        modifyButton.targetGraphic = img;
        var colors = modifyButton.colors;
        colors.highlightedColor = new Color(0.32f, 0.36f, 0.48f, 1f);
        colors.pressedColor = new Color(0.16f, 0.18f, 0.24f, 1f);
        modifyButton.colors = colors;
        modifyButton.onClick.AddListener(OpenCardModifier);

        var label = new GameObject("Label", typeof(RectTransform));
        label.transform.SetParent(go.transform, false);
        var ltmp = label.AddComponent<TextMeshProUGUI>();
        if (font != null) ltmp.font = font;
        ltmp.text = "改造";
        ltmp.fontSize = 24;
        ltmp.alignment = TextAlignmentOptions.Center;
        ltmp.color = Color.white;
        var lrt = ltmp.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
    }

    private void EnsurePauseButton()
    {
        if (pauseButton != null) return;

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var go = new GameObject("PauseButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-20f, -96f);
        rt.sizeDelta = new Vector2(120f, 48f);

        var img = go.GetComponent<Image>();
        img.color = new Color(0.22f, 0.24f, 0.32f, 1f);

        pauseButton = go.GetComponent<Button>();
        pauseButton.targetGraphic = img;
        var colors = pauseButton.colors;
        colors.highlightedColor = new Color(0.32f, 0.36f, 0.48f, 1f);
        colors.pressedColor = new Color(0.16f, 0.18f, 0.24f, 1f);
        pauseButton.colors = colors;
        pauseButton.onClick.AddListener(() =>
        {
            AudioManager.Instance?.Play(Sfx.Click);
            if (UIManager.Instance != null) UIManager.Instance.ShowPanel<PausePanel>();
        });

        var label = new GameObject("Label", typeof(RectTransform));
        label.transform.SetParent(go.transform, false);
        var ltmp = label.AddComponent<TextMeshProUGUI>();
        if (font != null) ltmp.font = font;
        ltmp.text = "暂停";
        ltmp.fontSize = 24;
        ltmp.alignment = TextAlignmentOptions.Center;
        ltmp.color = Color.white;
        var lrt = ltmp.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
    }

    private void OpenCardModifier()
    {
        if (UIManager.Instance == null || battleManager == null) return;

        var selected = battleManager.GetHandArea().GetSelectedCards();
        CardData target = null;
        foreach (var c in selected)
        {
            if (c.CanWildcard || c.CanSuitShift || c.CanMirror) { target = c; break; }
        }
        if (target == null) return;

        var panel = UIManager.Instance.ShowPanel<CardModifierPanel>();
        panel?.ShowCard(target, battleManager, () => UIManager.Instance.Hide<CardModifierPanel>());
    }

    // ===== 命格 HUD（左侧）=====

    private void EnsureDestinyHud()
    {
        if (destinyHudText != null && destinyButton != null && activeSkillButton != null && fatePowerDisplay != null) return;
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");

        if (destinyHudText == null)
        {
            var go = new GameObject("DestinyHudText", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            destinyHudText = go.AddComponent<TextMeshProUGUI>();
            if (font != null) destinyHudText.font = font;
            destinyHudText.fontSize = 20;
            destinyHudText.alignment = TextAlignmentOptions.TopLeft;
            destinyHudText.color = Color.white;
            var rt = destinyHudText.rectTransform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(20f, 70f);
            rt.sizeDelta = new Vector2(360f, 120f);
        }

        if (fatePowerDisplay == null)
        {
            var meter = new GameObject("FatePowerDisplay", typeof(RectTransform), typeof(FatePowerDisplay));
            meter.transform.SetParent(destinyHudText.transform, false);
            var meterRt = meter.GetComponent<RectTransform>();
            meterRt.anchorMin = meterRt.anchorMax = meterRt.pivot = new Vector2(0, 1);
            meterRt.anchoredPosition = new Vector2(0, -36);
            meterRt.sizeDelta = new Vector2(210, 52);
            fatePowerDisplay = meter.GetComponent<FatePowerDisplay>();
            fatePowerDisplay.Initialize(font);
            destinyHudText.raycastTarget = false;
        }

        if (activeSkillButton == null)
            activeSkillButton = CreateSmallButton("ActiveSkillButton", "主动技能", 0f, OnActiveSkillClicked);
        if (destinyButton == null)
            destinyButton = CreateSmallButton("DestinyButton", "命格", -60f, OpenDestinyPanel);
        fatePowerDisplay.SetSkillTarget(activeSkillButton);
        // 流光显示在按钮上方，直到抵达按钮上沿。
        destinyHudText.transform.SetAsLastSibling();
    }

    // ===== 查看牌堆 / 弃牌堆（点击「牌堆: N」/「弃牌: M」文字）=====

    private bool pileClicksHooked;

    private void EnsurePileTextClicks()
    {
        if (pileClicksHooked) return;
        pileClicksHooked = true;

        HookPileText(deckCountText, () => OpenPileViewer(true));
        HookPileText(discardCountText, () => OpenPileViewer(false));
    }

    /// <summary>给数量文本挂上点击（文字本身即点击区域）</summary>
    private static void HookPileText(TextMeshProUGUI text, UnityEngine.Events.UnityAction onClick)
    {
        if (text == null) return;

        text.raycastTarget = true;

        var btn = text.GetComponent<Button>();
        if (btn == null) btn = text.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = null;
        btn.onClick.AddListener(onClick);
    }

    private void OpenPileViewer(bool deck)
    {
        if (UIManager.Instance == null || battleManager == null) return;

        var cards = deck ? battleManager.GetDeckCards() : battleManager.GetDiscardCards();
        var panel = UIManager.Instance.ShowPanel<DiscardPickerPanel>();
        panel?.ShowViewer(
            deck ? $"牌堆（{cards.Count} 张）" : $"弃牌堆（{cards.Count} 张）",
            cards,
            () => UIManager.Instance.Hide<DiscardPickerPanel>());
    }

    private Button CreateSmallButton(string name, string label, float y, UnityEngine.Events.UnityAction onClick)
    {
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(20f, y);
        rt.sizeDelta = new Vector2(200f, 48f);

        var img = go.GetComponent<Image>();
        img.color = new Color(0.22f, 0.24f, 0.32f, 1f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.32f, 0.36f, 0.48f, 1f);
        colors.pressedColor = new Color(0.16f, 0.18f, 0.24f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        var lgo = new GameObject("Label", typeof(RectTransform));
        lgo.transform.SetParent(go.transform, false);
        var ltmp = lgo.AddComponent<TextMeshProUGUI>();
        if (font != null) ltmp.font = font;
        ltmp.text = label;
        ltmp.fontSize = 22;
        ltmp.alignment = TextAlignmentOptions.Center;
        ltmp.color = Color.white;
        var lrt = ltmp.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        return btn;
    }

    private void RefreshDestinyHud()
    {
        if (battleManager == null) return;
        var rd = battleManager.GetRunData();

        if (destinyHudText != null)
        {
            if (rd != null && rd.HasMainDestiny)
            {
                var suit = (Suit)rd.mainDestinySuit;
                int rank = rd.GetDestinyRank(suit);
                destinyHudText.text = $"主命格 {DestinyInfo.SuitSymbol(suit)} {DestinyInfo.SuitName(suit)} Lv.{rank}";
            }
            else
            {
                destinyHudText.text = "主命格：未确立";
            }
        }

        if (fatePowerDisplay != null)
            fatePowerDisplay.Refresh(rd != null ? rd.fatePower : 0,
                DestinyPassiveSystem.GetFatePowerCap(rd), rd != null && rd.HasMainDestiny);

        if (activeSkillButton != null)
        {
            bool ready = false;
            if (rd != null && rd.HasMainDestiny)
            {
                var suit = (Suit)rd.mainDestinySuit;
                int rank = Mathf.Max(1, rd.GetDestinyRank(suit));
                ready = rd.fatePower >= DestinyPassiveSystem.GetActiveFatePowerCost(suit, rank);
            }
            bool usable = ready && !battleManager.IsBattleOver && battleManager.IsPlayerTurn && battleManager.CanPlayerAct;
            activeSkillButton.interactable = usable;
            if (!usable && activeSkillButton.targetGraphic != null)
                activeSkillButton.targetGraphic.CrossFadeColor(activeSkillButton.colors.disabledColor, 0f, true, true);
            var label = activeSkillButton.transform.Find("Label");
            var text = label != null ? label.GetComponent<TMP_Text>() : null;
            if (text != null)
                text.color = usable ? Color.Lerp(BattlePanelTheme.Accent(1), Color.white, 0.65f)
                    : new Color(0.46f, 0.47f, 0.52f);
        }
    }

    private void OpenDestinyPanel()
    {
        if (UIManager.Instance == null || battleManager == null) return;
        var panel = UIManager.Instance.ShowPanel<DestinyPanel>();
        panel?.ShowDestiny(battleManager.GetRunData(), () => UIManager.Instance.Hide<DestinyPanel>());
    }

    private void OnActiveSkillClicked()
    {
        if (battleManager == null) return;
        battleManager.ActivateDestinySkill();
        RefreshDestinyHud();
    }

    // ===== 药水栏（遗物栏下方，最左侧）=====

    private void AlignPotionSlots()
    {
        if (potionSlots == null || relicSlots == null || relicSlots.Length == 0) return;
        const float potionGap = 20f;

        for (int i = 0; i < potionSlots.Length; i++)
        {
            if (potionSlots[i] == null) continue;
            var prt = potionSlots[i].transform as RectTransform;
            var rrt = Rt(relicSlots[Mathf.Min(i, relicSlots.Length - 1)]);
            if (prt == null || rrt == null) continue;

            // 直接沿用遗物槽的锚点/位置，再往下挪：保证两者左对齐
            prt.anchorMin = rrt.anchorMin;
            prt.anchorMax = rrt.anchorMax;
            prt.pivot = rrt.pivot;
            prt.sizeDelta = new Vector2(90f, 90f);
            float half = rrt.sizeDelta.y * 0.5f;
            float y = rrt.anchoredPosition.y - (half + potionGap + 45f);
            prt.anchoredPosition = new Vector2(rrt.anchoredPosition.x, y);
        }
    }

    private void EnsurePotionBar()
    {
        int cap = 3;
        var rd = battleManager != null ? battleManager.GetRunData() : null;
        if (rd != null) cap = Mathf.Max(1, rd.PotionSlotCap);

        // 已按当前容量创建好 → 跳过；容量变化（如获得「炼金术士之石」）→ 重建
        if (potionSlots != null && potionSlots.Length == cap && cap > 0 && potionSlots[0] != null)
            return;

        if (potionSlots != null)
            foreach (var s in potionSlots) if (s != null) Destroy(s.gameObject);
        potionSlots = new PotionSlotUI[cap];

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        Transform parent = (relicSlots != null && relicSlots.Length > 0 && relicSlots[0] != null)
            ? relicSlots[0].transform.parent
            : transform;

        for (int i = 0; i < cap; i++)
        {
            var go = new GameObject($"PotionSlot{i}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            // 以中心为基准：最左格 x = -900，后面的每格 +potionSlotSpacing
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(90, 90);
            rt.anchoredPosition = new Vector2(-900f + i * (90f + 20f), potionBarStart.y);   // 90 槽 + 20 间距

            var img = go.GetComponent<Image>();
            img.color = new Color(0.20f, 0.20f, 0.25f, 0.60f);   // 背景框（始终保留）

            // 药水图标：单独一层，压在背景框上（内缩，露出边框）
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(go.transform, false);
            var irt = iconGo.GetComponent<RectTransform>();
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(6f, 6f);
            irt.offsetMax = new Vector2(-6f, -6f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.enabled = false;
            iconImg.raycastTarget = false;

            var label = new GameObject("Name", typeof(RectTransform));
            label.transform.SetParent(go.transform, false);
            var ltmp = label.AddComponent<TextMeshProUGUI>();
            if (font != null) ltmp.font = font;
            ltmp.fontSize = 20;
            ltmp.alignment = TextAlignmentOptions.Center;
            ltmp.color = Color.white;
            var lrt = ltmp.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(4, 4);
            lrt.offsetMax = new Vector2(-4, -4);

            var slot = go.AddComponent<PotionSlotUI>();
            slot.iconImage = iconImg;
            slot.nameText = ltmp;
            int idx = i;
            slot.OnClick = () => OnPotionClicked(idx);
            potionSlots[i] = slot;
        }

        AlignPotionSlots();
    }

    private void RefreshPotions()
    {
        if (battleManager == null) return;
        EnsurePotionBar();

        var rd = battleManager.GetRunData();
        for (int i = 0; i < potionSlots.Length; i++)
        {
            if (potionSlots[i] == null) continue;
            if (rd != null && i < rd.PotionIds.Count)
                potionSlots[i].SetPotion(ConfigLoader.GetPotion(rd.PotionIds[i]));
            else
                potionSlots[i].Clear();
        }
    }

    private void OnPotionClicked(int index)
    {
        if (battleManager == null) return;
        if (!battleManager.IsPlayerTurn || !battleManager.CanPlayerAct) return;

        var rd = battleManager.GetRunData();
        if (rd == null || index < 0 || index >= rd.PotionIds.Count) return;

        int potionId = rd.PotionIds[index];

        // 需要敌人目标但未选中 → 提示，不消耗药水
        var blockReason = battleManager.Potions.GetUseBlockReason(potionId);
        if (blockReason != null)
        {
            ShowToast(blockReason);
            return;
        }

        battleManager.Potions.UsePotion(potionId);
        RefreshPotions();

        // 升/降格药水：遮住手牌区以外，等待玩家点选一张手牌
        if (battleManager.Potions.HasPendingRankShift)
            ShowRankShiftOverlay(battleManager.Potions.PendingRankShift);
    }

    // ===== 升/降格药水：手牌区外遮罩，等待点选一张手牌 =====
    private GameObject rankShiftMask;
    private readonly Image[] rankShiftDims = new Image[4];
    private TextMeshProUGUI rankShiftPrompt;

    private void EnsureRankShiftMask()
    {
        if (rankShiftMask != null) return;

        rankShiftMask = new GameObject("RankShiftMask", typeof(RectTransform));
        var mrt = (RectTransform)rankShiftMask.transform;
        mrt.SetParent(transform, false);
        mrt.anchorMin = Vector2.zero;
        mrt.anchorMax = Vector2.one;
        mrt.offsetMin = Vector2.zero;
        mrt.offsetMax = Vector2.zero;

        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject("Dim" + i, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(rankShiftMask.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.68f);
            img.raycastTarget = true;
            rankShiftDims[i] = img;
        }

        var pgo = new GameObject("Prompt", typeof(RectTransform));
        pgo.transform.SetParent(rankShiftMask.transform, false);
        rankShiftPrompt = pgo.AddComponent<TextMeshProUGUI>();
        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        if (font != null) rankShiftPrompt.font = font;
        rankShiftPrompt.fontSize = 34;
        rankShiftPrompt.alignment = TextAlignmentOptions.Center;
        rankShiftPrompt.color = new Color(1f, 0.9f, 0.5f);
        rankShiftPrompt.raycastTarget = false;
        var prt = rankShiftPrompt.rectTransform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
        prt.pivot = new Vector2(0.5f, 1f);
        prt.anchoredPosition = new Vector2(0f, -80f);
        prt.sizeDelta = new Vector2(1200f, 60f);

        rankShiftMask.SetActive(false);
    }

    private void ShowRankShiftOverlay(int shift)
    {
        EnsureRankShiftMask();
        if (rankShiftPrompt != null)
            rankShiftPrompt.text = shift >= 0 ? "选择一张手牌：点数 +1" : "选择一张手牌：点数 -1";

        rankShiftMask.SetActive(true);
        rankShiftMask.transform.SetAsLastSibling();
        LayoutRankShiftMask();

        // 防止误点底部按钮
        if (playButton != null) playButton.interactable = false;
        if (endTurnButton != null) endTurnButton.interactable = false;
        if (mulliganButton != null) mulliganButton.interactable = false;
    }

    private void HideRankShiftOverlay()
    {
        if (rankShiftMask != null) rankShiftMask.SetActive(false);
        UpdateButtonStates();
    }

    private void LayoutRankShiftMask()
    {
        if (rankShiftMask == null) return;
        var mrt = (RectTransform)rankShiftMask.transform;
        var r = mrt.rect;

        var handRt = Rt(handContainer);
        if (handRt == null)
        {
            SetRankDim(0, Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, r.yMax), r);
            for (int i = 1; i < 4; i++) if (rankShiftDims[i] != null) rankShiftDims[i].gameObject.SetActive(false);
            return;
        }

        var canvas = GetComponentInParent<Canvas>();
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
        var wc = new Vector3[4];
        handRt.GetWorldCorners(wc);
        Vector2 smin = RectTransformUtility.WorldToScreenPoint(cam, wc[0]);
        Vector2 smax = RectTransformUtility.WorldToScreenPoint(cam, wc[2]);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mrt, smin, cam, out _);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mrt, smax, cam, out var lmax);

        // 手牌区 = 整个底部横条（全宽，从屏幕底到牌顶上方一点），遮罩只盖住它上方
        float topPad = 56f;
        float hyMax = Mathf.Clamp(lmax.y + topPad, r.yMin, r.yMax);

        SetRankDim(0, Rect.MinMaxRect(r.xMin, hyMax, r.xMax, r.yMax), r);   // 只压暗手牌区上方
        for (int i = 1; i < 4; i++)
            if (rankShiftDims[i] != null) rankShiftDims[i].gameObject.SetActive(false);
    }

    private void SetRankDim(int i, Rect d, Rect r)
    {
        var img = rankShiftDims[i];
        if (img == null) return;
        var rt = (RectTransform)img.transform;
        bool on = d.width > 0.5f && d.height > 0.5f;
        img.gameObject.SetActive(on);
        if (!on) return;
        rt.anchoredPosition = new Vector2(d.xMin - r.xMin, d.yMin - r.yMin);
        rt.sizeDelta = new Vector2(d.width, d.height);
    }

    private TextMeshProUGUI toastText;
    private Coroutine toastRoutine;

    /// <summary>战斗中屏幕中部的临时提示（如「请先选中敌人」）</summary>
    private void ShowToast(string message)
    {
        if (string.IsNullOrEmpty(message)) return;

        if (toastText == null)
        {
            var go = new GameObject("BattleToast", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1000f, 60f);
            rt.anchoredPosition = new Vector2(0f, 40f);

            toastText = go.AddComponent<TextMeshProUGUI>();
            toastText.font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
            toastText.fontSize = 34;
            toastText.alignment = TextAlignmentOptions.Center;
            toastText.raycastTarget = false;
            toastText.enableWordWrapping = false;
            go.transform.SetAsLastSibling();
        }

        toastText.text = message;
        toastText.gameObject.SetActive(true);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine());
    }

    private System.Collections.IEnumerator ToastRoutine()
    {
        var baseColor = new Color(1f, 0.55f, 0.5f);
        const float hold = 0.9f;
        const float fade = 0.45f;

        toastText.color = baseColor;
        yield return new WaitForSeconds(hold);

        float t = 0f;
        while (t < fade && toastText != null)
        {
            t += Time.deltaTime;
            toastText.color = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Lerp(1f, 0f, t / fade));
            yield return null;
        }

        if (toastText != null) toastText.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0f);
        toastRoutine = null;
    }

    private void OnSuitTallyChanged(Suit suit, int count)
    {
        RefreshSuitHud();
    }

    private void RefreshSuitHud()
    {
        if (suitHudText == null || battleManager == null) return;

        // 事件专属战斗：不显示命运花色与命运一览
        bool eventBattle = RunDirector.Instance != null && RunDirector.Instance.InEventBattle;
        suitHudText.gameObject.SetActive(!eventBattle);
        if (fateButton != null) fateButton.gameObject.SetActive(!eventBattle);
        if (eventBattle) return;

        var runData = battleManager.GetRunData();
        var resolved = battleManager.GetDominantSuit();
        var leaders = battleManager.Suits.Leaders;

        var sb = new System.Text.StringBuilder();
        sb.Append("花色命运（本场）\n");

        Suit[] order = { Suit.Spade, Suit.Heart, Suit.Club, Suit.Diamond };
        foreach (var s in order)
        {
            int c = battleManager.GetSuitCount(s);
            string seg = $"{SuitSymbol(s)}{c}";
            if (battleManager.Suits.IsHighlighted(s))
                seg = $"<color=#FFD700>{seg}</color>";
            sb.Append(seg);
            sb.Append("  ");
        }
        sb.Append("\n");

        if (!resolved.HasValue)
        {
            sb.Append(leaders.Count == 0 ? "打出最多的花色决定下个事件" : "胜利后从高亮花色中随机");
            suitHudText.text = sb.ToString();
            return;
        }
        var dominant = resolved.Value;
        int shopSuit = runData != null ? runData.shopSuitIndex : -1;

        // 当前主导花色就是商店槽位 → 提示商店；否则照常显示该花色对应的事件
        if (shopSuit >= 0 && (int)dominant == shopSuit)
        {
            sb.Append($"最多 {SuitSymbol(dominant)} → 商店");
        }
        else
        {
            int eventId = runData != null ? runData.GetSuitEventId(dominant) : 0;
            var ev = ConfigLoader.GetEvent(eventId);
            bool revealAll = runData != null && runData.nextBattleRevealAll;
            if (runData != null && runData.IsSuitHidden(dominant) && !revealAll)
                sb.Append($"最多 {SuitSymbol(dominant)} → ？？？");
            else if (ev != null)
                sb.Append($"最多 {SuitSymbol(dominant)} → {ev.title}");
            else
                sb.Append("打出最多花色决定下个事件");
        }

        suitHudText.text = sb.ToString();
    }

    private static string SuitSymbol(Suit s)
    {
        switch (s)
        {
            case Suit.Spade: return "♠";
            case Suit.Heart: return "♥";
            case Suit.Club: return "♣";
            case Suit.Diamond: return "♦";
            default: return "?";
        }
    }
}
