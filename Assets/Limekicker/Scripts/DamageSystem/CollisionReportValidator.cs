using System;
using UnityEngine;

/// <summary>
/// Checks an owner's collision report against what the server knows about the two cars. The rules are in
/// <see cref="CollisionReportRules"/>; this holds their tuning and gathers positions and speed caps.
/// </summary>
[Serializable]
public class CollisionReportValidator
{
    [Tooltip("Multiplier on the cars' speed cap to absorb collision impulses.")]
    [SerializeField] private float speedTolerance = 1.5f;
    [Tooltip("Multiplier on the reported speeds that bounds the reported impact.")]
    [SerializeField] private float impactSpeedFactor = 1.25f;
    [SerializeField] private float impactSlack = 3f;
    [Tooltip("Replicated positions lag the owner, so these distances include that slack.")]
    [SerializeField] private float maxCarSeparation = 12f;
    [SerializeField] private float maxContactDistance = 10f;
    [SerializeField] private float minNormalAlignment = 0.1f;

    public CollisionReportVerdict Evaluate(CollisionReport report, PlayerController reporter, PlayerController other)
    {
        float speedCap = Mathf.Max(GetSpeedCap(reporter), GetSpeedCap(other));

        return CollisionReportRules.Evaluate(report, new CollisionReportLimits
        {
            ReporterPosition = reporter.transform.position,
            OtherPosition = other.transform.position,
            MaxSpeed = speedCap * speedTolerance,
            ImpactSpeedFactor = impactSpeedFactor,
            ImpactSlack = impactSlack,
            MaxCarSeparation = maxCarSeparation,
            MaxContactDistance = maxContactDistance,
            MinNormalAlignment = minNormalAlignment
        });
    }

    private static float GetSpeedCap(PlayerController player)
    {
        return player.TryGetComponent(out HoverCarMover mover) ? mover.SpeedCap : 0f;
    }
}
