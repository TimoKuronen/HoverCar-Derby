using UnityEngine;

/// <summary>
/// Rules for turning dealt damage into points and for ordering participants by points.
/// </summary>
public static class ScoreRules
{
    /// <summary>
    /// Points earned for dealing damage. False when the damage is not scorable: non-positive,
    /// or without an attacker (ulong.MaxValue).
    /// </summary>
    public static bool TryGetDamagePoints(float damage, ulong attackerId, out int points)
    {
        points = 0;
        if (damage <= 0f || attackerId == ulong.MaxValue)
            return false;

        points = Mathf.RoundToInt(damage);
        return true;
    }

    /// <summary>
    /// Sort order for a ranking: highest points first. Equal points fall back to the lower id, so
    /// every peer lists tied participants in the same order.
    /// </summary>
    public static int CompareRank(int pointsA, ulong idA, int pointsB, ulong idB)
    {
        int byPoints = pointsB.CompareTo(pointsA);
        return byPoints != 0 ? byPoints : idA.CompareTo(idB);
    }
}
