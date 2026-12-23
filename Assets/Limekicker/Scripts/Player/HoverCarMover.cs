using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// Applies thrust, brake, reverse and turn forces from input to the hover car rigidbody.
/// </summary>
public class HoverCarMover : NetworkBehaviour
{
    private const float ReverseEngageSpeed = 0.5f;

    [Header("References")]
    [SerializeField] private Rigidbody rig;
    [SerializeField] private CarManager carManager;

    /// <summary>
    /// Speed the mover clamps to; the server uses it as the basis for its owner movement check.
    /// </summary>
    public float SpeedCap =>
        carManager != null && carManager.CarData != null
            ? carManager.CarData.GetMaxSpeedMultiplier() * carManager.CarData.TopSpeed
            : float.PositiveInfinity;

    private IInputService inputService;
    private IGameManager gameManager;
    private EventBinding<GameStateChangeEvent> gameStateChangeEvent;

    private float throttleHeld;
    private float reverseWaited;
    private float currentThrust;
    private float currentTurn;
    private bool isReady;

    [Inject]
    public void Construct(IInputService inputService, IGameManager gameManager)
    {
        this.inputService = inputService;
        this.gameManager = gameManager;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            enabled = false;
            return;
        }

        gameStateChangeEvent = new EventBinding<GameStateChangeEvent>(HandleGameStateChange);
        EventBus<GameStateChangeEvent>.Register(gameStateChangeEvent);
        isReady = gameManager.CurrentGameState is PlayState;
    }

    public override void OnNetworkDespawn()
    {
        EventBus<GameStateChangeEvent>.Unregister(gameStateChangeEvent);
        base.OnNetworkDespawn();
    }

    /// <summary>
    /// Replaces the local player's input, for cars that are driven by something else.
    /// </summary>
    public void SetInputService(IInputService inputService)
    {
        this.inputService = inputService;
    }

    private void HandleGameStateChange(GameStateChangeEvent @event)
    {
        isReady = @event.NewState is PlayState;
    }

    private void FixedUpdate()
    {
        if (!IsOwner || !isReady)
        {
            throttleHeld = 0f;
            return;
        }

        if (rig == null || carManager == null || carManager.CarData == null)
            return;

        rig.maxAngularVelocity = carManager.CarData.MaxAngularVelocity;
        ApplyMovement();
    }

    private void ApplyMovement()
    {
        if (carManager.DamageManager != null && carManager.DamageManager.IsDestroyed)
        {
            throttleHeld = 0f;
            return;
        }

        CarData car = carManager.CarData;
        if (inputService.IsBrakePressed)
        {
            ApplyBrakeOrReverse(car);
        }
        else
        {
            reverseWaited = 0f;
            ApplyThrottle(car);
        }

        currentTurn = inputService.Steering * car.TurnStrength;
        if (Mathf.Abs(currentTurn) > 0.01f)
            rig.AddTorque(Vector3.up * currentTurn, ForceMode.Acceleration);

        if (rig.linearVelocity.magnitude > SpeedCap)
            rig.linearVelocity = SpeedCap * rig.linearVelocity.normalized;
    }

    // Brake wins over gas: it slows a car that is rolling forward, then backs it up after a pause at a standstill.
    private void ApplyBrakeOrReverse(CarData car)
    {
        throttleHeld = 0f;
        currentThrust = 0f;

        float forwardSpeed = Vector3.Dot(rig.linearVelocity, transform.forward);
        if (forwardSpeed > ReverseEngageSpeed)
        {
            reverseWaited = 0f;
            rig.AddForce(-transform.forward * car.BrakeDeceleration, ForceMode.Acceleration);
            return;
        }

        if (reverseWaited < car.ReverseDelaySeconds)
        {
            reverseWaited += Time.fixedDeltaTime;
            return;
        }

        if (forwardSpeed > -car.MaxReverseSpeed)
            rig.AddForce(car.GetAccelerationMultiplier() * car.ReverseAcceleration * -transform.forward, ForceMode.Acceleration);
    }

    private void ApplyThrottle(CarData car)
    {
        // Thrust builds up while the gas is held and drops the moment it is released.
        throttleHeld = inputService.IsGasPressed
            ? Mathf.MoveTowards(throttleHeld, 1f, Time.fixedDeltaTime / Mathf.Max(car.ThrottleRampSeconds, Time.fixedDeltaTime))
            : 0f;
        currentThrust = inputService.IsGasPressed ? car.ThrottleCurve.Evaluate(throttleHeld) * car.ForwardAcceleration : 0f;
        if (currentThrust != 0)
            rig.AddForce(car.GetAccelerationMultiplier() * currentThrust * transform.forward, ForceMode.Acceleration);
    }
}
