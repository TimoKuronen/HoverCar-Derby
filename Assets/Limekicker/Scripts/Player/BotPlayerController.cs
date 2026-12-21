using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Bot player controller for stationary test targets.
/// Handles bot initialization and gives the car mover an inert input service.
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
            // Bots are server-controlled, disable on clients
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
            hoverCarMover.Construct(botInputService);
            // Enable the mover even though bot isn't an "owner" in the traditional sense
            // We'll override the owner check by ensuring the component stays enabled
            hoverCarMover.enabled = true;
        }

        isInitialized = true;
        Debug.Log($"[BotPlayerController] Bot initialized: {gameObject.name}");
    }
}

