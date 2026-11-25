using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using Roguelike;
using Roguelike.Data;

/// <summary>结算与历史详情共用的只读数据副本，不依赖当前对局。</summary>
[Serializable]
public sealed class RunResultData
{
    public int version = 1;
    public int difficulty;
    public bool win, hasDamage, hasTotalGold, hasSeed, hasItems;
    public int actId, battleIndex, Gold, totalDamageDealt, totalGoldGained, seed;
    public int mainDestinySuit = -1;
    public int PotionSlotCap = 3;
    public List<int> RelicIds = new List<int>();
    public List<int> PotionIds = new List<int>();
    public List<int> destinyPoints = new List<int>();
    public List<string> battleLog = new List<string>();
    public bool HasMainDestiny => mainDestinySuit >= 0 && mainDestinySuit < 4;

    public static RunResultData Capture(RunData run, bool victory)
    {
        if (run == null) return null;
        return new RunResultData
        {
            win = victory, hasDamage = true, hasTotalGold = true, hasSeed = true, hasItems = true,
            difficulty = run.difficulty,
            actId = run.actId, battleIndex = run.battleIndex, Gold = run.Gold,
            totalDamageDealt = run.totalDamageDealt, totalGoldGained = run.totalGoldGained, seed = run.seed,
            mainDestinySuit = run.mainDestinySuit, PotionSlotCap = run.PotionSlotCap,
            RelicIds = new List<int>(run.RelicIds), PotionIds = new List<int>(run.PotionIds),
            destinyPoints = run.destinyPoints != null ? new List<int>(run.destinyPoints) : new List<int>(),
            battleLog = run.battleLog != null ? new List<string>(run.battleLog) : new List<string>()
        };
    }

    public static RunResultData FromHistory(RunHistory.Record record)
    {
        if (!string.IsNullOrEmpty(record.snapshot))
        {
            try
            {
                var saved = JsonUtility.FromJson<RunResultData>(record.snapshot);
                if (saved != null && saved.version == 1) return saved;
            }
            catch (ArgumentException) { /* 旧战绩仍可用摘要恢复。 */ }
        }
        var data = new RunResultData
        {
            win = (record.result ?? "").Contains("通关"), actId = record.actId,
            battleIndex = record.battleIndex, Gold = record.gold,
            battleLog = new List<string>((record.log ?? "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
        };
        string summary = record.summary ?? "";
        data.hasDamage = ReadNumber(summary, @"总伤害\s*(\d+)", out data.totalDamageDealt);
        data.hasTotalGold = ReadNumber(summary, @"总金币\s*(\d+)", out data.totalGoldGained);
        data.hasSeed = ReadNumber(summary, @"种子\s*[:：]?\s*(-?\d+)", out data.seed);
        string[] symbols = { "♠", "♥", "♣", "♦" };
        string[] suits = { "黑桃", "红桃", "梅花", "方块" };
        foreach (string symbol in symbols)
            if (ReadNumber(summary, Regex.Escape(symbol) + @"\s*(\d+)", out int points)) data.destinyPoints.Add(points);
        string main = Regex.Match(summary, @"主命格：([^\r\n（]+)").Groups[1].Value;
        for (int i = 0; i < suits.Length; i++) if (main.Contains(suits[i])) data.mainDestinySuit = i;
        var relics = Regex.Match(summary, @"(?m)^遗物[^：\r\n]*：([^\r\n]*)");
        var potions = Regex.Match(summary, @"(?m)^药水[^：\r\n]*：([^\r\n]*)");
        data.hasItems = relics.Success || potions.Success;
        var config = ConfigLoader.Config;
        if (config != null)
        {
            foreach (string name in relics.Groups[1].Value.Split('、'))
            {
                var item = config.relics.Find(r => r.name == name.Trim());
                if (item != null) data.RelicIds.Add(item.id);
            }
            foreach (string name in potions.Groups[1].Value.Split('、'))
            {
                var item = config.potions.Find(p => p.name == name.Trim());
                if (item != null) data.PotionIds.Add(item.id);
            }
        }
        if (ReadNumber(summary, @"药水（\d+/(\d+)）", out int cap)) data.PotionSlotCap = cap;
        data.PotionSlotCap = Math.Max(data.PotionSlotCap, data.PotionIds.Count);
        return data;
    }

    private static bool ReadNumber(string text, string pattern, out int number)
        => int.TryParse(Regex.Match(text, pattern).Groups[1].Value, out number);
}
