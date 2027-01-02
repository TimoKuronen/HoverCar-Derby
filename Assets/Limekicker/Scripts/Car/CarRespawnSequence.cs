using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Brings a destroyed car back. The server waits, has the car moved to a spawn point and repairs it; the
/// owner then snaps its camera and hops, because it holds authority over the transform.
/// </summary>
public class CarRespawnSequence : NetworkBehaviour
{
    private const float RespawnDelaySeconds = 2f;
    private const float RepairDelaySeconds = 0.1f;
    private const float RepairAmount = 100f;

    [SerializeField] private float hopHeight = 1f;
    [SerializeField] private float hopDuration = 0.5f;

    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private CarTeleportReceiver teleportReceiver;
    [SerializeField] private CarVFX carVFX;
    [SerializeField] private Rigidbody carRigidbody;

    /// <summary>
    /// Raised on the server when a car needs a spawn point. The callback reports that the teleport was ordered.
    /// </summary>
    public static event Action<NetworkObject, Action> OnSpawnPointNeeded;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            playerController.DamageManager.OnCarDestroyed += BeginRespawn;
    }

    public override void OnNetworkDespawn()
    {
        playerController.DamageManager.OnCarDestroyed -= BeginRespawn;
    }

    private void BeginRespawn()
    {
        StartCoroutine(Respawn());
    }

    private IEnumerator Respawn()
    {
        yield return new WaitForSeconds(RespawnDelaySeconds);

        bool teleportComplete = false;

        OnSpawnPointNeeded?.Invoke(NetworkObject, () => teleportComplete = true);

        yield return new WaitUntil(() => teleportComplete);

        yield return new WaitForSeconds(RepairDelaySeconds);

        playerController.DamageManager.Repair(RepairAmount);
        carVFX.StopFireEffect();

        CompleteRespawnRpc();
    }

    [Rpc(SendTo.Owner)]
    private void CompleteRespawnRpc()
    {
        StartCoroutine(SnapCameraAndHop());
    }

    private IEnumerator SnapCameraAndHop()
    {
        yield return new WaitUntil(() => !teleportReceiver.IsTeleportPending);

        EventBus<PlayerTeleportedEvent>.Raise(new PlayerTeleportedEvent { NetworkObject = NetworkObject });

        yield return HopIntoAir();
    }

    private IEnumerator HopIntoAir()
    {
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

            carRigidbody.position = Vector3.Lerp(originalPosition, targetPosition, easedT);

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
