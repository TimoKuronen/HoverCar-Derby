using NUnit.Framework;
using UnityEngine;

public class SpawnSelectionTests
{
    private static readonly Vector3[] Points =
    {
        new Vector3(-10f, 0f, 0f),
        new Vector3(0f, 0f, 0f),
        new Vector3(10f, 0f, 0f)
    };

    [Test]
    public void FarthestIndex_OneOtherCar_PicksOppositeSide()
    {
        var others = new[] { new Vector3(-9f, 0f, 0f) };

        Assert.AreEqual(2, SpawnSelection.FarthestIndex(Points, others));
    }

    [Test]
    public void FarthestIndex_CarsAtBothEnds_PicksClearMiddle()
    {
        var others = new[] { new Vector3(-10f, 0f, 0f), new Vector3(10f, 0f, 0f) };

        Assert.AreEqual(1, SpawnSelection.FarthestIndex(Points, others));
    }

    [Test]
    public void FarthestIndex_NoOtherCars_PicksFirst()
    {
        Assert.AreEqual(0, SpawnSelection.FarthestIndex(Points, new Vector3[0]));
    }

    [Test]
    public void FarthestIndex_NoCandidates_ReturnsMinusOne()
    {
        Assert.AreEqual(-1, SpawnSelection.FarthestIndex(new Vector3[0], Points));
    }
}
