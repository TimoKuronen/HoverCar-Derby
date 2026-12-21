using NUnit.Framework;

public class CarStatRulesTests
{
    private const float Tolerance = 0.0001f;

    [TestCase(1, 1.05f)]
    [TestCase(5, 1.25f)]
    public void AccelerationMultiplier_AddsFivePercentPerPoint(int points, float expected)
    {
        Assert.AreEqual(expected, CarStatRules.AccelerationMultiplier(points), Tolerance);
    }

    [TestCase(1, 1.05f)]
    [TestCase(5, 1.25f)]
    public void MaxSpeedMultiplier_AddsFivePercentPerPoint(int points, float expected)
    {
        Assert.AreEqual(expected, CarStatRules.MaxSpeedMultiplier(points), Tolerance);
    }

    [TestCase(1, 1.0f)]
    [TestCase(2, 0.95f)]
    [TestCase(3, 0.9f)]
    [TestCase(4, 0.85f)]
    [TestCase(5, 0.8f)]
    public void DamageTakenMultiplier_RemovesFivePercentPerPointAboveOne(int points, float expected)
    {
        Assert.AreEqual(expected, CarStatRules.DamageTakenMultiplier(points), Tolerance);
    }

    [TestCase(0, 1.0f)]
    [TestCase(-3, 1.0f)]
    [TestCase(9, 0.8f)]
    public void DamageTakenMultiplier_ClampsPointsToTheStatRange(int points, float expected)
    {
        Assert.AreEqual(expected, CarStatRules.DamageTakenMultiplier(points), Tolerance);
    }
}
