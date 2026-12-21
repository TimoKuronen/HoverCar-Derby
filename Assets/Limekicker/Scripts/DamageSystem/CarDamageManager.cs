using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-authoritative car health, damage application, and destruction events.
/// </summary>
public class CarDamageManager : NetworkBehaviour
{
    private NetworkVariable<float> currentCarHealth = new NetworkVariable<float>(
        100f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly float maxCarHealth = 100f;
    private DamageNumberSync damageNumberSync;
    private CarManager carManager;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        damageNumberSync = GetComponent<DamageNumberSync>();
        carManager = GetComponentInParent<CarManager>();

        if (IsServer && currentCarHealth.Value == 0)
        {
            currentCarHealth.Value = maxCarHealth;
        }

        currentCarHealth.OnValueChanged += OnHealthChanged;
    }

    public override void OnNetworkDespawn()
    {
        currentCarHealth.OnValueChanged -= OnHealthChanged;
        base.OnNetworkDespawn();
    }

    public PlayerController PlayerController { get; private set; }
    public float CarHealthPercentage => currentCarHealth.Value / maxCarHealth * 100f;
    public float CurrentCarHealth => currentCarHealth.Value;
    public bool IsDestroyed => currentCarHealth.Value <= 0f;

    public event Action OnCarDestroyed;
    public event Action OnCarRestored;
    public event Action<Vector3> OnCarDamaged;

    public void Initialize(PlayerController playerController)
    {
        PlayerController = playerController;
    }

    /// <summary>
    /// Applies damage to this car. Must be called on server. Updates health, triggers VFX,
    /// displays damage numbers, and raises damage events for scoring. The car's endurance reduces the
    /// incoming damage first, so numbers and score reflect what was actually taken.
    /// </summary>
    public void ApplyDamage(float damage, Vector3 damagePosition, ulong? attackerClientId = null)
    {
        if (!IsServer)
        {
            Debug.LogWarning("[CarDamageManager] ApplyDamage called on client - damage is server-only");
            return;
        }

        if (carManager != null && carManager.CarData != null)
            damage *= carManager.CarData.GetDamageTakenMultiplier();

        ulong attackerId = attackerClientId ?? ulong.MaxValue;
        ulong victimId = ulong.MaxValue;

        if (PlayerController != null && NetworkObject != null)
        {
            victimId = PlayerController.IsBot ? NetworkObject.NetworkObjectId : PlayerController.OwnerClientId;
        }

        float newHealth = Mathf.Max(0f, currentCarHealth.Value - damage);
        currentCarHealth.Value = newHealth;

        OnCarDamaged.Invoke(damagePosition);
        Debug.Log($"[CarDamageManager] Car took {damage} damage");

        if (damageNumberSync != null)
        {
            damageNumberSync.ShowDamageNumberRpc(damagePosition, damage, attackerId, victimId);
        }
        else if (DamageNumberPool.Instance != null)
        {
            DamageNumberPool.Instance.ShowDamageNumber(damagePosition, damage, attackerId, victimId);
        }

        if (attackerId != ulong.MaxValue && damage > 0)
        {
            EventBus<DamageDealtEvent>.Raise(new DamageDealtEvent
            {
                AttackerClientId = attackerId,
                DamageAmount = damage
            });
        }
    }

    public void Repair(float amount)
    {
        if (!IsServer)
        {
            Debug.LogWarning("[CarDamageManager] Repair called on client - repair is server-only");
            return;
        }

        currentCarHealth.Value = Mathf.Min(currentCarHealth.Value + amount, maxCarHealth);
    }

    private void OnHealthChanged(float oldValue, float newValue)
    {
        if (oldValue > 0 && newValue <= 0)
        {
            OnCarDestroyed?.Invoke();
        }
        else if (oldValue <= 0 && newValue > 0)
        {
            OnCarRestored?.Invoke();
        }
    }
}
