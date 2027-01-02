using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Holds the car's stats and connects its health to the parts that react to it: hovering, effects and
/// collected pickups.
/// </summary>
public class CarManager : NetworkBehaviour
{
    [field: SerializeField] public CarData CarData { get; private set; }

    public CarDamageManager DamageManager { get; private set; }

    private HoverCarControl hoverCarControl;
    private CarVFX carVFX;
    private EventBinding<CollectibleCollectedEvent> collectibleCollectedEvent;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        PlayerController playerController = GetComponent<PlayerController>();
        hoverCarControl = GetComponentInChildren<HoverCarControl>();
        DamageManager = playerController.DamageManager;

        DamageManager.Initialize(playerController);
        DamageManager.OnCarDestroyed += HandleCarDestroyed;
        DamageManager.OnCarRestored += HandleCarRestored;

        if (TryGetComponent<CarVFX>(out carVFX))
        {
            carVFX.Initialize(DamageManager);
        }

        if (IsServer)
        {
            collectibleCollectedEvent = new EventBinding<CollectibleCollectedEvent>(OnCollectibleCollected);
            EventBus<CollectibleCollectedEvent>.Register(collectibleCollectedEvent);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (collectibleCollectedEvent != null)
        {
            EventBus<CollectibleCollectedEvent>.Unregister(collectibleCollectedEvent);
        }

        DamageManager.OnCarDestroyed -= HandleCarDestroyed;
        DamageManager.OnCarRestored -= HandleCarRestored;
        base.OnNetworkDespawn();
    }

    private void OnCollectibleCollected(CollectibleCollectedEvent collectedEvent)
    {
        if (collectedEvent.CollectorNetworkObjectId != NetworkObjectId)
            return;

        switch (collectedEvent.Type)
        {
            case CollectibleType.Repair:
                DamageManager.Repair(collectedEvent.Magnitude);
                break;

            case CollectibleType.Damage:
                DamageManager.ApplyDamage(collectedEvent.Magnitude, collectedEvent.WorldPosition);
                break;
        }
    }

    private void HandleCarDestroyed()
    {
        if (hoverCarControl != null)
        {
            hoverCarControl.ToggleHovering(false);
        }

        if (carVFX != null)
        {
            carVFX.EnableFireEffect();
        }
    }

    /// <summary>
    /// Runs on every peer so the owning client resumes hovering, not only the server that drives the respawn.
    /// </summary>
    private void HandleCarRestored()
    {
        if (hoverCarControl != null)
        {
            hoverCarControl.ToggleHovering(true);
        }
    }
}
