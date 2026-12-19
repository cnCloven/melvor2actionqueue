namespace ActiveActionQueue;

public sealed class RecipeCost
{
    public string ItemId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
}

public sealed class RecipeDef
{
    public string Id { get; set; } = "";
    public string ActionId { get; set; } = "";
    public string SkillId { get; set; } = "";
    public string SkillName { get; set; } = "";
    public string Name { get; set; } = "";
    public string SourceName { get; set; } = "";
    public bool Fixed { get; set; }
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public int Batch { get; set; }
    public List<RecipeCost> Inputs { get; set; } = new();
    public List<RecipeCost> Currencies { get; set; } = new();
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Plot { get; set; }

    public string ShownName => string.IsNullOrWhiteSpace(Name) ? SourceName : Name;

    public string ShownSkill => string.IsNullOrWhiteSpace(SkillName) ? SkillId : SkillName;
}

public sealed class RecipeBookFile
{
    public string Build { get; set; } = "";
    public List<RecipeDef> Recipes { get; set; } = new();
}

public sealed class PlannedTask
{
    public string ActionId { get; init; } = "";
    public int Count { get; init; }
    public StopKind Kind { get; init; } = StopKind.CraftCount;
    public string? ItemId { get; init; }
    public long Amount { get; init; }
}

public sealed class BringItem
{
    public string Name { get; init; } = "";
    public long Quantity { get; init; }
}

public sealed class ExpandResult
{
    public bool Ok { get; init; }
    public string? Error { get; init; }
    public List<PlannedTask> Tasks { get; init; } = new();
    public List<BringItem> Bring { get; init; } = new();

    public static ExpandResult Fail(string error) => new() { Error = error };

    public static ExpandResult Done(List<PlannedTask> tasks, List<BringItem> bring)
        => new() { Ok = true, Tasks = tasks, Bring = bring };
}

public static class RecipeBook
{
    public static RecipeBookFile Read(string path)
    {
        var json = File.ReadAllText(path);
        return System.Text.Json.JsonSerializer.Deserialize<RecipeBookFile>(json, JsonPlan.Options)
            ?? new RecipeBookFile();
    }
}

public static class RecipeCounts
{
    public static bool TryParse(string? text, out int count)
    {
        count = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        var trimmed = text.Trim();
        if (trimmed.Contains('.') || trimmed.Contains(','))
            return false;
        return int.TryParse(trimmed, out count) && count > 0;
    }
}

public static class RecipeExpand
{
    public static ExpandResult Expand(IReadOnlyList<RecipeDef> recipes, string recipeId, int count)
    {
        if (count <= 0)
            return ExpandResult.Fail("个数不合法");
        var target = recipes.FirstOrDefault(recipe => recipe.ActionId == recipeId);
        if (target == null)
            return ExpandResult.Fail("没有这条配方");
        if (!target.Fixed || target.Batch <= 0)
            return ExpandResult.Fail("不能按个数排");

        var producers = new Dictionary<string, List<RecipeDef>>(StringComparer.Ordinal);
        foreach (var recipe in recipes)
        {
            if (recipe.Plot || !recipe.Fixed || recipe.Batch <= 0 || string.IsNullOrEmpty(recipe.ProductId))
                continue;
            if (!producers.TryGetValue(recipe.ProductId, out var list))
            {
                list = new List<RecipeDef>();
                producers[recipe.ProductId] = list;
            }
            list.Add(recipe);
        }

        var planned = new Dictionary<string, PlanNode>(StringComparer.Ordinal);
        var bring = new Dictionary<string, long>(StringComparer.Ordinal);
        var bringNames = new Dictionary<string, string>(StringComparer.Ordinal);
        var edges = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var tooBig = false;
        if (!Schedule(target, count, new HashSet<string>(StringComparer.Ordinal), recipes, producers, planned, bring, bringNames, edges, ref tooBig) || tooBig)
            return ExpandResult.Fail("不能按个数排");

        return ExpandResult.Done(Order(planned, edges), BringList(bring, bringNames));
    }

    sealed class PlanNode
    {
        public required RecipeDef Recipe { get; init; }
        public int Count { get; set; }
        public long Amount { get; set; }
        public bool ByBank { get; set; }
    }

    const string CoalItemId = "MelvorBase:Coal";

    static bool Schedule(
        RecipeDef recipe,
        long need,
        HashSet<string> stack,
        IReadOnlyList<RecipeDef> recipes,
        Dictionary<string, List<RecipeDef>> producers,
        Dictionary<string, PlanNode> planned,
        Dictionary<string, long> bring,
        Dictionary<string, string> bringNames,
        Dictionary<string, HashSet<string>> edges,
        ref bool tooBig)
    {
        if (!stack.Add(recipe.ActionId))
            return false;
        var completions = Ceil(need, recipe.Batch);
        if (!planned.TryGetValue(recipe.ActionId, out var node))
        {
            node = new PlanNode { Recipe = recipe };
            planned[recipe.ActionId] = node;
        }
        if (node.ByBank)
        {
            tooBig = true;
            stack.Remove(recipe.ActionId);
            return false;
        }
        node.Count += completions;
        foreach (var input in recipe.Inputs)
        {
            var amount = (long)input.Quantity * completions;
            if (producers.TryGetValue(input.ItemId, out var makers) && ChooseFixed(makers, input.ItemId) is RecipeDef maker)
            {
                if (!Schedule(maker, amount, stack, recipes, producers, planned, bring, bringNames, edges, ref tooBig))
                {
                    if (tooBig)
                    {
                        stack.Remove(recipe.ActionId);
                        return false;
                    }
                    AddBring(bring, bringNames, input.Name, input.ItemId, amount);
                    continue;
                }
                Link(edges, maker.ActionId, recipe.ActionId);
                continue;
            }
            var gather = BankSource(recipes, input.ItemId, producers);
            if (gather == null)
            {
                AddBring(bring, bringNames, input.Name, input.ItemId, amount);
                continue;
            }
            if (!ScheduleBank(gather, amount, stack, planned, bring, bringNames, ref tooBig))
            {
                if (tooBig)
                {
                    stack.Remove(recipe.ActionId);
                    return false;
                }
                AddBring(bring, bringNames, input.Name, input.ItemId, amount);
                continue;
            }
            Link(edges, gather.ActionId, recipe.ActionId);
        }
        foreach (var currency in recipe.Currencies)
            AddBring(bring, bringNames, currency.Name, currency.ItemId, (long)currency.Quantity * completions);
        stack.Remove(recipe.ActionId);
        return true;
    }

    static RecipeDef? ChooseFixed(List<RecipeDef> makers, string itemId)
    {
        if (makers.Count == 1)
            return makers[0];
        RecipeDef? named = null;
        foreach (var maker in makers)
        {
            if (maker.Id != itemId)
                continue;
            if (named != null)
                return null;
            named = maker;
        }
        return named;
    }

    static RecipeDef? BankSource(
        IReadOnlyList<RecipeDef> recipes,
        string itemId,
        Dictionary<string, List<RecipeDef>> producers)
    {
        if (producers.ContainsKey(itemId))
            return null;
        var sources = new List<RecipeDef>();
        foreach (var recipe in recipes)
        {
            if (recipe.Fixed || recipe.ProductId != itemId || string.IsNullOrEmpty(recipe.ProductId))
                continue;
            sources.Add(recipe);
        }
        if (sources.Count == 1)
            return sources[0];
        if (sources.Count > 1 && itemId == CoalItemId)
        {
            RecipeDef? named = null;
            foreach (var recipe in sources)
            {
                if (recipe.Id != itemId)
                    continue;
                if (named != null)
                    return null;
                named = recipe;
            }
            return named;
        }
        return null;
    }

    static bool ScheduleBank(
        RecipeDef recipe,
        long need,
        HashSet<string> stack,
        Dictionary<string, PlanNode> planned,
        Dictionary<string, long> bring,
        Dictionary<string, string> bringNames,
        ref bool tooBig)
    {
        if (!stack.Add(recipe.ActionId))
            return false;
        if (need > int.MaxValue)
        {
            tooBig = true;
            stack.Remove(recipe.ActionId);
            return false;
        }
        var first = !planned.TryGetValue(recipe.ActionId, out var node);
        if (first)
        {
            node = new PlanNode { Recipe = recipe, ByBank = true };
            planned[recipe.ActionId] = node;
        }
        if (!node!.ByBank || node.Amount > int.MaxValue - need)
        {
            tooBig = true;
            stack.Remove(recipe.ActionId);
            return false;
        }
        node.Amount += need;
        if (first)
        {
            foreach (var input in recipe.Inputs)
                AddBring(bring, bringNames, input.Name, input.ItemId, input.Quantity);
            foreach (var currency in recipe.Currencies)
                AddBring(bring, bringNames, currency.Name, currency.ItemId, currency.Quantity);
        }
        stack.Remove(recipe.ActionId);
        return true;
    }

    static void Link(Dictionary<string, HashSet<string>> edges, string before, string after)
    {
        if (before == after)
            return;
        if (!edges.TryGetValue(before, out var next))
        {
            next = new HashSet<string>(StringComparer.Ordinal);
            edges[before] = next;
        }
        next.Add(after);
    }

    static void AddBring(Dictionary<string, long> bring, Dictionary<string, string> names, string name, string id, long amount)
    {
        if (amount <= 0)
            return;
        var key = string.IsNullOrEmpty(name) ? id : name;
        names[key] = key;
        bring[key] = bring.GetValueOrDefault(key) + amount;
    }

    static List<PlannedTask> Order(Dictionary<string, PlanNode> planned, Dictionary<string, HashSet<string>> edges)
    {
        var indegree = planned.Keys.ToDictionary(id => id, _ => 0, StringComparer.Ordinal);
        foreach (var (before, afters) in edges)
        {
            if (!indegree.ContainsKey(before))
                continue;
            foreach (var after in afters)
            {
                if (indegree.ContainsKey(after))
                    indegree[after]++;
            }
        }
        var ready = new SortedSet<string>(Comparer<string>.Create((left, right) =>
        {
            var bySkill = string.Compare(planned[left].Recipe.SkillId, planned[right].Recipe.SkillId, StringComparison.Ordinal);
            if (bySkill != 0)
                return bySkill;
            var byRecipe = string.Compare(planned[left].Recipe.Id, planned[right].Recipe.Id, StringComparison.Ordinal);
            if (byRecipe != 0)
                return byRecipe;
            return string.Compare(left, right, StringComparison.Ordinal);
        }));
        foreach (var (id, degree) in indegree)
        {
            if (degree == 0)
                ready.Add(id);
        }
        var ordered = new List<PlannedTask>();
        while (ready.Count > 0)
        {
            var id = ready.Min!;
            ready.Remove(id);
            var node = planned[id];
            if (node.ByBank && node.Amount > 0)
                ordered.Add(new PlannedTask
                {
                    ActionId = node.Recipe.ActionId,
                    Kind = StopKind.Quantity,
                    ItemId = node.Recipe.ProductId,
                    Amount = node.Amount,
                });
            else if (node.Count > 0)
                ordered.Add(new PlannedTask { ActionId = node.Recipe.ActionId, Count = node.Count });
            if (!edges.TryGetValue(id, out var afters))
                continue;
            foreach (var after in afters)
            {
                if (!indegree.ContainsKey(after))
                    continue;
                indegree[after]--;
                if (indegree[after] == 0)
                    ready.Add(after);
            }
        }
        return ordered;
    }

    static List<BringItem> BringList(Dictionary<string, long> bring, Dictionary<string, string> names)
        => bring
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new BringItem { Name = names[pair.Key], Quantity = pair.Value })
            .ToList();

    static int Ceil(long need, int batch)
    {
        if (need <= 0)
            return 0;
        var count = (need + batch - 1) / batch;
        return count > int.MaxValue ? int.MaxValue : (int)count;
    }
}

public static class BuiltinApply
{
    public static EditResult TryApply(QueuePlan disk, IReadOnlyList<CatalogNode>? catalog, string? countText, ExpandResult expanded, bool atFront = false, TaskProgress? held = null)
    {
        if (!RecipeCounts.TryParse(countText, out _))
            return EditResult.Fail("个数不合法");
        if (catalog == null)
            return EditResult.Fail("游戏还没报出动作");
        if (!expanded.Ok)
            return EditResult.Fail(expanded.Error ?? "不能按个数排");
        foreach (var task in expanded.Tasks)
        {
            if (!PlanEditor.ContainsLeaf(catalog, task.ActionId))
                return EditResult.Fail("只能从名单里添加");
            if (!Fits(task))
                return EditResult.Fail("不能按个数排");
        }
        var next = disk.Copy();
        var items = new List<PlanItem>();
        foreach (var task in expanded.Tasks)
        {
            items.Add(new PlanItem
            {
                ActionId = task.ActionId,
                Stop = task.Kind == StopKind.Quantity
                    ? new StopSpec { Kind = StopKind.Quantity, ItemOrCurrencyId = task.ItemId, Amount = task.Amount }
                    : new StopSpec { Kind = StopKind.CraftCount, Count = task.Count },
            });
        }

        PlanEditor.Place(next, items, atFront, held);
        return EditResult.Done(next);
    }

    public static string ListedAction(IReadOnlyList<RecipeDef> book, string? skillId, string leafId)
    {
        if (book.Any(item => item.ActionId == leafId))
            return leafId;
        if (leafId.Contains('>') || string.IsNullOrEmpty(skillId))
            return leafId;
        return book.FirstOrDefault(item => item.SkillId == skillId && item.Id == leafId)?.ActionId ?? leafId;
    }

    public static EditResult TryAddExpanded(
        QueuePlan disk,
        IReadOnlyList<CatalogNode>? catalog,
        IReadOnlyList<RecipeDef> book,
        string actionId,
        BuiltinStopChoice choice,
        string? text,
        out IReadOnlyList<BringItem> bring,
        bool atFront = false,
        TaskProgress? held = null)
    {
        bring = Array.Empty<BringItem>();
        var recipe = book.FirstOrDefault(item => item.ActionId == actionId);
        if (recipe == null)
            return EditResult.Fail("没有这条配方");
        var expandCount = 1;
        int level = 0;
        if (choice != BuiltinStopChoice.Forever)
        {
            if (!RecipeCounts.TryParse(text, out var number))
                return EditResult.Fail("个数不合法");
            if (choice == BuiltinStopChoice.TotalCount)
                expandCount = number;
            else
                level = number;
        }

        var expanded = RecipeExpand.Expand(book, recipe.ActionId, expandCount);
        if (!expanded.Ok)
            return EditResult.Fail(expanded.Error ?? "不能按个数排");
        bring = expanded.Bring;
        if (choice == BuiltinStopChoice.TotalCount)
            return TryApply(disk, catalog, text, expanded, atFront, held);

        if (catalog == null)
            return EditResult.Fail("游戏还没报出动作");
        var items = new List<PlanItem>();
        foreach (var task in expanded.Tasks)
        {
            if (!PlanEditor.ContainsLeaf(catalog, task.ActionId))
                return EditResult.Fail("只能从名单里添加");
            var step = book.First(item => item.ActionId == task.ActionId);
            items.Add(new PlanItem
            {
                ActionId = task.ActionId,
                Stop = choice == BuiltinStopChoice.Forever
                    ? new StopSpec { Kind = StopKind.Forever }
                    : new StopSpec { Kind = StopKind.Level, SkillId = step.SkillId, Level = level },
            });
        }

        var next = disk.Copy();
        PlanEditor.Place(next, items, atFront, held);
        return EditResult.Done(next);
    }

    static bool Fits(PlannedTask task)
    {
        if (task.Kind == StopKind.Quantity)
            return !string.IsNullOrEmpty(task.ItemId) && task.Amount > 0 && task.Amount <= int.MaxValue;
        return task.Kind == StopKind.CraftCount && task.Count > 0;
    }
}

public sealed class BuiltinView
{
    public IReadOnlyList<string> SkillNames { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> RecipeNames { get; init; } = Array.Empty<string>();
    public bool CountEnabled { get; init; }
    public bool ApplyEnabled { get; init; }
    public bool NoteVisible { get; init; }
    public string Note { get; init; } = "";
    public string ProductLabel { get; init; } = "";
}

public static class BuiltinPicker
{
    public static IReadOnlyList<RecipeDef> Skills(IReadOnlyList<RecipeDef> recipes)
        => recipes
            .GroupBy(recipe => recipe.SkillId, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderBy(recipe => recipe.ShownSkill, StringComparer.Ordinal)
            .ToList();

    public static IReadOnlyList<RecipeDef> RecipesIn(IReadOnlyList<RecipeDef> recipes, string? skillId)
        => recipes
            .Where(recipe => recipe.SkillId == skillId)
            .OrderBy(recipe => recipe.ShownName, StringComparer.Ordinal)
            .ToList();

    public static string StopText(IReadOnlyList<RecipeDef> recipes, StopSpec stop)
    {
        if (stop.Kind != StopKind.Quantity || string.IsNullOrEmpty(stop.ItemOrCurrencyId))
            return stop.Summary();
        var name = ItemLabel(recipes, stop.ItemOrCurrencyId);
        if (name == null)
            return stop.Summary();
        return "数量 " + name + " " + stop.Amount;
    }

    static string? ItemLabel(IReadOnlyList<RecipeDef> recipes, string itemId)
    {
        RecipeDef? match = null;
        foreach (var recipe in recipes)
        {
            if (recipe.ProductId != itemId)
                continue;
            match = recipe;
            if (recipe.Id == itemId)
                break;
        }
        match ??= recipes.FirstOrDefault(recipe => recipe.Id == itemId);
        if (match == null)
            return null;
        if (match.ProductId == itemId && Readable(match.ProductName))
            return match.ProductName;
        if (Readable(match.Name))
            return match.Name;
        if (Readable(match.SourceName))
            return match.SourceName;
        return null;
    }

    static bool Readable(string? text)
        => !string.IsNullOrWhiteSpace(text) && text.IndexOf(':') < 0;

    public static BuiltinView View(IReadOnlyList<RecipeDef> recipes, string? skillId, string? recipeId, string? countText, bool catalogReady)
    {
        var inSkill = RecipesIn(recipes, skillId);
        var selected = inSkill.FirstOrDefault(recipe => recipe.Id == recipeId);
        var note = "";
        var visible = false;
        var apply = false;
        var countEnabled = selected is { Fixed: true, Batch: > 0 };
        if (selected != null && !countEnabled)
        {
            note = "不能按个数排";
            visible = true;
        }
        else if (selected != null && RecipeCounts.TryParse(countText, out var count))
        {
            var expanded = RecipeExpand.Expand(recipes, selected.ActionId, count);
            if (expanded.Ok && expanded.Bring.Count > 0)
            {
                note = string.Join("\n", expanded.Bring.Select(item => "自备 " + item.Name + " " + item.Quantity));
                visible = true;
            }
            apply = expanded.Ok && catalogReady;
        }
        return new BuiltinView
        {
            SkillNames = Skills(recipes).Select(recipe => recipe.ShownSkill).ToList(),
            RecipeNames = inSkill.Select(recipe => recipe.ShownName).ToList(),
            CountEnabled = countEnabled,
            ApplyEnabled = apply,
            NoteVisible = visible,
            Note = note,
            ProductLabel = selected == null ? "" : selected.ProductName,
        };
    }
}

public enum BuiltinStopChoice
{
    TotalCount,
    TotalLevel,
    Forever,
}

public static class BuiltinStop
{
    public static StopSpec? TryBuild(BuiltinStopChoice choice, string? text, string? skillId)
    {
        if (choice == BuiltinStopChoice.Forever)
            return new StopSpec { Kind = StopKind.Forever };
        if (!Positive(text, out var number))
            return null;
        if (choice == BuiltinStopChoice.TotalCount)
            return new StopSpec { Kind = StopKind.CraftCount, Count = number };
        if (string.IsNullOrEmpty(skillId))
            return null;
        return new StopSpec { Kind = StopKind.Level, SkillId = skillId, Level = number };
    }

    static bool Positive(string? text, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        var trimmed = text.Trim();
        if (trimmed.Contains('.') || trimmed.Contains(','))
            return false;
        return int.TryParse(trimmed, out value) && value > 0;
    }
}

public static class BuiltinTree
{
    public static List<CatalogNode> Filter(IReadOnlyList<CatalogNode>? catalog, IEnumerable<string> actionIds)
        => Filter(catalog, actionIds, Array.Empty<string>());

    public static List<CatalogNode> Filter(IReadOnlyList<CatalogNode>? catalog, IEnumerable<string> actionIds, IEnumerable<string> hidden)
    {
        var ids = actionIds as HashSet<string> ?? new HashSet<string>(actionIds, StringComparer.Ordinal);
        foreach (var id in hidden)
            ids.Remove(id);
        if (catalog == null || ids.Count == 0)
            return new List<CatalogNode>();
        var entities = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in ids)
            entities.Add(ActionAddress.Split(id).EntityId);
        var kept = new List<CatalogNode>();
        foreach (var node in catalog)
        {
            var copy = Keep(node, ids, entities);
            if (copy != null)
                kept.Add(copy);
        }

        return Order(kept);
    }

    static CatalogNode? Keep(CatalogNode node, HashSet<string> ids, HashSet<string> entities)
    {
        if (node.IsLeaf)
            return Listed(node.Id, ids, entities) ? Copy(node, new List<CatalogNode>()) : null;
        var children = new List<CatalogNode>();
        foreach (var child in node.Children)
        {
            var kept = Keep(child, ids, entities);
            if (kept != null)
                children.Add(kept);
        }

        if (children.Count == 0)
            return null;
        return Copy(node, Order(children));
    }

    static bool Listed(string leafId, HashSet<string> ids, HashSet<string> entities)
        => ids.Contains(leafId) || (!leafId.Contains('>') && entities.Contains(leafId));

    static CatalogNode Copy(CatalogNode node, List<CatalogNode> children) => new()
    {
        Id = node.Id,
        Name = node.Name,
        Level = node.Level,
        Children = children,
    };

    static List<CatalogNode> Order(List<CatalogNode> nodes)
        => nodes.OrderBy(EffectiveLevel).ToList();

    static int EffectiveLevel(CatalogNode node)
        => node.Level ?? MinLevel(node) ?? int.MaxValue;

    static int? MinLevel(CatalogNode node)
    {
        int? min = null;
        foreach (var child in node.Children)
        {
            var level = child.Level ?? MinLevel(child);
            if (level is int value && (min == null || value < min))
                min = value;
        }

        return min;
    }
}
