using System;
using System.Linq;
using Unity.Netcode;
using VContainer.Unity;

/// <summary>
/// Returns a destroyed car to the spawn point farthest from the other cars. Only the server raises respawns.
/// </summary>
public class CarRespawner : IStartable, IDisposable
{
    private readonly SpawnPointService spawnPointService;
    private readonly PlayerTracker playerTracker;
    private readonly CarTeleporter carTeleporter;

    public CarRespawner(SpawnPointService spawnPointService, PlayerTracker playerTracker, CarTeleporter carTeleporter)
    {
        this.spawnPointService = spawnPointService;
        this.playerTracker = playerTracker;
        this.carTeleporter = carTeleporter;
    }

    public void Start()
    {
        CarRespawnSequence.OnSpawnPointNeeded += HandleCarRespawn;
    }

    public void Dispose()
    {
        CarRespawnSequence.OnSpawnPointNeeded -= HandleCarRespawn;
    }

    private void HandleCarRespawn(NetworkObject respawning, Action onTeleportComplete)
    {
        var otherPositions = playerTracker.GetAllPlayers()
            .Where(player => player != null && player != respawning)
            .Select(player => player.transform.position)
            .ToList();

        var spawnData = spawnPointService.ReassignFarthestSpawnPoint(respawning, otherPositions);

        carTeleporter.Teleport(respawning, spawnData, onTeleportComplete);
    }
}
