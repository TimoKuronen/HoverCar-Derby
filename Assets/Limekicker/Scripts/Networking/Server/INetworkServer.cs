using System;
using System.Collections.Generic;

/// <summary>
/// Server-side contract for connected users.
/// </summary>
public interface INetworkServer
{
    event Action<UserData> OnUserJoined;
    event Action<UserData> OnUserLeft;

    bool TryGetClientIdForUser(UserData userData, out ulong clientId);

    IReadOnlyList<UserData> GetConnectedUsers();
}