using System.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Runs the match phases on the server: cinematic, countdown, play and completion. Writes the replicated
/// phase and timing that every peer follows.
/// </summary>
public class MatchFlow
{
    private readonly NetworkManager networkManager;
    private readonly RaceContext context;
    private readonly ParticipantRoster roster;
    private readonly HostGameManager hostGameManager;
    private readonly NetworkVariable<RaceContext.MatchPhase> matchPhase;
    private readonly NetworkVariable<double> phaseStartServerTime;
    private readonly NetworkVariable<double> roundEndServerTime;

    public MatchFlow(
        NetworkManager networkManager,
        RaceContext context,
        ParticipantRoster roster,
        HostGameManager hostGameManager,
        NetworkVariable<RaceContext.MatchPhase> matchPhase,
        NetworkVariable<double> phaseStartServerTime,
        NetworkVariable<double> roundEndServerTime)
    {
        this.networkManager = networkManager;
        this.context = context;
        this.roster = roster;
        this.hostGameManager = hostGameManager;
        this.matchPhase = matchPhase;
        this.phaseStartServerTime = phaseStartServerTime;
        this.roundEndServerTime = roundEndServerTime;
    }

    public bool IsRoundRunning => matchPhase.Value == RaceContext.MatchPhase.Playing && roundEndServerTime.Value > 0d;

    /// <summary>
    /// Takes the match from the cinematic to the start of the round. The cinematic phase is set before the
    /// first yield, so it applies in the frame the routine starts.
    /// </summary>
    public IEnumerator RunToRoundStart()
    {
        double cinematicStart = networkManager.ServerTime.Time + context.PhaseReplicationBufferSeconds;
        SetPhase(RaceContext.MatchPhase.Cinematic, cinematicStart);

        yield return new WaitUntil(IsListening);

        yield return new WaitUntil(() =>
            roster.ReadyCount >= context.RequiredPlayerCount &&
            networkManager.ServerTime.Time >= cinematicStart + context.CinematicDurationSeconds);

        double countdownStart = networkManager.ServerTime.Time;
        SetPhase(RaceContext.MatchPhase.Countdown, countdownStart);

        float countdownDuration = context.CountdownIntervalSeconds * 3f + context.CountdownGoDelaySeconds;
        yield return new WaitUntil(() =>
            networkManager.ServerTime.Time >= countdownStart + countdownDuration);

        StartRound();
    }

    /// <summary>
    /// Starts the round without cinematic, countdown or waiting for participants.
    /// </summary>
    public IEnumerator SkipToRoundStart()
    {
        yield return new WaitUntil(IsListening);

        StartRound();
    }

    /// <summary>
    /// The only place a round ends. Anything that ends a round early moves the deadline instead.
    /// </summary>
    public void EndRoundAtDeadline()
    {
        if (!IsRoundRunning || networkManager == null)
            return;

        if (networkManager.ServerTime.Time >= roundEndServerTime.Value)
            SetPhase(RaceContext.MatchPhase.Completed, networkManager.ServerTime.Time);
    }

    public void ExtendRound(double seconds)
    {
        if (IsRoundRunning)
            roundEndServerTime.Value += seconds;
    }

    public void SetRemainingRoundTime(double seconds)
    {
        if (IsRoundRunning && networkManager != null)
            roundEndServerTime.Value = networkManager.ServerTime.Time + seconds;
    }

    private bool IsListening()
    {
        return networkManager != null && networkManager.IsListening;
    }

    private void StartRound()
    {
        double playStart = networkManager.ServerTime.Time;
        roundEndServerTime.Value = playStart + context.RoundDurationInSeconds;
        SetPhase(RaceContext.MatchPhase.Playing, playStart);
    }

    private void SetPhase(RaceContext.MatchPhase phase, double startServerTime)
    {
        phaseStartServerTime.Value = startServerTime;
        matchPhase.Value = phase;

        if (phase == RaceContext.MatchPhase.Countdown || phase == RaceContext.MatchPhase.Playing)
            _ = hostGameManager.LockSessionAsync();
    }
}
