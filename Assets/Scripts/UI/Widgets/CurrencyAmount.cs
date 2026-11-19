using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>把普通金币 Image 排在显式指定的金额前，支持多行状态栏和滚动裁切。</summary>
[DisallowMultipleComponent]
public sealed class CurrencyAmount : MonoBehaviour
{
    private TMP_Text label;
    private readonly List<Image> images = new List<Image>();
    private string previousText;
    private Vector2 previousSize;
    private float previousFontSize;

    private void Awake() { label = GetComponent<TMP_Text>(); }

    private void LateUpdate()
    {
        if (label == null) return;
        var sprite = CurrencyUI.Icon;
        if (sprite == null) return; // 资源尚未就绪时保持原文字。
        bool changed = previousText != label.text || previousSize != label.rectTransform.rect.size
            || previousFontSize != label.fontSize || label.havePropertiesChanged;
        if (!changed) return;
        label.text = CurrencyUI.Format(label.text);
        if (string.IsNullOrEmpty(label.text)) { previousText = label.text; return; }
        int count = 0;
        for (int i = 0; (i = label.text.IndexOf(CurrencyUI.Space, i, System.StringComparison.Ordinal)) >= 0; i += CurrencyUI.Space.Length)
            count++;
        while (images.Count < count)
        {
            var go = new GameObject("CurrencyCoin", typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.raycastTarget = false; image.preserveAspect = true;
            images.Add(image);
        }
        foreach (var image in images) image.enabled = false;
        if (count > 0)
        {
            // 在 Canvas 重建前取得文字位置，不在 TMP 网格回调中创建图形。
            label.ForceMeshUpdate();
            int imageIndex = 0;
            var info = label.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                var character = info.characterInfo[i];
                int index = character.index;
                if (index + CurrencyUI.Space.Length > label.text.Length
                    || string.CompareOrdinal(label.text, index, CurrencyUI.Space, 0, CurrencyUI.Space.Length) != 0) continue;
                var image = images[imageIndex++];
                var rt = image.rectTransform;
                rt.anchorMin = rt.anchorMax = label.rectTransform.pivot;
                float advance = Mathf.Max(1f, character.xAdvance - character.origin);
                float size = Mathf.Min(character.pointSize * 0.9f, advance * 0.94f);
                rt.sizeDelta = Vector2.one * size;
                rt.anchoredPosition = new Vector2((character.origin + character.xAdvance) * 0.5f,
                    (character.ascender + character.descender) * 0.5f);
                image.color = new Color(1, 1, 1, label.color.a);
                image.enabled = true;
            }
        }
        previousText = label.text;
        previousSize = label.rectTransform.rect.size;
        previousFontSize = label.fontSize;
    }
}
