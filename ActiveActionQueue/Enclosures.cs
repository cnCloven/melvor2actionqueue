using System.Text.Json;

namespace ActiveActionQueue;

public sealed class EnclosureCost
{
    public string ItemId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
}

public sealed class EnclosureTier
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string SourceName { get; set; } = "";
    public int? Level { get; set; }
    public string? UpgradesTo { get; set; }
    public List<EnclosureCost> Costs { get; set; } = new();
}

public sealed class EnclosureBookFile
{
    public string Build { get; set; } = "";
    public List<EnclosureTier> Tiers { get; set; } = new();
}

public static class EnclosureBook
{
    public static EnclosureBookFile Read(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<EnclosureBookFile>(json, JsonPlan.Options) ?? new EnclosureBookFile();
    }

    public static EnclosureBookFile FromObjects(
        JsonElement objects,
        Func<string, string>? tierName = null,
        Func<string, string>? itemName = null)
    {
        var book = new EnclosureBookFile();
        if (!objects.TryGetProperty("RanchingEnclosure", out var list) || list.ValueKind != JsonValueKind.Array)
            return book;
        foreach (var entry in list.EnumerateArray())
            book.Tiers.Add(ReadTier(entry, tierName, itemName));
        return book;
    }

    public static IReadOnlyList<IReadOnlyList<EnclosureTier>> Chains(IReadOnlyList<EnclosureTier> tiers)
    {
        var byId = new Dictionary<string, EnclosureTier>(StringComparer.Ordinal);
        foreach (var tier in tiers)
            byId[tier.Id] = tier;
        var pointed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tier in tiers)
        {
            if (!string.IsNullOrEmpty(tier.UpgradesTo))
                pointed.Add(tier.UpgradesTo);
        }

        var chains = new List<List<EnclosureTier>>();
        foreach (var tier in tiers)
        {
            if (pointed.Contains(tier.Id))
                continue;
            var chain = new List<EnclosureTier>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            EnclosureTier? current = tier;
            while (current != null && seen.Add(current.Id))
            {
                chain.Add(current);
                current = current.UpgradesTo != null && byId.TryGetValue(current.UpgradesTo, out var next) ? next : null;
            }
            chains.Add(chain);
        }

        chains.Sort((left, right) =>
        {
            var leftLevel = left[0].Level;
            var rightLevel = right[0].Level;
            if (leftLevel == null && rightLevel == null)
                return string.Compare(left[0].Id, right[0].Id, StringComparison.Ordinal);
            if (leftLevel == null)
                return 1;
            if (rightLevel == null)
                return -1;
            var byLevel = leftLevel.Value.CompareTo(rightLevel.Value);
            return byLevel != 0 ? byLevel : string.Compare(left[0].Id, right[0].Id, StringComparison.Ordinal);
        });
        return chains;
    }

    static EnclosureTier ReadTier(JsonElement entry, Func<string, string>? tierName, Func<string, string>? itemName)
    {
        var english = entry.TryGetProperty("DisplayName", out var display) && display.ValueKind == JsonValueKind.String
            ? display.GetString() ?? ""
            : "";
        var shown = tierName?.Invoke(english);
        var tier = new EnclosureTier
        {
            Id = Full(entry.GetProperty("Id").GetString() ?? ""),
            Name = string.IsNullOrEmpty(shown) ? english : shown,
            SourceName = english,
            Level = LevelOf(entry),
            UpgradesTo = Next(entry),
        };
        if (entry.TryGetProperty("Costs", out var costs))
            AddCosts(tier, costs, itemName);
        return tier;
    }

    static void AddCosts(EnclosureTier tier, JsonElement costs, Func<string, string>? itemName)
    {
        AddList(tier, costs, "Items", "Item", itemName);
        AddList(tier, costs, "Currencies", "Currency", itemName);
    }

    static void AddList(EnclosureTier tier, JsonElement costs, string listName, string field, Func<string, string>? itemName)
    {
        if (!costs.TryGetProperty(listName, out var list) || list.ValueKind != JsonValueKind.Array)
            return;
        foreach (var cost in list.EnumerateArray())
        {
            var id = Full(cost.GetProperty(field).GetString() ?? "");
            var shown = itemName?.Invoke(id);
            var quantity = cost.TryGetProperty("Quantity", out var quantityValue) ? quantityValue.GetInt32() : 0;
            tier.Costs.Add(new EnclosureCost
            {
                ItemId = id,
                Name = string.IsNullOrEmpty(shown) ? id : shown,
                Quantity = quantity,
            });
        }
    }

    static int? LevelOf(JsonElement entry)
    {
        if (!entry.TryGetProperty("Requirements", out var requirements) || requirements.ValueKind != JsonValueKind.Array)
            return null;
        foreach (var requirement in requirements.EnumerateArray())
        {
            var type = requirement.TryGetProperty("Type", out var typeValue) ? typeValue.GetString() ?? "" : "";
            if (!type.EndsWith("Level", StringComparison.Ordinal))
                continue;
            if (requirement.TryGetProperty("Data", out var data)
                && data.TryGetProperty("Level", out var level)
                && level.TryGetInt32(out var number))
                return number;
        }
        return null;
    }

    static string? Next(JsonElement entry)
    {
        if (!entry.TryGetProperty("UpgradesTo", out var next) || next.ValueKind != JsonValueKind.String)
            return null;
        var raw = next.GetString();
        return string.IsNullOrEmpty(raw) ? null : Full(raw);
    }

    static string Full(string id) => id.Contains(':') ? id : "MelvorBase:" + id;
}

public static class EnclosureWood
{
    public const string NoWood = "这一级没有木头";
    public const string NotUnique = "对不上唯一的树";

    public static ExpandResult Plan(IReadOnlyList<RecipeDef> recipes, EnclosureTier tier)
    {
        var trees = new List<PlannedTask>();
        var bring = new List<BringItem>();
        foreach (var cost in tier.Costs)
        {
            if (cost.Quantity <= 0)
                continue;
            var matches = Trees(recipes, cost.ItemId);
            if (matches.Count == 0)
            {
                bring.Add(new BringItem { Name = string.IsNullOrEmpty(cost.Name) ? cost.ItemId : cost.Name, Quantity = cost.Quantity });
                continue;
            }
            if (matches.Count > 1)
                return ExpandResult.Fail(NotUnique);
            trees.Add(new PlannedTask { ActionId = matches[0].ActionId, Count = cost.Quantity });
        }
        if (trees.Count == 0)
            return ExpandResult.Fail(NoWood);
        return ExpandResult.Done(trees, bring);
    }

    static List<RecipeDef> Trees(IReadOnlyList<RecipeDef> recipes, string itemId)
    {
        var matches = new List<RecipeDef>();
        foreach (var recipe in recipes)
        {
            if (recipe.SkillId != "MelvorBase:Woodcutting" || !recipe.Fixed || recipe.Batch != 1 || recipe.ProductId != itemId)
                continue;
            matches.Add(recipe);
        }
        return matches;
    }
}

public static class EnclosureApply
{
    public static EditResult TryAdd(
        QueuePlan disk,
        IReadOnlyList<CatalogNode>? catalog,
        IReadOnlyList<RecipeDef> recipes,
        EnclosureTier tier)
    {
        if (catalog == null)
            return EditResult.Fail("游戏还没报出动作");
        var planned = EnclosureWood.Plan(recipes, tier);
        if (!planned.Ok)
            return EditResult.Fail(planned.Error ?? EnclosureWood.NoWood);
        foreach (var task in planned.Tasks)
        {
            if (!PlanEditor.ContainsLeaf(catalog, task.ActionId))
                return EditResult.Fail("只能从名单里添加");
        }
        var next = disk.Copy();
        foreach (var task in planned.Tasks)
        {
            next.Items.Add(new PlanItem
            {
                ActionId = task.ActionId,
                Stop = new StopSpec { Kind = StopKind.CraftCount, Count = task.Count },
            });
        }
        return EditResult.Done(next);
    }
}

public static class EnclosurePicker
{
    public static List<CatalogNode> Chains(IReadOnlyList<EnclosureTier> tiers)
    {
        var nodes = new List<CatalogNode>();
        foreach (var chain in EnclosureBook.Chains(tiers))
        {
            var head = chain[0];
            var node = new CatalogNode { Id = head.Id, Name = Shown(head), Level = head.Level };
            foreach (var tier in chain)
                node.Children.Add(new CatalogNode { Id = tier.Id, Name = Shown(tier), Level = tier.Level });
            nodes.Add(node);
        }
        return nodes;
    }

    public static string Explain(ExpandResult planned, IReadOnlyList<RecipeDef> recipes)
    {
        if (!planned.Ok)
            return planned.Error ?? EnclosureWood.NoWood;
        var lines = new List<string>();
        foreach (var task in planned.Tasks)
        {
            var recipe = recipes.FirstOrDefault(item => item.ActionId == task.ActionId);
            var name = recipe == null ? task.ActionId : string.IsNullOrWhiteSpace(recipe.ShownName) ? task.ActionId : recipe.ShownName;
            lines.Add(name + " " + task.Count + " 次");
        }
        foreach (var item in planned.Bring)
            lines.Add("自备 " + item.Name + " " + item.Quantity);
        return string.Join("，", lines);
    }

    static string Shown(EnclosureTier tier) => string.IsNullOrWhiteSpace(tier.Name) ? tier.SourceName : tier.Name;
}
