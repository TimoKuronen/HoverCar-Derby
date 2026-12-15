using System;
using System.Collections.Generic;

/// <summary>
/// First-in, first-out pool of reusable instances. An instance that has been taken is not
/// handed out again until it is returned.
/// </summary>
public class InstancePool<T> where T : class
{
    private readonly Queue<T> idle = new();
    private readonly Func<T> create;

    public InstancePool(Func<T> create)
    {
        this.create = create ?? throw new ArgumentNullException(nameof(create));
    }

    public int IdleCount => idle.Count;

    public void Prewarm(int count)
    {
        for (int i = 0; i < count; i++)
            idle.Enqueue(create());
    }

    /// <summary>
    /// Returns an idle instance, or a new one when none is idle.
    /// </summary>
    public T Take() => idle.Count > 0 ? idle.Dequeue() : create();

    public void Return(T instance) => idle.Enqueue(instance);
}
