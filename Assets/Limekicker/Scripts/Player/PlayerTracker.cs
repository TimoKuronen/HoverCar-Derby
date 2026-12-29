using System;
using System.Collections.Generic;
using Unity.Netcode;

/// <summary>
/// Registry of spawned cars, bots included, keyed by network object id. One instance per game scene.
/// </summary>
public class PlayerTracker : IDisposable
{
    private readonly Dictionary<ulong, NetworkObject> players = new();

    private EventBinding<PlayerSpawnedEvent> playerSpawnEvent;

    public PlayerTracker()
    {
        playerSpawnEvent = new EventBinding<PlayerSpawnedEvent>(AddPlayer);
        EventBus<PlayerSpawnedEvent>.Register(playerSpawnEvent);
    }

    private void AddPlayer(PlayerSpawnedEvent playerSpawned)
    {
        if (playerSpawned.NetworkObject == null)
            return;

        ulong networkObjectId = playerSpawned.NetworkObject.NetworkObjectId;
        players[networkObjectId] = playerSpawned.NetworkObject;
    }

    public void RemovePlayer(ulong networkObjectId)
    {
        if (!players.Remove(networkObjectId))
            return;

        EventBus<PlayerRemovedEvent>.Raise(new PlayerRemovedEvent
        {
            NetworkObjectId = networkObjectId
        });
    }

    public NetworkObject GetPlayerByNetworkObjectId(ulong networkObjectId)
    {
        return players.TryGetValue(networkObjectId, out var player) ? player : null;
    }

    public IEnumerable<NetworkObject> GetAllPlayers()
    {
        return players.Values;
    }

    public void Dispose()
    {
        if (playerSpawnEvent != null)
        {
            EventBus<PlayerSpawnedEvent>.Unregister(playerSpawnEvent);
            playerSpawnEvent = null;
        }

        players.Clear();
    }
}
