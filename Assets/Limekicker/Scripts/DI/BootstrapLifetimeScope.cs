using VContainer;
using VContainer.Unity;

/// <summary>
/// Registers cross-scene singleton services such as audio, input and the network session.
/// </summary>
public class BootstrapLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.Register<IAudioService, AudioService>(Lifetime.Singleton);
        builder.Register<IInputService, TouchInputService>(Lifetime.Singleton).As<ITickable>();

        builder.Register<LocalPlayerProfile>(Lifetime.Singleton);
        builder.Register<GameSessionService>(Lifetime.Singleton);
        builder.Register<HostGameManager>(Lifetime.Singleton);
        builder.Register<SessionExit>(Lifetime.Singleton);
        builder.Register<ClientGameManager>(Lifetime.Singleton);
        builder.Register<SessionFlow>(Lifetime.Singleton);
    }

    private new void Awake()
    {
        DontDestroyOnLoad(this.gameObject);
        base.Awake();
    }
}
