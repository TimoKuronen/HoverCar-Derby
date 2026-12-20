using VContainer.Unity;

/// <summary>
/// Contract for steering, gas and brake input consumed by hover car movement.
/// </summary>
public interface IInputService : ITickable
{
    float Steering { get; }
    bool IsGasPressed { get; }
    bool IsBrakePressed { get; }
    void SetGasPressed(bool value);
    void SetBrakePressed(bool value);
}
