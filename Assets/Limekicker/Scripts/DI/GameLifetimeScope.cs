using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// Wires game-scene dependencies including scoring, spawning, and UI.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameLifetimeScope : LifetimeScope
{
    [SerializeField] private CarPrefabs carPrefabs;

    protected override void Configure(IContainerBuilder builder)
    {
        builder.Register<PlayerTracker>(Lifetime.Scoped);
        builder.Register<ParticipantRoster>(Lifetime.Scoped);
        builder.Register<IScoreManager, ScoreManager>(Lifetime.Scoped);

        var gameManager = FindFirstObjectByType<GameManager>();
        builder.RegisterComponent(gameManager)
               .AsImplementedInterfaces()
               .AsSelf();

        builder.RegisterComponentInHierarchy<DamageNumberPool>();
        builder.RegisterComponentInHierarchy<VFXImpactPool>();
        builder.Register<CarFactory>(Lifetime.Scoped).WithParameter(carPrefabs);
        builder.RegisterBuildCallback(resolver => resolver.Resolve<CarFactory>().RegisterPrefabHandlers());

        builder.Register<MatchRestarter>(Lifetime.Scoped);
        builder.Register<SpawnPointService>(Lifetime.Scoped);
        builder.Register<CarTeleporter>(Lifetime.Scoped);
        builder.Register<CarSpawner>(Lifetime.Scoped);

        // Entry points start in this order: the UI listens before the first car spawns.
        builder.RegisterEntryPoint<GameUiPresenterBootstrap>(Lifetime.Scoped);
        builder.RegisterEntryPoint<CarRespawner>(Lifetime.Scoped);
        builder.RegisterEntryPoint<PlayerSpawnManager>(Lifetime.Scoped);

        builder.RegisterComponentInHierarchy<GasButton>();
        builder.RegisterComponentInHierarchy<BrakeButton>();
        builder.RegisterComponentInHierarchy<CollectibleSpawner>();
        builder.RegisterBuildCallback(resolver => resolver.Resolve<CollectibleSpawner>());
    }
}
