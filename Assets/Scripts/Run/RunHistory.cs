using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Roguelike.Data;

namespace Roguelike
{
    /// <summary>
    /// 战绩历史：把每局结束（通关/失败）的记录持久化到 PlayerPrefs，供主菜单「战绩查看」。
    /// 用「键值 + 分隔符」存储，避免 JsonUtility 泛型在 AOT 下的问题。
    /// </summary>
    public static class RunHistory
    {
        private const string CountKey = "rh_count";
        private const int MaxRecords = 30;

        public struct Record
        {
            public string result;      // 通关胜利 / 战斗失败
            public int actId;
            public int battlesWon;
            public int gold;
            public int battleIndex;
            public long timeUnix;
            public string log;         // 战斗轨迹（\n 连接）
            public string deck;        // 牌组附魔（\n 连接，如「A♠：毒刃」）
            public string summary;     // 一局回顾摘要（与结算面板一致）
            public string snapshot;    // 完整结算数据，旧战绩允许为空
        }

        public static int Count => PlayerPrefs.GetInt(CountKey, 0);

        /// <summary>追加一条战绩（保留最近 MaxRecords 条）</summary>
        public static void Add(string result, int actId, int battlesWon, int gold, int battleIndex, List<string> log, List<string> deck, string summary, RunData run = null)
        {
            int n = PlayerPrefs.GetInt(CountKey, 0);

            // 满了：丢弃最旧（下标 0），整体前移
            if (n >= MaxRecords)
            {
                for (int i = 1; i < n; i++)
                {
                    PlayerPrefs.SetString($"rh_{i - 1}_meta", PlayerPrefs.GetString($"rh_{i}_meta", ""));
                    PlayerPrefs.SetString($"rh_{i - 1}_log", PlayerPrefs.GetString($"rh_{i}_log", ""));
                    PlayerPrefs.SetString($"rh_{i - 1}_deck", PlayerPrefs.GetString($"rh_{i}_deck", ""));
                    PlayerPrefs.SetString($"rh_{i - 1}_summary", PlayerPrefs.GetString($"rh_{i}_summary", ""));
                    PlayerPrefs.SetString($"rh_{i - 1}_snapshot", PlayerPrefs.GetString($"rh_{i}_snapshot", ""));
                }
                n = MaxRecords - 1;
            }

            long t = UnixNow();
            PlayerPrefs.SetString($"rh_{n}_meta", $"{result}|{actId}|{battlesWon}|{gold}|{battleIndex}|{t}");
            PlayerPrefs.SetString($"rh_{n}_log", log != null ? string.Join("\n", log) : "");
            PlayerPrefs.SetString($"rh_{n}_deck", deck != null ? string.Join("\n", deck) : "");
            PlayerPrefs.SetString($"rh_{n}_summary", summary ?? "");
            var snapshot = RunResultData.Capture(run, (result ?? "").Contains("通关"));
            PlayerPrefs.SetString($"rh_{n}_snapshot", snapshot != null ? JsonUtility.ToJson(snapshot) : "");
            PlayerPrefs.SetInt(CountKey, n + 1);
            PlayerPrefs.Save();
        }

        /// <summary>清空全部战绩</summary>
        public static void Clear()
        {
            PlayerPrefs.DeleteKey(CountKey);
            for (int i = 0; i < MaxRecords; i++)
            {
                PlayerPrefs.DeleteKey($"rh_{i}_meta");
                PlayerPrefs.DeleteKey($"rh_{i}_log");
                PlayerPrefs.DeleteKey($"rh_{i}_deck");
                PlayerPrefs.DeleteKey($"rh_{i}_summary");
                PlayerPrefs.DeleteKey($"rh_{i}_snapshot");
            }
            PlayerPrefs.Save();
        }

        public static Record Get(int index)
        {
            var rec = new Record();
            string meta = PlayerPrefs.GetString($"rh_{index}_meta", "");
            if (!string.IsNullOrEmpty(meta))
            {
                var p = meta.Split('|');
                if (p.Length >= 6)
                {
                    rec.result = p[0];
                    int.TryParse(p[1], out rec.actId);
                    int.TryParse(p[2], out rec.battlesWon);
                    int.TryParse(p[3], out rec.gold);
                    int.TryParse(p[4], out rec.battleIndex);
                    long.TryParse(p[5], out rec.timeUnix);
                }
            }
            rec.log = PlayerPrefs.GetString($"rh_{index}_log", "");
            rec.deck = PlayerPrefs.GetString($"rh_{index}_deck", "");
            rec.summary = PlayerPrefs.GetString($"rh_{index}_summary", "");
            rec.snapshot = PlayerPrefs.GetString($"rh_{index}_snapshot", "");
            return rec;
        }

        private static long UnixNow()
            => (long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalSeconds;

        /// <summary>一局回顾摘要（与结算面板 ResultPanel 一致，不含战斗轨迹）</summary>
        public static string BuildSummary(RunData run, bool win)
        {
            if (run == null) return "（无对局数据）";

            var sb = new StringBuilder();
            sb.AppendLine($"结果：{(win ? "通关胜利" : "战斗失败")}");
            sb.AppendLine($"章节：第 {run.actId} 章    到达：第 {run.battleIndex} 场战斗");
            sb.AppendLine($"生命：{run.CurrentHp} / {run.MaxHp}    金币：{run.Gold}    种子：{run.seed}");
            if (run.destinyPoints != null && run.destinyPoints.Count >= 4)
                sb.AppendLine($"命格：♠{run.destinyPoints[(int)Suit.Spade]}  ♥{run.destinyPoints[(int)Suit.Heart]}  ♣{run.destinyPoints[(int)Suit.Club]}  ♦{run.destinyPoints[(int)Suit.Diamond]}");
            if (run.HasMainDestiny)
                sb.AppendLine($"主命格：{DestinyInfo.SuitName((Suit)run.mainDestinySuit)}（命运之力 {run.fatePower}/{RunData.FatePowerMax}）");
            sb.AppendLine($"遗物（{run.RelicIds.Count}/6）：{JoinRelicNames(run)}");
            sb.AppendLine($"药水（{run.PotionIds.Count}/3）：{JoinPotionNames(run)}");
            sb.AppendLine($"统计：战斗胜利 {run.battlesWon} 场 · 总伤害 {run.totalDamageDealt} · 总金币 {run.totalGoldGained}");
            return sb.ToString();
        }

        private static string JoinRelicNames(RunData run)
        {
            if (run.RelicIds.Count == 0) return "无";
            var sb = new StringBuilder();
            for (int i = 0; i < run.RelicIds.Count; i++)
            {
                var r = ConfigLoader.GetRelic(run.RelicIds[i]);
                if (i > 0) sb.Append("、");
                sb.Append(r != null ? r.name : $"#{run.RelicIds[i]}");
            }
            return sb.ToString();
        }

        private static string JoinPotionNames(RunData run)
        {
            if (run.PotionIds.Count == 0) return "无";
            var sb = new StringBuilder();
            for (int i = 0; i < run.PotionIds.Count; i++)
            {
                var p = ConfigLoader.GetPotion(run.PotionIds[i]);
                if (i > 0) sb.Append("、");
                sb.Append(p != null ? p.name : $"#{run.PotionIds[i]}");
            }
            return sb.ToString();
        }
    }
}
