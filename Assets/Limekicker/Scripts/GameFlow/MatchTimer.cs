using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Countdown and round time for display, derived on every peer from the server's match timing.
/// </summary>
public class MatchTimer
{
    /// <summary>
    /// Countdown value while no countdown is showing. 3 to 1 are the numbers, 0 is "GO".
    /// </summary>
    public const int NoCountdown = -1;

    private readonly RaceContext context;
    private readonly NetworkVariable<RaceContext.MatchPhase> matchPhase;
    private readonly NetworkVariable<double> phaseStartServerTime;
    private readonly NetworkVariable<double> roundEndServerTime;

    public event Action<int> CountdownChanged;
    public event Action<int> RemainingSecondsChanged;

    public int Countdown { get; private set; } = NoCountdown;
    public int RemainingSeconds { get; private set; }

    public MatchTimer(
        RaceContext context,
        NetworkVariable<RaceContext.MatchPhase> matchPhase,
        NetworkVariable<double> phaseStartServerTime,
        NetworkVariable<double> roundEndServerTime)
    {
        this.context = context;
        this.matchPhase = matchPhase;
        this.phaseStartServerTime = phaseStartServerTime;
        this.roundEndServerTime = roundEndServerTime;
        RemainingSeconds = context.RoundDurationInSeconds;
    }

    public void Tick()
    {
        SyncCountdownFromServerTime();
        SyncRoundTimerFromServerTime();
    }

    /// <summary>
    /// Ends the countdown display when the countdown phase is left.
    /// </summary>
    public void ClearCountdown()
    {
        SetCountdown(NoCountdown);
    }

    private void SyncCountdownFromServerTime()
    {
        if (matchPhase.Value != RaceContext.MatchPhase.Countdown || NetworkManager.Singleton == null)
            return;

        SetCountdown(GetCountdown(NetworkManager.Singleton.ServerTime.Time - phaseStartServerTime.Value));
    }

    private void SetCountdown(int value)
    {
        if (Countdown == value)
            return;

        Countdown = value;
        CountdownChanged?.Invoke(value);
    }

    private int GetCountdown(double elapsedSeconds)
    {
        if (elapsedSeconds < 0d)
            return NoCountdown;

        float interval = context.CountdownIntervalSeconds;
        if (elapsedSeconds < interval)
            return 3;
        if (elapsedSeconds < interval * 2f)
            return 2;
        if (elapsedSeconds < interval * 3f)
            return 1;
        if (elapsedSeconds < interval * 3f + context.CountdownGoDelaySeconds)
            return 0;

        return NoCountdown;
    }

    private void SyncRoundTimerFromServerTime()
    {
        if (matchPhase.Value != RaceContext.MatchPhase.Playing || NetworkManager.Singleton == null)
            return;

        int remaining = Mathf.CeilToInt((float)(roundEndServerTime.Value - NetworkManager.Singleton.ServerTime.Time));
        remaining = Mathf.Max(0, remaining);

        if (RemainingSeconds == remaining)
            return;

        RemainingSeconds = remaining;
        RemainingSecondsChanged?.Invoke(remaining);
    }
}
