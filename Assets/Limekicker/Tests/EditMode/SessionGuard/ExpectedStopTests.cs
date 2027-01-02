using NUnit.Framework;

public class ExpectedStopTests
{
    private ExpectedStop stop;

    [SetUp]
    public void SetUp()
    {
        stop = new ExpectedStop();
    }

    [Test]
    public void Consume_WithoutARequest_IsUnexpected()
    {
        Assert.IsFalse(stop.Consume());
    }

    [Test]
    public void Consume_AfterARequest_IsExpected()
    {
        stop.Expect(isNetworkRunning: true);

        Assert.IsTrue(stop.Consume());
    }

    [Test]
    public void Consume_CoversOneStopOnly()
    {
        stop.Expect(isNetworkRunning: true);
        stop.Consume();

        Assert.IsFalse(stop.Consume());
    }

    [Test]
    public void Expect_WhileTheNetworkIsDown_DoesNotHideALaterStop()
    {
        stop.Expect(isNetworkRunning: false);

        Assert.IsFalse(stop.Consume());
    }

    [Test]
    public void Expect_RepeatedBeforeTheStop_CoversOneStop()
    {
        stop.Expect(isNetworkRunning: true);
        stop.Expect(isNetworkRunning: true);

        Assert.IsTrue(stop.Consume());
        Assert.IsFalse(stop.Consume());
    }
}
