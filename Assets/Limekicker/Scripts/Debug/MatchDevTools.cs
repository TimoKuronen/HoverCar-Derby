using Unity.Netcode;
using UnityEngine.InputSystem;

/// <summary>
/// Development help for the server's round timing: T ends the round early, and pausing the editor pauses
/// the round. Compiled to no-ops in release builds.
/// </summary>
public class MatchDevTools
{
    private const double EarlyEndSeconds = 1d;

    private readonly NetworkManager networkManager;
    private readonly MatchFlow matchFlow;

#if UNITY_EDITOR
    private const double EditorPauseGapSeconds = 1d;
    private double lastServerTimeSample = -1d;
#endif

    public MatchDevTools(NetworkManager networkManager, MatchFlow matchFlow)
    {
        this.networkManager = networkManager;
        this.matchFlow = matchFlow;
    }

    /// <summary>
    /// Pausing the editor freezes frames while real time (and so the shared server clock) jumps on resume.
    /// The round deadline moves out by that jump so the round pauses for every peer.
    /// </summary>
    public void ExtendRoundAcrossEditorPause()
    {
#if UNITY_EDITOR
        if (networkManager == null || !networkManager.IsListening)
        {
            lastServerTimeSample = -1d;
            return;
        }

        double now = networkManager.ServerTime.Time;
        double gap = lastServerTimeSample < 0d ? 0d : now - lastServerTimeSample;
        lastServerTimeSample = now;

        if (gap > EditorPauseGapSeconds)
            matchFlow.ExtendRound(gap);
#endif
    }

    public void HandleShortcuts()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
            matchFlow.SetRemainingRoundTime(EarlyEndSeconds);
#endif
    }
}
