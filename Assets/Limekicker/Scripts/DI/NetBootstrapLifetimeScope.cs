using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// Injects the app entry point. As a child of the root scope it also guarantees the root exists before startup runs.
/// </summary>
[DefaultExecutionOrder(-100)]
public class NetBootstrapLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInHierarchy<ApplicationController>();
    }
}
