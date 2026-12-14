/// <summary>
/// Turns car stat points into the multipliers applied to a car's base values.
/// </summary>
public static class CarStatRules
{
    public static float AccelerationMultiplier(int points) => 1f + points / 20f;

    public static float MaxSpeedMultiplier(int points) => 1f + points / 20f;

    public static float EnduranceMultiplier(int points) => 1f + points / 10f;
}
