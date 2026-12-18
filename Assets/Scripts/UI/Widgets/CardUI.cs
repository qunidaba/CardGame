using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Roguelike;

public class CardUI : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Image bgImage;
    public Image artworkImage;  // 卡牌图案图片
    public TextMeshProUGUI enchantmentText;  // 附魔显示文本
    public Transform enchantmentIconContainer;  // 附魔图标容器（可选）
    public GameObject enchantmentIconPrefab;  // 附魔图标预制体（可选）

    [Header("附魔提示")]
    public float tooltipDelay = 0.3f;
    public int maxNamesOnCard = 2;   // 牌面上最多显示的附魔名数量，超出显示 +N

    public System.Action OnPress;
    /// <summary>拖选进行中：抑制 tooltip，避免拖动时弹提示。</summary>
    public static bool GlobalPainting;

    private CardData cardData;
    private float hoverTimer;
    private bool isHovering;
    public CardData GetCardData() => cardData;
    private static Sprite[] cocoonFrames;
    private Image cocoonBorder;
    private float cocoonStart;

    public void SetCocoonBound(bool bound)
    {
        if (!bound)
        {
            if (cocoonBorder != null) cocoonBorder.gameObject.SetActive(false);
            return;
        }
        if (cocoonBorder != null && cocoonBorder.gameObject.activeSelf) return;
        if (cocoonFrames == null || cocoonFrames.Length == 0 || cocoonFrames[0] == null)
        {
            cocoonFrames = Res.LoadAll<Sprite>("Effect/CocoonWeb");
            if (cocoonFrames.Length == 0) return;
            System.Array.Sort(cocoonFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
        }
        if (cocoonBorder == null)
        {
            var web = new GameObject("CocoonBorder", typeof(RectTransform), typeof(Image));
            web.transform.SetParent(transform, false);
            cocoonBorder = web.GetComponent<Image>();
            cocoonBorder.raycastTarget = false;
            var rt = cocoonBorder.rectTransform;
            rt.anchorMin = new Vector2(-.13f, -.09f);
            rt.anchorMax = Vector2.one - rt.anchorMin;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
        cocoonStart = Time.time;
        cocoonBorder.sprite = cocoonFrames[0];
        cocoonBorder.gameObject.SetActive(true);
    }

    private void Awake()
    {
        // 触屏没有 hover：按住即显示（长按查看）
        if (PlatformUtil.IsMobile) tooltipDelay = 0f;
    }

    public void Init(CardData card)
    {
        cardData = card;

        // 加载卡牌图片
        if (artworkImage != null)
        {
            string resourcePath = GetResourcePath(card);
            Sprite sprite = Res.Load<Sprite>($"Poker/{resourcePath}");
            if (sprite != null)
            {
                artworkImage.sprite = sprite;
                artworkImage.enabled = true;
            }
            else
            {
                Debug.LogWarning($"[CardUI] 未找到卡牌图片: Poker/{resourcePath}");
                artworkImage.enabled = false;
            }
        }

        // 显示附魔
        RefreshEnchantmentDisplay();

        // 初始化时默认白色
        bgImage.color = Color.white;
    }

    /// <summary>重新读取牌面图片（花色/点数被临时改变后刷新用）</summary>
    public void RefreshArtwork()
    {
        if (cardData == null || artworkImage == null) return;

        string resourcePath = GetResourcePath(cardData);
        Sprite sprite = Res.Load<Sprite>($"Poker/{resourcePath}");
        if (sprite != null)
        {
            artworkImage.sprite = sprite;
            artworkImage.enabled = true;
        }
    }

    private string GetResourcePath(CardData card)
    {
        string rankStr = card.EffectiveRank switch
        {
            11 => "J",
            12 => "Q",
            13 => "K",
            14 => "A",
            _ => card.EffectiveRank.ToString()
        };

        string suitLetter = card.EffectiveSuit switch
        {
            Suit.Spade => "S",
            Suit.Heart => "H",
            Suit.Club => "C",
            Suit.Diamond => "D",
            _ => ""
        };

        return $"{rankStr}-{suitLetter}";
    }

    /// <summary>
    /// 刷新附魔显示
    /// </summary>
    public void RefreshEnchantmentDisplay()
    {
        if (cardData == null) return;
        var ids = cardData.GetDisplayEnchantmentIds();
        CardViewerTheme.ApplyCardEffects(artworkImage, ids.Count > 0, cardData.IsPolluted);

        if (enchantmentText != null)
        {
            var names = cardData.GetEnchantmentNames();
            int show = Mathf.Min(names.Count, Mathf.Max(1, maxNamesOnCard));
            string text = string.Join("\n", names.GetRange(0, show));
            if (names.Count > show)
                text += $"\n<size=80%>+{names.Count - show}</size>";
            enchantmentText.text = text;
            enchantmentText.enabled = names.Count > 0;
        }

        if (enchantmentIconContainer != null && enchantmentIconPrefab != null)
        {
            foreach (Transform child in enchantmentIconContainer)
                Destroy(child.gameObject);
            foreach (int id in ids)
            {
                var ench = Roguelike.Data.ConfigLoader.GetEnchantment(id);
                if (ench == null) continue;
                var icon = Instantiate(enchantmentIconPrefab, enchantmentIconContainer);
                var label = icon.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = ench.name;
            }
        }
    }

    /// <summary>
    /// 刷新选中状态
    /// </summary>
    public void SetSelected(bool selected)
    {
        bgImage.color = selected ? Color.yellow : Color.white;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        AudioManager.Instance?.Play(Sfx.CardSelect);
        OnPress?.Invoke();
    }

    /// <summary>手机拖选时手动显示当前手指下卡牌的详情。</summary>
    public void ShowTooltipNow()
    {
        if (cardData == null) return;
        TooltipManager.Instance?.Show(cardData.DisplayName, BuildTooltip(), GetComponent<RectTransform>(), true);
    }

    public void HideTooltipNow() => TooltipManager.Instance?.Hide();

    // ===== 悬停显示附魔详情（显示在牌的上方）=====

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        hoverTimer = 0f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        TooltipManager.Instance?.Hide();
    }

    private void Update()
    {
        if (cocoonBorder != null && cocoonBorder.gameObject.activeSelf)
        {
            int frame = Mathf.Min((int)((Time.time - cocoonStart) * 14f), cocoonFrames.Length - 1);
            if (cocoonBorder.sprite != cocoonFrames[frame]) cocoonBorder.sprite = cocoonFrames[frame];
        }

        if (GlobalPainting)
        {
            TooltipManager.Instance?.Hide();
            return;
        }   // 拖选时不出 tooltip
        if (!isHovering || cardData == null) return;

        hoverTimer += Time.unscaledDeltaTime;
        if (hoverTimer >= tooltipDelay)
        {
            TooltipManager.Instance?.Show(cardData.DisplayName, BuildTooltip(), GetComponent<RectTransform>(), true);
        }
    }

    private string BuildTooltip()
    {
        var sb = new System.Text.StringBuilder();
        if (cardData.IsPolluted)
            sb.Append(CardViewerTheme.PollutionInfo);

        var ids = cardData.GetDisplayEnchantmentIds();
        if (ids != null)
        {
            foreach (int id in ids)
            {
                var ench = Roguelike.Data.ConfigLoader.GetEnchantment(id);
                if (ench == null) continue;
                if (sb.Length > 0) sb.Append("\n");
                sb.Append($"<color=#FFD700>{ench.name}</color>\n{ench.description}");
            }
        }
        return sb.Length > 0 ? sb.ToString() : "无附魔";
    }
}
