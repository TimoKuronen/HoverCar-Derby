using Unity.Netcode;
using UnityEngine;

/// <summary>
/// NetBootstrap entry: creates the host and client singletons, authenticates, and loads the main menu.
/// Scene flow is documented in docs/architecture.md.
/// </summary>
public class ApplicationController : MonoBehaviour
{
    public const string PlayerNameKey = "PlayerName";

    [SerializeField] private ClientSingleton clientPrefab;
    [SerializeField] private HostSingleton hostPrefab;
    [SerializeField] private NetworkObject playerPrefab;
    [SerializeField] private NetworkObject botPrefab;

    private async void Start()
    {
        DontDestroyOnLoad(gameObject);

        if (string.IsNullOrEmpty(PlayerPrefs.GetString(PlayerNameKey, string.Empty)))
        {
            PlayerPrefs.SetString(PlayerNameKey, "Player");
            Debug.LogWarning("[ApplicationController] Player name not set, using default 'Player'.");
        }

        HostSingleton hostSingleton = Instantiate(hostPrefab);
        hostSingleton.CreateHost(playerPrefab, botPrefab);

        ClientSingleton clientSingleton = Instantiate(clientPrefab);
        bool authenticated = await clientSingleton.CreateClient();

        if (authenticated)
        {
            clientSingleton.GameManager.GoToMenu();
        }
    }
}
