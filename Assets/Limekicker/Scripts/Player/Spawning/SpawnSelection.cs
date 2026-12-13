using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chooses where a car returns to the arena.
/// </summary>
public static class SpawnSelection
{
    /// <summary>
    /// Index of the candidate whose nearest other car is the farthest away, or -1 without candidates.
    /// Ties, including the case with no other cars, go to the first candidate.
    /// </summary>
    public static int FarthestIndex(IReadOnlyList<Vector3> candidates, IReadOnlyList<Vector3> others)
    {
        int bestIndex = -1;
        float bestClearance = float.NegativeInfinity;

        for (int i = 0; i < candidates.Count; i++)
        {
            float clearance = float.PositiveInfinity;
            for (int j = 0; j < others.Count; j++)
            {
                clearance = Mathf.Min(clearance, (candidates[i] - others[j]).sqrMagnitude);
            }

            if (clearance > bestClearance)
            {
                bestClearance = clearance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }
}
