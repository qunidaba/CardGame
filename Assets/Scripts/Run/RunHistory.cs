using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Roguelike.Data;

namespace Roguelike
{
    /// <summary>
    /// 战绩历史：把每局结束（通关/失败）的记录持久化到 Saves/userdata.json，供主菜单「战绩查看」。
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

        private static bool migrated;

        private static void EnsureMigrated()
        {
            if (migrated) return;
            migrated = true;
            if (SavesStore.Has(CountKey)) return;      // 文件里已有战绩
            int old = PlayerPrefs.GetInt(CountKey, 0);
            if (old <= 0) return;
            int upto = Mathf.Min(old, MaxRecords);
            SavesStore.SetInt(CountKey, upto);
            string[] sufs = { "meta", "log", "deck", "summary", "snapshot" };
            for (int i = 0; i < upto; i++)
                foreach (var suf in sufs)
                {
                    string k = $"rh_{i}_{suf}";
                    string v = PlayerPrefs.GetString(k, "");
                    if (!string.IsNullOrEmpty(v)) SavesStore.SetString(k, v);
                }
            SavesStore.Save();
            ClearPlayerPrefsSource();
        }

        private static void ClearPlayerPrefsSource()
        {
            string[] sufs = { "meta", "log", "deck", "summary", "snapshot" };
            PlayerPrefs.DeleteKey(CountKey);
            for (int i = 0; i < MaxRecords; i++)
                foreach (var suf in sufs) PlayerPrefs.DeleteKey($"rh_{i}_{suf}");
            PlayerPrefs.Save();
        }

        public static int Count { get { EnsureMigrated(); return SavesStore.GetInt(CountKey, 0); } }

        /// <summary>追加一条战绩（保留最近 MaxRecords 条）</summary>
        public static bool Add(string result, int actId, int battlesWon, int gold, int battleIndex, List<string> log, List<string> deck, string summary, RunData run = null)
        {
            EnsureMigrated();
            int n = SavesStore.GetInt(CountKey, 0);

            // 满了：丢弃最旧（下标 0），整体前移
            if (n >= MaxRecords)
            {
                string[] sufs = { "meta", "log", "deck", "summary", "snapshot" };
                for (int i = 1; i < n; i++)
                    foreach (var suf in sufs)
                        SavesStore.SetString($"rh_{i - 1}_{suf}", SavesStore.GetString($"rh_{i}_{suf}", ""));
                n = MaxRecords - 1;
            }

            long t = UnixNow();
            SavesStore.SetString($"rh_{n}_meta", $"{result}|{actId}|{battlesWon}|{gold}|{battleIndex}|{t}");
            SavesStore.SetString($"rh_{n}_log", log != null ? string.Join("\n", log) : "");
            SavesStore.SetString($"rh_{n}_deck", deck != null ? string.Join("\n", deck) : "");
            SavesStore.SetString($"rh_{n}_summary", summary ?? "");
            var snapshot = RunResultData.Capture(run, (result ?? "").Contains("通关"));
            SavesStore.SetString($"rh_{n}_snapshot", snapshot != null ? JsonUtility.ToJson(snapshot) : "");
            SavesStore.SetInt(CountKey, n + 1);
            return SavesStore.TrySave();
        }

        /// <summary>清空全部战绩</summary>
        public static void Clear()
        {
            EnsureMigrated();
            SavesStore.DeleteKey(CountKey);
            string[] sufs = { "meta", "log", "deck", "summary", "snapshot" };
            for (int i = 0; i < MaxRecords; i++)
                foreach (var suf in sufs) SavesStore.DeleteKey($"rh_{i}_{suf}");
            SavesStore.Save();
            ClearPlayerPrefsSource();   // 防止下次又从旧 PlayerPrefs 迁移回来
        }

        public static Record Get(int index)
        {
            EnsureMigrated();
            var rec = new Record();
            string meta = SavesStore.GetString($"rh_{index}_meta", "");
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
            rec.log = SavesStore.GetString($"rh_{index}_log", "");
            rec.deck = SavesStore.GetString($"rh_{index}_deck", "");
            rec.summary = SavesStore.GetString($"rh_{index}_summary", "");
            rec.snapshot = SavesStore.GetString($"rh_{index}_snapshot", "");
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
            sb.AppendLine($"难度：{run.difficulty}");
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
