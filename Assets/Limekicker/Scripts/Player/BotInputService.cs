/// <summary>
/// Input for bot players: a stationary target with no steering, gas or brake.
/// </summary>
public class BotInputService : IInputService
{
    public float Steering => 0f;
    public bool IsGasPressed => false;
    public bool IsBrakePressed => false;

    public void SetGasPressed(bool value) { }

    public void SetBrakePressed(bool value) { }

    public void Tick() { }
}
