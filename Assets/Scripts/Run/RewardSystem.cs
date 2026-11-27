using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Roguelike.Data;

namespace Roguelike
{
    /// <summary>
    /// 奖励系统：战斗胜利后生成附魔三选一、宝箱奖励等
    /// </summary>
    public class RewardSystem
    {
        /// <summary>
        /// 随机遗物池：按稀有度筛选，排除事件专属与**已拥有**的遗物。
        /// 已拥有的不会出现在池子里；若该档已全部拥有，池子为空（本次不给遗物）。
        /// </summary>
        public static List<RelicData> GetRandomRelicPool(RunData runData, string rarityFilter)
        {
            return ConfigLoader.Config.relics.FindAll(r =>
                RarityUtil.Matches(r.rarity, rarityFilter) &&
                !r.eventOnly &&
                (runData == null || !runData.HasRelic(r.id)));
        }
        // ===== 测试用掉率倍率（Inspector 可调，或代码修改）=====
        public static float RelicDropRateMultiplier = 1f;   // 遗物掉率倍率
        public static float PotionDropRateMultiplier = 1f;  // 药水掉率倍率
        public static bool ForceRelicDrop = true;          // 强制掉落遗物（测试用）
        public static bool ForcePotionDrop = false;         // 强制掉落药水（测试用）

        /// <summary>药水稀有度掉落权重：普通 45 / 稀有 30 / 史诗 25</summary>
        private static readonly (string rarity, int weight)[] PotionRarityWeights =
        {
            ("Common", 45), ("Rare", 30), ("Epic", 25)
        };

        public CombatReward GenerateCombatReward(RunData runData, bool isElite, bool isBoss, List<EnemyData> enemies = null)
        {
            var reward = new CombatReward();

            // 金币：每个敌人各滚一次自己的 goldRange 再求和（没有敌人数据时退回按类型给固定范围）
            if (enemies != null && enemies.Count > 0)
            {
                int gold = 0;
                foreach (var e in enemies)
                {
                    if (e == null || e.goldRange == null || e.goldRange.Count < 2) continue;
                    int lo = e.goldRange[0];
                    int hi = Mathf.Max(lo, e.goldRange[1]);
                    gold += UnityEngine.Random.Range(lo, hi + 1);
                }
                reward.gold = gold;
            }
            else if (isBoss)
            {
                reward.gold = UnityEngine.Random.Range(50, 101);
            }
            else if (isElite)
            {
                reward.gold = UnityEngine.Random.Range(25, 51);
            }
            else
            {
                reward.gold = UnityEngine.Random.Range(10, 31);
            }

            reward.gold = DifficultySystem.EnemyGold(runData, reward.gold);

            // 精英/Boss 额外奖励：遗物掉落
            if (isElite || isBoss)
            {
                float relicChance = 1f;
                relicChance *= RelicDropRateMultiplier;

                if (ForceRelicDrop || UnityEngine.Random.value < relicChance)
                {
                    var rarity = isBoss ? "Epic" : (isElite ? "Rare" : "Common");
                    var relics = GetRandomRelicPool(runData, rarity);
                    if (relics.Count > 0)
                        reward.relicId = relics[UnityEngine.Random.Range(0, relics.Count)].id;
                }
            }

            // 药水掉落：精英/Boss 必掉，普通战斗 30%
            float potionChance = (isElite || isBoss) ? 1f : 0.3f;
            potionChance *= PotionDropRateMultiplier;
            if (DifficultySystem.AllowPotion(runData, isElite, isBoss)
                && (ForcePotionDrop || potionChance >= 1f || UnityEngine.Random.value < potionChance))
            {
                var potion = PickRandomPotionByRarity();
                if (potion != null) reward.potionId = potion.id;
            }

            // 附魔三选一（梅花 Lv2 → 四选一）——选项数集中在 DestinyPassiveSystem
            int optCount = DestinyPassiveSystem.GetEnchantOptionCount(runData);
            reward.enchantmentOptions = GenerateEnchantmentOptions(runData, optCount);

            // 图鉴：战斗奖励里出现过的都算「发现」
            if (reward.relicId > 0) CodexData.DiscoverRelic(reward.relicId);
            if (reward.potionId > 0) CodexData.DiscoverPotion(reward.potionId);
            foreach (var opt in reward.enchantmentOptions)
                CodexData.DiscoverEnchantment(opt.enchantmentId);

            return reward;
        }

        public List<EnchantmentRewardOption> GenerateEnchantmentOptions(RunData runData, int count, string rarityFilter = "")
        {
            var options = new List<EnchantmentRewardOption>();
            var availableCards = GetAvailableCardKeys(runData);

            // 随机打乱所有牌
            var shuffled = new List<string>(availableCards);
            for (int i = 0; i < shuffled.Count; i++)
            {
                int j = UnityEngine.Random.Range(i, shuffled.Count);
                var temp = shuffled[i];
                shuffled[i] = shuffled[j];
                shuffled[j] = temp;
            }

            var usedCards = new HashSet<string>();

            // 逐张牌尝试：排除该牌「已有的附魔」，抽不到就换下一张
            for (int i = 0; i < shuffled.Count && options.Count < count; i++)
            {
                string cardKey = shuffled[i];
                if (usedCards.Contains(cardKey)) continue;

                var existing = ExistingEnchants(runData, cardKey);
                var enchantment = PickRandomEnchantment(runData, rarityFilter, existing);
                if (enchantment == null) continue;   // 这张牌的候选都被排除了

                usedCards.Add(cardKey);
                options.Add(new EnchantmentRewardOption
                {
                    cardKey = cardKey,
                    cardDisplayName = GetCardDisplayName(cardKey),
                    enchantmentId = enchantment.id
                });
            }

            // 不足时补充（同样排除已有附魔，且不重复牌）
            int guard = 0;
            while (options.Count < count && guard++ < 300 && availableCards.Count > 0)
            {
                string cardKey = availableCards[UnityEngine.Random.Range(0, availableCards.Count)];
                if (usedCards.Contains(cardKey)) continue;

                var existing = ExistingEnchants(runData, cardKey);
                var enchantment = PickRandomEnchantment(runData, rarityFilter, existing);
                if (enchantment == null) continue;

                usedCards.Add(cardKey);
                options.Add(new EnchantmentRewardOption
                {
                    cardKey = cardKey,
                    cardDisplayName = GetCardDisplayName(cardKey),
                    enchantmentId = enchantment.id
                });
            }

            return options;
        }

        /// <summary>某张牌身上已有的附魔 id 集合。</summary>
        private static HashSet<int> ExistingEnchants(RunData runData, string cardKey)
        {
            var set = new HashSet<int>();
            if (runData == null || string.IsNullOrEmpty(cardKey)) return set;
            var parts = cardKey.Split('_');
            if (parts.Length == 2 && System.Enum.TryParse(parts[0], out Suit suit) && int.TryParse(parts[1], out int rank))
                foreach (var id in runData.GetCardEnchantments(rank, suit)) set.Add(id);
            return set;
        }

        public void ApplyEnchantmentReward(RunData runData, EnchantmentRewardOption option)
        {
            if (option == null) return;

            // 解析 cardKey (如 "Spade_14")
            var parts = option.cardKey.Split('_');
            if (parts.Length == 2 && 
                System.Enum.TryParse(parts[0], out Suit suit) && 
                int.TryParse(parts[1], out int rank))
            {
                int goldBefore = runData.Gold;
                var before = JourneyLootRecord.CopyEnchantments(runData.cardEnchantmentIds);
                runData.AddEnchantment(rank, suit, option.enchantmentId, allowBonus: true);
                foreach (var added in JourneyLootRecord.AddedEnchantments(before, runData.cardEnchantmentIds))
                    runData.LogBattle(JourneyLootRecord.Encode("enchantment", added.Id, cardKey: added.CardKey));
                if (runData.Gold != goldBefore)
                    runData.LogBattle(JourneyLootRecord.Encode("gold", amount: runData.Gold - goldBefore));
                Debug.Log($"[RewardSystem] 给 {option.cardDisplayName} 添加附魔: {ConfigLoader.GetEnchantment(option.enchantmentId)?.name}");
            }
        }

        private List<string> GetAvailableCardKeys(RunData runData)
        {
            var suits = new[] { "Spade", "Heart", "Club", "Diamond" };
            var keys = new List<string>();
            foreach (var suit in suits)
            {
                for (int rank = 2; rank <= 14; rank++)
                {
                    keys.Add($"{suit}_{rank}");
                }
            }
            return keys;
        }

        private string GetCardDisplayName(string cardKey)
        {
            var parts = cardKey.Split('_');
            if (parts.Length != 2) return cardKey;
            string suit = parts[0];
            int rank = int.Parse(parts[1]);

            string rankStr = rank switch
            {
                11 => "J",
                12 => "Q",
                13 => "K",
                14 => "A",
                _ => rank.ToString()
            };

            string suitSymbol = suit switch
            {
                "Spade" => "♠",
                "Heart" => "♥",
                "Club" => "♣",
                "Diamond" => "♦",
                _ => ""
            };

            return $"{rankStr}{suitSymbol}";
        }

        /// <summary>按稀有度权重（普通 45 / 稀有 30 / 史诗 25）随机一种药水；该稀有度为空则跳过。
        /// 事件专属药水（rarity = Event）不参与随机掉落。</summary>
        private static PotionData PickRandomPotionByRarity()
        {
            var all = ConfigLoader.Config?.potions;
            if (all == null || all.Count == 0) return null;

            var pool = all.FindAll(p => p.rarity != "Event");
            if (pool.Count == 0) return null;

            int total = 0;
            foreach (var w in PotionRarityWeights)
                if (pool.Exists(p => p.rarity == w.rarity)) total += w.weight;

            if (total <= 0) return pool[UnityEngine.Random.Range(0, pool.Count)];

            int roll = UnityEngine.Random.Range(0, total);
            foreach (var w in PotionRarityWeights)
            {
                var sub = pool.FindAll(p => p.rarity == w.rarity);
                if (sub.Count == 0) continue;
                if (roll < w.weight) return sub[UnityEngine.Random.Range(0, sub.Count)];
                roll -= w.weight;
            }
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        // 附魔抽取统一规则：先按稀有度比例定档、档内再按各附魔 weight 抽
        public static readonly (string rarity, int weight)[] EnchantRarityWeights =
        {
            ("Common", 55), ("Rare", 35), ("Epic", 10)
        };

        /// <summary>
        /// 统一抽取：candidates 需已做资格过滤（weight>0 / 稀有度过滤 / 排除已有）。
        /// 先在 Common/Rare/Epic 间按 55/35/10 定档（只在实际有候选的档位间归一化），再档内按 weight 抽。
        /// </summary>
        public static EnchantmentData PickEnchantmentByRarityTier(List<EnchantmentData> candidates)
        {
            if (candidates == null || candidates.Count == 0) return null;

            var buckets = new Dictionary<string, List<EnchantmentData>>();
            var usable = new List<(string rarity, int weight)>();
            int totalTierWeight = 0;
            foreach (var w in EnchantRarityWeights)
            {
                var list = new List<EnchantmentData>();
                foreach (var e in candidates)
                {
                    if (e == null || e.weight <= 0 || e.rarity != w.rarity) continue;
                    list.Add(e);
                }
                if (list.Count == 0) continue;
                buckets[w.rarity] = list;
                usable.Add(w);
                totalTierWeight += w.weight;
            }
            if (usable.Count == 0) return null;

            // 第一步：按稀有度比例定档（可用档位间归一化）
            int roll = UnityEngine.Random.Range(0, totalTierWeight);
            int cumulative = 0;
            string chosen = usable[usable.Count - 1].rarity;
            foreach (var u in usable)
            {
                cumulative += u.weight;
                if (roll < cumulative) { chosen = u.rarity; break; }
            }

            // 第二步：档内按 weight 抽
            var pool = buckets[chosen];
            int totalWeight = 0;
            foreach (var e in pool) totalWeight += e.weight;
            int roll2 = UnityEngine.Random.Range(0, totalWeight);
            int cumulative2 = 0;
            foreach (var e in pool)
            {
                cumulative2 += e.weight;
                if (roll2 < cumulative2) return e;
            }
            return pool[pool.Count - 1];
        }

        private EnchantmentData PickRandomEnchantment(RunData runData, string rarityFilter, HashSet<int> excludeIds = null)
        {
            var all = ConfigLoader.Config.enchantments;

            // 候选：正常附魔（weight>0）、匹配稀有度过滤、排除该牌已有
            var candidates = all.FindAll(e => e.weight > 0
                && RarityUtil.Matches(e.rarity, rarityFilter)
                && (excludeIds == null || !excludeIds.Contains(e.id)));
            var picked = PickEnchantmentByRarityTier(candidates);
            if (picked != null) return picked;

            // 保底：过滤后为空则放宽到所有正常附魔（仍排除已有）
            candidates = all.FindAll(e => e.weight > 0
                && (excludeIds == null || !excludeIds.Contains(e.id)));
            return PickEnchantmentByRarityTier(candidates);
        }
    }
}
