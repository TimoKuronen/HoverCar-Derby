using System;

internal interface IEventBinding<T>
{
    public Action<T> OnEvent { get; set; }
    public Action OnEventNoArgs { get; set; }
}

/// <summary>
/// Wraps callbacks for registering with the typed event bus.
/// </summary>
public class EventBinding<T> : IEventBinding<T> where T : IEvent
{
    Action<T> OnEvent = delegate (T _) { };
    Action OnEventNoArgs = delegate { };

    Action<T> IEventBinding<T>.OnEvent
    {
        get => OnEvent;
        set => OnEvent = value;
    }

    Action IEventBinding<T>.OnEventNoArgs
    {
        get => OnEventNoArgs;
        set => OnEventNoArgs = value;
    }

    public EventBinding(Action<T> onEvent) => this.OnEvent = onEvent;
    public EventBinding(Action onEventNoArgs) => this.OnEventNoArgs = onEventNoArgs;
}