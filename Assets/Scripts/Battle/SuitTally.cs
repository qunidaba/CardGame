using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike
{
    /// <summary>
    /// 本场战斗的花色统计（供花色命运 / 主命格判定）。
    /// </summary>
    public class SuitTally
    {
        private readonly Dictionary<Suit, int> tally = new Dictionary<Suit, int>();
        private readonly List<Suit> leaders = new List<Suit>(4);
        public IReadOnlyList<Suit> Leaders => leaders;
        private static readonly Suit[] AllSuits = { Suit.Spade, Suit.Heart, Suit.Club, Suit.Diamond };
        private readonly List<Suit> markSuitsBeforePlay = new List<Suit>(4);
        private Suit? finalDominant;
        private readonly Action<Suit, int> onChanged;

        public SuitTally(Action<Suit, int> onChanged = null)
        {
            this.onChanged = onChanged;
        }

        public int GetCount(Suit suit) => tally.TryGetValue(suit, out var v) ? v : 0;

        public Dictionary<Suit, int> GetAll() => new Dictionary<Suit, int>(tally);

        public Suit? Dominant() => finalDominant ?? (leaders.Count == 1 ? leaders[0] : (Suit?)null);
        public bool IsHighlighted(Suit suit) => finalDominant.HasValue ? finalDominant == suit : leaders.Contains(suit);

        // 预览只列出候选。未出牌时四种增益均可触发。
        public IReadOnlyList<Suit> MarkCandidates => leaders.Count == 0 ? (IReadOnlyList<Suit>)AllSuits : leaders;

        public Suit RollMarkSuit()
        {
            var candidates = markSuitsBeforePlay.Count == 0 ? MarkCandidates : markSuitsBeforePlay;
            return candidates.Count == 1 ? candidates[0] : candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

        private void RefreshLeaders()
        {
            leaders.Clear();
            int max = 0;
            foreach (var pair in tally)
            {
                if (pair.Value <= 0 || pair.Value < max) continue;
                if (pair.Value > max) leaders.Clear();
                max = pair.Value;
                leaders.Add(pair.Key);
            }
        }

        public Suit ResolveFinalDominant()
        {
            if (finalDominant.HasValue) return finalDominant.Value;
            // 未出牌就胜利时，也只在此刻确定去向。
            var winner = leaders.Count == 0 ? (Suit)UnityEngine.Random.Range(0, 4)
                : leaders.Count == 1 ? leaders[0] : leaders[UnityEngine.Random.Range(0, leaders.Count)];
            finalDominant = winner;
            if (leaders.Count != 1) onChanged?.Invoke(winner, GetCount(winner));
            return winner;
        }

        public void Reset()
        {
            finalDominant = null;
            tally.Clear();
            leaders.Clear();
            markSuitsBeforePlay.Clear();
        }

        /// <summary>直接给某花色计数加成（事件「下场开局花色计数 +N」用）</summary>
        public void AddFlat(Suit suit, int amount)
        {
            if (amount == 0) return;
            tally[suit] = GetCount(suit) + amount;
            RefreshLeaders();
            onChanged?.Invoke(suit, GetCount(suit));
        }

        public void CountPlayed(List<CardData> cards)
        {
            // 同一手里的每张四色印记独立抽取，共用出牌前的候选范围。
            markSuitsBeforePlay.Clear();
            markSuitsBeforePlay.AddRange(MarkCandidates);
            foreach (var card in cards)
            {
                var s = card.EffectiveSuit;   // 用被附魔/遗物/药水改变后的花色
                tally[s] = GetCount(s) + 1;
            }
            RefreshLeaders();
            foreach (var card in cards)
            {
                var s = card.EffectiveSuit;
                onChanged?.Invoke(s, GetCount(s));
            }
        }
    }
}
