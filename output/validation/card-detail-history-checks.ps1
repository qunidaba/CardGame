$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../../Assets/Scripts/UI/Panels/CardDetailPanel.cs') -Raw
$start = $source.IndexOf('    private static List<EnchantmentData> ResolveEnchantments(')
$end = $source.IndexOf('    private static string ResourceName(', $start)
if ($start -lt 0 -or $end -lt 0) { throw 'Cannot locate actual card detail resolver' }
$method = $source.Substring($start, $end - $start).Replace('private static', 'public static')
$harness = @'
using System;
using System.Collections.Generic;
public enum Suit { Spade, Heart, Club, Diamond }
public class EnchantmentData { public int id; public string name, description, rarity; }
public class AllConfig { public List<EnchantmentData> enchantments = new List<EnchantmentData>(); }
public static class ConfigLoader {
    public static AllConfig Config = new AllConfig();
    public static EnchantmentData GetEnchantment(int id) { return Config.enchantments.Find(e => e.id == id); }
}
public class RunData {
    public List<int> ids = new List<int>();
    public List<int> GetCardEnchantments(int rank, Suit suit) { return ids; }
}
public class RunDirector { public static RunDirector Instance; public RunData RunData = new RunData(); }
public static class CardDetailHistoryChecks {
METHOD
    public static string Run() {
        var historical = new EnchantmentData { id = 1, name = "历史附魔", description = "历史效果" };
        var current = new EnchantmentData { id = 2, name = "当前附魔", description = "当前效果" };
        ConfigLoader.Config.enchantments.Add(historical);
        ConfigLoader.Config.enchantments.Add(current);
        RunDirector.Instance = new RunDirector();
        RunDirector.Instance.RunData.ids.Add(2);
        var saved = new List<string> { "历史附魔", "历史附魔", "已移除附魔" };
        var result = ResolveEnchantments(14, Suit.Spade, saved);
        if (result.Count != 3 || result[0] != historical || result[1] != historical
            || result[2].name != "已移除附魔" || result[2].description.Length == 0)
            throw new Exception("Historical names, duplicates or missing-config fallback failed");
        if (saved.Count != 3 || RunDirector.Instance.RunData.ids[0] != 2)
            throw new Exception("Source records were modified");
        if (ResolveEnchantments(14, Suit.Spade, new List<string>()).Count != 0)
            throw new Exception("Empty historical card leaked current-run enchantments");
        result = ResolveEnchantments(14, Suit.Spade, null);
        if (result.Count != 1 || result[0] != current)
            throw new Exception("Live detail did not reset to current-run data");
        RunDirector.Instance = null;
        result = ResolveEnchantments(14, Suit.Spade, new List<string> { "历史附魔" });
        if (result.Count != 1 || result[0] != historical)
            throw new Exception("History depends on a running game");
        if (ResolveEnchantments(14, Suit.Spade, null).Count != 0)
            throw new Exception("No current game fallback failed");
        return "PASS: history with/without a live run, empty historical cards, duplicates, missing configuration, and switching back to live details.";
    }
}
'@
Add-Type -TypeDefinition $harness.Replace('METHOD', $method)
[CardDetailHistoryChecks]::Run()
