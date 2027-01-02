using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Holds the car's stats and connects its health to the parts that react to it: hovering, effects and
/// collected pickups.
/// </summary>
public class CarManager : NetworkBehaviour
{
    [field: SerializeField] public CarData CarData { get; private set; }

    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private HoverCarControl hoverCarControl;
    [SerializeField] private CarVFX carVFX;

    public CarDamageManager DamageManager => playerController.DamageManager;

    private EventBinding<CollectibleCollectedEvent> collectibleCollectedEvent;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        DamageManager.Initialize(playerController);
        DamageManager.OnCarDestroyed += HandleCarDestroyed;
        DamageManager.OnCarRestored += HandleCarRestored;

        carVFX.Initialize(DamageManager);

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
        hoverCarControl.ToggleHovering(false);
        carVFX.EnableFireEffect();
    }

    /// <summary>
    /// Runs on every peer so the owning client resumes hovering, not only the server that drives the respawn.
    /// </summary>
    private void HandleCarRestored()
    {
        hoverCarControl.ToggleHovering(true);
    }
}
