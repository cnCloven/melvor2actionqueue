namespace ActiveActionQueue;

public static class FarmKinds
{
    public const string Crop = "crop";
    public const string Regrow = "regrow";
    public const string Flower = "flower";
    public const string Compost = "compost";
}

public sealed record FarmStep(string Act, string ItemId, string Note)
{
    public const string Harvest = "harvest";
    public const string Compost = "compost";
    public const string Plant = "plant";
    public const string Water = "water";
    public const string Wait = "wait";
}

public sealed class FarmStock
{
    public string ItemId { get; init; } = "";
    public long Quantity { get; init; }
}

public sealed class FarmState
{
    public string Kind { get; set; } = "";
    public string? ChosenCropId { get; set; }
    public string? PlantedCropId { get; set; }
    public bool Ready { get; set; }
    public bool Empty { get; set; }
    public bool BankFull { get; set; }
    public bool HasCompost { get; set; }
    public bool Watered { get; set; }
    public int RegrowsLeft { get; set; }
    public string BestCompostId { get; set; } = "";
    public List<FarmStock> Bank { get; set; } = new();
    public List<FarmCost> Costs { get; set; } = new();
}

public static class FarmRound
{
    public static IReadOnlyList<FarmStep> Decide(FarmState state)
    {
        if (string.IsNullOrEmpty(state.ChosenCropId))
            return Array.Empty<FarmStep>();
        return state.Kind switch
        {
            FarmKinds.Flower => Flower(state),
            FarmKinds.Compost => Bin(state),
            FarmKinds.Regrow => Regrow(state),
            _ => Crop(state),
        };
    }

    static IReadOnlyList<FarmStep> Flower(FarmState state)
    {
        if (state.PlantedCropId == state.ChosenCropId && !state.Empty)
            return Array.Empty<FarmStep>();
        if (!state.Empty && !state.Ready)
            return Array.Empty<FarmStep>();
        var steps = new List<FarmStep>();
        if (state.Ready)
        {
            if (state.BankFull)
                return new[] { new FarmStep(FarmStep.Wait, "", "银行满了") };
            steps.Add(new FarmStep(FarmStep.Harvest, "", ""));
        }
        var missing = Missing(state);
        if (missing != null)
            return new[] { new FarmStep(FarmStep.Wait, missing.ItemId, "缺" + missing.Name) };
        steps.Add(new FarmStep(FarmStep.Plant, state.ChosenCropId!, ""));
        return steps;
    }

    static IReadOnlyList<FarmStep> Bin(FarmState state)
    {
        var steps = new List<FarmStep>();
        if (state.Ready)
        {
            if (state.BankFull)
                return new[] { new FarmStep(FarmStep.Wait, "", "银行满了") };
            steps.Add(new FarmStep(FarmStep.Harvest, "", ""));
        }
        if (!state.Empty && !state.Ready)
            return steps;
        var missing = Missing(state);
        if (missing != null)
        {
            steps.Add(new FarmStep(FarmStep.Wait, missing.ItemId, "缺" + missing.Name));
            return steps;
        }
        steps.Add(new FarmStep(FarmStep.Plant, state.ChosenCropId!, ""));
        return steps;
    }

    static IReadOnlyList<FarmStep> Regrow(FarmState state)
    {
        if (state.Ready && state.RegrowsLeft > 0 && state.PlantedCropId == state.ChosenCropId)
        {
            if (state.BankFull)
                return new[] { new FarmStep(FarmStep.Wait, "", "银行满了") };
            return new[] { new FarmStep(FarmStep.Harvest, "", "") };
        }
        return Crop(state);
    }

    static IReadOnlyList<FarmStep> Crop(FarmState state)
    {
        var steps = new List<FarmStep>();
        if (state.Ready)
        {
            if (state.BankFull)
                return new[] { new FarmStep(FarmStep.Wait, "", "银行满了") };
            steps.Add(new FarmStep(FarmStep.Harvest, "", ""));
        }
        if (!state.Empty && !state.Ready && state.PlantedCropId == state.ChosenCropId)
        {
            if (!state.Watered)
                steps.Add(new FarmStep(FarmStep.Water, "", ""));
            return steps;
        }
        if (!state.Empty && !state.Ready)
            return steps;
        var missing = Missing(state);
        if (missing != null)
        {
            steps.Add(new FarmStep(FarmStep.Wait, missing.ItemId, "缺" + missing.Name));
            return steps;
        }
        if (!state.HasCompost)
        {
            if (state.BestCompostId.Length > 0)
                steps.Add(new FarmStep(FarmStep.Compost, state.BestCompostId, ""));
            else
                steps.Add(new FarmStep(FarmStep.Wait, "", "没施肥"));
        }
        steps.Add(new FarmStep(FarmStep.Plant, state.ChosenCropId!, ""));
        if (!state.Watered)
            steps.Add(new FarmStep(FarmStep.Water, "", ""));
        return steps;
    }

    static FarmCost? Missing(FarmState state)
    {
        foreach (var cost in state.Costs)
        {
            var owned = state.Bank.FirstOrDefault(stock => stock.ItemId == cost.ItemId)?.Quantity ?? 0;
            if (owned < cost.Quantity)
                return cost;
        }
        return null;
    }
}
