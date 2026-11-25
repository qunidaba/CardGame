using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>命运结晶与逐点充能格；只展示数据，不改动技能可用条件。</summary>
public sealed class FatePowerDisplay : MonoBehaviour
{
    private Image crystal;
    private TMP_Text caption;
    private readonly List<Image> pips = new List<Image>();
    private bool charged;
    private FatePowerStream stream;
    private static Sprite icon;
    private static readonly Color Lit = new Color32(193, 151, 246, 255);
    private static readonly Color Empty = new Color32(50, 43, 67, 255);

    public void Initialize(TMP_FontAsset font)
    {
        if (caption != null) return;
        if (icon == null)
        {
            var texture = Res.Load<Texture2D>("Battle/FatePowerCrystal");
            if (texture == null) texture = Resources.Load<Texture2D>("UI/FatePowerCrystal");
            if (texture != null)
                icon = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 100);
        }
        var back = Picture("UnlitCrystal", transform, new Vector2(0, -2), new Vector2(48, 48));
        back.sprite = icon;
        back.enabled = icon != null;
        back.preserveAspect = true;
        back.color = new Color(.25f, .23f, .32f);
        crystal = Picture("ChargedCrystal", transform, new Vector2(0, -2), new Vector2(48, 48));
        crystal.sprite = icon;
        crystal.enabled = icon != null;
        crystal.preserveAspect = true;
        crystal.type = Image.Type.Filled;
        crystal.fillMethod = Image.FillMethod.Vertical;
        crystal.fillOrigin = (int)Image.OriginVertical.Bottom;
        crystal.fillAmount = 0;

        var go = new GameObject("Amount", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        caption = go.GetComponent<TextMeshProUGUI>();
        if (font != null) caption.font = font;
        caption.fontSize = 16;
        caption.alignment = TextAlignmentOptions.Left;
        caption.color = new Color32(216, 203, 235, 255);
        caption.raycastTarget = false;
        caption.enableWordWrapping = false;
        Place(caption.rectTransform, new Vector2(56, 0), new Vector2(152, 23));
    }

    public void Refresh(int amount, int capacity, bool unlocked)
    {
        if (caption == null) return;
        capacity = Mathf.Max(1, capacity);
        amount = Mathf.Clamp(amount, 0, capacity);
        charged = unlocked && amount >= capacity;
        if (stream != null) stream.SetCharged(charged);
        crystal.fillAmount = unlocked ? (float)amount / capacity : 0;
        crystal.color = Color.white;
        caption.text = unlocked ? $"命运之力 {amount}/{capacity}" : "命运之力 未解锁";
        caption.color = charged ? new Color32(255, 224, 164, 255) : new Color32(216, 203, 235, 255);
        int columns = Mathf.CeilToInt(capacity / 2f);
        float step = Mathf.Min(14, 144f / columns);
        while (pips.Count < capacity)
            pips.Add(Picture("ChargePoint" + pips.Count, transform, Vector2.zero, Vector2.one));
        for (int i = 0; i < pips.Count; i++)
        {
            var pip = pips[i];
            pip.gameObject.SetActive(unlocked && i < capacity);
            if (i >= capacity) continue;
            Place(pip.rectTransform, new Vector2(58 + (i % columns) * step, -28 - (i / columns) * 11),
                new Vector2(step - 3, 7));
            pip.color = unlocked && i < amount ? (charged ? (Color)new Color32(244, 201, 125, 255) : Lit) : Empty;
        }
    }

    private void LateUpdate()
    {
        if (crystal == null || !charged) return;
        float pulse = .5f + .5f * Mathf.Sin(Time.time * 3);
        crystal.color = Color.Lerp(new Color(.8f, .72f, 1), Color.white, pulse);
    }

    public void SetSkillTarget(Button skill)
    {
        if (crystal == null) return;
        if (stream == null)
        {
            var go = new GameObject("SkillReadyStreams", typeof(RectTransform), typeof(CanvasRenderer), typeof(FatePowerStream));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            stream = go.GetComponent<FatePowerStream>();
            Place(stream.rectTransform, Vector2.zero, new Vector2(210, 52));
        }
        stream.Bind(crystal.rectTransform, skill);
        stream.SetCharged(charged);
    }

    private static Image Picture(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        Place(image.rectTransform, position, size);
        return image;
    }

    private static void Place(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }
}
