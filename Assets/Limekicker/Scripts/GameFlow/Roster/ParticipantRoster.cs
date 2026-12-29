using System.Collections.Generic;

/// <summary>
/// The server's record of which cars take part in the match and which of them are ready, by network object id.
/// </summary>
public class ParticipantRoster
{
    private readonly HashSet<ulong> registered = new();
    private readonly HashSet<ulong> ready = new();

    public int ReadyCount => ready.Count;

    public void Register(ulong networkObjectId)
    {
        registered.Add(networkObjectId);
    }

    /// <summary>
    /// Ignored for a car that is not registered.
    /// </summary>
    public void MarkReady(ulong networkObjectId)
    {
        if (registered.Contains(networkObjectId))
            ready.Add(networkObjectId);
    }

    public void Unregister(ulong networkObjectId)
    {
        registered.Remove(networkObjectId);
        ready.Remove(networkObjectId);
    }
}
