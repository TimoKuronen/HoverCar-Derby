using System;
using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// Creates every car through the game scope's container, so its components are injected before they awake.
/// The server creates cars directly; on clients Netcode asks for them through the registered prefab handlers.
/// </summary>
public class CarFactory : IDisposable
{
    private readonly IObjectResolver resolver;
    private readonly CarPrefabs prefabs;
    private NetworkPrefabHandler prefabHandler;

    public CarFactory(IObjectResolver resolver, CarPrefabs prefabs)
    {
        this.resolver = resolver;
        this.prefabs = prefabs;
    }

    /// <summary>
    /// Takes over the creation of replicated cars. Runs before the first car can arrive from the server.
    /// </summary>
    public void RegisterPrefabHandlers()
    {
        prefabHandler = NetworkManager.Singleton.PrefabHandler;
        AddHandler(prefabs.Player);
        AddHandler(prefabs.Bot);
    }

    public NetworkObject CreatePlayerCar() => Create(prefabs.Player, Vector3.zero, Quaternion.identity);

    public NetworkObject CreateBotCar() => Create(prefabs.Bot, Vector3.zero, Quaternion.identity);

    public void Dispose()
    {
        if (prefabHandler == null)
            return;

        prefabHandler.RemoveHandler(prefabs.Player);
        prefabHandler.RemoveHandler(prefabs.Bot);
        prefabHandler = null;
    }

    private void AddHandler(NetworkObject prefab)
    {
        if (!prefabHandler.AddHandler(prefab, new InjectingPrefabHandler(this, prefab)))
            Debug.LogError($"[CarFactory] {prefab.name} already has a prefab handler; its cars will miss this scene's services.");
    }

    // The explicit null parent skips VContainer's default of parenting the car to the scope and back,
    // so Netcode never sees a parent change on a car that is not spawned.
    private NetworkObject Create(NetworkObject prefab, Vector3 position, Quaternion rotation)
    {
        return resolver.Instantiate(prefab, position, rotation, null);
    }

    private class InjectingPrefabHandler : INetworkPrefabInstanceHandler
    {
        private readonly CarFactory factory;
        private readonly NetworkObject prefab;

        public InjectingPrefabHandler(CarFactory factory, NetworkObject prefab)
        {
            this.factory = factory;
            this.prefab = prefab;
        }

        public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
        {
            return factory.Create(prefab, position, rotation);
        }

        public void Destroy(NetworkObject networkObject)
        {
            UnityEngine.Object.Destroy(networkObject.gameObject);
        }
    }
}
