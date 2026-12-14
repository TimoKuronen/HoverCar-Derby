using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;

public class SignInRetryTests
{
    private int attempts;
    private int waits;

    [SetUp]
    public void SetUp()
    {
        attempts = 0;
        waits = 0;
    }

    [Test]
    public void RunAsync_SuccessAfterTransientFailures_SignsIn()
    {
        var outcome = Run(5, SignInRetry.Failure.Transient, SignInRetry.Failure.Transient);

        Assert.AreEqual(SignInRetry.Outcome.SignedIn, outcome);
        Assert.AreEqual(3, attempts);
        Assert.AreEqual(2, waits);
    }

    [Test]
    public void RunAsync_Rejection_StopsAtOnce()
    {
        var outcome = Run(5, SignInRetry.Failure.Rejected);

        Assert.AreEqual(SignInRetry.Outcome.Failed, outcome);
        Assert.AreEqual(1, attempts);
    }

    [Test]
    public void RunAsync_RequestsKeepFailing_UsesEveryTryAndFails()
    {
        var outcome = Run(3, SignInRetry.Failure.Transient, SignInRetry.Failure.Transient,
            SignInRetry.Failure.Transient);

        Assert.AreEqual(SignInRetry.Outcome.Failed, outcome);
        Assert.AreEqual(3, attempts);
        Assert.AreEqual(2, waits);
    }

    [Test]
    public void RunAsync_LastFailureTimedOut_ReportsTimeout()
    {
        var outcome = Run(2, SignInRetry.Failure.Transient, SignInRetry.Failure.TimedOut);

        Assert.AreEqual(SignInRetry.Outcome.TimedOut, outcome);
    }

    /// <summary>Each scripted failure is thrown once, in order; later attempts succeed.</summary>
    private SignInRetry.Outcome Run(int maxTries, params SignInRetry.Failure[] failures)
    {
        var scripted = new Queue<SignInRetry.Failure>(failures);
        var current = SignInRetry.Failure.Transient;

        return SignInRetry.RunAsync(
            () =>
            {
                attempts++;
                if (scripted.Count == 0)
                    return Task.FromResult(true);

                current = scripted.Dequeue();
                throw new InvalidOperationException();
            },
            _ => current,
            () =>
            {
                waits++;
                return Task.CompletedTask;
            },
            maxTries).GetAwaiter().GetResult();
    }
}
