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

    [TestCase(1, 1.1f)]
    [TestCase(5, 1.5f)]
    public void EnduranceMultiplier_AddsTenPercentPerPoint(int points, float expected)
    {
        Assert.AreEqual(expected, CarStatRules.EnduranceMultiplier(points), Tolerance);
    }
}
