using NUnit.Framework;

public class ParticipantRosterTests
{
    private const ulong FirstCar = 1;
    private const ulong SecondCar = 2;

    private ParticipantRoster roster;

    [SetUp]
    public void SetUp()
    {
        roster = new ParticipantRoster();
    }

    [Test]
    public void RegisteredCar_IsNotReadyUntilMarked()
    {
        roster.Register(FirstCar);
        Assert.AreEqual(0, roster.ReadyCount);

        roster.MarkReady(FirstCar);
        Assert.AreEqual(1, roster.ReadyCount);
    }

    [Test]
    public void UnregisteredCar_CannotBecomeReady()
    {
        roster.MarkReady(FirstCar);

        Assert.AreEqual(0, roster.ReadyCount);
    }

    [Test]
    public void RepeatedReadyReport_CountsOnce()
    {
        roster.Register(FirstCar);
        roster.MarkReady(FirstCar);
        roster.MarkReady(FirstCar);

        Assert.AreEqual(1, roster.ReadyCount);
    }

    [Test]
    public void LeavingCar_StopsCountingAndOthersStayReady()
    {
        roster.Register(FirstCar);
        roster.Register(SecondCar);
        roster.MarkReady(FirstCar);
        roster.MarkReady(SecondCar);

        roster.Unregister(FirstCar);

        Assert.AreEqual(1, roster.ReadyCount);
    }

    [Test]
    public void ReusedId_IsNotReadyAfterRegisteringAgain()
    {
        roster.Register(FirstCar);
        roster.MarkReady(FirstCar);
        roster.Unregister(FirstCar);

        roster.Register(FirstCar);

        Assert.AreEqual(0, roster.ReadyCount);
    }
}
