using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// NetworkBehaviour component that syncs damage events from server to clients
/// for displaying damage numbers. Attach this to player prefabs.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class DamageNumberSync : NetworkBehaviour
{
    private DamageNumberPool damageNumberPool;

    [Inject]
    public void Construct(DamageNumberPool damageNumberPool)
    {
        this.damageNumberPool = damageNumberPool;
    }

    /// <summary>
    /// Called by server to display a damage number on all relevant clients.
    /// </summary>
    /// <param name="worldPosition">World position where damage occurred</param>
    /// <param name="damageAmount">Amount of damage dealt</param>
    /// <param name="attackerId">Network object id of the attacking car (ulong.MaxValue for non-player sources)</param>
    /// <param name="victimId">Network object id of the damaged car (ulong.MaxValue for non-player sources)</param>
    public void ShowDamageNumberRpc(Vector3 worldPosition, float damageAmount, ulong attackerId, ulong victimId)
    {
        if (!IsServer)
            return;

        ShowDamageNumberClientRpc(worldPosition, damageAmount, attackerId, victimId);
    }

    [ClientRpc]
    private void ShowDamageNumberClientRpc(Vector3 worldPosition, float damageAmount, ulong attackerId, ulong victimId)
    {
        damageNumberPool.ShowDamageNumber(worldPosition, damageAmount, attackerId, victimId);
    }
}
