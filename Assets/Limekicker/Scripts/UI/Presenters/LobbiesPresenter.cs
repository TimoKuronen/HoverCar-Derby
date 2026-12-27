using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;

/// <summary>
/// Drives the session browser: queries open sessions and joins the one the player picks.
/// The session query is rate limited, so the view stays busy for a cooldown after each refresh,
/// and it is also busy while any host or join is in progress.
/// </summary>
public class LobbiesPresenter : BasePresenter
{
    private const int MaxSessions = 25;
    private const int RefreshCooldownMs = 3000;

    private readonly ILobbiesView view;
    private readonly SessionFlow sessionFlow;
    private bool isRefreshing;
    private bool isDisposed;

    public LobbiesPresenter(ILobbiesView view, SessionFlow sessionFlow)
    {
        this.view = view;
        this.sessionFlow = sessionFlow;
    }

    private bool IsBusy => isRefreshing || sessionFlow.IsBusy;

    protected override void SubscribeToModels()
    {
        view.OnRefreshRequested += HandleRefreshRequested;
        view.OnJoinRequested += HandleJoinRequested;
        sessionFlow.BusyChanged += SyncBusyState;

        SyncBusyState();
    }

    protected override void UnsubscribeFromModels()
    {
        view.OnRefreshRequested -= HandleRefreshRequested;
        view.OnJoinRequested -= HandleJoinRequested;
        sessionFlow.BusyChanged -= SyncBusyState;
    }

    public override void Dispose()
    {
        isDisposed = true;
        base.Dispose();
    }

    private async void HandleRefreshRequested()
    {
        if (IsBusy)
            return;

        SetRefreshing(true);

        try
        {
            await LoadSessionsAsync();
            await Task.Delay(RefreshCooldownMs);
        }
        finally
        {
            SetRefreshing(false);
        }
    }

    private async void HandleJoinRequested(string sessionId)
    {
        if (IsBusy)
            return;

        SessionNotifications.Info("Joining game...");
        bool joined = await sessionFlow.JoinByIdAsync(sessionId);

        if (joined || isDisposed)
            return;

        SetRefreshing(true);

        try
        {
            await LoadSessionsAsync();
        }
        finally
        {
            SetRefreshing(false);
        }
    }

    private async Task LoadSessionsAsync()
    {
        try
        {
            IReadOnlyList<ISessionInfo> sessions = await sessionFlow.QueryAvailableAsync(MaxSessions);
            if (isDisposed)
                return;

            List<SessionListEntry> entries = new List<SessionListEntry>(sessions.Count);
            foreach (ISessionInfo session in sessions)
            {
                entries.Add(new SessionListEntry(
                    session.Id,
                    session.Name,
                    session.MaxPlayers - session.AvailableSlots,
                    session.MaxPlayers));
            }

            view.ShowSessions(entries);
        }
        catch (Exception e)
        {
            SessionNotifications.Error(
                "Could not load sessions.",
                $"[LobbiesPresenter] Failed to query sessions: {e.Message}");
        }
    }

    private void SetRefreshing(bool refreshing)
    {
        isRefreshing = refreshing;
        SyncBusyState();
    }

    private void SyncBusyState()
    {
        if (!isDisposed)
        {
            view.SetBusy(IsBusy);
        }
    }
}
