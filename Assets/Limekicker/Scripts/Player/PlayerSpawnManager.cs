using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using VContainer.Unity;

/// <summary>
/// Gives every connected user one car on the server: spawns it when the user joins and removes it when the
/// user leaves. Also adds the test bot when it is enabled.
/// </summary>
public class PlayerSpawnManager : IStartable, IDisposable
{
    private readonly HostGameManager hostGameManager;
    private readonly SpawnPointService spawnPointService;
    private readonly CarSpawner carSpawner;

    private readonly HashSet<ulong> spawnedClientIds = new();
    private INetworkServer networkServer;
    private Coroutine spawnCoroutine;

    public PlayerSpawnManager(
        HostGameManager hostGameManager,
        SpawnPointService spawnPointService,
        CarSpawner carSpawner)
    {
        this.hostGameManager = hostGameManager;
        this.spawnPointService = spawnPointService;
        this.carSpawner = carSpawner;
    }

    public void Start()
    {
        spawnPointService.Initialize();
        spawnCoroutine = CoroutineMonoBehavior.Instance.StartCoroutine(SpawnConnectedUsers());
    }

    public void Dispose()
    {
        if (spawnCoroutine != null && CoroutineMonoBehavior.Instance != null)
            CoroutineMonoBehavior.Instance.StopCoroutine(spawnCoroutine);

        if (networkServer != null)
        {
            networkServer.OnUserJoined -= HandleUserJoined;
            networkServer.OnUserLeft -= HandleUserLeft;
        }
    }

    private IEnumerator SpawnConnectedUsers()
    {
        yield return new WaitUntil(() => NetworkManager.Singleton != null);

        if (!NetworkManager.Singleton.IsServer)
            yield break;

        yield return new WaitUntil(() => hostGameManager.NetworkServer != null);

        networkServer = hostGameManager.NetworkServer;

        foreach (UserData existing in networkServer.GetConnectedUsers())
        {
            HandleUserJoined(existing);
        }

        networkServer.OnUserJoined += HandleUserJoined;
        networkServer.OnUserLeft += HandleUserLeft;

        yield return new WaitForSeconds(1f);

        if (DevMenuOptions.IsSpawnBotEnabled())
        {
            yield return new WaitForSeconds(0.5f);

            if (NetworkManager.Singleton.IsServer)
                carSpawner.SpawnBotCar();
        }
    }

    private void HandleUserJoined(UserData userData)
    {
        NetworkManager networkManager = NetworkManager.Singleton;

        if (!networkManager.IsServer)
            return;

        if (!networkServer.TryGetClientIdForUser(userData, out ulong clientId))
        {
            Debug.LogWarning($"[PlayerSpawnManager] Could not resolve clientId for {userData.userName}; aborting spawn.");
            return;
        }

        if (!spawnedClientIds.Add(clientId))
        {
            Debug.Log($"[PlayerSpawnManager] Player for {userData.userName} (Client ID: {clientId}) already tracked as spawned, skipping duplicate spawn.");
            return;
        }

        if (networkManager.SpawnManager.GetPlayerNetworkObject(clientId) != null)
        {
            Debug.Log($"[PlayerSpawnManager] Player for {userData.userName} (Client ID: {clientId}) already exists, skipping spawn.");
            return;
        }

        carSpawner.SpawnPlayerCar(clientId, userData.userName);
    }

    private void HandleUserLeft(UserData userData)
    {
        if (!networkServer.TryGetClientIdForUser(userData, out ulong clientId))
            return;

        spawnedClientIds.Remove(clientId);

        if (NetworkManager.Singleton == null || NetworkManager.Singleton.SpawnManager == null)
            return;

        NetworkObject car = NetworkManager.Singleton.SpawnManager.GetPlayerNetworkObject(clientId);
        if (car != null)
            carSpawner.RemoveCar(car);
    }
}
