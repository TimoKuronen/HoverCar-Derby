using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// Follow camera for the local player's hover car during countdown and play. Drives the transform of
/// the race virtual camera it sits on. The camera trails a damped copy of the car's heading, so the car's
/// pitch, roll and quick steering corrections do not shake the view, and it never rolls.
/// </summary>
public class SimpleHoverChaseCam : MonoBehaviour
{
    private const float MinSpeedForLead = 2f;
    private const float LeadPerSpeed = 0.1f;

    [Header("Settings")]
    [SerializeField] private float distance = 8;
    [SerializeField] private float height = 3;
    [SerializeField] private float rotationSpeed = 5;
    [SerializeField] private float headingSmoothTime = 0.25f;
    [SerializeField] private float positionSmoothTime = 0.12f;
    [SerializeField] private float minTiltAngle = 5;
    [SerializeField] private float maxTiltAngle = 15;
    [SerializeField] private float maxSpeedForTilt = 45;

    private Vector3 velocity;
    private float heading;
    private float headingVelocity;
    private IGameManager gameManager;
    private Transform target;
    private Rigidbody targetRigidbody;
    private EventBinding<GameStateChangeEvent> gameStateChangeEvent;
    private EventBinding<PlayerSpawnedEvent> playerSpawnedEvent;
    private EventBinding<PlayerTeleportedEvent> playerTeleportedEvent;

    [Inject]
    public void Construct(IGameManager gameManager)
    {
        this.gameManager = gameManager;
    }

    private void Start()
    {
        gameStateChangeEvent = new EventBinding<GameStateChangeEvent>(HandleGameStateChange);
        EventBus<GameStateChangeEvent>.Register(gameStateChangeEvent);

        playerSpawnedEvent = new EventBinding<PlayerSpawnedEvent>(HandlePlayerSpawned);
        EventBus<PlayerSpawnedEvent>.Register(playerSpawnedEvent);

        playerTeleportedEvent = new EventBinding<PlayerTeleportedEvent>(HandlePlayerTeleported);
        EventBus<PlayerTeleportedEvent>.Register(playerTeleportedEvent);

        TryAssignLocalPlayerTarget();
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        MoveCamera();
    }

    private void OnDestroy()
    {
        EventBus<GameStateChangeEvent>.Unregister(gameStateChangeEvent);
        EventBus<PlayerSpawnedEvent>.Unregister(playerSpawnedEvent);
        EventBus<PlayerTeleportedEvent>.Unregister(playerTeleportedEvent);
    }

    /// <summary>
    /// Snaps the camera to the target immediately; used after teleports.
    /// </summary>
    public void ForceUpdatePosition()
    {
        if (target == null)
            return;

        float speed = GetTargetSpeed();
        heading = GetTargetHeading();
        headingVelocity = 0f;
        velocity = Vector3.zero;

        transform.position = GetDesiredPosition(speed);
        transform.rotation = Quaternion.Euler(GetDesiredTilt(speed), GetYawToTarget(), 0f);
    }

    private void HandleGameStateChange(GameStateChangeEvent @event)
    {
        if (@event.NewState is PlayState)
            TryAssignLocalPlayerTarget();
    }

    private void HandlePlayerSpawned(PlayerSpawnedEvent @event)
    {
        if (@event.NetworkObject == null || !@event.NetworkObject.IsOwner)
            return;

        if (@event.NetworkObject.TryGetComponent(out PlayerController playerController) && playerController.IsBot)
            return;

        AssignTarget(@event.NetworkObject.transform);
    }

    private void HandlePlayerTeleported(PlayerTeleportedEvent @event)
    {
        if (@event.NetworkObject != null && target != null && @event.NetworkObject.transform == target)
            ForceUpdatePosition();
    }

    private void TryAssignLocalPlayerTarget()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsConnectedClient)
            return;

        NetworkObject localPlayer = NetworkManager.Singleton.SpawnManager?.GetLocalPlayerObject();
        if (localPlayer == null || !localPlayer.IsOwner)
            return;

        AssignTarget(localPlayer.transform);
    }

    private void AssignTarget(Transform newTarget)
    {
        target = newTarget;
        targetRigidbody = newTarget.GetComponent<Rigidbody>();

        // A player joining mid-round has no state change to hand it the view.
        if (gameManager.CurrentMatchPhase == RaceContext.MatchPhase.Playing)
            gameManager.Context.ActivateRaceCamera();

        ForceUpdatePosition();
    }

    private void MoveCamera()
    {
        float speed = GetTargetSpeed();
        heading = Mathf.SmoothDampAngle(heading, GetTargetHeading(), ref headingVelocity, headingSmoothTime);
        transform.position = Vector3.SmoothDamp(transform.position, GetDesiredPosition(speed), ref velocity, positionSmoothTime);

        // Tilt and yaw are blended as separate angles, which keeps roll at zero.
        float blend = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
        Vector3 angles = transform.eulerAngles;
        float tilt = Mathf.LerpAngle(angles.x, GetDesiredTilt(speed), blend);
        float yaw = Mathf.LerpAngle(angles.y, GetYawToTarget(), blend);
        transform.rotation = Quaternion.Euler(tilt, yaw, 0f);
    }

    private float GetTargetSpeed()
    {
        return targetRigidbody != null ? targetRigidbody.linearVelocity.magnitude : 0f;
    }

    private float GetTargetHeading()
    {
        Vector3 forward = Vector3.ProjectOnPlane(target.forward, Vector3.up);

        // A car pointing straight up or down has no heading; the camera holds the last one.
        return forward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(forward).eulerAngles.y : heading;
    }

    private Vector3 GetDesiredPosition(float speed)
    {
        Vector3 forward = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
        Vector3 position = target.position - forward * distance + Vector3.up * height;

        if (speed > MinSpeedForLead)
            position += forward * (speed * LeadPerSpeed);

        return position;
    }

    private float GetDesiredTilt(float speed)
    {
        return Mathf.Lerp(minTiltAngle, maxTiltAngle, Mathf.Clamp01(speed / maxSpeedForTilt));
    }

    private float GetYawToTarget()
    {
        Vector3 lookDir = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up);
        return lookDir.sqrMagnitude > Mathf.Epsilon
            ? Quaternion.LookRotation(lookDir).eulerAngles.y
            : transform.eulerAngles.y;
    }
}
