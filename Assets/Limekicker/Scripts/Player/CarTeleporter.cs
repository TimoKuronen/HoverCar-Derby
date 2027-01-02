using System;
using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

/// <summary>
/// Moves cars to a spawn point on the server's order. A player car has an owner-driven transform, so its
/// owner is asked to teleport it; a bot is teleported on the server directly.
/// </summary>
public class CarTeleporter
{
    private const float OwnerTeleportDelaySeconds = 0.1f;

    /// <summary>
    /// Runs one frame later, once the NetworkTransform of a newly spawned car has initialized.
    /// </summary>
    public void Teleport(NetworkObject car, SpawnPointData spawnData, Action onComplete = null)
    {
        CoroutineMonoBehavior.Instance.StartCoroutine(TeleportNextFrame(car, spawnData, onComplete));
    }

    private static IEnumerator TeleportNextFrame(NetworkObject car, SpawnPointData spawnData, Action onComplete)
    {
        yield return null;

        if (car == null || spawnData == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        bool usesClientAuthority = car.TryGetComponent<ClientNetworkTransform>(out _);
        car.TryGetComponent<PlayerController>(out var controller);
        bool isPlayerCar = controller != null && !controller.IsBot;

        if (usesClientAuthority && isPlayerCar)
        {
            yield return new WaitForSeconds(OwnerTeleportDelaySeconds);

            if (car.TryGetComponent<ServerMovementGuard>(out var movementGuard))
            {
                movementGuard.ExpectTeleport(spawnData.Position);
            }

            car.GetComponent<CarTeleportReceiver>().TeleportClientRpc(spawnData.Position, spawnData.Rotation);
        }
        else if (car.TryGetComponent<NetworkTransform>(out var networkTransform))
        {
            networkTransform.Teleport(spawnData.Position, spawnData.Rotation, Vector3.one);
        }
        else
        {
            car.transform.SetPositionAndRotation(spawnData.Position, spawnData.Rotation);
            Debug.LogWarning($"[CarTeleporter] NetworkTransform not found on {car.name}, using direct transform set");
        }

        onComplete?.Invoke();
    }
}
