using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Roguelike;

/// <summary>
/// 主菜单：游戏启动后显示的第一个界面。
/// 完全在运行时构建 UI，无需预制体（和 EventPanel 一样）。
/// 目前实现「开始游戏 / 退出游戏」，其余入口后续逐步加入。
/// </summary>
public class MainMenuPanel : BasePanel
{
    private bool built;
    private Sprite goldButtonSkin;
    private Sprite silverButtonSkin;

    public override void Init()
    {
        base.Init();
        EnsureBuilt();
    }

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;

        var font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        goldButtonSkin = LoadButtonSkin("Battle/MenuButtonGold");
        silverButtonSkin = LoadButtonSkin("Battle/MenuButtonSilver");

        // 全屏背景（同时拦截点击，挡住下面的东西）
        var bg = gameObject.GetComponent<Image>();
        if (bg == null) bg = gameObject.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.06f, 0.09f, 1f);
        bg.raycastTarget = true;

        var rt = gameObject.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // 背景等比铺满：宽高比不同时裁切边缘，避免拉伸像素画。
        var backgroundSprite = Res.Load<Sprite>("BackGrounds/MainMenu");
        if (backgroundSprite != null)
        {
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            background.transform.SetParent(transform, false);
            background.transform.SetAsFirstSibling();
            var backgroundImage = background.GetComponent<Image>();
            backgroundImage.sprite = backgroundSprite;
            backgroundImage.raycastTarget = false;
            var aspect = background.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = backgroundSprite.rect.width / backgroundSprite.rect.height;
        }

        // 标题
        var title = CreateText(transform, "Title", font, 72, TextAlignmentOptions.Center, new Vector2(1200, 120));
        title.text = "王 牌 命 途";
        title.color = new Color(0.95f, 0.9f, 0.7f);
        title.fontStyle = FontStyles.Bold;
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -160));

        var subtitle = CreateText(transform, "Subtitle", font, 24, TextAlignmentOptions.Center, new Vector2(1200, 50));
        subtitle.text = "扑克牌型 · 卡牌构筑 Roguelike";
        subtitle.color = new Color(0.6f, 0.6f, 0.68f);
        Anchor(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -250));

        // 按钮容器（垂直排列）
        var container = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup));
        container.transform.SetParent(transform, false);
        var crt = container.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(420, 660);
        crt.anchoredPosition = new Vector2(0, -70);
        var vlg = container.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 14;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        CreateButton(container.transform, "开始游戏", new Vector2(400, 74), OnStartGame, font, true);
        if (RunSaveSystem.HasSave())
        {
            // 有存档时「继续游戏」在「开始游戏」下方（新手教学排在其后）
            CreateButton(container.transform, "继续游戏", new Vector2(400, 74), OnContinueGame, font, true);
        }
        CreateButton(container.transform, "新手教学", new Vector2(400, 74), OnStartTutorial, font, false);
        CreateButton(container.transform, "图鉴", new Vector2(400, 74), OnOpenCodex, font, false);
        CreateButton(container.transform, "玩法说明", new Vector2(400, 74), OnOpenHelp, font, false);
        CreateButton(container.transform, "设置", new Vector2(400, 74), OnOpenSettings, font, false);
        CreateButton(container.transform, "退出游戏", new Vector2(400, 74), OnQuit, font, false);

        // 版本号（右下角：客户端版本 + 当前资源版本）
        var ver = CreateText(transform, "Version", font, 18, TextAlignmentOptions.BottomRight, new Vector2(700, 30));
        ver.text = BuildVersionLabel();
        ver.color = new Color(0.45f, 0.45f, 0.5f);
        Anchor(ver.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20, 15));

        // 右侧：战绩查看
        var histBtn = CreateButton(transform, "战绩查看", new Vector2(190, 64), OnOpenHistory, font, false);
        var hrt = (RectTransform)histBtn.transform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(1f, 0.5f);
        hrt.pivot = new Vector2(1f, 0.5f);
        hrt.anchoredPosition = new Vector2(-60f, 0f);
    }

    private void OnOpenHistory()
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowPanel<RunHistoryPanel>();
    }

    private static string BuildVersionLabel()
    {
        string res = Res.LoadedVersion;
        return string.IsNullOrEmpty(res) ? "-" : res;
    }

    private void OnStartTutorial()
    {
        // 从主菜单直接进教程也算"已知晓"，避免下次开始游戏又弹推荐
        SavesStore.SetInt(TutorialPromptKey, 1);
        SavesStore.Save();
        Roguelike.RunDirector.Instance?.StartTutorial();
    }

    private const string TutorialPromptKey = "tutorial.recommended";
    private int selectedDifficulty;

    private void OnStartGame()
    {
        var panel = UIManager.Instance != null ? UIManager.Instance.ShowPanel<DifficultyPanel>() : null;
        panel?.Show(level => { selectedDifficulty = level; BeginSelectedGame(); });
    }

    private void BeginSelectedGame()
    {
        if (RunDirector.Instance == null)
        {
            Debug.LogError("[MainMenu] RunDirector 不存在，无法开始游戏");
            return;
        }

        // 第一次开始游戏：先推荐新手教程（可进入 / 跳过）
        if (SavesStore.GetInt(TutorialPromptKey, 0) == 0)
        {
            var prompt = UIManager.Instance != null ? UIManager.Instance.ShowPanel<TutorialPromptPanel>() : null;
            if (prompt != null)
            {
                prompt.Show(
                    () => BeginAfterTutorialPrompt(true),
                    () => BeginAfterTutorialPrompt(false));
                return;
            }
        }

        if (UIManager.Instance != null) UIManager.Instance.Destroy<MainMenuPanel>();
        RunDirector.Instance.StartNewRun(difficulty: selectedDifficulty);
    }

    private void BeginAfterTutorialPrompt(bool tutorial)
    {
        SavesStore.SetInt(TutorialPromptKey, 1);
        SavesStore.Save();
        if (UIManager.Instance != null) UIManager.Instance.Destroy<MainMenuPanel>();
        if (tutorial) RunDirector.Instance?.StartTutorial();
        else RunDirector.Instance?.StartNewRun(difficulty: selectedDifficulty);
    }

    private void OnContinueGame()
    {
        if (!RunSaveSystem.HasSave()) return;
        if (UIManager.Instance != null) UIManager.Instance.Destroy<MainMenuPanel>();

        if (RunDirector.Instance == null)
        {
            Debug.LogError("[MainMenu] RunDirector 不存在，无法继续游戏");
            return;
        }

        RunDirector.Instance.ContinueFromSave();
    }

    private void OnOpenSettings()
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowPanel<SettingsPanel>();
    }

    private void OnOpenHelp()
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowPanel<HelpPanel>();
    }

    private void OnOpenCodex()
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowPanel<CodexPanel>();
    }

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ===== 构建辅助（与 EventPanel 风格一致）=====

    private Button CreateButton(Transform parent, string text, Vector2 size, Action onClick, TMP_FontAsset font, bool primary)
    {
        var go = new GameObject("Btn_" + text, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;

        var img = go.GetComponent<Image>();
        img.sprite = primary ? goldButtonSkin : silverButtonSkin;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 6f;
        img.color = Color.white;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = primary ? Color.white : new Color(0.85f, 0.87f, 0.96f);
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
        colors.selectedColor = new Color(1.15f, 1.15f, 1.15f);
        colors.pressedColor = new Color(0.7f, 0.73f, 0.84f);
        colors.disabledColor = new Color(0.35f, 0.35f, 0.42f, 0.85f);
        colors.fadeDuration = 0.12f;
        btn.colors = colors;
        btn.onClick.AddListener(() => { AudioManager.Instance?.Play(Sfx.Click); onClick?.Invoke(); });

        var label = CreateText(go.transform, "Label", font, 30, TextAlignmentOptions.Center, Vector2.zero);
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        label.text = text;
        label.fontSize = size.x < 250f ? 25 : primary ? 30 : 28;
        label.fontStyle = primary ? FontStyles.Bold : FontStyles.Normal;
        label.characterSpacing = primary ? 5f : 3f;
        label.color = primary ? new Color(1f, 0.91f, 0.7f) : new Color(0.85f, 0.89f, 1f);
        lrt.offsetMin = new Vector2(32f, 4f);
        lrt.offsetMax = new Vector2(-32f, -4f);
        var shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.02f, 0.02f, 0.08f, 0.9f);
        shadow.effectDistance = new Vector2(1f, -2f);
        var events = go.AddComponent<EventTrigger>();
        AddButtonFeedback(events, EventTriggerType.PointerDown, () =>
        {
            if (btn.IsInteractable()) lrt.anchoredPosition = new Vector2(0f, -2f);
        });
        AddButtonFeedback(events, EventTriggerType.PointerUp, () => lrt.anchoredPosition = Vector2.zero);
        AddButtonFeedback(events, EventTriggerType.PointerExit, () => lrt.anchoredPosition = Vector2.zero);

        return btn;
    }

    private static Sprite LoadButtonSkin(string path)
    {
        var sprites = Res.LoadAll<Sprite>(path);
        return sprites != null && sprites.Length > 0 ? sprites[0] : null;
    }

    private static void AddButtonFeedback(EventTrigger trigger, EventTriggerType type, Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions align, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = sizeDelta;
        return t;
    }

    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
    }
}
