using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Network prefabs of the cars a match can spawn.
/// </summary>
[Serializable]
public class CarPrefabs
{
    [field: SerializeField] public NetworkObject Player { get; private set; }
    [field: SerializeField] public NetworkObject Bot { get; private set; }
}
