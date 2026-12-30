using NUnit.Framework;

public class PlayerIndexSelectionTests
{
    [Test]
    public void LowestUnused_NoCars_IsZero()
    {
        Assert.AreEqual(0, PlayerIndexSelection.LowestUnused(new int[0]));
    }

    [Test]
    public void LowestUnused_NoGaps_IsNextIndex()
    {
        Assert.AreEqual(3, PlayerIndexSelection.LowestUnused(new[] { 2, 0, 1 }));
    }

    [Test]
    public void LowestUnused_CarLeft_ReusesItsIndex()
    {
        Assert.AreEqual(1, PlayerIndexSelection.LowestUnused(new[] { 0, 2, 3 }));
    }

    [Test]
    public void LowestUnused_SharedIndex_CountsOnce()
    {
        Assert.AreEqual(1, PlayerIndexSelection.LowestUnused(new[] { 0, 0 }));
    }
}
