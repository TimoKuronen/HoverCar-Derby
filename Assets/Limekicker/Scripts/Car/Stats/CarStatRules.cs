/// <summary>
/// Turns car stat points into the multipliers applied to a car's base values. Endurance reduces damage taken
/// from 0 percent at 1 point to 20 percent at 5 points.
/// </summary>
public static class CarStatRules
{
    public static float AccelerationMultiplier(int points) => 1f + points / 20f;

    public static float MaxSpeedMultiplier(int points) => 1f + points / 20f;

    public static float DamageTakenMultiplier(int points)
    {
        int clamped = System.Math.Max(1, System.Math.Min(5, points));
        return 1f - (clamped - 1) * 0.05f;
    }
}
