using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-side connection approval, user tracking, and player spawn orchestration.
/// </summary>
public class NetworkServer : INetworkServer, IDisposable
{
    private NetworkManager networkManager;

    public NetworkObject PlayerPrefab { get; private set; }
    public NetworkObject BotPrefab { get; private set; }

    public event Action<UserData> OnUserJoined;
    public event Action<UserData> OnUserLeft;

    private Dictionary<ulong, string> clientIdToAuth = new Dictionary<ulong, string>();
    private Dictionary<string, UserData> authIdToUserData = new Dictionary<string, UserData>();

    public NetworkServer(NetworkManager networkManager, NetworkObject playerPrefab, NetworkObject botPrefab)
    {
        this.networkManager = networkManager;
        this.PlayerPrefab = playerPrefab;
        this.BotPrefab = botPrefab;

        networkManager.ConnectionApprovalCallback += ApprovalCheck;
        networkManager.OnServerStarted += OnNetworkReady;
        networkManager.OnClientConnectedCallback += OnClientConnected;
    }

    /// <summary>Registers host user data and raises OnUserJoined event. Called when host starts.</summary>
    public void RegisterHostUserData(UserData userData)
    {
        ulong hostClientId = NetworkManager.Singleton.LocalClientId;

        clientIdToAuth[hostClientId] = userData.userAuthId;
        authIdToUserData[userData.userAuthId] = userData;

        OnUserJoined?.Invoke(userData);
    }

    /// <summary>Approves the host's own connection, and client connections whose payload passes JoinApproval. Maps clientId to authId.</summary>
    private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        response.CreatePlayerObject = false;

        if (request.ClientNetworkId == NetworkManager.ServerClientId)
        {
            response.Approved = true;
            return;
        }

        JoinApproval.Decision decision = JoinApproval.Evaluate(request.Payload, authIdToUserData.ContainsKey);

        if (!decision.Approved)
        {
            Debug.LogWarning($"[NetworkServer] Rejected connection (Client ID: {request.ClientNetworkId}): {decision.Reason}");
            response.Approved = false;
            response.Reason = decision.Reason;
            return;
        }

        UserData userData = decision.User;
        clientIdToAuth[request.ClientNetworkId] = userData.userAuthId;
        authIdToUserData[userData.userAuthId] = userData;
        Debug.Log($"[NetworkServer] Approved connection for {userData.userName} (Client ID: {request.ClientNetworkId})");
        response.Approved = true;
    }

    /// <summary>Sets up disconnect callback when server becomes ready.</summary>
    private void OnNetworkReady()
    {
        networkManager.OnClientDisconnectCallback += OnClientDisconnect;
    }

    /// <summary>Raises OnUserJoined when client fully connects. Called after approval.</summary>
    private void OnClientConnected(ulong clientId)
    {
        if (clientIdToAuth.TryGetValue(clientId, out var authId))
        {
            if (authIdToUserData.TryGetValue(authId, out var userData))
            {
                Debug.Log($"[NetworkServer] Client connected: {clientId} ({userData.userName}) — raising OnUserJoined");
                OnUserJoined?.Invoke(userData);
            }
        }
    }

    /// <summary>Retrieves UserData for a given clientId.</summary>
    public UserData GetUserData(ulong clientId)
    {
        if (clientIdToAuth.TryGetValue(clientId, out string authId))
        {
            if (authIdToUserData.TryGetValue(authId, out UserData userData))
            {
                return userData;
            }
        }

        return null;
    }

    /// <summary>Returns list of all currently connected users.</summary>
    public IReadOnlyList<UserData> GetConnectedUsers()
    {
        var list = new List<UserData>();
        foreach (var authId in clientIdToAuth.Values)
        {
            if (authIdToUserData.TryGetValue(authId, out var user)) list.Add(user);
        }
        return list;
    }

    /// <summary>Maps userAuthId to clientId. Returns false if not found.</summary>
    public bool TryGetClientIdByAuthId(string userAuthId, out ulong clientId)
    {
        foreach (var kvp in clientIdToAuth)
        {
            if (kvp.Value == userAuthId)
            {
                clientId = kvp.Key;
                return true;
            }
        }
        clientId = 0UL;
        return false;
    }

    /// <summary>Gets clientId for a UserData object via its authId.</summary>
    public bool TryGetClientIdForUser(UserData userData, out ulong clientId)
    {
        clientId = 0UL;
        if (userData == null || string.IsNullOrEmpty(userData.userAuthId)) return false;
        return TryGetClientIdByAuthId(userData.userAuthId, out clientId);
    }

    /// <summary>Handles client disconnect: raises OnUserLeft and cleans up mappings.</summary>
    private void OnClientDisconnect(ulong clientId)
    {
        if (clientIdToAuth.TryGetValue(clientId, out string authId))
        {
            OnUserLeft?.Invoke(authIdToUserData[authId]);
            clientIdToAuth.Remove(clientId);
            authIdToUserData.Remove(authId);
        }
    }

    public void Dispose()
    {
        if (networkManager == null)
            return;

        networkManager.ConnectionApprovalCallback -= ApprovalCheck;
        networkManager.OnServerStarted -= OnNetworkReady;
        networkManager.OnClientConnectedCallback -= OnClientConnected;
        networkManager.OnClientDisconnectCallback -= OnClientDisconnect;

        if (networkManager.IsListening)
        {
            networkManager.Shutdown();
        }
    }
}
