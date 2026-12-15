using NUnit.Framework;

public class InstancePoolTests
{
    private int created;

    private InstancePool<object> CreatePool()
    {
        created = 0;
        return new InstancePool<object>(() =>
        {
            created++;
            return new object();
        });
    }

    [Test]
    public void Take_ExhaustedPool_NeverHandsOutATakenInstance()
    {
        var pool = CreatePool();
        pool.Prewarm(1);

        var first = pool.Take();
        var second = pool.Take();
        var third = pool.Take();

        Assert.AreNotSame(first, second);
        Assert.AreNotSame(second, third);
        Assert.AreNotSame(first, third);
        Assert.AreEqual(0, pool.IdleCount);
    }

    [Test]
    public void Take_AfterReturn_ReusesInstance()
    {
        var pool = CreatePool();
        var first = pool.Take();

        pool.Return(first);

        Assert.AreSame(first, pool.Take());
        Assert.AreEqual(1, created);
    }

    [Test]
    public void Prewarm_CreatesIdleInstances()
    {
        var pool = CreatePool();

        pool.Prewarm(3);

        Assert.AreEqual(3, pool.IdleCount);
        Assert.AreEqual(3, created);
    }
}
