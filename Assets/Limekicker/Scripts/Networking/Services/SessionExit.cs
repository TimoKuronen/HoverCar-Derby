using System;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine.SceneManagement;

/// <summary>
/// The one owner of ending a session and returning to the main menu, for host and client. Covers a stop this
/// instance asks for and one that happens to it, such as a lost connection or the host leaving.
/// </summary>
public class SessionExit : IDisposable
{
    private const string MenuSceneName = "MainMenu";

    private readonly HostGameManager hostGameManager;
    private readonly GameSessionService sessionService;
    private readonly ExpectedStop expectedStop = new ExpectedStop();
    private NetworkManager networkManager;

    public SessionExit(HostGameManager hostGameManager, GameSessionService sessionService)
    {
        this.hostGameManager = hostGameManager;
        this.sessionService = sessionService;
    }

    /// <summary>Starts reacting to stops of the given network manager.</summary>
    public void Watch(NetworkManager networkManager)
    {
        Unwatch();
        this.networkManager = networkManager;

        // Raised once per stop on host and client, whatever the cause, after the network is torn down.
        networkManager.OnClientStopped += HandleStopped;
    }

    /// <summary>Loads the main menu unless it is already the active scene.</summary>
    public void LoadMenu()
    {
        if (SceneManager.GetActiveScene().name != MenuSceneName)
        {
            SceneManager.LoadScene(MenuSceneName);
        }
    }

    /// <summary>Stops the network and loads the main menu at once; the task completes when the session is closed.</summary>
    public Task LeaveAsync()
    {
        Task closed = StopAsync();
        LoadMenu();
        return closed;
    }

    /// <summary>
    /// Stops the network without leaving the scene or notifying the player; the task completes when the session
    /// is closed. Netcode finishes the stop later in the frame.
    /// </summary>
    public Task StopAsync()
    {
        bool isRunning = networkManager != null && networkManager.IsListening;
        bool isHost = isRunning && networkManager.IsHost;
        expectedStop.Expect(isRunning);

        if (isRunning)
        {
            networkManager.Shutdown();
        }

        return CloseAsync(isHost);
    }

    public void Dispose()
    {
        Unwatch();
    }

    private async void HandleStopped(bool wasHost)
    {
        if (expectedStop.Consume())
            return;

        NotifyUnexpectedStop(wasHost);

        Task closed = CloseAsync(wasHost);
        LoadMenu();
        await closed;
    }

    private void NotifyUnexpectedStop(bool wasHost)
    {
        string reason = networkManager.DisconnectReason;
        string message = wasHost ? "The session stopped unexpectedly." : "Disconnected from host.";

        if (!wasHost && !string.IsNullOrEmpty(reason))
        {
            message = $"Disconnected from host: {reason}";
        }

        SessionNotifications.Warn(
            message,
            $"[SessionExit] Network stopped unexpectedly. wasHost={wasHost}, reason={reason}");
    }

    private Task CloseAsync(bool isHost)
    {
        return isHost ? hostGameManager.ShutdownAsync() : sessionService.CloseAsync();
    }

    private void Unwatch()
    {
        if (networkManager != null)
        {
            networkManager.OnClientStopped -= HandleStopped;
        }
    }
}
