using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

/// <summary>数字使用现有文本，金币用普通 UI Image，不使用 TMP SpriteAsset。</summary>
public static class CurrencyUI
{
    internal const string Space = "\u3000\u2060";
    private static readonly Regex Prefix = new Regex(@"(?<total>总|累计)?金币\s*[:：]?\s*(?<open>(?:<(?:color|size|b)(?:=[^>]*)?>)*)(?<amount>[+\-−]?\s*\d+(?:\s*[~～–-]\s*\d+)?)");
    private static readonly Regex Suffix = new Regex(@"(?<amount>[+\-−]?\d+(?:\s*[~～–-]\s*\d+)?)(?<close>(?:</(?:color|size|b)>)*)(?:\s*)(?:金币|金)(?![币色光属])");
    private static Sprite icon;
    private static bool initialized;

    public static void Initialize()
    {
        if (initialized) return;
        initialized = true;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
    }

    internal static Sprite Icon
    {
        get
        {
            if (icon == null && Res.Ready) icon = Res.Load<Sprite>("Battle/CurrencyCoin");
            return icon;
        }
    }

    public static string Format(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        text = Prefix.Replace(text, m => (m.Groups["total"].Success ? "总计 " : "")
            + Space + m.Groups["open"].Value + m.Groups["amount"].Value.Trim());
        return Suffix.Replace(text, m => Space + m.Groups["amount"].Value + m.Groups["close"].Value);
    }

    public static void Set(TMP_Text label, string text)
    {
        if (label == null) return;
        Initialize();
        label.text = text;
        Attach(label);
    }

    private static void OnTextChanged(Object value)
    {
        var label = value as TMP_Text;
        if (label != null && label.GetComponentInParent<TMP_InputField>() == null) Attach(label);
    }

    private static void Attach(TMP_Text label)
    {
        if (label == null) return;

        string raw = label.text;
        if (string.IsNullOrEmpty(raw)) return;      // 文本为空/null 时不处理（避免 NRE）

        string formatted = Format(raw);
        if (string.IsNullOrEmpty(formatted) || formatted == raw) return;

        if (label.GetComponent<CurrencyAmount>() == null)
            label.gameObject.AddComponent<CurrencyAmount>();
    }
}
