using System;
using System.Collections.Generic;
using Unity.Netcode;

/// <summary>
/// Server-side contract for connected users and car prefab access.
/// </summary>
public interface INetworkServer
{
    event Action<UserData> OnUserJoined;
    event Action<UserData> OnUserLeft;

    NetworkObject PlayerPrefab { get; }
    NetworkObject BotPrefab { get; }
    bool TryGetClientIdForUser(UserData userData, out ulong clientId);

    IReadOnlyList<UserData> GetConnectedUsers();
}