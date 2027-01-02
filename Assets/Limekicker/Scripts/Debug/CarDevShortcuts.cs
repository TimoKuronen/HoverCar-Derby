using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Development keys for a car: R destroys the local player's own car, and U gives a bot points on the
/// server. Has no effect in release builds.
/// </summary>
public class CarDevShortcuts : NetworkBehaviour
{
    [SerializeField] private PlayerController playerController;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private const float BotScoreDamage = 10f;

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (playerController.IsBot)
        {
            if (IsServer && Keyboard.current.uKey.wasPressedThisFrame)
                ScoreForBot();
        }
        else if (IsOwner && Keyboard.current.rKey.wasPressedThisFrame)
        {
            DestroyOwnCarServerRpc();
        }
    }

    private void ScoreForBot()
    {
        EventBus<DamageDealtEvent>.Raise(new DamageDealtEvent
        {
            AttackerId = NetworkObjectId,
            DamageAmount = BotScoreDamage
        });
    }

    /// <summary>
    /// Damage is server-only, so the owner asks the server to destroy its own car.
    /// </summary>
    [ServerRpc]
    private void DestroyOwnCarServerRpc()
    {
        CarDamageManager damageManager = playerController.DamageManager;
        damageManager.ApplyDamage(damageManager.CurrentCarHealth * 2, transform.position);
    }
#endif
}
