using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Puts player and bot cars into the match on the server and takes them out again: spawn point, player
/// index, display name and roster entry.
/// </summary>
public class CarSpawner
{
    private readonly CarFactory carFactory;
    private readonly SpawnPointService spawnPointService;
    private readonly CarTeleporter carTeleporter;
    private readonly ParticipantRoster participantRoster;
    private readonly PlayerTracker playerTracker;

    public CarSpawner(
        CarFactory carFactory,
        SpawnPointService spawnPointService,
        CarTeleporter carTeleporter,
        ParticipantRoster participantRoster,
        PlayerTracker playerTracker)
    {
        this.carFactory = carFactory;
        this.spawnPointService = spawnPointService;
        this.carTeleporter = carTeleporter;
        this.participantRoster = participantRoster;
        this.playerTracker = playerTracker;
    }

    public void SpawnPlayerCar(ulong clientId, string userName)
    {
        int playerIndex = GetUnusedPlayerIndex();
        NetworkObject car = carFactory.CreatePlayerCar();
        car.gameObject.SetActive(false);

        if (!TryPlaceAtSpawnPoint(car, out SpawnPointData spawnData))
            return;

        car.gameObject.SetActive(true);
        car.SpawnAsPlayerObject(clientId);
        carTeleporter.Teleport(car, spawnData);

        if (car.TryGetComponent<PlayerController>(out var controller))
        {
            controller.Initialize(playerIndex);
            controller.PlayerName.Value = PlayerDisplayNameUtility.BuildDisplayName(userName, playerIndex + 1);
        }
        else
        {
            Debug.LogWarning($"[CarSpawner] Could not find PlayerController on spawned instance for {userName}");
        }

        participantRoster.Register(car.NetworkObjectId);
    }

    /// <summary>
    /// Spawns the bot car, a server-owned test target that is ready at once.
    /// </summary>
    public void SpawnBotCar()
    {
        int botIndex = GetUnusedPlayerIndex();
        NetworkObject car = carFactory.CreateBotCar();

        if (!TryPlaceAtSpawnPoint(car, out SpawnPointData spawnData))
            return;

        car.SpawnWithOwnership(NetworkManager.ServerClientId);
        carTeleporter.Teleport(car, spawnData);

        if (car.TryGetComponent<PlayerController>(out var controller))
        {
            controller.Initialize(botIndex);
            controller.PlayerName.Value = new FixedString32Bytes("Bot Player " + (botIndex + 1));
        }

        participantRoster.Register(car.NetworkObjectId);
        participantRoster.MarkReady(car.NetworkObjectId);
    }

    public void RemoveCar(NetworkObject car)
    {
        spawnPointService.ReleaseSpawnPoint(car);
        participantRoster.Unregister(car.NetworkObjectId);
        playerTracker.RemovePlayer(car.NetworkObjectId);
        car.Despawn(true);
    }

    private bool TryPlaceAtSpawnPoint(NetworkObject car, out SpawnPointData spawnData)
    {
        spawnData = spawnPointService.GetRandomUnusedSpawnPoint(car);
        if (spawnData == null)
        {
            Debug.LogError($"[CarSpawner] No spawn points available for {car.name}!");
            Object.Destroy(car);
            return false;
        }

        car.transform.SetPositionAndRotation(spawnData.Position, spawnData.Rotation);
        return true;
    }

    /// <summary>
    /// Player index (and so car color) not used by any spawned car. Read before the new car spawns, since an
    /// uninitialized car reports index 0.
    /// </summary>
    private static int GetUnusedPlayerIndex()
    {
        var usedIndices = new List<int>();
        foreach (NetworkObject spawned in NetworkManager.Singleton.SpawnManager.SpawnedObjects.Values)
        {
            if (spawned != null && spawned.TryGetComponent<PlayerController>(out var controller))
            {
                usedIndices.Add(controller.PlayerIndex.Value);
            }
        }

        return PlayerIndexSelection.LowestUnused(usedIndices);
    }
}
