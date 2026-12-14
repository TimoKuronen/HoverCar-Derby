using System;
using System.Threading.Tasks;

/// <summary>
/// Retry policy for signing in: transient failures are repeated, rejections end the run at once.
/// </summary>
public static class SignInRetry
{
    public enum Failure
    {
        Transient,
        TimedOut,
        Rejected
    }

    public enum Outcome
    {
        SignedIn,
        Failed,
        TimedOut
    }

    /// <summary>
    /// Runs the attempt until it reports success or the tries run out. The outcome is a timeout only when
    /// the last failure was one.
    /// </summary>
    public static async Task<Outcome> RunAsync(Func<Task<bool>> attempt, Func<Exception, Failure> classify,
        Func<Task> waitBeforeRetry, int maxTries)
    {
        Outcome outcome = Outcome.Failed;

        for (int tryNumber = 1; tryNumber <= maxTries; tryNumber++)
        {
            try
            {
                if (await attempt())
                    return Outcome.SignedIn;

                outcome = Outcome.Failed;
            }
            catch (Exception exception)
            {
                Failure failure = classify(exception);
                if (failure == Failure.Rejected)
                    return Outcome.Failed;

                outcome = failure == Failure.TimedOut ? Outcome.TimedOut : Outcome.Failed;
            }

            if (tryNumber < maxTries)
                await waitBeforeRetry();
        }

        return outcome;
    }
}
