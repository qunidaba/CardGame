using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike
{
    /// <summary>
    /// 本场战斗的花色统计（供花色命运 / 主命格判定）。
    /// 从 BattleManager 抽出（纯搬运，逻辑未改动）。
    /// </summary>
    public class SuitTally
    {
        private readonly Dictionary<Suit, int> tally = new Dictionary<Suit, int>();
        private Suit lastPlayed = Suit.Spade;
        private readonly Action<Suit, int> onChanged;

        public SuitTally(Action<Suit, int> onChanged = null)
        {
            this.onChanged = onChanged;
        }

        public int GetCount(Suit suit) => tally.TryGetValue(suit, out var v) ? v : 0;

        public Dictionary<Suit, int> GetAll() => new Dictionary<Suit, int>(tally);

        /// <summary>本场战斗打出的最多花色；平局时以最后打出的花色优先</summary>
        public Suit Dominant()
        {
            int max = 0;
            Suit best = lastPlayed;
            foreach (Suit s in Enum.GetValues(typeof(Suit)))
            {
                int c = GetCount(s);
                if (c > max) { max = c; best = s; }
            }
            if (max <= 0) return lastPlayed;                 // 还没出牌：用本场初始（随机）花色
            if (GetCount(lastPlayed) == max) best = lastPlayed;
            return best;
        }

        public void Reset()
        {
            tally.Clear();
            lastPlayed = (Suit)UnityEngine.Random.Range(0, 4);   // 每场随机初始命运花色
        }

        /// <summary>直接给某花色计数加成（事件「下场开局花色计数 +N」用）</summary>
        public void AddFlat(Suit suit, int amount)
        {
            if (amount == 0) return;
            tally[suit] = GetCount(suit) + amount;
            onChanged?.Invoke(suit, GetCount(suit));
        }

        public void CountPlayed(List<CardData> cards)
        {
            foreach (var card in cards)
            {
                var s = card.EffectiveSuit;   // 用被附魔/遗物/药水改变后的花色
                tally[s] = GetCount(s) + 1;
                lastPlayed = s;
            }
            foreach (var card in cards)
            {
                var s = card.EffectiveSuit;
                onChanged?.Invoke(s, GetCount(s));
            }
        }
    }
}