using System.Collections.Generic;

/// <summary>
/// Chooses the player index of a new car, which decides its color and join-order name.
/// </summary>
public static class PlayerIndexSelection
{
    /// <summary>
    /// Lowest index from zero that no car uses, so the index of a car that left is handed out again.
    /// </summary>
    public static int LowestUnused(IEnumerable<int> usedIndices)
    {
        var used = new HashSet<int>(usedIndices);

        int index = 0;
        while (used.Contains(index))
        {
            index++;
        }

        return index;
    }
}
