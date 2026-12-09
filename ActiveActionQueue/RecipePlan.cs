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
        var target = recipes.FirstOrDefault(recipe => recipe.Id == recipeId);
        if (target == null)
            return ExpandResult.Fail("没有这条配方");
        if (!target.Fixed || target.Batch <= 0)
            return ExpandResult.Fail("不能按个数排");

        var producers = new Dictionary<string, List<RecipeDef>>(StringComparer.Ordinal);
        foreach (var recipe in recipes)
        {
            if (!recipe.Fixed || recipe.Batch <= 0 || string.IsNullOrEmpty(recipe.ProductId))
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
        if (!Schedule(target, count, new HashSet<string>(StringComparer.Ordinal), producers, planned, bring, bringNames, edges))
            return ExpandResult.Fail("不能按个数排");

        return ExpandResult.Done(Order(planned, edges), BringList(bring, bringNames));
    }

    sealed class PlanNode
    {
        public required RecipeDef Recipe { get; init; }
        public int Count { get; set; }
    }

    static bool Schedule(
        RecipeDef recipe,
        long need,
        HashSet<string> stack,
        Dictionary<string, List<RecipeDef>> producers,
        Dictionary<string, PlanNode> planned,
        Dictionary<string, long> bring,
        Dictionary<string, string> bringNames,
        Dictionary<string, HashSet<string>> edges)
    {
        if (!stack.Add(recipe.Id))
            return false;
        var completions = Ceil(need, recipe.Batch);
        if (!planned.TryGetValue(recipe.ActionId, out var node))
        {
            node = new PlanNode { Recipe = recipe };
            planned[recipe.ActionId] = node;
        }
        node.Count += completions;
        foreach (var input in recipe.Inputs)
        {
            var amount = (long)input.Quantity * completions;
            if (!producers.TryGetValue(input.ItemId, out var makers) || makers.Count != 1)
            {
                AddBring(bring, bringNames, input.Name, input.ItemId, amount);
                continue;
            }
            if (!Schedule(makers[0], amount, stack, producers, planned, bring, bringNames, edges))
            {
                AddBring(bring, bringNames, input.Name, input.ItemId, amount);
                continue;
            }
            Link(edges, makers[0].ActionId, recipe.ActionId);
        }
        foreach (var currency in recipe.Currencies)
            AddBring(bring, bringNames, currency.Name, currency.ItemId, (long)currency.Quantity * completions);
        stack.Remove(recipe.Id);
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
            if (node.Count > 0)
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
    public static EditResult TryApply(QueuePlan disk, IReadOnlyList<CatalogNode>? catalog, string? countText, ExpandResult expanded)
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
        }
        var next = disk.Copy();
        foreach (var task in expanded.Tasks)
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
            var expanded = RecipeExpand.Expand(recipes, selected.Id, count);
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
