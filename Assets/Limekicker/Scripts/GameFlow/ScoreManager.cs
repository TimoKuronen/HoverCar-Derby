using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// Tracks per-player scores and updates them from gameplay events.
/// </summary>
public class ScoreManager : IScoreManager, IDisposable
{
    public event Action<PlayerData> OnScoreChanged;
    public event Action<PlayerData> OnPlayerAdded;

    private readonly ScoreLedger ledger = new ScoreLedger();
    private readonly Dictionary<ulong, FixedString32Bytes> namesById = new Dictionary<ulong, FixedString32Bytes>();

    private EventBinding<PlayerSpawnedEvent> playerSpawnedEvent;
    private EventBinding<PlayerRemovedEvent> playerRemovedEvent;
    private EventBinding<DamageDealtEvent> damageDealtEvent;
    private EventBinding<CollectibleCollectedEvent> collectibleCollectedEvent;

    [Inject]
    public void Construct()
    {
        playerSpawnedEvent = new EventBinding<PlayerSpawnedEvent>(AddPlayerToScoreBoard);
        playerRemovedEvent = new EventBinding<PlayerRemovedEvent>(RemovePlayerFromScoreBoard);
        damageDealtEvent = new EventBinding<DamageDealtEvent>(HandleDamageDealt);
        collectibleCollectedEvent = new EventBinding<CollectibleCollectedEvent>(HandleCollectibleCollected);
        EventBus<PlayerSpawnedEvent>.Register(playerSpawnedEvent);
        EventBus<PlayerRemovedEvent>.Register(playerRemovedEvent);
        EventBus<DamageDealtEvent>.Register(damageDealtEvent);
        EventBus<CollectibleCollectedEvent>.Register(collectibleCollectedEvent);
    }

    private void AddPlayerToScoreBoard(PlayerSpawnedEvent playerSpawnedEvent)
    {
        var data = playerSpawnedEvent.UserData;
        var @object = playerSpawnedEvent.NetworkObject;

        bool isBot = @object.TryGetComponent<PlayerController>(out var controller) && controller.IsBot;
        ulong id = @object.NetworkObjectId;

        if (!ledger.TryAddPlayer(id))
            return;

        namesById[id] = ResolvePlayerName(data, controller, isBot);

        OnPlayerAdded?.Invoke(BuildPlayerData(id, 0));
    }

    // Netcode reuses the ids of despawned objects, so a later car must not find an old entry.
    private void RemovePlayerFromScoreBoard(PlayerRemovedEvent playerRemovedEvent)
    {
        ledger.RemovePlayer(playerRemovedEvent.NetworkObjectId);
        namesById.Remove(playerRemovedEvent.NetworkObjectId);
    }

    /// <summary>
    /// Awards points equal to the damage dealt to the attacker.
    /// </summary>
    private void HandleDamageDealt(DamageDealtEvent @event)
    {
        if (!ScoreLedger.TryGetDamagePoints(@event.DamageAmount, @event.AttackerId, out int pointsToAdd))
            return;

        if (PlayerTracker.players.TryGetValue(@event.AttackerId, out NetworkObject attackerObject) &&
            attackerObject != null &&
            attackerObject.TryGetComponent<PlayerController>(out var attackerController))
        {
            IncreaseScore(attackerController, pointsToAdd);
        }
    }

    private void HandleCollectibleCollected(CollectibleCollectedEvent collectedEvent)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            return;

        if (collectedEvent.Type != CollectibleType.Points || collectedEvent.Magnitude <= 0f)
            return;

        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(
                collectedEvent.CollectorNetworkObjectId,
                out NetworkObject collectorObject))
            return;

        if (!collectorObject.TryGetComponent<PlayerController>(out PlayerController controller))
            return;

        IncreaseScore(controller, Mathf.RoundToInt(collectedEvent.Magnitude));
    }

    /// <summary>
    /// Increases score for a player and mirrors it to the player's networked Score.
    /// </summary>
    private void IncreaseScore(PlayerController data, int scoreToAdd)
    {
        if (!ledger.TryAward(data.NetworkObjectId, scoreToAdd, out int total))
            return;

        data.Score.Value = total;

        OnScoreChanged?.Invoke(BuildPlayerData(data.NetworkObjectId, total));
    }

    public PlayerData GetLeadingPlayer()
    {
        var ranked = GetRankedPlayersByScore();
        return ranked.Count > 0 ? ranked[0] : default;
    }

    public IReadOnlyList<PlayerData> GetRankedPlayersByScore()
    {
        var ranked = ledger.GetRanked();
        var list = new List<PlayerData>(ranked.Count);
        foreach (var entry in ranked)
            list.Add(BuildPlayerData(entry.Key, entry.Value));
        return list;
    }

    public void Dispose()
    {
        EventBus<PlayerSpawnedEvent>.Unregister(playerSpawnedEvent);
        EventBus<PlayerRemovedEvent>.Unregister(playerRemovedEvent);
        EventBus<DamageDealtEvent>.Unregister(damageDealtEvent);
        EventBus<CollectibleCollectedEvent>.Unregister(collectibleCollectedEvent);
    }

    private PlayerData BuildPlayerData(ulong id, int points)
    {
        return new PlayerData
        {
            PlayerName = namesById[id],
            NetworkObjectId = id,
            Points = points
        };
    }

    private static FixedString32Bytes ResolvePlayerName(UserData data, PlayerController controller, bool isBot)
    {
        if (controller != null && controller.PlayerName.Value.Length > 0)
            return controller.PlayerName.Value;

        if (data != null && !string.IsNullOrWhiteSpace(data.userName))
            return new FixedString32Bytes(data.userName);

        return isBot ? new FixedString32Bytes("Bot") : new FixedString32Bytes("Unknown");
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