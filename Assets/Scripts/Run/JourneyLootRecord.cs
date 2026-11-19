using System;
using System.Globalization;
using System.Collections.Generic;

/// <summary>以独立日志行保存真实交易和奖励，跟随现有对局存档与战绩持久化。</summary>
public sealed class JourneyLootRecord
{
    public string Kind, CardKey;
    public int Id, Amount, Price, ReplacedId;
    public bool Purchase;
    public const string Prefix = "@loot1|";

    public static string Encode(string kind, int id = 0, int amount = 1, int price = 0,
        string cardKey = "", bool purchase = false, int replacedId = 0)
        => Prefix + kind + "|" + id.ToString(CultureInfo.InvariantCulture) + "|"
            + amount.ToString(CultureInfo.InvariantCulture) + "|" + price.ToString(CultureInfo.InvariantCulture)
            + "|" + (cardKey ?? "").Replace("|", "") + "|" + (purchase ? "1" : "0")
            + "|" + replacedId.ToString(CultureInfo.InvariantCulture);

    public static bool TryDecode(string line, out JourneyLootRecord result)
    {
        result = null;
        if (line == null || !line.StartsWith(Prefix, StringComparison.Ordinal)) return false;
        var parts = line.Split('|');
        if (parts.Length != 8 || (parts[1] != "gold" && parts[1] != "relic" && parts[1] != "potion" && parts[1] != "enchantment")) return false;
        if (!Number(parts[2], out int id) || !Number(parts[3], out int amount)
            || !Number(parts[4], out int price) || !Number(parts[7], out int replaced)
            || id < 0 || price < 0 || replaced < 0 || (parts[6] != "0" && parts[6] != "1")) return false;
        result = new JourneyLootRecord { Kind = parts[1], Id = id, Amount = amount,
            Price = price, CardKey = parts[5], Purchase = parts[6] == "1", ReplacedId = replaced };
        return true;
    }

    private static bool Number(string value, out int number)
        => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);

    public static Dictionary<string, List<int>> CopyEnchantments(Dictionary<string, List<int>> source)
    {
        var copy = new Dictionary<string, List<int>>();
        if (source != null)
            foreach (var pair in source) copy[pair.Key] = pair.Value != null ? new List<int>(pair.Value) : new List<int>();
        return copy;
    }

    public static List<JourneyLootRecord> AddedEnchantments(Dictionary<string, List<int>> before, Dictionary<string, List<int>> after)
    {
        var added = new List<JourneyLootRecord>();
        if (after == null) return added;
        foreach (var pair in after)
        {
            var old = before != null && before.TryGetValue(pair.Key, out var ids) ? new List<int>(ids) : new List<int>();
            if (pair.Value == null) continue;
            foreach (int id in pair.Value)
                if (!old.Remove(id)) added.Add(new JourneyLootRecord { Kind = "enchantment", Id = id, Amount = 1, CardKey = pair.Key });
        }
        return added;
    }
}
