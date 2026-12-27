using NUnit.Framework;

public class ExclusiveActionTests
{
    private ExclusiveAction action;
    private int changes;

    [SetUp]
    public void SetUp()
    {
        changes = 0;
        action = new ExclusiveAction();
        action.Changed += () => changes++;
    }

    [Test]
    public void TryBegin_WhenIdle_ClaimsTheAction()
    {
        Assert.IsTrue(action.TryBegin());
        Assert.IsTrue(action.IsBusy);
        Assert.AreEqual(1, changes);
    }

    [Test]
    public void TryBegin_WhileBusy_IsRefusedWithoutAChange()
    {
        action.TryBegin();

        Assert.IsFalse(action.TryBegin());
        Assert.IsTrue(action.IsBusy);
        Assert.AreEqual(1, changes);
    }

    [Test]
    public void End_LetsTheNextActionBegin()
    {
        action.TryBegin();
        action.End();

        Assert.IsFalse(action.IsBusy);
        Assert.AreEqual(2, changes);
        Assert.IsTrue(action.TryBegin());
    }

    [Test]
    public void End_WhenIdle_RaisesNothing()
    {
        action.End();

        Assert.IsFalse(action.IsBusy);
        Assert.AreEqual(0, changes);
    }
}
