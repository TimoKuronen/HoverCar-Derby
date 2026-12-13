using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Networked car lifecycle hub for respawn, VFX, and player linkage.
/// </summary>
public class CarManager : NetworkBehaviour
{
    [field: SerializeField] public CarData CarData { get; private set; }

    [Header("Respawn Settings")]
    [SerializeField] private float hopHeight = 1f;
    [SerializeField] private float hopDuration = 0.5f;

    private HoverCarControl hoverCarControl;
    private CarVFX carVFX;
    private Rigidbody carRigidbody;
    private EventBinding<CollectibleCollectedEvent> collectibleCollectedEvent;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.rKey.wasPressedThisFrame)
            return;

        if (!IsOwner || PlayerController.IsBot)
            return;

        DestroyOwnCarServerRpc();
    }

    /// <summary>
    /// Damage is server-only, so the owner asks the server to destroy its own car.
    /// </summary>
    [ServerRpc]
    private void DestroyOwnCarServerRpc()
    {
        DamageManager.ApplyDamage(DamageManager.CurrentCarHealth * 2, transform.position);
    }
#endif

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        PlayerController = GetComponent<PlayerController>();
        hoverCarControl = GetComponentInChildren<HoverCarControl>();
        carRigidbody = GetComponent<Rigidbody>();
        DamageManager = PlayerController.DamageManager;

        DamageManager.Initialize(PlayerController);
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

    public CarDamageManager DamageManager { get; private set; }
    public PlayerController PlayerController { get; private set; }

    public static event Action<CarManager, Action> OnCarRespawned;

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

        if (IsServer)
        {
            StartCoroutine(Respawn());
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

    private IEnumerator Respawn()
    {
        yield return new WaitForSeconds(2f);

        bool teleportComplete = false;

        OnCarRespawned?.Invoke(this, () => teleportComplete = true);

        yield return new WaitUntil(() => teleportComplete);

        yield return new WaitForSeconds(0.1f);

        DamageManager.Repair(100f);

        if (carVFX != null)
        {
            carVFX.StopFireEffect();
        }

        CompleteRespawnRpc();
    }

    /// <summary>
    /// The owner moves its own car, so the camera snap and the hop run there.
    /// </summary>
    [Rpc(SendTo.Owner)]
    private void CompleteRespawnRpc()
    {
        StartCoroutine(SnapCameraAndHop());
    }

    private IEnumerator SnapCameraAndHop()
    {
        yield return new WaitUntil(() => !PlayerController.IsTeleportPending);

        EventBus<PlayerTeleportedEvent>.Raise(new PlayerTeleportedEvent { NetworkObject = NetworkObject });

        yield return HopCarIntoAir();
    }

    private IEnumerator HopCarIntoAir()
    {
        if (carRigidbody == null)
        {
            Debug.LogWarning("[CarManager] Rigidbody not found, cannot perform hop");
            yield break;
        }

        Vector3 originalPosition = transform.position;
        Vector3 targetPosition = originalPosition + Vector3.up * hopHeight;

        bool wasKinematic = carRigidbody.isKinematic;
        carRigidbody.isKinematic = true;

        float elapsedTime = 0f;
        while (elapsedTime < hopDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / hopDuration;
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            Vector3 currentPosition = Vector3.Lerp(originalPosition, targetPosition, easedT);
            carRigidbody.position = currentPosition;

            yield return null;
        }

        transform.position = targetPosition;
        carRigidbody.position = targetPosition;
        carRigidbody.isKinematic = wasKinematic;
        carRigidbody.linearVelocity = Vector3.zero;
        carRigidbody.angularVelocity = Vector3.zero;

        Physics.SyncTransforms();
    }
}
