using System.Collections.Generic;
using NUnit.Framework;

public class ScoreRulesTests
{
    [Test]
    public void CompareRank_OrdersHighestPointsFirst()
    {
        var ranked = Rank((1, 10), (2, 30), (3, 20));

        CollectionAssert.AreEqual(new ulong[] { 2, 3, 1 }, ranked);
    }

    [Test]
    public void CompareRank_TiedPoints_OrderTheSameFromAnyStartingOrder()
    {
        var expected = new ulong[] { 4, 2, 7 };

        CollectionAssert.AreEqual(expected, Rank((7, 10), (2, 10), (4, 25)));
        CollectionAssert.AreEqual(expected, Rank((2, 10), (4, 25), (7, 10)));
    }

    [Test]
    public void CompareRank_SameParticipant_IsEqual()
    {
        Assert.AreEqual(0, ScoreRules.CompareRank(10, 1, 10, 1));
    }

    [Test]
    public void TryGetDamagePoints_RoundsDamage()
    {
        Assert.IsTrue(ScoreRules.TryGetDamagePoints(4.6f, 1, out int up));
        Assert.IsTrue(ScoreRules.TryGetDamagePoints(4.4f, 1, out int down));

        Assert.AreEqual(5, up);
        Assert.AreEqual(4, down);
    }

    [TestCase(0f)]
    [TestCase(-3f)]
    public void TryGetDamagePoints_NonPositiveDamage_IsNotScorable(float damage)
    {
        Assert.IsFalse(ScoreRules.TryGetDamagePoints(damage, 1, out int points));
        Assert.AreEqual(0, points);
    }

    [Test]
    public void TryGetDamagePoints_WithoutAttacker_IsNotScorable()
    {
        Assert.IsFalse(ScoreRules.TryGetDamagePoints(30f, ulong.MaxValue, out int points));
        Assert.AreEqual(0, points);
    }

    private static List<ulong> Rank(params (ulong id, int points)[] participants)
    {
        var list = new List<(ulong id, int points)>(participants);
        list.Sort((a, b) => ScoreRules.CompareRank(a.points, a.id, b.points, b.id));
        return list.ConvertAll(participant => participant.id);
    }
}
