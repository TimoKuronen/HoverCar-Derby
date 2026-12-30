using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Pushes two cars apart after a collision. The server applies the forces to its own copies and sends them
/// to the clients, since each car is simulated by its owner.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CollisionForceApplier : NetworkBehaviour
{
    [SerializeField] private float explosiveForceMultiplier = 1f;
    [SerializeField] private float upwardModifier = 0.5f;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    /// <summary>
    /// The other car takes the full force along the direction and this car half of it in reverse. On the
    /// server both also get an upward "pop".
    /// </summary>
    public void Apply(NetworkObject other, Vector3 contactPoint, Vector3 direction, float impactForce)
    {
        float force = impactForce * explosiveForceMultiplier;
        Rigidbody otherRb = other.GetComponent<Rigidbody>();

        rb.AddForceAtPosition(-direction * (force * 0.5f), contactPoint, ForceMode.Impulse);
        rb.AddForce(Vector3.up * force * upwardModifier, ForceMode.Impulse);

        otherRb.AddForceAtPosition(direction * force, contactPoint, ForceMode.Impulse);
        otherRb.AddForce(Vector3.up * force * upwardModifier, ForceMode.Impulse);

        SyncForceClientRpc(other.NetworkObjectId, contactPoint, direction, force);
    }

    [ClientRpc]
    private void SyncForceClientRpc(ulong otherNetworkObjectId, Vector3 contactPoint, Vector3 direction, float force)
    {
        if (IsServer)
            return;

        rb.AddForceAtPosition(-direction * (force * 0.5f), contactPoint, ForceMode.Impulse);

        if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(otherNetworkObjectId, out NetworkObject other))
            other.GetComponent<Rigidbody>()?.AddForceAtPosition(direction * force, contactPoint, ForceMode.Impulse);
    }
}
