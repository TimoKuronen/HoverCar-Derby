using UnityEngine;
using VContainer;

/// <summary>
/// NetBootstrap entry: signs the player in and loads the main menu.
/// Scene flow is documented in docs/architecture.md.
/// </summary>
public class ApplicationController : MonoBehaviour
{
    private ClientGameManager clientGameManager;

    [Inject]
    public void Construct(ClientGameManager clientGameManager)
    {
        this.clientGameManager = clientGameManager;
    }

    private async void Start()
    {
        DontDestroyOnLoad(gameObject);

        bool authenticated = await clientGameManager.InitAsync();

        if (authenticated)
        {
            clientGameManager.GoToMenu();
        }
    }
}
