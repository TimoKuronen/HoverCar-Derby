using System;
using UnityEngine;

/// <summary>
/// Deals the damage of one collision to both cars on the server. The amounts are decided by
/// <see cref="CollisionDamageCalculator"/>; this holds their tuning.
/// </summary>
[Serializable]
public class CollisionDamageApplier
{
    [SerializeField] private float damageMultiplier = 1f;
    [SerializeField] private float minDamageThreshold = 5f;

    [Header("Velocity Thresholds")]
    [SerializeField] private float idleSpeedThreshold = 2f;
    [SerializeField] private float decentSpeedThreshold = 8f;

    public void Apply(CollisionReport collision, PlayerController reporter, PlayerController other)
    {
        CollisionDamage damage = CollisionDamageCalculator.Calculate(
            new CollisionInput
            {
                ThisForward = reporter.transform.forward,
                ThisRight = reporter.transform.right,
                OtherForward = other.transform.forward,
                OtherRight = other.transform.right,
                HitNormal = collision.HitNormal,
                ThisSpeed = collision.ReporterSpeed,
                OtherSpeed = collision.OtherSpeed,
                ImpactForce = collision.ImpactForce
            },
            new DamageSettings
            {
                DamageMultiplier = damageMultiplier,
                MinDamageThreshold = minDamageThreshold,
                IdleSpeedThreshold = idleSpeedThreshold,
                DecentSpeedThreshold = decentSpeedThreshold
            });

        if (damage.ToThis > 0f)
            Damage(reporter, other, damage.ToThis, collision.ContactPoint);

        if (damage.ToOther > 0f)
            Damage(other, reporter, damage.ToOther, collision.ContactPoint);
    }

    private static void Damage(PlayerController victim, PlayerController attacker, float amount, Vector3 contactPoint)
    {
        if (victim.DamageManager == null)
            return;

        victim.DamageManager.ApplyDamage(amount, contactPoint, attacker.NetworkObjectId);
        Debug.Log($"[CollisionDamageApplier] Applied {amount} damage to {victim.PlayerName.Value} from collision with {attacker.PlayerName.Value}.");
    }
}
