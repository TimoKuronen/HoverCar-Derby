using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// Applies thrust and turn forces from input to the hover car rigidbody.
/// </summary>
public class HoverCarMover : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody rig;
    [SerializeField] private CarManager carManager;

    [Header("Movement")]
    [SerializeField] private float forwardAcceleration = 30f;
    [SerializeField] private float throttleRampSeconds = 1.5f;
    [Tooltip("Share of full thrust (vertical) over the share of the ramp time the gas has been held (horizontal).")]
    [SerializeField] private AnimationCurve throttleCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3f),
        new Keyframe(1f, 1f, 0f, 0f));
    [SerializeField] private float turnStrength = 10f;
    [SerializeField] private float maxSpeed = 40f;
    [SerializeField] private float maxAngularVelocity = 60f;

    /// <summary>
    /// Speed the mover clamps to; the server uses it as the basis for its owner movement check.
    /// </summary>
    public float SpeedCap =>
        carManager != null && carManager.CarData != null
            ? carManager.CarData.GetMaxSpeedMultiplier() * maxSpeed
            : maxSpeed;

    private IInputService inputService;
    private EventBinding<GameStateChangeEvent> gameStateChangeEvent;

    private float throttleHeld;
    private float currentThrust;
    private float currentTurn;
    private bool isReady;
    private bool isBot;

    public override void OnNetworkSpawn()
    {
        isBot = GetComponent<BotPlayerController>() != null;

        if (!IsOwner && !isBot)
        {
            enabled = false;
            return;
        }

        gameStateChangeEvent = new EventBinding<GameStateChangeEvent>(HandleGameStateChange);
        EventBus<GameStateChangeEvent>.Register(gameStateChangeEvent);
        SyncGameplayReady();

        if (!isBot && IsOwner && inputService == null)
            TryConstructFromContainer();
    }

    public override void OnNetworkDespawn()
    {
        EventBus<GameStateChangeEvent>.Unregister(gameStateChangeEvent);
        base.OnNetworkDespawn();
    }

    private void Start()
    {
        SyncGameplayReady();

        if (!isBot && IsOwner && inputService == null)
            TryConstructFromContainer();
    }

    public void Construct(IInputService inputService)
    {
        this.inputService = inputService;
    }

    private void TryConstructFromContainer()
    {
        var bootstrapScope = FindFirstObjectByType<BootstrapLifetimeScope>();
        if (bootstrapScope != null)
        {
            try
            {
                var container = bootstrapScope.Container;
                Construct(container.Resolve<IInputService>());
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[HoverCarMover] Failed to resolve IInputService from container: {ex.Message}");
            }
        }
    }

    private void HandleGameStateChange(GameStateChangeEvent @event)
    {
        isReady = @event.NewState is PlayState;
    }

    private void SyncGameplayReady()
    {
        GameManager gameManager = FindFirstObjectByType<GameManager>();
        isReady = gameManager != null && gameManager.CurrentGameState is PlayState;
    }

    private void FixedUpdate()
    {
        if ((!IsOwner && !isBot) || !isReady || inputService == null)
        {
            throttleHeld = 0f;
            return;
        }

        if (rig == null || carManager == null || carManager.CarData == null)
            return;

        rig.maxAngularVelocity = maxAngularVelocity;
        ApplyMovement();
    }

    private void ApplyMovement()
    {
        if (carManager.DamageManager != null && carManager.DamageManager.IsDestroyed)
        {
            throttleHeld = 0f;
            return;
        }

        // Thrust builds up while the gas is held and drops the moment it is released.
        throttleHeld = inputService.IsGasPressed
            ? Mathf.MoveTowards(throttleHeld, 1f, Time.fixedDeltaTime / Mathf.Max(throttleRampSeconds, Time.fixedDeltaTime))
            : 0f;
        currentThrust = inputService.IsGasPressed ? throttleCurve.Evaluate(throttleHeld) * forwardAcceleration : 0f;
        if (currentThrust != 0)
            rig.AddForce(carManager.CarData.GetAccelerationMultiplier() * currentThrust * transform.forward, ForceMode.Acceleration);

        currentTurn = inputService.Steering * turnStrength;
        if (Mathf.Abs(currentTurn) > 0.01f)
            rig.AddTorque(Vector3.up * currentTurn, ForceMode.Acceleration);

        if (rig.linearVelocity.magnitude > SpeedCap)
            rig.linearVelocity = SpeedCap * rig.linearVelocity.normalized;
    }
}
