using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// Awards points on the server and ranks participants on every peer. Each car's replicated
/// PlayerController.Score is the only place points are stored. Scores are final once the round is
/// completed, so every peer shows the same results.
/// </summary>
public class ScoreManager : IScoreManager, IDisposable
{
    private PlayerTracker playerTracker;
    private EventBinding<DamageDealtEvent> damageDealtEvent;
    private EventBinding<CollectibleCollectedEvent> collectibleCollectedEvent;
    private EventBinding<GameStateChangeEvent> gameStateChangeEvent;
    private bool isRoundCompleted;

    [Inject]
    public void Construct(PlayerTracker playerTracker)
    {
        this.playerTracker = playerTracker;

        damageDealtEvent = new EventBinding<DamageDealtEvent>(HandleDamageDealt);
        collectibleCollectedEvent = new EventBinding<CollectibleCollectedEvent>(HandleCollectibleCollected);
        gameStateChangeEvent = new EventBinding<GameStateChangeEvent>(HandleGameStateChange);
        EventBus<DamageDealtEvent>.Register(damageDealtEvent);
        EventBus<CollectibleCollectedEvent>.Register(collectibleCollectedEvent);
        EventBus<GameStateChangeEvent>.Register(gameStateChangeEvent);
    }

    public IReadOnlyList<PlayerData> GetRankedPlayersByScore()
    {
        var ranked = new List<PlayerData>();
        foreach (NetworkObject player in playerTracker.GetAllPlayers())
        {
            if (player == null || !player.IsSpawned || !player.TryGetComponent(out PlayerController controller))
                continue;

            ranked.Add(new PlayerData
            {
                PlayerName = controller.PlayerName.Value,
                NetworkObjectId = controller.NetworkObjectId,
                Points = controller.Score.Value
            });
        }

        ranked.Sort((a, b) => ScoreRules.CompareRank(a.Points, a.NetworkObjectId, b.Points, b.NetworkObjectId));
        return ranked;
    }

    public void Dispose()
    {
        EventBus<DamageDealtEvent>.Unregister(damageDealtEvent);
        EventBus<CollectibleCollectedEvent>.Unregister(collectibleCollectedEvent);
        EventBus<GameStateChangeEvent>.Unregister(gameStateChangeEvent);
    }

    private void HandleGameStateChange(GameStateChangeEvent @event)
    {
        isRoundCompleted = @event.NewState is RaceCompletionState;
    }

    /// <summary>
    /// Awards points equal to the damage dealt to the attacker.
    /// </summary>
    private void HandleDamageDealt(DamageDealtEvent @event)
    {
        if (ScoreRules.TryGetDamagePoints(@event.DamageAmount, @event.AttackerId, out int points))
            AwardPoints(@event.AttackerId, points);
    }

    private void HandleCollectibleCollected(CollectibleCollectedEvent collectedEvent)
    {
        if (collectedEvent.Type != CollectibleType.Points || collectedEvent.Magnitude <= 0f)
            return;

        AwardPoints(collectedEvent.CollectorNetworkObjectId, Mathf.RoundToInt(collectedEvent.Magnitude));
    }

    // Collectible events are raised on clients too, for presentation. Only the server awards points.
    private void AwardPoints(ulong networkObjectId, int points)
    {
        if (isRoundCompleted || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            return;

        NetworkObject player = playerTracker.GetPlayerByNetworkObjectId(networkObjectId);
        if (player != null && player.TryGetComponent(out PlayerController controller))
            controller.Score.Value += points;
    }
}

/// <summary>
/// Identifies a participant with display name, network object id, and score.
/// </summary>
public struct PlayerData
{
    public FixedString32Bytes PlayerName;
    public ulong NetworkObjectId;
    public int Points { get; set; }
}
