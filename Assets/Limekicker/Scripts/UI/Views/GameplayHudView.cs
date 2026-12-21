using UnityEngine;

/// <summary>
/// Gameplay HUD root that toggles HUD and driving control visibility.
/// </summary>
public class GameplayHudView : MonoBehaviour, IGameplayHudView
{
    [SerializeField] private GameObject timePanelRoot;
    [SerializeField] private GameObject pauseMenuButton;
    [SerializeField] private GameObject steeringWheelRoot;
    [SerializeField] private GameObject gasButtonRoot;
    [SerializeField] private GameObject brakeButtonRoot;

    public void SetGameplayHudVisible(bool visible)
    {
        if (timePanelRoot != null)
            timePanelRoot.SetActive(visible);

        if (pauseMenuButton != null)
            pauseMenuButton.SetActive(visible);
    }

    public void SetDrivingControlsVisible(bool visible)
    {
        if (steeringWheelRoot != null)
            steeringWheelRoot.SetActive(visible);

        if (gasButtonRoot != null)
            gasButtonRoot.SetActive(visible);

        if (brakeButtonRoot != null)
            brakeButtonRoot.SetActive(visible);
    }
}
