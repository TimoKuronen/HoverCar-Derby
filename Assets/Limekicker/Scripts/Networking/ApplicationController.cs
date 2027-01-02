using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// NetBootstrap entry: signs the player in and loads the main menu. A failed sign-in can be retried from the boot screen.
/// Scene flow is documented in docs/architecture.md.
/// </summary>
public class ApplicationController : MonoBehaviour
{
    [SerializeField] private SignInView signInView;

    private ClientGameManager clientGameManager;
    private SessionExit sessionExit;

    [Inject]
    public void Construct(ClientGameManager clientGameManager, SessionExit sessionExit)
    {
        this.clientGameManager = clientGameManager;
        this.sessionExit = sessionExit;
    }

    private void Start()
    {
        signInView.OnRetryClicked += SignIn;
        SignIn();
    }

    private void OnDestroy()
    {
        if (signInView != null)
            signInView.OnRetryClicked -= SignIn;
    }

    // The retry button is hidden during an attempt, so attempts do not overlap.
    private async void SignIn()
    {
        signInView.ShowProgress();

        bool signedIn = await clientGameManager.InitAsync();

        // Play mode can end during sign-in.
        if (this == null)
            return;

        if (!signedIn)
        {
            signInView.ShowFailure();
            return;
        }

        sessionExit.Watch(NetworkManager.Singleton);
        sessionExit.LoadMenu();
    }
}
