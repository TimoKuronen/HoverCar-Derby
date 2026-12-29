using Unity.Netcode;

/// <summary>
/// Contract for match state, pause control, and ready reports.
/// </summary>
public interface IGameManager
{
    RaceContext Context { get; }
    MatchTimer MatchTimer { get; }
    IGameState CurrentGameState { get; }
    RaceContext.MatchPhase CurrentMatchPhase { get; }
    bool CanPause { get; }
    void ReturnToPreviousState();
    void TogglePause();

    void ReportPlayerReadyServerRpc(ulong participantNetworkObjectId, RpcParams rpcParams = default);
}
