using TMPro;
using UnityEngine;
using VContainer;

/// <summary>
/// Displays remaining match time during gameplay.
/// </summary>
public class MatchDurationDisplayView : MonoBehaviour, IMatchDurationDisplayView
{
    [SerializeField] private TextMeshProUGUI matchDurationText;

    private MatchDurationPresenter presenter;
    private MatchTimer matchTimer;

    [Inject]
    public void Construct(IGameManager gameManager)
    {
        matchTimer = gameManager.MatchTimer;
    }

    private void Start()
    {
        presenter = new MatchDurationPresenter(this, matchTimer);
        presenter.Initialize();
    }

    public void SetTime(string timeString)
    {
        matchDurationText.text = timeString;
    }

    public void Show()
    {
        matchDurationText.gameObject.SetActive(true);
    }

    public void Hide()
    {
        matchDurationText.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        presenter?.Dispose();
    }
}
