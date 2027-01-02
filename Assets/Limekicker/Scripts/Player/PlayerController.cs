using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// Replicated identity of a car: name, index and score. Announces the car when it spawns, reports its owner
/// as ready and takes the car off the roster when it despawns.
/// </summary>
public class PlayerController : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private CarColorPainter carColorPainter;
    [SerializeField] private CarDamageManager damageManager;

    public CarDamageManager DamageManager => damageManager;
    public bool IsBot { get; private set; }

    public NetworkVariable<FixedString32Bytes> PlayerName = new NetworkVariable<FixedString32Bytes>(new FixedString32Bytes("Player"));
    public NetworkVariable<int> PlayerIndex = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );
    public NetworkVariable<int> Score = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private IGameManager gameManager;
    private PlayerTracker playerTracker;
    private ParticipantRoster participantRoster;

    [Inject]
    public void Construct(IGameManager gameManager, PlayerTracker playerTracker, ParticipantRoster participantRoster)
    {
        this.gameManager = gameManager;
        this.playerTracker = playerTracker;
        this.participantRoster = participantRoster;
    }

    private void Awake()
    {
        IsBot = TryGetComponent<BotPlayerController>(out _);
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer && IsBot)
        {
            PlayerName.Value = new FixedString32Bytes("Bot " + PlayerIndex.Value);
        }

        PlayerIndex.OnValueChanged += OnPlayerIndexChanged;

        if (PlayerIndex.Value > 0)
        {
            OnPlayerIndexChanged(0, PlayerIndex.Value);
        }

        if (IsOwner && !IsBot)
        {
            StartCoroutine(ReportReadyWhenInitialized());
        }

        StartCoroutine(RaisePlayerSpawnedEventNextFrame());
    }

    public override void OnNetworkDespawn()
    {
        try
        {
            PlayerIndex.OnValueChanged -= OnPlayerIndexChanged;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[PlayerController] Failed to unsubscribe from PlayerIndex (expected during shutdown): {e.Message}");
        }

        if (IsServer)
        {
            participantRoster.Unregister(NetworkObjectId);
        }

        playerTracker.RemovePlayer(NetworkObjectId);
    }

    /// <summary>
    /// Server assigns player index; replicated to clients via NetworkVariable.
    /// </summary>
    public void Initialize(int playerIndex)
    {
        if (!IsServer)
        {
            Debug.LogWarning("[PlayerController] Initialize called on client - this should only be called on server!");
            return;
        }

        PlayerIndex.Value = playerIndex;
    }

    private IEnumerator RaisePlayerSpawnedEventNextFrame()
    {
        yield return null;

        if (!IsSpawned)
            yield break;

        EventBus<PlayerSpawnedEvent>.Raise(new PlayerSpawnedEvent
        {
            UserData = null,
            NetworkObject = NetworkObject
        });
    }

    private IEnumerator ReportReadyWhenInitialized()
    {
        yield return null;

        if (!IsOwner || IsBot)
            yield break;

        gameManager.ReportPlayerReadyServerRpc(NetworkObjectId);
    }

    private void OnPlayerIndexChanged(int oldIndex, int newIndex)
    {
        if (IsServer && carColorPainter != null && newIndex >= 0)
        {
            carColorPainter.AssignColor(newIndex);
        }
    }
}
