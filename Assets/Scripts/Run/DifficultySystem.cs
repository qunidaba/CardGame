using UnityEngine;

namespace Roguelike
{
    /// <summary>难度规则逐级叠加；解锁进度独立于局内存档。</summary>
    public static class DifficultySystem
    {
        public const int MaxDifficulty = 5;
        private const string UnlockKey = "difficulty.highestUnlocked";
        public static int HighestUnlocked => Mathf.Clamp(SavesStore.GetInt(UnlockKey, 0), 0, MaxDifficulty);
        public static int Level(RunData run) => run == null ? 0 : Mathf.Clamp(run.difficulty, 0, MaxDifficulty);
        public static int EnemyBuff(RunData run) => Level(run) >= 5 ? 1 : 0;
        public static int MulliganPenalty(RunData run) => Level(run) >= 3 ? 1 : 0;
        public static int MulliganCardLimit(RunData run) => Level(run) >= 4 ? 4 : int.MaxValue;
        public static int EnemyGold(RunData run, int gold) => Level(run) >= 1 ? Mathf.FloorToInt(gold * .8f) : gold;
        public static bool AllowPotion(RunData run, bool elite, bool boss) => Level(run) < 2 || elite || boss;

        public static void Complete(int difficulty)
        {
            int next = Mathf.Clamp(difficulty + 1, 0, MaxDifficulty);
            if (next <= HighestUnlocked) return;
            SavesStore.SetInt(UnlockKey, next);
            SavesStore.Save();
        }

        public static string Effect(int level)
        {
            switch (level)
            {
                case 1: return "敌人掉落金币数量降低 20%";
                case 2: return "普通敌人不再掉落药水";
                case 3: return "每回合弃牌重抽次数 -1";
                case 4: return "弃牌重抽最多选择 4 张牌";
                case 5: return "所有敌人自带强化 1";
                default: return "无特殊效果";
            }
        }

        public static string Description(int level)
        {
            if (level <= 0) return Effect(0);
            var text = new System.Text.StringBuilder();
            for (int i = 1; i <= Mathf.Min(level, MaxDifficulty); i++)
                text.Append(i == 1 ? "" : "\n").Append(i).Append(". ").Append(Effect(i));
            return text.ToString();
        }
    }
}
