using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine.SceneManagement;

/// <summary>
/// Starts a rematch by reloading the play scene. The host reloads through NGO so clients follow; a client
/// reloads locally as a fallback.
/// </summary>
public class MatchRestarter
{
    public void Restart()
    {
        NetworkManager networkManager = NetworkManager.Singleton;

        if (networkManager != null && networkManager.IsHost)
        {
            DespawnAllCars(networkManager);
            networkManager.SceneManager.LoadScene(SceneManager.GetActiveScene().name, LoadSceneMode.Single);
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>
    /// Player objects survive NGO scene loads while bots do not, so a rematch would otherwise keep stale
    /// player cars and skip respawning them. Despawning every car lets the reloaded scene spawn a clean set.
    /// Collectibles are spawned with destroyWithScene, so the scene load clears them and they are never
    /// migrated into the new scene.
    /// </summary>
    private static void DespawnAllCars(NetworkManager networkManager)
    {
        var cars = new List<NetworkObject>();
        foreach (NetworkObject spawned in networkManager.SpawnManager.SpawnedObjects.Values)
        {
            if (spawned != null && spawned.TryGetComponent<PlayerController>(out _))
            {
                cars.Add(spawned);
            }
        }

        foreach (NetworkObject car in cars)
        {
            car.Despawn(true);
        }
    }
}
