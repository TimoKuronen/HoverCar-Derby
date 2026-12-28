/// <summary>
/// Maps countdown model values to countdown display states.
/// </summary>
public class CountdownPresenter : BasePresenter
{
    private readonly ICountdownDisplayView view;
    private readonly MatchTimer matchTimer;

    public CountdownPresenter(ICountdownDisplayView view, MatchTimer matchTimer)
    {
        this.view = view;
        this.matchTimer = matchTimer;
    }

    protected override void SubscribeToModels()
    {
        matchTimer.CountdownChanged += OnCountdownChanged;
        OnCountdownChanged(matchTimer.Countdown);
    }

    protected override void UnsubscribeFromModels()
    {
        matchTimer.CountdownChanged -= OnCountdownChanged;
    }

    private void OnCountdownChanged(int value)
    {
        if (value < 0 || value > 3)
        {
            view.Hide();
            return;
        }

        if (value == 0)
        {
            view.ShowGo();
        }
        else
        {
            view.ShowCountdown(value);
        }
    }
}
