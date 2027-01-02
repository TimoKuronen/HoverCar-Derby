/// <summary>
/// Tells a network stop this instance asked for from one that happened to it. A request made while the network
/// is down is ignored, so it cannot hide a later unexpected stop.
/// </summary>
public class ExpectedStop
{
    private bool isExpected;

    /// <summary>Records that this instance is stopping the network.</summary>
    public void Expect(bool isNetworkRunning)
    {
        isExpected = isNetworkRunning;
    }

    /// <summary>Returns whether the stop that just happened was expected, and resets for the next one.</summary>
    public bool Consume()
    {
        bool wasExpected = isExpected;
        isExpected = false;
        return wasExpected;
    }
}
