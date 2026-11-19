using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>将既有日志归并为遭遇与事件节点，保留每条原始详情。</summary>
public sealed class RunJourneyNode
{
    public bool IsEvent, IsShop, IsElite, IsBoss, Won;
    public string Title;
    public readonly List<string> Details = new List<string>();
    public readonly List<JourneyLootRecord> Loot = new List<JourneyLootRecord>();
}

public static class RunJourney
{
    public static bool ShouldLogShop(IReadOnlyList<string> log, bool restoring)
    {
        if (!restoring || log == null) return true;
        for (int i = log.Count - 1; i >= 0; i--)
        {
            string line = log[i]?.Trim() ?? "";
            if (line.StartsWith("进入商店", StringComparison.Ordinal)) return false;
            if (line.StartsWith("遭遇：", StringComparison.Ordinal) || line.StartsWith("进入事件", StringComparison.Ordinal)) return true;
        }
        return true;
    }

    public static string EnemyBaseName(string displayName)
        => Regex.Replace(displayName ?? "", @"\s*(?:强化|虚弱)\s*\d+\s*$", "").Trim();

    public static List<int> LegacyGoldChanges(RunJourneyNode node)
    {
        var result = new List<int>();
        foreach (string raw in node.Details)
        {
            string line = Regex.Replace(raw ?? "", "<[^>]+>", "");
            if (!line.StartsWith("获得：", StringComparison.Ordinal)
                && !line.StartsWith("事件结果：", StringComparison.Ordinal)) continue;
            foreach (string part in Regex.Split(line, @"[；;]|(?:\s+·\s+)"))
            {
                if (part.Contains("胜利后") || part.Contains("下场") || part.Contains("下次")) continue;
                var signed = Regex.Match(part, @"金币\s*([+\-−])\s*(\d+)");
                if (signed.Success && int.TryParse(signed.Groups[2].Value, out int value))
                { result.Add(signed.Groups[1].Value == "+" ? value : -value); continue; }
                var gain = Regex.Match(part, @"(?:获得|得到|奖励)\s*(\d+)\s*(?:枚)?金币|获得金币\s*[:：]?\s*(\d+)");
                if (gain.Success && int.TryParse(gain.Groups[1].Success ? gain.Groups[1].Value : gain.Groups[2].Value, out value))
                { result.Add(value); continue; }
                var loss = Regex.Match(part, @"(?:失去|花费|支付|扣除|投入)\s*(\d+)\s*金币");
                if (loss.Success && int.TryParse(loss.Groups[1].Value, out value)) result.Add(-value);
            }
        }
        return result;
    }

    /// <summary>仅接受明确的获得记录，事件名称、挑战预告与失去物品都不算获得。</summary>
    public static bool HasObtainedItem(RunJourneyNode node, string name, bool potion)
    {
        if (node == null || string.IsNullOrEmpty(name)) return false;
        string kind = potion ? "药水：" : "遗物：";
        foreach (string raw in node.Details)
        {
            string line = Regex.Replace(raw ?? "", "<[^>]+>", "").Trim();
            bool reward = line.StartsWith("获得：", StringComparison.Ordinal);
            if (reward) line = line.Substring(3);
            else if (line.StartsWith("事件结果：", StringComparison.Ordinal)) line = line.Substring(5);
            else if (!line.StartsWith("获得" + kind, StringComparison.Ordinal)) continue;
            foreach (string part in Regex.Split(line, @"[；;\r\n]|(?:\s+·\s+)"))
            {
                string message = part.Trim();
                if (message.Contains("竞拍成功") && message.Contains("《" + name + "》")) return true;
                string prefix = message.StartsWith("获得" + kind, StringComparison.Ordinal) ? "获得" + kind
                    : reward && message.StartsWith(kind, StringComparison.Ordinal) ? kind : null;
                if (prefix == null) continue;
                string items = message.Substring(prefix.Length);
                if (items.Contains("槽已满") || items.Contains("需要替换") || items.Contains("胜利后")) continue;
                foreach (string item in items.Split('、'))
                    if (item.Trim(' ', '。', '（', '）') == name) return true;
            }
        }
        return false;
    }

    public static List<RunJourneyNode> Build(IEnumerable<string> log)
    {
        var nodes = new List<RunJourneyNode>();
        RunJourneyNode current = null;
        if (log == null) return nodes;
        foreach (string raw in log)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string line = raw.Trim();
            bool combat = line.StartsWith("遭遇：", StringComparison.Ordinal);
            bool ev = line.StartsWith("进入事件", StringComparison.Ordinal);
            bool shop = line.StartsWith("进入商店", StringComparison.Ordinal);
            if (combat || ev || shop)
            {
                current = new RunJourneyNode
                {
                    IsEvent = ev || shop, IsShop = shop,
                    IsBoss = combat && line.Contains("（Boss）"), IsElite = combat && line.Contains("（精英）"),
                    Title = shop ? "旅途商店" : combat ? line.Substring(3).Replace("（Boss）", "").Replace("（精英）", "").Trim()
                        : line.Substring(4).Trim('「', '」', ' ', '：')
                };
                nodes.Add(current);
            }
            if (current == null) { current = new RunJourneyNode { Title = "旅途记录" }; nodes.Add(current); }
            if (line.StartsWith(JourneyLootRecord.Prefix, StringComparison.Ordinal))
            {
                if (JourneyLootRecord.TryDecode(line, out var loot)) current.Loot.Add(loot);
                continue;
            }
            current.Details.Add(line);
            if (!current.IsEvent && line.StartsWith("胜利", StringComparison.Ordinal)) current.Won = true;
        }
        return nodes;
    }
}
