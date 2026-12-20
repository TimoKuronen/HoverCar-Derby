using UnityEngine;
using UnityEngine.EventSystems;
using VContainer;

/// <summary>
/// Touch UI button that forwards brake press state to input service. Holding it brakes, then reverses.
/// </summary>
public class BrakeButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private IInputService inputService;

    [Inject]
    public void Construct(IInputService inputService)
    {
        this.inputService = inputService;
    }

    public void OnPointerDown(PointerEventData eventData) => inputService.SetBrakePressed(true);
    public void OnPointerUp(PointerEventData eventData) => inputService.SetBrakePressed(false);

    // Hiding the controls mid-press sends no pointer up.
    private void OnDisable() => inputService?.SetBrakePressed(false);
}
