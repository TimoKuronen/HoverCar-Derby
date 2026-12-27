using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;

/// <summary>
/// Client authentication, session join, and scene transition orchestration.
/// </summary>
public class ClientGameManager : IDisposable
{
    private const string MenuSceneName = "MainMenu";
    private const string PlaySceneName = "PlayScene";
    private const int RelayConnectTimeoutMs = 15000;

    private NetworkClient networkClient;
    private readonly GameSessionService sessionService;
    private readonly LocalPlayerProfile playerProfile;

    /// <summary>True once Unity Services are initialized and the player is signed in.</summary>
    public bool IsReady { get; private set; }

    [Inject]
    public ClientGameManager(GameSessionService sessionService, LocalPlayerProfile playerProfile)
    {
        this.sessionService = sessionService;
        this.playerProfile = playerProfile;
    }

    /// <summary>
    /// Initializes Unity Services and signs the player in. Returns false when either fails; a failed call leaves
    /// nothing behind, so it can be repeated.
    /// </summary>
    public async Task<bool> InitAsync()
    {
        try
        {
            await UnityServices.InitializeAsync();
        }
        catch (Exception e)
        {
            Debug.LogError($"[ClientGameManager] Unity Services failed to initialize: {e.Message}");
            return false;
        }

        AuthenticatorState authenticatorState = await AuthenticatorHandler.DoAuthentication();
        if (authenticatorState != AuthenticatorState.Authenticated)
            return false;

        networkClient = new NetworkClient(NetworkManager.Singleton);
        IsReady = true;
        return true;
    }

    /// <summary>Loads MainMenu scene.</summary>
    public void GoToMenu()
    {
        SceneManager.LoadScene(MenuSceneName);
    }

    /// <summary>Joins the session with the given code. Returns false when the join failed.</summary>
    public Task<bool> StartClientAsync(string sessionCode)
    {
        return JoinAsync(() => sessionService.JoinByCodeAsync(sessionCode), "Could not join. Check the join code.");
    }

    /// <summary>Joins a session found by <see cref="QueryAvailableSessionsAsync"/>. Returns false when the join failed.</summary>
    public Task<bool> StartClientByIdAsync(string sessionId)
    {
        return JoinAsync(() => sessionService.JoinByIdAsync(sessionId), "Could not join this lobby.");
    }

    public Task<IReadOnlyList<ISessionInfo>> QueryAvailableSessionsAsync(int count)
    {
        return sessionService.QueryAvailableAsync(count);
    }

    private async Task<bool> JoinAsync(Func<Task<ISession>> join, string failureMessage)
    {
        NetworkManager nm = await PrepareClientAsync();
        if (nm == null)
            return false;

        try
        {
            SessionNotifications.Info($"Connecting as {playerProfile.Name}...");
            await join();
            return true;
        }
        catch (Exception e)
        {
            SessionNotifications.Error(
                failureMessage,
                $"[ClientGameManager] Failed to join session: {e.Message}");

            if (nm.IsListening)
            {
                nm.Shutdown();
            }

            await sessionService.CloseAsync();
            return false;
        }
    }

    /// <summary>Resets the network, wires connection callbacks and sets the UserData payload. Returns null when not ready to connect.</summary>
    private async Task<NetworkManager> PrepareClientAsync()
    {
        NetworkManager nm = NetworkManager.Singleton;
        if (nm == null)
        {
            SessionNotifications.Error(
                "Network manager is missing.",
                "[ClientGameManager] NetworkManager.Singleton is null.");
            return null;
        }

        if (!IsReady)
        {
            SessionNotifications.Error(
                "Not signed in.",
                "[ClientGameManager] Cannot connect before the player is signed in.");
            return null;
        }

        await EnsureNetworkShutdownAsync(nm);

        UnityTransport transport = ConnectionService.GetTransport();
        transport.ConnectTimeoutMS = RelayConnectTimeoutMs;

        if (nm.SceneManager != null)
        {
            nm.SceneManager.OnSceneEvent -= HandleSceneEvent;
            nm.SceneManager.OnSceneEvent += HandleSceneEvent;
        }

        nm.OnClientConnectedCallback -= HandleClientConnected;
        nm.OnClientConnectedCallback += HandleClientConnected;
        nm.OnClientDisconnectCallback -= HandleClientDisconnect;
        nm.OnClientDisconnectCallback += HandleClientDisconnect;

        string payload = JsonUtility.ToJson(playerProfile.CreateUserData());
        nm.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(payload);

        return nm;
    }

    private static async Task EnsureNetworkShutdownAsync(NetworkManager nm)
    {
        if (!nm.IsListening)
            return;

        Debug.LogWarning("[ClientGameManager] NetworkManager is already listening; shutting down before reconnect.");
        nm.Shutdown();

        float timeoutAt = Time.realtimeSinceStartup + 3f;
        while (nm.IsListening && Time.realtimeSinceStartup < timeoutAt)
        {
            await Task.Yield();
        }

        if (nm.IsListening)
        {
            SessionNotifications.Error(
                "Could not reset network connection.",
                "[ClientGameManager] NetworkManager is still listening after Shutdown.");
        }
    }

    private void HandleClientConnected(ulong clientId)
    {
        if (clientId != NetworkManager.Singleton.LocalClientId)
            return;

        SessionNotifications.Info("Connected to host. Loading game...");

        if (!NetworkManager.Singleton.NetworkConfig.EnableSceneManagement)
        {
            Debug.LogWarning("[ClientGameManager] Scene management is off; loading PlayScene locally as fallback.");
            if (SceneManager.GetActiveScene().name != PlaySceneName)
            {
                SceneManager.LoadScene(PlaySceneName);
            }
        }
    }

    private async void HandleClientDisconnect(ulong clientId)
    {
        if (clientId != 0 && clientId != NetworkManager.Singleton.LocalClientId)
            return;

        string reason = NetworkManager.Singleton.DisconnectReason;
        SessionNotifications.Warn(
            string.IsNullOrEmpty(reason) ? "Disconnected from host." : $"Disconnected from host: {reason}",
            $"[ClientGameManager] Disconnected from host. clientId={clientId}, localClientId={NetworkManager.Singleton.LocalClientId}, reason={reason}");

        await sessionService.CloseAsync();
    }

    private void HandleSceneEvent(SceneEvent sceneEvent)
    {
        if (sceneEvent.SceneEventType == SceneEventType.LoadComplete && sceneEvent.ClientId == NetworkManager.Singleton.LocalClientId)
            SessionNotifications.Info("Game loaded.");
    }

    /// <summary>Disconnects and returns to the menu at once, then completes when the session is left.</summary>
    public async Task DisconnectAsync()
    {
        networkClient.Disconnect();
        await sessionService.CloseAsync();
    }

    public void Dispose()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnect;
        }

        networkClient?.Dispose();
    }
}
