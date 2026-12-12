using System.Collections;
using System.Reflection;

namespace ActiveActionQueue;

public static class FarmWatch
{
    static readonly (string Id, int Percent)[] CompostRank =
    {
        ("MelvorBase:UltraCompost", 60),
        ("MelvorBase:Coalmpost", 50),
        ("MelvorBase:SuperCompost", 45),
        ("MelvorBase:Compost", 40),
    };

    public static void WriteCatalog(object game, string path)
    {
        var passive = Passive(game);
        if (passive == null)
            return;
        var file = new FarmCatalogFile();
        foreach (var (_, category) in Entries(Prop(passive, "ActiveCategories")))
        {
            if (category == null)
                continue;
            var data = Prop(category, "Data");
            var kind = KindOf(data);
            if (kind == null)
                continue;
            var crops = CropsOf(category);
            foreach (var (_, plot) in Entries(Prop(passive, "ActivePlots")))
            {
                if (plot == null || Prop(plot, "IsPurchased") is not true)
                    continue;
                var owned = Prop(plot, "Plot");
                if (!SameCategory(owned, data))
                    continue;
                file.Plots.Add(new FarmPlot
                {
                    Id = Id(owned),
                    Name = NameOf(owned),
                    Category = Id(data),
                    Kind = kind,
                    Crops = crops,
                });
            }
        }

        FarmFiles.WriteCatalog(path, file);
    }

    public static bool IsPlot(string? actionId, string catalogPath)
    {
        if (string.IsNullOrEmpty(actionId))
            return false;
        var wanted = ActionAddress.Split(actionId);
        if (wanted.SkillId.Length > 0 && wanted.SkillId != "MelvorBase:Farming")
            return false;
        var catalog = FarmFiles.ReadCatalog(catalogPath);
        if (catalog == null)
            return false;
        return catalog.Plots.Any(plot => plot.Crops.Any(crop => crop.Id == wanted.EntityId));
    }

    public static void Tend(object game, FarmChoicesFile choices, Action<string> log)
    {
        var passive = Passive(game);
        if (passive == null)
            return;
        var bank = Bank(game);
        foreach (var choice in choices.Plots)
        {
            var plot = Plot(passive, choice.PlotId);
            if (plot == null || Prop(plot, "IsPurchased") is not true)
                continue;
            var state = StateOf(plot, choice.CropId, bank);
            foreach (var step in FarmRound.Decide(state))
            {
                if (step.Act == FarmStep.Wait)
                {
                    log(choice.PlotId + " " + step.Note);
                    continue;
                }
                if (!Act(plot, passive, step, log))
                    break;
            }
        }
    }

    static bool Act(object plot, object passive, FarmStep step, Action<string> log)
    {
        switch (step.Act)
        {
            case FarmStep.Harvest:
                Call(plot, "Harvest");
                return true;
            case FarmStep.Plant:
                var recipe = Recipe(passive, step.ItemId);
                if (recipe == null)
                {
                    log("找不到配方 " + step.ItemId);
                    return false;
                }
                Call(plot, "SelectRecipe", recipe);
                Call(plot, "Plant");
                return true;
            case FarmStep.Compost:
                var item = CompostItem(passive, step.ItemId);
                if (item == null)
                {
                    log("找不到肥料 " + step.ItemId);
                    return false;
                }
                Call(plot, "SelectCompost", item);
                Call(plot, "Compost");
                return true;
            case FarmStep.Water:
                var water = plot.GetType().GetMethod("Water", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
                if (water == null)
                {
                    log("没有不消耗的浇水，这块停下");
                    return false;
                }
                water.Invoke(plot, null);
                return true;
            default:
                return true;
        }
    }

    static FarmState StateOf(object plot, string cropId, object? bank)
    {
        var planted = Prop(plot, "PlantedRecipe");
        var plantedData = DataOf(planted);
        var current = Prop(plot, "CurrentCompost");
        var state = new FarmState
        {
            Kind = KindOf(Prop(Prop(plot, "Plot"), "Category"), plantedData) ?? FarmKinds.Crop,
            ChosenCropId = cropId,
            PlantedCropId = planted == null ? null : Id(plantedData),
            Ready = Prop(plot, "CanHarvest") is true,
            Empty = planted == null,
            HasCompost = current != null,
            Watered = Prop(plot, "IsWatered") is true,
            BankFull = Prop(plot, "CanHarvest") is true && Prop(plot, "ReadyToHarvestProduct") == null,
            RegrowsLeft = Prop(Prop(plot, "State"), "RegrowsRemaining") is int left ? left : 0,
            Bank = Stock(bank),
            Costs = CostsOf(Recipe(Prop(plot, "Component"), cropId)),
        };
        state.BestCompostId = CompostRank.FirstOrDefault(rank => state.Bank.Any(stock => stock.ItemId == rank.Id && stock.Quantity > 0)).Id ?? "";
        return state;
    }

    static List<FarmStock> Stock(object? bank)
    {
        var stock = new List<FarmStock>();
        if (bank == null)
            return stock;
        foreach (var (item, tab) in Entries(Prop(bank, "ItemTabLookup")))
        {
            if (item == null || tab == null)
                continue;
            var quantity = QuantityIn(tab, item);
            if (quantity > 0)
                stock.Add(new FarmStock { ItemId = Id(item), Quantity = quantity });
        }
        return stock;
    }

    static int QuantityIn(object tab, object item)
    {
        foreach (var (key, cache) in Entries(Prop(tab, "ItemLookup")))
        {
            if (key != item || cache == null)
                continue;
            if (Prop(cache, "Quantity") is int quantity)
                return quantity;
        }
        return 0;
    }

    static List<FarmCost> CostsOf(object? recipe)
    {
        var costs = new List<FarmCost>();
        var ingredients = Prop(recipe, "Ingredients");
        foreach (var quantity in List(Prop(ingredients, "Items")))
        {
            var item = Prop(quantity, "Item");
            costs.Add(new FarmCost
            {
                ItemId = Id(item),
                Name = NameOf(item),
                Quantity = Prop(quantity, "Quantity") is int count ? count : 0,
            });
        }
        return costs;
    }

    static string? KindOf(object? category, object? planted = null)
    {
        if (category == null)
            return null;
        var id = Id(category);
        if (id.EndsWith(":Flowers", StringComparison.Ordinal))
            return FarmKinds.Flower;
        if (id.EndsWith(":CompostBins", StringComparison.Ordinal))
            return FarmKinds.Compost;
        if (id.EndsWith(":Distillery", StringComparison.Ordinal))
            return null;
        if (Prop(planted, "Regrows") is int regrows && regrows > 0)
            return FarmKinds.Regrow;
        return FarmKinds.Crop;
    }

    static List<FarmCrop> CropsOf(object category)
    {
        var crops = new List<FarmCrop>();
        foreach (var recipe in List(Prop(category, "Recipes")))
        {
            if (recipe == null)
                continue;
            crops.Add(new FarmCrop { Id = Id(recipe), Name = NameOf(recipe), Costs = CostsOf(recipe) });
        }
        return crops;
    }

    static object? Plot(object passive, string plotId)
    {
        foreach (var (key, plot) in Entries(Prop(passive, "ActivePlots")))
        {
            if (Id(key) == plotId)
                return plot;
        }
        return null;
    }

    static object? Recipe(object? passive, string recipeId)
    {
        if (passive == null)
            return null;
        foreach (var (_, category) in Entries(Prop(passive, "ActiveCategories")))
        {
            foreach (var recipe in List(Prop(category, "Recipes")))
            {
                if (Id(recipe) == recipeId)
                    return recipe;
            }
        }
        return null;
    }

    static object? CompostItem(object passive, string itemId)
    {
        foreach (var item in List(Prop(passive, "CompostItems")))
        {
            if (Id(item) == itemId)
                return item;
        }
        return null;
    }

    static object? DataOf(object? value)
    {
        var current = value;
        for (var depth = 0; current != null && depth < 4; depth++)
        {
            if (Id(current).Length > 0)
                return current;
            var next = Prop(current, "Data") ?? Prop(current, "Recipe");
            if (next == null || next == current)
                break;
            current = next;
        }
        return value;
    }

    static bool SameCategory(object? plot, object? category)
        => Id(Prop(plot, "Category")) == Id(category);

    static object? Passive(object game)
    {
        foreach (var entity in List(Prop(Prop(game, "Entities"), "GetAllObjects") == null ? null : null))
            ;
        return Component(game, "FarmingPassiveComponent");
    }

    static object? Bank(object game) => Component(game, "BankInventoryComponent");

    static object? Component(object game, string name)
    {
        var entities = Prop(game, "Entities");
        var all = entities?.GetType().GetMethod("GetAllObjects")?.Invoke(entities, null) as IEnumerable;
        if (all == null)
            return null;
        foreach (var entity in all)
        {
            if (entity == null || Prop(entity, "Components") is not IDictionary components)
                continue;
            foreach (var value in components.Values)
            {
                if (value != null && value.GetType().Name == name)
                    return value;
            }
        }
        return null;
    }

    static void Call(object target, string name, params object[] args)
    {
        var method = target.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.Instance);
        method?.Invoke(target, args.Length == 0 ? null : args);
    }

    static IEnumerable<(object? Key, object? Value)> Entries(object? map)
    {
        if (map is not IEnumerable list)
            yield break;
        foreach (var entry in list)
        {
            if (entry == null)
                continue;
            yield return (Prop(entry, "Key"), Prop(entry, "Value"));
        }
    }

    static IEnumerable<object?> List(object? value)
    {
        if (value is not IEnumerable list || value is string)
            yield break;
        foreach (var item in list)
            yield return item;
    }

    static object? Prop(object? target, string name)
        => target?.GetType().GetProperty(name)?.GetValue(target);

    static string Id(object? value)
        => Prop(value, "Id") as string ?? "";

    static string NameOf(object? value)
    {
        var display = Prop(value, "DisplayName");
        var text = Prop(display, "Text") as string;
        if (!string.IsNullOrEmpty(text))
            return text;
        return display?.ToString() ?? Id(value);
    }
}
