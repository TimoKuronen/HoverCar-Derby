using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// VContainer bootstrap that wires main menu presenters at startup.
/// </summary>
public class MenuUiPresenterBootstrap : IStartable, IDisposable
{
    private readonly SessionFlow sessionFlow;
    private readonly List<BasePresenter> presenters = new();

    [Inject]
    public MenuUiPresenterBootstrap(SessionFlow sessionFlow)
    {
        this.sessionFlow = sessionFlow;
    }

    public void Start()
    {
        InitializePresenter(FindView<MainMenuView>(), view => new MainMenuPresenter(view, sessionFlow));
        InitializePresenter(FindView<LobbiesView>(), view => new LobbiesPresenter(view, sessionFlow));
    }

    public void Dispose()
    {
        foreach (BasePresenter presenter in presenters)
            presenter.Dispose();

        presenters.Clear();
    }

    private void InitializePresenter<TView>(TView view, Func<TView, BasePresenter> factory)
        where TView : class
    {
        if (view == null)
        {
            Debug.LogError($"[MenuUiPresenterBootstrap] Missing view for {typeof(TView).Name}.");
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
