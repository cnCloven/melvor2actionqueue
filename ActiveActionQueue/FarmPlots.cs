namespace ActiveActionQueue;

public sealed class FarmCrop
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<FarmCost> Costs { get; set; } = new();
}

public sealed class FarmCost
{
    public string ItemId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
}

public sealed class FarmPlot
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Kind { get; set; } = "";
    public List<FarmCrop> Crops { get; set; } = new();
}

public sealed class FarmCatalogFile
{
    public List<FarmPlot> Plots { get; set; } = new();
}

public sealed class FarmChoice
{
    public string PlotId { get; set; } = "";
    public string CropId { get; set; } = "";
}

public sealed class FarmChoicesFile
{
    public List<FarmChoice> Plots { get; set; } = new();
}

public static class FarmFiles
{
    public static FarmCatalogFile? ReadCatalog(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            return JsonPlan.Read<FarmCatalogFile>(path);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    public static void WriteCatalog(string path, FarmCatalogFile catalog)
        => JsonPlan.WriteAtomic(path, System.Text.Json.JsonSerializer.Serialize(catalog, JsonPlan.Options));

    public static FarmChoicesFile ReadChoices(string path)
    {
        if (!File.Exists(path))
            return new FarmChoicesFile();
        try
        {
            return JsonPlan.Read<FarmChoicesFile>(path) ?? new FarmChoicesFile();
        }
        catch (System.Text.Json.JsonException)
        {
            return new FarmChoicesFile();
        }
    }

    public static void WriteChoices(string path, FarmChoicesFile choices)
        => JsonPlan.WriteAtomic(path, System.Text.Json.JsonSerializer.Serialize(choices, JsonPlan.Options));

    public static FarmChoicesFile Choose(FarmCatalogFile? catalog, FarmChoicesFile current, string plotId, string? cropId)
    {
        var known = catalog?.Plots.FirstOrDefault(plot => plot.Id == plotId);
        var next = new FarmChoicesFile
        {
            Plots = current.Plots
                .Where(choice => choice.PlotId != plotId)
                .Select(choice => new FarmChoice { PlotId = choice.PlotId, CropId = choice.CropId })
                .ToList(),
        };
        if (known == null || string.IsNullOrEmpty(cropId))
            return next;
        if (known.Crops.All(crop => crop.Id != cropId))
            return next;
        next.Plots.Add(new FarmChoice { PlotId = plotId, CropId = cropId });
        return next;
    }
}
