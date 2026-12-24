using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguelike;
using Roguelike.Data;

/// <summary>
/// 只读的「遗物栏 + 药水栏」，尺寸与位置跟随战斗栏。
/// 战斗面板尚未创建时，使用相同的默认槽位和图标尺寸。
/// 槽位背景独立（空槽也可见），图标/名字在子对象上。
/// </summary>
public class InventoryBar : MonoBehaviour
{
    private const float SlotSize = 90f;
    private const float SlotSpacing = 110f;   // 90 槽 + 20 间距
    private const float StartX = -900f;
    private const float RelicY = 450f;
    private const float PotionY = 340f;

    private static readonly Color RelicSlotBg = new Color(0f, 0f, 0f, 0.58f);       // 同战斗面板遗物槽
    private static readonly Color PotionSlotBg = new Color(0.20f, 0.20f, 0.25f, 0.60f); // 同战斗面板药水槽

    private RelicSlotUI[] relicSlots;
    private readonly List<PotionSlotUI> potionSlots = new List<PotionSlotUI>();
    private TMP_FontAsset font;

    /// <summary>点击药水槽时的回调（事件等场景按需设置；未设置则不可点击）。第二个参数为槽位 RectTransform。</summary>
    public System.Action<PotionData, RectTransform> onPotionClicked;

    private RectTransform panel, overlay;
    private Vector2 preferredPosition, lastSize;
    private Rect lastSafeArea;
    private bool overlayMatchesPanel, framesReady;

    public static InventoryBar Build(Transform parent, RectTransform panel)
    {
        var go = new GameObject("InventoryBar", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;

        var bar = go.AddComponent<InventoryBar>();
        bar.panel = panel;
        bar.preferredPosition = panel.anchoredPosition;
        bar.Build();
        bar.Refresh();
        return bar;
    }

    private void Build()
    {
        font = Res.Load<TMP_FontAsset>("Fonts/simhei SDF");
        relicSlots = new RelicSlotUI[RelicSystem.MaxSlots];
        for (int i = 0; i < relicSlots.Length; i++)
        {
            var icon = MakeSlot($"Relic{i}", RelicY, i, RelicSlotBg);
            var slot = icon.transform.parent.gameObject.AddComponent<RelicSlotUI>();
            slot.iconImage = icon;
            slot.nameText = icon.transform.parent.Find("Name").GetComponent<TextMeshProUGUI>();
            relicSlots[i] = slot;
        }
    }

    /// <summary>创建槽位（返回图标子对象的 Image）</summary>
    private Image MakeSlot(string name, float y, int i, Color bg)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(SlotSize, SlotSize);
        PositionSlot(rt, i, y);
        go.GetComponent<Image>().color = bg;

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(go.transform, false);
        var irt = iconGo.GetComponent<RectTransform>();
        irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
        irt.sizeDelta = Vector2.one * (name.StartsWith("Potion") ? 78f : 100f);
        irt.anchoredPosition = Vector2.zero;
        var icon = iconGo.GetComponent<Image>();
        icon.enabled = false;

        var label = new GameObject("Name", typeof(RectTransform));
        label.transform.SetParent(go.transform, false);
        var t = label.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = 18;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.richText = true;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        var lrt = t.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(4, 4);
        lrt.offsetMax = new Vector2(-4, -4);
        t.enabled = false;

        return icon;
    }

    /// <summary>按当前 RunData 刷新（拥有遗物 / 携带药水）</summary>
    public void Refresh()
    {
        var run = RunDirector.Instance != null ? RunDirector.Instance.RunData : null;
        if (run == null) return;

        if (relicSlots != null)
            for (int i = 0; i < relicSlots.Length; i++)
            {
                if (relicSlots[i] == null) continue;
                if (i < run.RelicIds.Count)
                {
                    var r = ConfigLoader.GetRelic(run.RelicIds[i]);
                    if (r != null) relicSlots[i].SetRelic(r); else relicSlots[i].Clear();
                }
                else relicSlots[i].Clear();
            }

        int cap = Mathf.Max(1, run.PotionSlotCap);
        if (potionSlots.Count != cap)
        {
            foreach (var s in potionSlots) if (s != null) { s.gameObject.SetActive(false); Destroy(s.gameObject); }
            potionSlots.Clear();
            framesReady = false;
            for (int i = 0; i < cap; i++)
            {
                var icon = MakeSlot($"Potion{i}", PotionY, i, PotionSlotBg);
                var slot = icon.transform.parent.gameObject.AddComponent<PotionSlotUI>();
                slot.iconImage = icon;
                slot.nameText = icon.transform.parent.Find("Name").GetComponent<TextMeshProUGUI>();
                var captured = slot;
                slot.OnClick = () => { if (captured.Potion != null) onPotionClicked?.Invoke(captured.Potion, captured.transform as RectTransform); };
                potionSlots.Add(slot);
            }
        }

        for (int i = 0; i < potionSlots.Count; i++)
        {
            if (potionSlots[i] == null) continue;
            if (i < run.PotionIds.Count) potionSlots[i].SetPotion(ConfigLoader.GetPotion(run.PotionIds[i]));
            else potionSlots[i].Clear();
        }
        LayoutPanels();
    }

    private void PositionSlot(RectTransform slot, int index, float y)
    {
        var size = ((RectTransform)transform.parent).rect.size;
        slot.anchoredPosition = new Vector2((1920f - size.x) * .5f + StartX + index * SlotSpacing + SafeAreaUtil.Left,
            (size.y - 1080f) * .5f + y - SafeAreaUtil.Top);
    }

    public void TrackOverlay(RectTransform card, bool matchPanel)
    {
        overlay = card;
        overlayMatchesPanel = matchPanel;
        LayoutPanels();
    }

    private void LateUpdate()
    {
        // 槽位外框在各槽位的 Start 中生成，首次渲染前按外框再量一次。
        if (!framesReady || lastSize != ((RectTransform)transform.parent).rect.size || lastSafeArea != Screen.safeArea)
        {
            framesReady = true;
            LayoutPanels();
        }
    }

    private void LayoutPanels()
    {
        lastSize = ((RectTransform)transform.parent).rect.size;
        lastSafeArea = Screen.safeArea;
        if (panel == null || lastSize.x <= 0 || lastSize.y <= 0) return;
        MatchBattleLayout();
        var half = lastSize * .5f;
        const float margin = 20f;
        var safe = Rect.MinMaxRect(-half.x + SafeAreaUtil.Left + margin, -half.y + SafeAreaUtil.Bottom + margin,
            half.x - SafeAreaUtil.Right - margin, half.y - SafeAreaUtil.Top - margin);
        // 左上两排分别计算，包含外框、空槽、图标及遗物增加的药水槽。
        Rect relics = RowBounds(relicSlots);
        Rect potions = RowBounds(potionSlots);
        Fit(panel, preferredPosition, safe, relics, potions);
        if (overlay != null && overlay.gameObject.activeInHierarchy)
            Fit(overlay, overlayMatchesPanel ? preferredPosition : Vector2.zero, safe, relics, potions);
    }

    private Rect RowBounds<T>(IList<T> slots) where T : Component
    {
        var row = Rect.MinMaxRect(-lastSize.x, lastSize.y, -lastSize.x, lastSize.y);
        foreach (var slot in slots)
        {
            if (slot == null) continue;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(transform, slot.transform);
            row.xMax = Mathf.Max(row.xMax, bounds.max.x);
            row.yMin = Mathf.Min(row.yMin, bounds.min.y);
        }
        return row;
    }

    private static void Fit(RectTransform card, Vector2 preferred, Rect safe, Rect relics, Rect potions)
    {
        const float gap = 24f;
        Vector2 size = card.rect.size;
        float bestScale = 0;
        Vector2 best = preferred;
        // 尝试靠右、避开第一排后靠右、整体放在下方。优先保持原尺寸，其次最少移动。
        void TryArea(float left, float top)
        {
            left = Mathf.Max(left, safe.xMin);
            top = Mathf.Min(top, safe.yMax);
            float scale = Mathf.Min(1f, (safe.xMax - left) / size.x, (top - safe.yMin) / size.y);
            if (scale <= 0 || scale < bestScale) return;
            Vector2 half = size * (.5f * scale);
            var pos = new Vector2(Mathf.Clamp(preferred.x, left + half.x, safe.xMax - half.x),
                Mathf.Clamp(preferred.y, safe.yMin + half.y, top - half.y));
            if (scale == bestScale && (pos - preferred).sqrMagnitude >= (best - preferred).sqrMagnitude) return;
            bestScale = scale;
            best = pos;
        }
        TryArea(Mathf.Max(relics.xMax, potions.xMax) + gap, safe.yMax);
        TryArea(potions.xMax + gap, relics.yMin - gap);
        TryArea(safe.xMin, Mathf.Min(relics.yMin, potions.yMin) - gap);
        card.anchoredPosition = best;
        card.localScale = new Vector3(bestScale, bestScale, 1f);
    }

    private void MatchBattleLayout()
    {
        var battle = UIManager.Instance?.GetPanel<BattlePanel>();
        if (battle == null)
        {
            for (int i = 0; i < relicSlots.Length; i++)
                PositionSlot((RectTransform)relicSlots[i].transform, i, RelicY);
            for (int i = 0; i < potionSlots.Count; i++)
                PositionSlot((RectTransform)potionSlots[i].transform, i, PotionY);
            return;
        }
        for (int i = 0; i < relicSlots.Length; i++)
        {
            var source = battle.relicSlots != null && i < battle.relicSlots.Length ? battle.relicSlots[i] : null;
            if (source != null && relicSlots[i] != null)
                MatchSlot(relicSlots[i].transform as RectTransform, relicSlots[i].iconImage,
                    source.transform as RectTransform, source.iconImage);
        }
        var sources = battle.GetComponentsInChildren<PotionSlotUI>(true);
        for (int i = 0; i < potionSlots.Count && i < sources.Length; i++)
            if (sources[i] != null && potionSlots[i] != null)
                MatchSlot(potionSlots[i].transform as RectTransform, potionSlots[i].iconImage,
                    sources[i].transform as RectTransform, sources[i].iconImage);
    }

    private void MatchSlot(RectTransform target, Image icon, RectTransform source, Image sourceIcon)
    {
        if (target == null || source == null) return;
        // 换算到当前物品栏坐标，保留战斗面板父级缩放后的实际显示大小。
        target.localScale = Vector3.one;
        var parentScale = target.parent.lossyScale;
        var sourceScale = source.lossyScale;
        target.sizeDelta = new Vector2(source.rect.width * Mathf.Abs(sourceScale.x / parentScale.x),
            source.rect.height * Mathf.Abs(sourceScale.y / parentScale.y));
        var center = transform.InverseTransformPoint(source.TransformPoint(source.rect.center));
        target.anchoredPosition = new Vector2(center.x, center.y);
        if (icon == null || sourceIcon == null) return;
        var iconRt = icon.rectTransform;
        var original = sourceIcon.rectTransform;
        iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        var scale = original.lossyScale;
        iconRt.sizeDelta = new Vector2(original.rect.width * Mathf.Abs(scale.x / target.lossyScale.x),
            original.rect.height * Mathf.Abs(scale.y / target.lossyScale.y));
        var iconCenter = target.InverseTransformPoint(original.TransformPoint(original.rect.center));
        iconRt.anchoredPosition = new Vector2(iconCenter.x, iconCenter.y);
    }
}

/// <summary>战斗槽位与共用物品栏使用相同的透明像素边框。</summary>
public static class InventorySlotFrame
{
    public static void Apply(Transform slot, string spritePath)
    {
        if (slot.Find("SlotFrame") != null) return;
        var sprite = Res.Load<Sprite>(spritePath);
        if (sprite == null) return;

        var frame = new GameObject("SlotFrame", typeof(RectTransform), typeof(Image));
        frame.layer = slot.gameObject.layer;
        frame.transform.SetParent(slot, false);
        var rt = frame.GetComponent<RectTransform>();
        // Border 分别记录四条直边的内沿（不以角部装饰为准）。
        // 各边独立外扩，使素材内沿准确落在槽位的四条边上。
        var border = sprite.border;
        float innerWidth = sprite.rect.width - border.x - border.z;
        float innerHeight = sprite.rect.height - border.y - border.w;
        rt.anchorMin = new Vector2(-border.x / innerWidth, -border.y / innerHeight);
        rt.anchorMax = new Vector2(1f + border.z / innerWidth, 1f + border.w / innerHeight);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var image = frame.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        image.preserveAspect = false;
        image.raycastTarget = false;
    }
}
