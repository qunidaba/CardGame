using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 牌型效果表：将牌型映射为具体效果
/// </summary>
public class HandEffectTable
{
    public enum EffectType
    {
        Damage,     // 造成伤害
        Defense,    // 获得防御
        DrawCard,   // 抽牌
        Heal,       // 回血
        HealPercentOfDamage,  // 按本次造成伤害的百分比回血（吸血）
        Note        // 仅用于预览显示的文字行（施状态 / 金币 / 自buff 等），不参与结算
    }

    public class HandEffect
    {
        public EffectType effectType;
        public int value;
        public string description;
        public string key;   // Note 合并用键（相同 key 的 Note 会合并 value）
        public int aux;      // Note 合并用附加数值（如状态持续回合）
    }

    /// <summary>
    /// 根据牌型获取对应效果列表
    /// </summary>
    public static List<HandEffect> GetEffects(HandTypeResult result)
    {
        if (!result.IsValid) return new List<HandEffect>();

        var effects = new List<HandEffect>();

        switch (result.type)
        {
            case HandType.OnePair:
                effects.Add(CreateEffect(EffectType.Damage, 1, "造成 1 点伤害"));
                effects.Add(CreateEffect(EffectType.Defense, 3, "获得 3 点防御"));
                break;

            case HandType.TwoConsecutivePairs:
                effects.Add(CreateEffect(EffectType.Damage, 6, "造成 6 点伤害"));
                effects.Add(CreateEffect(EffectType.DrawCard, 2, "额外抽 2 张牌"));
                effects.Add(CreateEffect(EffectType.Defense, 9, "获得 9 点防御"));
                break;

            case HandType.ThreeOfAKind:
                effects.Add(CreateEffect(EffectType.Damage, 6, "造成 6 点伤害"));
                effects.Add(CreateEffect(EffectType.Defense, 6, "获得 6 点防御"));
                break;

            case HandType.Straight3:
                effects.Add(CreateEffect(EffectType.Damage, 9, "造成 9 点伤害"));
                effects.Add(CreateEffect(EffectType.DrawCard, 1, "额外抽 1 张牌"));
                break;

            case HandType.Straight4:
                effects.Add(CreateEffect(EffectType.Damage, 11, "造成 11 点伤害"));
                effects.Add(CreateEffect(EffectType.DrawCard, 2, "额外抽 2 张牌"));
                effects.Add(CreateEffect(EffectType.Defense, 1, "获得 1 点防御"));
                break;

            case HandType.Straight5:
                effects.Add(CreateEffect(EffectType.Damage, 14, "造成 14 点伤害"));
                effects.Add(CreateEffect(EffectType.DrawCard, 3, "额外抽 3 张牌"));
                effects.Add(CreateEffect(EffectType.Defense, 2, "获得 2 点防御"));
                break;

            case HandType.Flush3:
                effects.Add(CreateEffect(EffectType.Damage, 12, "造成 12 点伤害"));
                effects.Add(CreateEffect(EffectType.Defense, 1, "获得 1 点防御"));
                break;

            case HandType.Flush4:
                effects.Add(CreateEffect(EffectType.Damage, 15, "造成 15 点伤害"));
                effects.Add(CreateEffect(EffectType.Defense, 3, "获得 3 点防御"));
                break;

            case HandType.Flush5:
                effects.Add(CreateEffect(EffectType.Damage, 20, "造成 20 点伤害"));
                effects.Add(CreateEffect(EffectType.Defense, 5, "获得 5 点防御"));
                break;

            case HandType.FullHouse:
                effects.Add(CreateEffect(EffectType.Damage, 10, "造成 10 点伤害"));
                effects.Add(CreateEffect(EffectType.Defense, 10, "获得 10 点防御"));
                break;

            case HandType.FourOfAKind:
                effects.Add(CreateEffect(EffectType.Damage, 20, "造成 20 点伤害"));
                effects.Add(CreateEffect(EffectType.Heal, 5, "回复 5 点血量"));
                effects.Add(CreateEffect(EffectType.Defense, 10, "获得 10 点防御"));
                effects.Add(CreateEffect(EffectType.DrawCard, 2, "额外抽 2 张牌"));
                break;

            case HandType.StraightFlush3:
                effects.Add(CreateEffect(EffectType.Damage, 11, "造成 11 点伤害"));
                effects.Add(CreateEffect(EffectType.DrawCard, 2, "额外抽 2 张牌"));
                effects.Add(CreateEffect(EffectType.Defense, 3, "获得 3 点防御"));
                break;

            case HandType.StraightFlush4:
                effects.Add(CreateEffect(EffectType.Damage, 15, "造成 15 点伤害"));
                effects.Add(CreateEffect(EffectType.DrawCard, 3, "额外抽 3 张牌"));
                effects.Add(CreateEffect(EffectType.Defense, 6, "获得 6 点防御"));
                break;

            case HandType.StraightFlush5:
                effects.Add(CreateEffect(EffectType.Damage, 20, "造成 20 点伤害"));
                effects.Add(CreateEffect(EffectType.DrawCard, 4, "额外抽 4 张牌"));
                effects.Add(CreateEffect(EffectType.Defense, 10, "获得 10 点防御"));
                break;
        }

        return effects;
    }

    private static HandEffect CreateEffect(EffectType type, int value, string description)
    {
        return new HandEffect { effectType = type, value = value, description = description };
    }

    /// <summary>把数值叠加到指定类型的效果上（不存在则新建），并自动刷新描述</summary>
    public static void AddOrMerge(List<HandEffect> effects, EffectType type, int amount)
    {
        if (effects == null || amount == 0) return;

        var e = effects.Find(x => x.effectType == type);
        if (e != null)
        {
            e.value += amount;
            e.description = Describe(type, e.value);
        }
        else
        {
            effects.Add(new HandEffect { effectType = type, value = amount, description = Describe(type, amount) });
        }
    }

    /// <summary>按效果类型生成描述文本</summary>
    public static string Describe(EffectType type, int value)
    {
        switch (type)
        {
            case EffectType.Damage: return $"造成 {value} 点伤害";
            case EffectType.Defense: return $"获得 {value} 点防御";
            case EffectType.DrawCard: return $"额外抽 {value} 张牌";
            case EffectType.Heal: return $"回复 {value} 点血量";
            case EffectType.HealPercentOfDamage: return $"回复伤害的 {value}%";
            default: return $"+{value}";
        }
    }

    /// <summary>加一行仅供预览显示的文字（不参与结算）</summary>
    public static void AddNote(List<HandEffect> effects, string text)
    {
        if (effects == null || string.IsNullOrEmpty(text)) return;
        effects.Add(new HandEffect { effectType = EffectType.Note, value = 0, description = text });
    }

    /// <summary>
    /// 加一行可合并的预览文字：相同 key 的条目累加 amount，并按 format(总amount, 最大回合数) 刷新描述。
    /// 回合数：任一来源为无限（&lt;=0）则结果视为无限（-1），否则取最大。
    /// </summary>
    public static void AddMergeNote(List<HandEffect> effects, string key, int amount, int duration, System.Func<int, int, string> format)
    {
        if (effects == null || string.IsNullOrEmpty(key) || format == null) return;
        if (amount == 0 && duration == 0) return;

        var e = effects.Find(x => x.effectType == EffectType.Note && x.key == key);
        if (e != null)
        {
            e.value += amount;
            int mergedDur = (e.aux <= 0 || duration <= 0) ? -1 : Mathf.Max(e.aux, duration);
            e.aux = mergedDur;
            e.description = format(e.value, e.aux);
        }
        else
        {
            effects.Add(new HandEffect
            {
                effectType = EffectType.Note,
                key = key,
                value = amount,
                aux = duration,
                description = format(amount, duration)
            });
        }
    }
}