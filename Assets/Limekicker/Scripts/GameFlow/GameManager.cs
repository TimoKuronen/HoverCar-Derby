using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// Holds the replicated match phase and timing, and turns phase changes into local game states on every
/// peer. The server's phase schedule is in <see cref="MatchFlow"/>.
/// </summary>
public class GameManager : NetworkBehaviour, IGameManager
{
    [Header("References")]
    [SerializeField] private RaceContext context;

    private IGameState currentState;
    private IScoreManager scoreManager;
    private PlayerTracker playerTracker;
    private ParticipantRoster participantRoster;
    private HostGameManager hostGameManager;
    private MatchPauseController pauseController;

    private PlayerSpawnManager playerSpawnManager;
    private MatchFlow matchFlow;
    private MatchDevTools matchDevTools;
    private Coroutine matchFlowCoroutine;

    private readonly NetworkVariable<RaceContext.MatchPhase> matchPhase = new NetworkVariable<RaceContext.MatchPhase>(
        RaceContext.MatchPhase.WaitingForPlayers,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<double> phaseStartServerTime = new NetworkVariable<double>(
        0d,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<double> roundEndServerTime = new NetworkVariable<double>(
        0d,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private RaceContext.MatchPhase lastAppliedPhase = RaceContext.MatchPhase.WaitingForPlayers;

    public MatchTimer MatchTimer { get; private set; }
    public IGameState CurrentGameState => currentState;
    public bool CanPause => pauseController != null && pauseController.CanPause;
    public RaceContext Context => context;
    public RaceContext.MatchPhase CurrentMatchPhase => matchPhase.Value;
    public double PhaseStartServerTime => phaseStartServerTime.Value;

    [Inject]
    public void Construct(
        IScoreManager scoreManager,
        PlayerTracker playerTracker,
        ParticipantRoster participantRoster,
        CarFactory carFactory,
        HostGameManager hostGameManager)
    {
        this.scoreManager = scoreManager;
        this.playerTracker = playerTracker;
        this.participantRoster = participantRoster;
        this.hostGameManager = hostGameManager;

        playerSpawnManager = new PlayerSpawnManager(carFactory, participantRoster, playerTracker, hostGameManager);
        pauseController = new MatchPauseController(() => currentState, ChangeState);
        MatchTimer = new MatchTimer(
            context,
            matchPhase,
            phaseStartServerTime,
            roundEndServerTime);
    }

    void Start()
    {
        StartCoroutine(playerSpawnManager.Initialize());
    }

    public override void OnNetworkSpawn()
    {
        matchPhase.OnValueChanged += HandleMatchPhaseChanged;

        if (IsServer && matchFlow == null)
            StartMatchFlow();

        ApplyMatchPhase(matchPhase.Value);
    }

    public override void OnNetworkDespawn()
    {
        matchPhase.OnValueChanged -= HandleMatchPhaseChanged;

        if (matchFlowCoroutine != null)
        {
            StopCoroutine(matchFlowCoroutine);
            matchFlowCoroutine = null;
        }
    }

    private void Update()
    {
        currentState?.Update();
        MatchTimer?.Tick();

        if (!IsServer || matchFlow == null)
            return;

        matchDevTools.ExtendRoundAcrossEditorPause();
        matchFlow.EndRoundAtDeadline();
        matchDevTools.HandleShortcuts();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void ReportPlayerReadyServerRpc(ulong participantNetworkObjectId, RpcParams rpcParams = default)
    {
        if (NetworkManager.SpawnManager == null ||
            !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(participantNetworkObjectId, out NetworkObject netObj))
        {
            return;
        }

        if (netObj.OwnerClientId != rpcParams.Receive.SenderClientId)
            return;

        participantRoster.MarkReady(participantNetworkObjectId);
    }

    private void StartMatchFlow()
    {
        matchFlow = new MatchFlow(
            NetworkManager,
            context,
            participantRoster,
            hostGameManager,
            matchPhase,
            phaseStartServerTime,
            roundEndServerTime);
        matchDevTools = new MatchDevTools(NetworkManager, matchFlow);

        matchFlowCoroutine = StartCoroutine(DevMenuOptions.IsSkipCountdownEnabled()
            ? matchFlow.SkipToRoundStart()
            : matchFlow.RunToRoundStart());
    }

    private void HandleMatchPhaseChanged(RaceContext.MatchPhase previous, RaceContext.MatchPhase current)
    {
        ApplyMatchPhase(current);
    }

    private void ApplyMatchPhase(RaceContext.MatchPhase phase)
    {
        if (phase == lastAppliedPhase && currentState != null)
            return;

        lastAppliedPhase = phase;

        IGameState newState = phase switch
        {
            RaceContext.MatchPhase.WaitingForPlayers => new IdleState(this),
            RaceContext.MatchPhase.Cinematic => new CinematicState(this),
            RaceContext.MatchPhase.Countdown => new CountdownState(this),
            RaceContext.MatchPhase.Playing => new PlayState(this),
            RaceContext.MatchPhase.Completed => new RaceCompletionState(this),
            _ => new IdleState(this)
        };

        ChangeState(newState);
    }

    public void ChangeState(IGameState newState)
    {
        currentState?.Exit();
        currentState = newState;
        currentState.Enter();

        EventBus<GameStateChangeEvent>.Raise(new GameStateChangeEvent { NewState = currentState });
    }

    public NetworkObject GetLeadingPlayer()
    {
        var ranked = scoreManager.GetRankedPlayersByScore();
        if (ranked.Count == 0)
            return null;

        return playerTracker.GetPlayerByNetworkObjectId(ranked[0].NetworkObjectId);
    }

    public void ReturnToPreviousState()
    {
        pauseController?.TryResumeFromPause();
    }

    public void TogglePause()
    {
        pauseController?.TogglePause();
    }

    public override void OnDestroy()
    {
        currentState?.Exit();

        playerSpawnManager?.Dispose();

        if (matchFlowCoroutine != null)
            StopCoroutine(matchFlowCoroutine);

        base.OnDestroy();
    }
}
