using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// In-game scoreboard UI with per-player score rows.
/// </summary>
public class ScoreDisplayView : MonoBehaviour, IScoreDisplayView
{
    [SerializeField] private LeaderboardEntity leaderboardEntityPrefab;
    [SerializeField] private Transform scoreContainer;
    [SerializeField] private RectTransform panelToMove;

    private Dictionary<ulong, LeaderboardEntity> playerScores = new Dictionary<ulong, LeaderboardEntity>();

    private bool gamePositionSaved;
    private Vector2 savedAnchorMin;
    private Vector2 savedAnchorMax;
    private Vector2 savedAnchoredPosition;

    public void AddPlayer(ulong carId, string playerName, int initialScore, bool isLocalPlayer)
    {
        if (playerScores.ContainsKey(carId))
        {
            playerScores[carId].Initialise(playerName, initialScore, isLocalPlayer);
            return;
        }

        playerScores.Add(carId, Instantiate(leaderboardEntityPrefab, scoreContainer));
        playerScores[carId].Initialise(playerName, initialScore, isLocalPlayer);
    }

    public void UpdatePlayerScore(ulong carId, int newScore)
    {
        if (playerScores.TryGetValue(carId, out var entity))
            entity.UpdatePoints(newScore);
    }

    public void RemovePlayer(ulong carId)
    {
        if (!playerScores.Remove(carId, out LeaderboardEntity entity))
            return;

        // A scene unload can destroy the row before the car that owns it despawns.
        if (entity != null)
            Destroy(entity.gameObject);
    }

    public void ResetToGamePosition()
    {
        if (!gamePositionSaved)
            return;

        panelToMove.anchorMin = savedAnchorMin;
        panelToMove.anchorMax = savedAnchorMax;
        panelToMove.anchoredPosition = savedAnchoredPosition;
    }

    private void Awake()
    {
        if (panelToMove == null)
            return;

        savedAnchorMin = panelToMove.anchorMin;
        savedAnchorMax = panelToMove.anchorMax;
        savedAnchoredPosition = panelToMove.anchoredPosition;
        gamePositionSaved = true;
    }
}
