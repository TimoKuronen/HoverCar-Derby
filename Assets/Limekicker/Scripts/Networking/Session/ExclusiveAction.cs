using System;

/// <summary>
/// Lets one long-running action run at a time. Not thread safe; meant for the main thread.
/// </summary>
public class ExclusiveAction
{
    /// <summary>Raised when <see cref="IsBusy"/> changes.</summary>
    public event Action Changed;

    public bool IsBusy { get; private set; }

    /// <summary>Claims the action. Returns false when another one is still running.</summary>
    public bool TryBegin()
    {
        if (IsBusy)
            return false;

        SetBusy(true);
        return true;
    }

    public void End()
    {
        if (IsBusy)
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        IsBusy = busy;
        Changed?.Invoke();
    }
}
