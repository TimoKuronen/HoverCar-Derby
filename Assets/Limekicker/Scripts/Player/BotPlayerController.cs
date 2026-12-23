using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Marks a car as a bot on every peer and gives its mover an inert input service on the server,
/// so the bot is a stationary test target.
/// </summary>
[RequireComponent(typeof(HoverCarMover))]
public class BotPlayerController : NetworkBehaviour
{
    private BotInputService botInputService;
    private HoverCarMover hoverCarMover;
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
        hoverCarMover = GetComponent<HoverCarMover>();

        if (hoverCarMover != null)
        {
            hoverCarMover.SetInputService(botInputService);
        }

        isInitialized = true;
        Debug.Log($"[BotPlayerController] Bot initialized: {gameObject.name}");
    }
}

