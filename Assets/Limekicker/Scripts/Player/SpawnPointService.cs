using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Assigns and tracks spawn points for network object placement.
/// </summary>
public class SpawnPointService
{
    private SpawnPoint[] allSpawnPoints;
    private Dictionary<NetworkObject, SpawnPointData> assignedSpawnPoints = new();
    private HashSet<SpawnPoint> usedSpawnPoints = new();
    public SpawnPointService() { }

    public void Initialize()
    {
        allSpawnPoints = Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .OrderBy(sp => sp.transform.position.x)
            .ToArray();

        assignedSpawnPoints.Clear();
        usedSpawnPoints.Clear();
    }

    /// <summary>
    /// Gets a random unused spawn point for a network object. If all spawn points are used,
    /// resets the used set to allow reuse. Marks spawn point as used immediately to prevent race conditions.
    /// </summary>
    public SpawnPointData GetRandomUnusedSpawnPoint(NetworkObject networkObject)
    {
        if (allSpawnPoints == null || allSpawnPoints.Length == 0)
        {
            Debug.LogError("[SpawnPointService] No spawn points available!");
            return null;
        }

        // Check if this network object already has a spawn point assigned
        if (networkObject != null && assignedSpawnPoints.ContainsKey(networkObject))
        {
            Debug.LogWarning($"[SpawnPointService] NetworkObject {networkObject.name} already has a spawn point assigned!");
            return assignedSpawnPoints[networkObject];
        }

        // Get all unused spawn points
        var unusedSpawnPoints = allSpawnPoints
            .Where(sp => !usedSpawnPoints.Contains(sp))
            .ToArray();

        if (unusedSpawnPoints.Length == 0)
        {
            Debug.LogWarning("[SpawnPointService] All spawn points are in use! Reusing spawn points.");
            // If all are used, reset and reuse (for respawning scenarios)
            usedSpawnPoints.Clear();
            unusedSpawnPoints = allSpawnPoints;
        }

        var selectedSpawnPoint = unusedSpawnPoints[Random.Range(0, unusedSpawnPoints.Length)];

        usedSpawnPoints.Add(selectedSpawnPoint);

        var spawnData = new SpawnPointData
        {
            SpawnPoint = selectedSpawnPoint,
            AssignedObject = networkObject
        };

        // Store the assignment IMMEDIATELY
        if (networkObject != null)
        {
            assignedSpawnPoints[networkObject] = spawnData;
        }

        return spawnData;
    }

    /// <summary>
    /// Moves a network object's assignment to the spawn point that is clearest of the other cars.
    /// </summary>
    public SpawnPointData ReassignFarthestSpawnPoint(NetworkObject networkObject, IReadOnlyList<Vector3> otherPositions)
    {
        if (allSpawnPoints == null || allSpawnPoints.Length == 0)
        {
            Debug.LogError("[SpawnPointService] No spawn points available!");
            return null;
        }

        var candidates = allSpawnPoints.Select(sp => sp.transform.position).ToArray();
        var selectedSpawnPoint = allSpawnPoints[SpawnSelection.FarthestIndex(candidates, otherPositions)];

        ReleaseSpawnPoint(networkObject);
        usedSpawnPoints.Add(selectedSpawnPoint);

        var spawnData = new SpawnPointData
        {
            SpawnPoint = selectedSpawnPoint,
            AssignedObject = networkObject
        };
        assignedSpawnPoints[networkObject] = spawnData;

        return spawnData;
    }

    public SpawnPointData GetSpawnPointForObject(NetworkObject networkObject)
    {
        if (networkObject == null)
            return null;

        if (assignedSpawnPoints.TryGetValue(networkObject, out var spawnData))
        {
            return spawnData;
        }

        return null;
    }

    public void ReleaseSpawnPoint(NetworkObject networkObject)
    {
        if (networkObject == null)
            return;

        if (assignedSpawnPoints.TryGetValue(networkObject, out var spawnData))
        {
            usedSpawnPoints.Remove(spawnData.SpawnPoint);
            assignedSpawnPoints.Remove(networkObject);
            Debug.Log($"[SpawnPointService] Released spawn point for {networkObject.name}");
        }
    }

    public SpawnPoint[] GetAllSpawnPoints()
    {
        return allSpawnPoints;
    }

}

/// <summary>
/// Data structure containing spawn point information.
/// </summary>
public class SpawnPointData
{
    public SpawnPoint SpawnPoint { get; set; }
    public Vector3 Position => SpawnPoint.transform.position;
    public Quaternion Rotation => SpawnPoint.transform.rotation;
    public NetworkObject AssignedObject { get; set; }
}