using System.Collections.Generic;

/// <summary>
/// Contract for reading the match ranking. Valid on every peer.
/// </summary>
public interface IScoreManager
{
    /// <summary>
    /// Participants in the match, highest score first.
    /// </summary>
    IReadOnlyList<PlayerData> GetRankedPlayersByScore();
}
