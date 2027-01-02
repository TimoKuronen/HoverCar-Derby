using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

/// <summary>
/// Carries out the server's teleport orders on the owning client, which alone may move a car with an
/// owner-driven transform.
/// </summary>
public class CarTeleportReceiver : NetworkBehaviour
{
    private const float ApplyDelaySeconds = 0.05f;

    [SerializeField] private Rigidbody carRigidbody;

    private int pendingTeleports;

    /// <summary>
    /// True on the owner while a server-ordered teleport has not been applied yet.
    /// </summary>
    public bool IsTeleportPending => pendingTeleports > 0;

    [ClientRpc]
    public void TeleportClientRpc(Vector3 position, Quaternion rotation)
    {
        if (!IsOwner)
            return;

        pendingTeleports++;
        StartCoroutine(ApplyTeleport(position, rotation));
    }

    private IEnumerator ApplyTeleport(Vector3 position, Quaternion rotation)
    {
        yield return new WaitForSeconds(ApplyDelaySeconds);

        pendingTeleports--;

        if (!IsOwner)
            yield break;

        carRigidbody.linearVelocity = Vector3.zero;
        carRigidbody.angularVelocity = Vector3.zero;
        carRigidbody.isKinematic = true;
        carRigidbody.position = position;
        carRigidbody.rotation = rotation;

        transform.SetPositionAndRotation(position, rotation);

        if (TryGetComponent<NetworkTransform>(out var networkTransform))
        {
            networkTransform.Teleport(position, rotation, Vector3.one);
        }

        carRigidbody.isKinematic = false;
        Physics.SyncTransforms();
    }
}
