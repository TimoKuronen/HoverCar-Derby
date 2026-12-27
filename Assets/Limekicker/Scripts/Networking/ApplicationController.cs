using UnityEngine;
using VContainer;

/// <summary>
/// NetBootstrap entry: hands the session managers to their singletons, authenticates, and loads the main menu.
/// Scene flow is documented in docs/architecture.md.
/// </summary>
public class ApplicationController : MonoBehaviour
{
    [SerializeField] private ClientSingleton clientPrefab;
    [SerializeField] private HostSingleton hostPrefab;

    private HostGameManager hostGameManager;
    private ClientGameManager clientGameManager;

    [Inject]
    public void Construct(HostGameManager hostGameManager, ClientGameManager clientGameManager)
    {
        this.hostGameManager = hostGameManager;
        this.clientGameManager = clientGameManager;
    }

    private async void Start()
    {
        DontDestroyOnLoad(gameObject);

        Instantiate(hostPrefab).Initialize(hostGameManager);
        Instantiate(clientPrefab).Initialize(clientGameManager);

        bool authenticated = await clientGameManager.InitAsync();

        if (authenticated)
        {
            clientGameManager.GoToMenu();
        }
    }
}
