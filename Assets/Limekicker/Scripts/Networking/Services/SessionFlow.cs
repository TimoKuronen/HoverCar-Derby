using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Multiplayer;

/// <summary>
/// Session actions for the UI: host, join, browse and leave. Hosting and joining share one guard, because
/// both replace the current session.
/// </summary>
public class SessionFlow
{
    private readonly HostGameManager hostGameManager;
    private readonly ClientGameManager clientGameManager;
    private readonly ExclusiveAction connecting = new ExclusiveAction();

    public SessionFlow(HostGameManager hostGameManager, ClientGameManager clientGameManager)
    {
        this.hostGameManager = hostGameManager;
        this.clientGameManager = clientGameManager;
    }

    /// <summary>Raised when <see cref="IsBusy"/> changes. Listeners from a scene must unsubscribe with it.</summary>
    public event Action BusyChanged
    {
        add => connecting.Changed += value;
        remove => connecting.Changed -= value;
    }

    /// <summary>True once the player is signed in.</summary>
    public bool IsReady => clientGameManager.IsReady;

    /// <summary>True while hosting or joining is in progress.</summary>
    public bool IsBusy => connecting.IsBusy;

    /// <summary>The code other players join with, or null when this instance is not hosting.</summary>
    public string HostJoinCode => IsHosting ? hostGameManager.joinCode : null;

    private static bool IsHosting => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;

    /// <summary>Creates a session, starts the host and loads the play scene.</summary>
    public Task HostAsync()
    {
        return RunExclusiveAsync(async () =>
        {
            await hostGameManager.StartHostAsync();
            return true;
        });
    }

    /// <summary>Returns false when the join failed or was refused.</summary>
    public Task<bool> JoinByCodeAsync(string joinCode)
    {
        return RunExclusiveAsync(() => clientGameManager.StartClientAsync(joinCode));
    }

    /// <summary>Joins a session listed by <see cref="QueryAvailableAsync"/>. Returns false when the join failed or was refused.</summary>
    public Task<bool> JoinByIdAsync(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            SessionNotifications.Error(
                "Could not join lobby.",
                "[SessionFlow] Cannot join session: session ID is null or empty.");
            return Task.FromResult(false);
        }

        return RunExclusiveAsync(() => clientGameManager.StartClientByIdAsync(sessionId));
    }

    /// <summary>Public sessions that are not full and not locked.</summary>
    public Task<IReadOnlyList<ISessionInfo>> QueryAvailableAsync(int count)
    {
        return clientGameManager.QueryAvailableSessionsAsync(count);
    }

    /// <summary>
    /// Stops the network and loads the main menu at once; the task completes when the session is closed.
    /// The host stops its server before the client side loads the menu.
    /// </summary>
    public Task LeaveAsync()
    {
        Task hostShutdown = IsHosting ? hostGameManager.ShutdownAsync() : Task.CompletedTask;
        Task clientDisconnect = clientGameManager.DisconnectAsync();

        return Task.WhenAll(hostShutdown, clientDisconnect);
    }

    private async Task<bool> RunExclusiveAsync(Func<Task<bool>> action)
    {
        if (!connecting.TryBegin())
        {
            SessionNotifications.Warn("Already starting or joining a game.");
            return false;
        }

        try
        {
            return await action();
        }
        finally
        {
            connecting.End();
        }
    }
}
