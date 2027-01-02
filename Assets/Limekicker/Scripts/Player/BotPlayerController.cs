using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Marks a car as a bot on every peer and gives its mover an inert input service on the server,
/// so the bot is a stationary test target.
/// </summary>
public class BotPlayerController : NetworkBehaviour
{
    [SerializeField] private HoverCarMover hoverCarMover;

    private BotInputService botInputService;
    private bool isInitialized = false;

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
        {
            enabled = false;
            return;
        }

        InitializeBot();
    }

    private void InitializeBot()
    {
        if (isInitialized)
            return;

        botInputService = new BotInputService();
        hoverCarMover.SetInputService(botInputService);

        isInitialized = true;
        Debug.Log($"[BotPlayerController] Bot initialized: {gameObject.name}");
    }
}

