using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Detects car-to-car collisions and resolves each one once on the server, from the server's own contact or
/// from the report of the car's owner. Damage and forces are applied by their own classes.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(PlayerController), typeof(CollisionForceApplier))]
public class ServerPhysicsCollisionHandler : NetworkBehaviour
{
    private static readonly CollisionDeduplicator recentCollisions = new CollisionDeduplicator();

    [Header("References")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private CollisionForceApplier forces;

    [Header("Rules")]
    [SerializeField] private float minImpactForce = 5f;
    [SerializeField] private float collisionCooldown = 0.5f;
    [SerializeField] private CollisionDamageApplier damage = new CollisionDamageApplier();
    [SerializeField] private CollisionReportValidator reportChecks = new CollisionReportValidator();

    private float lastCollisionTime;

    /// <summary>
    /// Speed sampled before the physics step. Collision callbacks run after the solver has already
    /// changed velocities, so live Rigidbody speeds make a rammed idle car look fast.
    /// </summary>
    public float PreStepSpeed { get; private set; }

    /// <summary>
    /// Raised on every peer for each contact with anything, before the car-to-car rules. Unity reports
    /// contacts only to the Rigidbody's object, so parts on child objects listen here.
    /// </summary>
    public event Action<Collision> OnContact;

    private void FixedUpdate()
    {
        PreStepSpeed = rb.linearVelocity.magnitude;
    }

    private void OnCollisionEnter(Collision collision)
    {
        OnContact?.Invoke(collision);

        if (Time.time - lastCollisionTime < collisionCooldown)
            return;

        PlayerController otherPlayer = collision.gameObject.GetComponent<PlayerController>();
        if (otherPlayer == null)
            return;

        if (IsServer)
        {
            // Both cars get this callback for one contact; the car with the lower id handles it.
            if (NetworkObjectId < otherPlayer.NetworkObjectId)
                TryResolveCollision(Observe(collision, otherPlayer), otherPlayer);
        }
        else if (IsOwner)
        {
            ReportToServer(Observe(collision, otherPlayer), otherPlayer);
        }
    }

    private CollisionReport Observe(Collision collision, PlayerController otherPlayer)
    {
        ContactPoint contact = collision.GetContact(0);

        return new CollisionReport
        {
            ImpactForce = collision.relativeVelocity.magnitude,
            ContactPoint = contact.point,
            HitNormal = contact.normal,
            ReporterSpeed = PreStepSpeed,
            OtherSpeed = GetPreStepSpeed(otherPlayer)
        };
    }

    private static float GetPreStepSpeed(PlayerController player)
    {
        return player.TryGetComponent(out ServerPhysicsCollisionHandler handler) ? handler.PreStepSpeed : 0f;
    }

    private void ReportToServer(CollisionReport report, PlayerController otherPlayer)
    {
        if (report.ImpactForce < minImpactForce)
            return;

        ReportCollisionServerRpc(
            otherPlayer.NetworkObjectId,
            report.ImpactForce,
            report.ContactPoint,
            report.HitNormal,
            report.ReporterSpeed,
            report.OtherSpeed);

        lastCollisionTime = Time.time;
    }

    /// <summary>
    /// Takes the owner's observation of a collision. The push direction is not part of the report; the server
    /// derives it from the replicated positions, and every other value must agree with them.
    /// </summary>
    [ServerRpc]
    private void ReportCollisionServerRpc(
        ulong otherNetworkObjectId,
        float impactForce,
        Vector3 contactPoint,
        Vector3 hitNormal,
        float reporterSpeed,
        float reportedOtherSpeed)
    {
        if (otherNetworkObjectId == NetworkObjectId)
            return;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(otherNetworkObjectId, out NetworkObject otherNetObj))
            return;

        PlayerController otherPlayer = otherNetObj.GetComponent<PlayerController>();
        if (otherPlayer == null)
            return;

        var report = new CollisionReport
        {
            ImpactForce = impactForce,
            ContactPoint = contactPoint,
            HitNormal = hitNormal,
            ReporterSpeed = reporterSpeed,
            OtherSpeed = reportedOtherSpeed
        };

        CollisionReportVerdict verdict = reportChecks.Evaluate(report, playerController, otherPlayer);
        if (verdict != CollisionReportVerdict.Accepted)
        {
            Debug.LogWarning($"[ServerPhysicsCollisionHandler] Client {OwnerClientId} collision report rejected ({verdict}).");
            return;
        }

        TryResolveCollision(report, otherPlayer);
    }

    /// <summary>
    /// Applies damage and forces unless the impact is too weak or this pair of cars collided a moment ago.
    /// </summary>
    private void TryResolveCollision(CollisionReport collision, PlayerController otherPlayer)
    {
        ulong collisionKey = CollisionDeduplicator.KeyFor(NetworkObjectId, otherPlayer.NetworkObjectId);

        if (recentCollisions.IsRecent(collisionKey, Time.time, collisionCooldown))
            return;

        if (collision.ImpactForce < minImpactForce)
            return;

        recentCollisions.Register(collisionKey, Time.time, collisionCooldown);

        Vector3 direction = (otherPlayer.transform.position - transform.position).normalized;

        damage.Apply(collision, playerController, otherPlayer);
        forces.Apply(otherPlayer.NetworkObject, collision.ContactPoint, direction, collision.ImpactForce);

        lastCollisionTime = Time.time;
    }
}
