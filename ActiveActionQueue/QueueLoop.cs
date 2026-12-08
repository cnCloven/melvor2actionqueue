namespace ActiveActionQueue;

public sealed class LoopView
{
    public bool SaveLoaded { get; init; }
    public bool Offline { get; init; }
    public bool ProcessAlive { get; init; } = true;
    public bool CurrentRunning { get; init; }
    public bool ConditionMet { get; init; }
    public bool ActionStopped { get; init; }
}

public sealed class LoopOutcome
{
    public bool WriteCatalog { get; set; }
    public bool Start { get; set; }
    public string? ActionId { get; set; }
    public StopSpec? Stop { get; set; }
    public bool IndexChanged { get; set; }
    public bool Paused { get; set; }
    public bool Replace { get; set; }
    public bool StopCurrent { get; set; }
}

public static class CurrentStop
{
    public static void Apply(LoopOutcome outcome, Action ignoreOwnStop, Action disarm, Action forceStop)
    {
        if (!outcome.StopCurrent)
            return;
        ignoreOwnStop();
        disarm();
        forceStop();
    }
}

public sealed class QueueLoop
{
    bool _driving;
    bool _catalogWritten;
    bool _waitRunning;
    string? _armedId;

    public QueueLoop(bool driving) => _driving = driving;

    public bool Driving => _driving;

    public void Halt()
    {
        _driving = false;
        _waitRunning = false;
        _armedId = null;
    }

    public void ResetCatalog() => _catalogWritten = false;

    public LoopOutcome Tick(LoopView view, QueuePlan plan)
    {
        var outcome = new LoopOutcome();
        if (!view.SaveLoaded)
            return outcome;

        if (!_catalogWritten && !view.Offline)
        {
            outcome.WriteCatalog = true;
            _catalogWritten = true;
        }

        if (!_driving || !view.ProcessAlive || view.Offline)
            return outcome;

        if (!plan.Started)
        {
            if (_armedId != null)
            {
                outcome.StopCurrent = true;
                _waitRunning = false;
                _armedId = null;
            }

            return outcome;
        }

        var wanted = plan.Index >= 0 && plan.Index < plan.Items.Count ? plan.Items[plan.Index].ActionId : null;
        var switched = _armedId != null && _armedId != wanted;
        if (switched)
        {
            _waitRunning = false;
            _armedId = null;
            outcome.Replace = true;
        }

        if (view.ActionStopped && !switched)
        {
            _waitRunning = false;
            _armedId = null;
            if (view.ConditionMet && !plan.Paused)
            {
                plan.Index++;
                outcome.IndexChanged = true;
                if (plan.Index >= 0 && plan.Index < plan.Items.Count)
                {
                    Arm(outcome, plan);
                }
            }
            else
            {
                plan.Paused = true;
                outcome.Paused = true;
            }

            return outcome;
        }

        if (!plan.Paused && !_waitRunning && plan.Index >= 0 && plan.Index < plan.Items.Count)
            Arm(outcome, plan);

        return outcome;
    }

    void Arm(LoopOutcome outcome, QueuePlan plan)
    {
        var item = plan.Items[plan.Index];
        outcome.Start = true;
        outcome.ActionId = item.ActionId;
        outcome.Stop = item.Stop;
        _armedId = item.ActionId;
        _waitRunning = true;
    }

    public void CancelArm()
    {
        _waitRunning = false;
        _armedId = null;
    }
}
