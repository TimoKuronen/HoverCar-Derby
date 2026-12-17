using NUnit.Framework;
using UnityEngine;

public class CollisionReportRulesTests
{
    private static CollisionReportLimits Limits => new CollisionReportLimits
    {
        ReporterPosition = Vector3.zero,
        OtherPosition = new Vector3(3f, 0f, 0f),
        MaxSpeed = 40f,
        ImpactSpeedFactor = 1.25f,
        ImpactSlack = 3f,
        MaxCarSeparation = 12f,
        MaxContactDistance = 10f,
        MinNormalAlignment = 0.1f
    };

    private static CollisionReport ValidReport => new CollisionReport
    {
        ImpactForce = 12f,
        ContactPoint = new Vector3(1.5f, 0f, 0f),
        HitNormal = Vector3.left,
        ReporterSpeed = 10f,
        OtherSpeed = 2f
    };

    [Test]
    public void Evaluate_ConsistentReport_IsAccepted()
    {
        Assert.AreEqual(CollisionReportVerdict.Accepted, CollisionReportRules.Evaluate(ValidReport, Limits));
    }

    [Test]
    public void Evaluate_NaNImpact_IsNotFinite()
    {
        CollisionReport report = ValidReport;
        report.ImpactForce = float.NaN;

        Assert.AreEqual(CollisionReportVerdict.NotFinite, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_InfiniteContactPoint_IsNotFinite()
    {
        CollisionReport report = ValidReport;
        report.ContactPoint = new Vector3(float.PositiveInfinity, 0f, 0f);

        Assert.AreEqual(CollisionReportVerdict.NotFinite, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_SpeedAboveCap_IsOutOfRange()
    {
        CollisionReport report = ValidReport;
        report.ReporterSpeed = 41f;

        Assert.AreEqual(CollisionReportVerdict.SpeedOutOfRange, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_NegativeSpeed_IsOutOfRange()
    {
        CollisionReport report = ValidReport;
        report.OtherSpeed = -1f;

        Assert.AreEqual(CollisionReportVerdict.SpeedOutOfRange, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_ImpactAtCeiling_IsAccepted()
    {
        CollisionReport report = ValidReport;
        report.ImpactForce = (10f + 2f) * 1.25f + 3f;

        Assert.AreEqual(CollisionReportVerdict.Accepted, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_ImpactBeyondSpeeds_IsOutOfRange()
    {
        CollisionReport report = ValidReport;
        report.ImpactForce = 500f;

        Assert.AreEqual(CollisionReportVerdict.ImpactOutOfRange, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_NegativeImpact_IsOutOfRange()
    {
        CollisionReport report = ValidReport;
        report.ImpactForce = -5f;

        Assert.AreEqual(CollisionReportVerdict.ImpactOutOfRange, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_CarsFarApart_AreTooFar()
    {
        CollisionReportLimits limits = Limits;
        limits.OtherPosition = new Vector3(50f, 0f, 0f);

        Assert.AreEqual(CollisionReportVerdict.CarsTooFar, CollisionReportRules.Evaluate(ValidReport, limits));
    }

    [Test]
    public void Evaluate_ContactAwayFromBothCars_IsTooFar()
    {
        CollisionReport report = ValidReport;
        report.ContactPoint = new Vector3(0f, 0f, 30f);

        Assert.AreEqual(CollisionReportVerdict.ContactTooFar, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_ContactNearOnlyOneCar_IsTooFar()
    {
        CollisionReportLimits limits = Limits;
        limits.OtherPosition = new Vector3(11f, 0f, 0f);
        CollisionReport report = ValidReport;
        report.ContactPoint = new Vector3(-0.5f, 0f, 0f);

        Assert.AreEqual(CollisionReportVerdict.ContactTooFar, CollisionReportRules.Evaluate(report, limits));
    }

    [Test]
    public void Evaluate_NormalPointingTheWrongWay_IsMisaligned()
    {
        CollisionReport report = ValidReport;
        report.HitNormal = Vector3.right;

        Assert.AreEqual(CollisionReportVerdict.NormalMisaligned, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_ZeroNormal_IsMisaligned()
    {
        CollisionReport report = ValidReport;
        report.HitNormal = Vector3.zero;

        Assert.AreEqual(CollisionReportVerdict.NormalMisaligned, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_OversizedNormal_IsMisaligned()
    {
        CollisionReport report = ValidReport;
        report.HitNormal = Vector3.left * 5f;

        Assert.AreEqual(CollisionReportVerdict.NormalMisaligned, CollisionReportRules.Evaluate(report, Limits));
    }

    [Test]
    public void Evaluate_SkewedNormalStillFacingTheOtherCar_IsAccepted()
    {
        CollisionReport report = ValidReport;
        report.HitNormal = new Vector3(-0.6f, 0f, 0.8f);

        Assert.AreEqual(CollisionReportVerdict.Accepted, CollisionReportRules.Evaluate(report, Limits));
    }
}
