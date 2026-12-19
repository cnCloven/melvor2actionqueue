namespace ActiveActionQueue;

public sealed class LoopView
{
    public bool SaveLoaded { get; init; }
    public bool Offline { get; init; }
    public bool ProcessAlive { get; init; } = true;
    public bool CurrentRunning { get; init; }
    public bool ConditionMet { get; init; }
    public bool ActionStopped { get; init; }
    public bool MaterialsShort { get; init; }
}

public sealed class LoopOutcome
{
    public bool WriteCatalog { get; set; }
    public bool Start { get; set; }
    public string? ActionId { get; set; }
    public StopSpec? Stop { get; set; }
    public bool IndexChanged { get; set; }
    public bool Paused { get; set; }
    public bool Shortage { get; set; }
    public bool Replace { get; set; }
    public bool StopCurrent { get; set; }
}

public static class OwnStop
{
    public const int Window = 2;

    public static bool Ignores(int armedFrame, int frame)
        => frame <= armedFrame + Window;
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
    string? _armedKey;

    public QueueLoop(bool driving) => _driving = driving;

    public bool Driving => _driving;

    public void Halt()
    {
        _driving = false;
        _waitRunning = false;
        _armedKey = null;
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
            if (_armedKey != null)
            {
                outcome.StopCurrent = true;
                _waitRunning = false;
                _armedKey = null;
            }

            return outcome;
        }

        var current = plan.Index >= 0 && plan.Index < plan.Items.Count ? plan.Items[plan.Index] : null;
        var wanted = current == null ? null : ArmKey(current);
        var switched = _armedKey != null && _armedKey != wanted;
        if (switched)
        {
            _waitRunning = false;
            _armedKey = null;
            outcome.Replace = true;
            if (current != null)
            {
                plan.Paused = false;
                plan.PauseReason = "";
                outcome.StopCurrent = true;
            }
        }

        if (view.ActionStopped && !switched)
        {
            _waitRunning = false;
            _armedKey = null;
            if (view.ConditionMet && !plan.Paused)
            {
                plan.Index = PlanEditor.NextOpen(plan, plan.Index + 1);
                outcome.IndexChanged = true;
                if (plan.Index >= 0 && plan.Index < plan.Items.Count)
                    Arm(outcome, plan);
            }
            else if (view.MaterialsShort && !plan.Paused)
            {
                plan.Index = PlanEditor.NextOpen(plan, plan.Index + 1);
                outcome.IndexChanged = true;
                outcome.Shortage = true;
                if (plan.Index >= 0 && plan.Index < plan.Items.Count)
                    Arm(outcome, plan);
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
        outcome.ActionId = item.RunKey;
        outcome.Stop = item.Stop;
        _armedKey = ArmKey(item);
        _waitRunning = true;
    }

    public void CancelArm()
    {
        _waitRunning = false;
        _armedKey = null;
    }

    public static string ArmKey(PlanItem item)
    {
        var stop = item.Stop;
        return item.RunKey
            + "|" + stop.Kind
            + "|" + stop.ItemOrCurrencyId
            + "|" + stop.Amount
            + "|" + stop.SkillId
            + "|" + stop.Level
            + "|" + stop.Count;
    }
}

public enum StartAnswer
{
    Started,
    Missing,
    Refused,
}

public static class MaterialSkip
{
    public static bool Counts(PlanItem item)
        => string.IsNullOrEmpty(item.AreaId)
           && string.IsNullOrEmpty(item.MasterId)
           && item.Stop.Kind != StopKind.Exhaust;

    public static void NoteStop(QueuePlan plan, int before, LoopOutcome outcome)
    {
        if (outcome.Shortage && before >= 0 && before < plan.Items.Count)
            plan.Items[before].Shortage = true;
    }

    public static void Walk(QueuePlan plan, QueueLoop loop, Func<PlanItem, StartAnswer> attempt)
    {
        var steps = 0;
        while (plan.Index >= 0 && plan.Index < plan.Items.Count && steps++ <= plan.Items.Count)
        {
            var item = plan.Items[plan.Index];
            if (!string.IsNullOrEmpty(item.AreaId) || !string.IsNullOrEmpty(item.MasterId))
                return;
            switch (attempt(item))
            {
                case StartAnswer.Missing when Counts(item):
                    item.Shortage = true;
                    plan.Index++;
                    plan.Paused = false;
                    loop.CancelArm();
                    continue;
                case StartAnswer.Missing:
                case StartAnswer.Refused:
                    return;
                default:
                    item.Shortage = false;
                    return;
            }
        }
    }
}
