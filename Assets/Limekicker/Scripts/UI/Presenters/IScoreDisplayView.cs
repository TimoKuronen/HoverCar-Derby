/// <summary>
/// Contract for per-player score rows and score updates.
/// </summary>
public interface IScoreDisplayView
{
    void AddPlayer(ulong carId, string playerName, int initialScore, bool isLocalPlayer);
    void UpdatePlayerScore(ulong carId, int newScore);
    void RemovePlayer(ulong carId);
    void ResetToGamePosition();
}
