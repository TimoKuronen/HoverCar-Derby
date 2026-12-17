using UnityEngine;

/// <summary>
/// The values an owner sends with a collision report.
/// </summary>
public struct CollisionReport
{
    public float ImpactForce;
    public Vector3 ContactPoint;
    public Vector3 HitNormal;
    public float ReporterSpeed;
    public float OtherSpeed;
}

/// <summary>
/// What the server knows about the two cars and how far a report may deviate from it.
/// Positions are the replicated transforms, which lag the owner, so the distance limits carry that slack.
/// </summary>
public struct CollisionReportLimits
{
    public Vector3 ReporterPosition;
    public Vector3 OtherPosition;
    public float MaxSpeed;
    public float ImpactSpeedFactor;
    public float ImpactSlack;
    public float MaxCarSeparation;
    public float MaxContactDistance;
    public float MinNormalAlignment;
}

public enum CollisionReportVerdict
{
    Accepted,
    NotFinite,
    SpeedOutOfRange,
    ImpactOutOfRange,
    CarsTooFar,
    ContactTooFar,
    NormalMisaligned
}

/// <summary>
/// Pure server-side check of an owner's collision report. A report is accepted only when its numbers are
/// finite, its speeds are within the cars' cap, its impact is explainable by those speeds, and its contact
/// geometry agrees with where the server sees the two cars.
/// </summary>
public static class CollisionReportRules
{
    public static CollisionReportVerdict Evaluate(CollisionReport report, CollisionReportLimits limits)
    {
        if (!IsFinite(report))
            return CollisionReportVerdict.NotFinite;

        if (report.ReporterSpeed < 0f || report.ReporterSpeed > limits.MaxSpeed ||
            report.OtherSpeed < 0f || report.OtherSpeed > limits.MaxSpeed)
            return CollisionReportVerdict.SpeedOutOfRange;

        // Relative speed cannot exceed the sum of both speeds, so the sum bounds a believable impact.
        float impactCeiling = (report.ReporterSpeed + report.OtherSpeed) * limits.ImpactSpeedFactor + limits.ImpactSlack;
        if (report.ImpactForce < 0f || report.ImpactForce > impactCeiling)
            return CollisionReportVerdict.ImpactOutOfRange;

        Vector3 toOther = limits.OtherPosition - limits.ReporterPosition;
        if (toOther.sqrMagnitude > limits.MaxCarSeparation * limits.MaxCarSeparation)
            return CollisionReportVerdict.CarsTooFar;

        float maxContactSqr = limits.MaxContactDistance * limits.MaxContactDistance;
        if ((report.ContactPoint - limits.ReporterPosition).sqrMagnitude > maxContactSqr ||
            (report.ContactPoint - limits.OtherPosition).sqrMagnitude > maxContactSqr)
            return CollisionReportVerdict.ContactTooFar;

        // The normal is seen from the reporter, so it points from the other car back at the reporter.
        float normalSqr = report.HitNormal.sqrMagnitude;
        if (normalSqr < 0.81f || normalSqr > 1.21f)
            return CollisionReportVerdict.NormalMisaligned;

        if (toOther.sqrMagnitude > 0.0001f &&
            Vector3.Dot(-report.HitNormal.normalized, toOther.normalized) < limits.MinNormalAlignment)
            return CollisionReportVerdict.NormalMisaligned;

        return CollisionReportVerdict.Accepted;
    }

    private static bool IsFinite(CollisionReport report)
    {
        return IsFinite(report.ImpactForce) && IsFinite(report.ReporterSpeed) && IsFinite(report.OtherSpeed) &&
               IsFinite(report.ContactPoint) && IsFinite(report.HitNormal);
    }

    private static bool IsFinite(Vector3 value)
    {
        return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
