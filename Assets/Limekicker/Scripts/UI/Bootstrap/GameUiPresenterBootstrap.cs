using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// VContainer bootstrap that wires in-game UI presenters at startup.
/// </summary>
public class GameUiPresenterBootstrap : IStartable, IDisposable
{
    private readonly IGameManager gameManager;
    private readonly IScoreManager scoreManager;
    private readonly PlayerTracker playerTracker;
    private readonly SessionFlow sessionFlow;
    private readonly MatchRestarter matchRestarter;
    private readonly List<BasePresenter> presenters = new();

    [Inject]
    public GameUiPresenterBootstrap(
        IGameManager gameManager,
        IScoreManager scoreManager,
        PlayerTracker playerTracker,
        SessionFlow sessionFlow,
        MatchRestarter matchRestarter)
    {
        this.gameManager = gameManager;
        this.scoreManager = scoreManager;
        this.playerTracker = playerTracker;
        this.sessionFlow = sessionFlow;
        this.matchRestarter = matchRestarter;
    }

    public void Start()
    {
        InitializePresenter(FindView<PauseMenuView>(), view =>
            new PauseMenuPresenter(view, gameManager, sessionFlow));

        InitializePresenter(FindView<RoundResultsView>(), view =>
            new RoundResultsPresenter(view, gameManager, scoreManager, sessionFlow, matchRestarter));

        InitializePresenter(FindView<ScoreDisplayView>(), view =>
            new ScoreDisplayPresenter(view, playerTracker));

        InitializePresenter(FindView<GameplayHudView>(), view =>
            new GameplayHudPresenter(view, gameManager));

        AnnounceJoinCode();
    }

    public void Dispose()
    {
        foreach (BasePresenter presenter in presenters)
            presenter.Dispose();

        presenters.Clear();
    }

    private void AnnounceJoinCode()
    {
        string joinCode = sessionFlow.HostJoinCode;

        if (!string.IsNullOrEmpty(joinCode))
        {
            SessionNotifications.Info($"Join code: {joinCode}");
        }
    }

    private void InitializePresenter<TView>(TView view, Func<TView, BasePresenter> factory)
        where TView : class
    {
        if (view == null)
        {
            Debug.LogError($"[GameUiPresenterBootstrap] Missing view for {typeof(TView).Name}.");
            return;
        }

        BasePresenter presenter = factory(view);
        presenter.Initialize();
        presenters.Add(presenter);
    }

    private static TView FindView<TView>() where TView : Component
    {
        return UnityEngine.Object.FindFirstObjectByType<TView>(FindObjectsInactive.Include);
    }
}
