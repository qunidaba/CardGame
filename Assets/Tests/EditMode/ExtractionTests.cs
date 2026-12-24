using System.Collections.Generic;
using NUnit.Framework;
using Roguelike;

/// <summary>拆出的小系统测试：SuitTally / HandEffectUtil</summary>
public class ExtractionTests
{
    [Test]
    public void SuitTally_CountsAndDominant()
    {
        var t = new SuitTally();
        t.CountPlayed(new List<CardData>
        {
            new CardData { rank = 3, suit = Suit.Heart },
            new CardData { rank = 4, suit = Suit.Heart },
            new CardData { rank = 5, suit = Suit.Spade },
        });

        Assert.AreEqual(2, t.GetCount(Suit.Heart));
        Assert.AreEqual(1, t.GetCount(Suit.Spade));
        Assert.AreEqual(Suit.Heart, t.Dominant());

        t.Reset();
        Assert.AreEqual(0, t.GetCount(Suit.Heart));
    }

    [Test]
    public void SuitTally_Preview_ShowsAllLeadersUntilVictory()
    {
        var t = new SuitTally();
        t.Reset();
        Assert.IsNull(t.Dominant());
        Assert.AreEqual(4, t.MarkCandidates.Count);
        Assert.IsEmpty(t.Leaders);
        t.CountPlayed(new List<CardData>
        {
            new CardData { rank = 3, suit = Suit.Heart },
            new CardData { rank = 5, suit = Suit.Spade },
        });
        Assert.IsNull(t.Dominant());
        CollectionAssert.AreEquivalent(new[] { Suit.Spade, Suit.Heart }, t.Leaders);
        CollectionAssert.AreEquivalent(new[] { Suit.Spade, Suit.Heart }, t.MarkCandidates);
        t.AddFlat(Suit.Heart, 1);
        Assert.AreEqual(Suit.Heart, t.Dominant());
        t.Reset();
        Assert.IsNull(t.Dominant());
        Assert.AreEqual(t.ResolveFinalDominant(), t.Dominant());
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void FourColorMark_UsesOnlyPrePlayLeaders(int count)
    {
        var state = UnityEngine.Random.state;
        try
        {
            UnityEngine.Random.InitState(43);
            var t = new SuitTally();
            for (int i = 0; i < count; i++) t.AddFlat((Suit)i, 1);
            var preview = new List<Suit>(t.MarkCandidates);
            Assert.AreEqual(count == 0 ? 4 : count, preview.Count);
            t.CountPlayed(new List<CardData> {
                new CardData { rank = 3, suit = Suit.Diamond },
                new CardData { rank = 4, suit = Suit.Diamond }
            });
            var seen = new HashSet<Suit>();
            for (int i = 0; i < 100; i++) seen.Add(t.RollMarkSuit());
            CollectionAssert.AreEquivalent(preview, seen);
            Assert.AreEqual(Suit.Diamond, t.Dominant());
        }
        finally { UnityEngine.Random.state = state; }
    }

    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void SuitTally_FinalTie_PicksOnceAmongLeaders(int count)
    {
        var state = UnityEngine.Random.state;
        try
        {
            UnityEngine.Random.InitState(173);
            var seen = new HashSet<Suit>();
            var tally = new SuitTally();
            for (int round = 0; round < 100; round++)
            {
                tally.Reset();
                var hand = new List<CardData>();
                for (int i = 0; i < count; i++)
                {
                    tally.AddFlat((Suit)i, 1);
                    hand.Add(new CardData { rank = 3, suit = (Suit)i });
                }
                if (count < 4) hand.Add(new CardData { rank = 4, suit = Suit.Diamond });
                tally.CountPlayed(hand);
                for (int i = 0; i < 4; i++)
                    Assert.AreEqual(i < count, tally.IsHighlighted((Suit)i));
                tally.ResolveFinalDominant();
                var selected = tally.Dominant();
                for (int i = 0; i < 4; i++)
                    Assert.AreEqual(selected == (Suit)i, tally.IsHighlighted((Suit)i));
                Assert.AreEqual(2, tally.GetCount(selected.Value));
                seen.Add(selected.Value);
                tally.ResolveFinalDominant();
                Assert.AreEqual(selected, tally.Dominant());
            }
            Assert.AreEqual(count, seen.Count);
        }
        finally { UnityEngine.Random.state = state; }
    }

    [Test]
    public void HandEffectUtil_AddDamage_MergesIntoExisting()
    {
        var effects = new List<HandEffectTable.HandEffect>
        {
            new HandEffectTable.HandEffect { effectType = HandEffectTable.EffectType.Damage, value = 10 }
        };
        HandEffectUtil.AddDamageToEffects(effects, 5);
        Assert.AreEqual(15, effects.Find(e => e.effectType == HandEffectTable.EffectType.Damage).value);
    }

    [Test]
    public void HandEffectUtil_MultiplyDamage()
    {
        var effects = new List<HandEffectTable.HandEffect>
        {
            new HandEffectTable.HandEffect { effectType = HandEffectTable.EffectType.Damage, value = 10 }
        };
        HandEffectUtil.MultiplyDamageEffect(effects, 2f);
        Assert.AreEqual(20, effects.Find(e => e.effectType == HandEffectTable.EffectType.Damage).value);
    }

    [Test]
    public void HandEffectUtil_StraightFlush_IsBothStraightAndFlush()
    {
        var sf = new HandTypeResult { type = HandType.StraightFlush5 };
        Assert.IsTrue(HandEffectUtil.IsStraightHand(sf));
        Assert.IsTrue(HandEffectUtil.IsFlushHand(sf));

        var flush = new HandTypeResult { type = HandType.Flush5 };
        Assert.IsFalse(HandEffectUtil.IsStraightHand(flush));
        Assert.IsTrue(HandEffectUtil.IsFlushHand(flush));
    }

    [Test]
    public void HandEffectUtil_AddEffectValue_CreatesWhenMissing()
    {
        var effects = new List<HandEffectTable.HandEffect>();
        HandEffectUtil.AddEffectValue(effects, HandEffectTable.EffectType.DrawCard, 3);
        Assert.AreEqual(1, effects.Count);
        Assert.AreEqual(3, effects[0].value);
    }
}
