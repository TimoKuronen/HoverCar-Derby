using System.Text;

/// <summary>
/// Formats and pushes match duration updates to the view.
/// </summary>
public class MatchDurationPresenter : BasePresenter
{
    private readonly IMatchDurationDisplayView view;
    private readonly MatchTimer matchTimer;
    private readonly StringBuilder stringBuilder = new StringBuilder(8);

    public MatchDurationPresenter(IMatchDurationDisplayView view, MatchTimer matchTimer)
    {
        this.view = view;
        this.matchTimer = matchTimer;
    }

    protected override void SubscribeToModels()
    {
        matchTimer.RemainingSecondsChanged += OnRemainingSecondsChanged;
        OnRemainingSecondsChanged(matchTimer.RemainingSeconds);
    }

    protected override void UnsubscribeFromModels()
    {
        matchTimer.RemainingSecondsChanged -= OnRemainingSecondsChanged;
    }

    private void OnRemainingSecondsChanged(int seconds)
    {
        int minutes = seconds / 60;
        int secs = seconds % 60;
        stringBuilder.Clear();
        stringBuilder.AppendFormat("{0:00}:{1:00}", minutes, secs);
        view.SetTime(stringBuilder.ToString());
    }
}
