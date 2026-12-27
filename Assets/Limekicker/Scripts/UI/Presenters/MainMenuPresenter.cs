/// <summary>
/// Handles host and join actions from the main menu view.
/// </summary>
public class MainMenuPresenter : BasePresenter
{
    private readonly IMainMenuView view;
    private readonly SessionFlow sessionFlow;

    public MainMenuPresenter(IMainMenuView view, SessionFlow sessionFlow)
    {
        this.view = view;
        this.sessionFlow = sessionFlow;
    }

    protected override void SubscribeToModels()
    {
        view.OnHostClicked += HandleHostClicked;
        view.OnJoinClicked += HandleJoinClicked;
        sessionFlow.BusyChanged += SyncBusyState;

        SyncBusyState();
    }

    protected override void UnsubscribeFromModels()
    {
        view.OnHostClicked -= HandleHostClicked;
        view.OnJoinClicked -= HandleJoinClicked;
        sessionFlow.BusyChanged -= SyncBusyState;
    }

    private void SyncBusyState()
    {
        view.SetBusy(!sessionFlow.IsReady || sessionFlow.IsBusy);
    }

    private async void HandleHostClicked()
    {
        if (sessionFlow.IsBusy)
            return;

        SessionNotifications.Info("Starting host...");
        await sessionFlow.HostAsync();
    }

    private async void HandleJoinClicked()
    {
        if (sessionFlow.IsBusy)
            return;

        string joinCode = view.GetJoinCode()?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(joinCode))
        {
            SessionNotifications.Warn("Enter a join code from the host.");
            return;
        }

        SessionNotifications.Info("Joining game...");
        await sessionFlow.JoinByCodeAsync(joinCode);
    }
}
