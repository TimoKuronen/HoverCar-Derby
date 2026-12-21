using UnityEngine;

/// <summary>
/// One car type: its base driving values, and the stat points that scale acceleration, top speed and endurance.
/// </summary>
[CreateAssetMenu(menuName = "Limekicker/CarData")]
public class CarData : ScriptableObject
{
    [field: Header("Forward")]
    [field: SerializeField] public float ForwardAcceleration { get; private set; } = 70f;
    [field: SerializeField] public float ThrottleRampSeconds { get; private set; } = 1.5f;
    [field: Tooltip("Share of full thrust (vertical) over the share of the ramp time the gas has been held (horizontal).")]
    [field: SerializeField]
    public AnimationCurve ThrottleCurve { get; private set; } = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3f),
        new Keyframe(1f, 1f, 0f, 0f));
    [field: SerializeField] public float TopSpeed { get; private set; } = 19f;

    [field: Header("Brake and reverse")]
    [field: SerializeField] public float BrakeDeceleration { get; private set; } = 20f;
    [field: Tooltip("Pause at a standstill before a held brake starts reversing.")]
    [field: SerializeField] public float ReverseDelaySeconds { get; private set; } = 0.3f;
    [field: SerializeField] public float ReverseAcceleration { get; private set; } = 15f;
    [field: SerializeField] public float MaxReverseSpeed { get; private set; } = 8f;

    [field: Header("Turning")]
    [field: SerializeField] public float TurnStrength { get; private set; } = 15f;
    [field: SerializeField] public float MaxAngularVelocity { get; private set; } = 80f;

    [Header("Stat points")]
    [Range(1, 5), SerializeField] private int acceleration;
    [Range(1, 5), SerializeField] private int maxSpeed;
    [Range(1, 5), SerializeField] private int endurance;

    public float GetAccelerationMultiplier()
    {
        return CarStatRules.AccelerationMultiplier(acceleration);
    }

    public float GetMaxSpeedMultiplier()
    {
        return CarStatRules.MaxSpeedMultiplier(maxSpeed);
    }

    public float GetDamageTakenMultiplier()
    {
        return CarStatRules.DamageTakenMultiplier(endurance);
    }

#if UNITY_EDITOR
    /// <summary>
    /// Editor-only stat roller; mutates the asset on disk.
    /// </summary>
    public void RandomiseCarValues(int pointsToDistribute)
    {
        int minValue = 1, maxValue = 5;
        int remaining = pointsToDistribute;

        acceleration = minValue;
        maxSpeed = minValue;
        endurance = minValue;
        remaining -= 3;

        int[] stats = { acceleration, maxSpeed, endurance };

        System.Random randomInt = new System.Random();

        while (remaining > 0)
        {
            int index = randomInt.Next(0, 3);

            if (stats[index] < maxValue)
            {
                stats[index]++;
                remaining--;
            }
        }

        acceleration = stats[0];
        maxSpeed = stats[1];
        endurance = stats[2];
    }
#endif
}
