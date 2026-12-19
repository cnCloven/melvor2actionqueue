using System.Reflection;

namespace ActiveActionQueue;

public sealed class TaskProgress
{
    public long Done { get; set; }
    public long Target { get; set; }
}

public sealed class ProgressSample
{
    public IReadOnlyList<object>? CountStats { get; init; }
    public long? CountBaseline { get; init; }
    public int? CountTarget { get; init; }
    public object? Experience { get; init; }
    public int? LevelTarget { get; init; }
    public object? StockHolder { get; init; }
    public object? StockItem { get; init; }
    public long? StockBaseline { get; init; }
    public object? StopHost { get; init; }
    public ActionCounter? Counter { get; init; }
}

public sealed class ActionCounter
{
    public long Count { get; private set; }

    public string? Detail { get; private set; }

    public void Bump() => Count++;

    public void BumpFrom(object? args)
    {
        Count++;
        Note(args);
    }

    public void Note(object? args)
    {
        var note = Describe(args);
        if (Detail == null)
            Detail = note;
        try
        {
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "yield.txt"), DateTime.Now.ToString("HH:mm:ss.fff ") + note + Environment.NewLine);
        }
        catch (Exception)
        {
        }
    }

    static string Describe(object? args)
    {
        if (args == null)
            return "null";
        object? qty = null;
        object? itemId = null;
        object? productQty = null;
        try
        {
            qty = args.GetType().GetProperty("Quantity")?.GetValue(args);
            var tree = args.GetType().GetProperty("Tree")?.GetValue(args);
            var recipe = tree?.GetType().GetProperty("Recipe")?.GetValue(tree);
            var product = recipe?.GetType().GetProperty("Product")?.GetValue(recipe);
            var item = product?.GetType().GetProperty("Item")?.GetValue(product);
            itemId = item?.GetType().GetProperty("Id")?.GetValue(item);
            productQty = product?.GetType().GetProperty("Quantity")?.GetValue(product);
        }
        catch (Exception)
        {
        }
        return args.GetType().Name
            + " qty=" + (qty?.ToString() ?? "-")
            + " item=" + (itemId?.ToString() ?? "-")
            + " productQty=" + (productQty?.ToString() ?? "-");
    }
}

public static class ProgressMath
{
    public static TaskProgress? Craft(long? baseline, long? current, int? target)
        => Gain(baseline, current, target);

    public static TaskProgress? Gain(long? baseline, long? current, long? target)
    {
        if (baseline == null || current == null || target == null || target <= 0)
            return null;
        var done = current.Value - baseline.Value;
        if (done < 0)
            done = 0;
        return new TaskProgress { Done = done, Target = target.Value };
    }

    public static TaskProgress? Level(int? current, int? target)
    {
        if (current == null || target == null || target <= 0)
            return null;
        var done = current.Value < 0 ? 0 : current.Value;
        return new TaskProgress { Done = done, Target = target.Value };
    }

    public static TaskProgress? Exhaust(long? startStock, long? remaining)
    {
        if (startStock == null || remaining == null || startStock <= 0)
            return null;
        var consumed = startStock.Value - remaining.Value;
        if (consumed < 0)
            consumed = 0;
        return new TaskProgress { Done = consumed, Target = startStock.Value };
    }

    public static bool ShouldForceStop(bool gameOwnsStop, TaskProgress? progress)
    {
        _ = gameOwnsStop;
        return progress != null && progress.Target > 0 && progress.Done >= progress.Target;
    }

    public static int? Percent(TaskProgress? progress)
    {
        if (progress == null || progress.Target <= 0)
            return null;
        if (progress.Done >= progress.Target)
            return 100;
        if (progress.Done <= 0)
            return 0;
        return (int)(progress.Done * 100 / progress.Target);
    }

    public static TaskProgress? Resume(TaskProgress? live, long? heldDone, long? heldTarget, bool addHeld)
    {
        if (!addHeld || heldDone == null || heldTarget == null || heldTarget <= 0)
            return live;
        return new TaskProgress { Done = heldDone.Value + (live?.Done ?? 0), Target = heldTarget.Value };
    }

    public static string? PercentLabel(TaskProgress? progress)
    {
        var percent = Percent(progress);
        return percent == null ? null : percent.Value + "%";
    }
}

public static class ProgressStore
{
    public static TaskProgress? Read(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            var progress = System.Text.Json.JsonSerializer.Deserialize<TaskProgress>(reader.ReadToEnd(), JsonPlan.Options);
            if (progress == null || progress.Target <= 0)
                return null;
            return progress;
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static void Write(string path, TaskProgress progress)
        => JsonPlan.WriteAtomic(path, System.Text.Json.JsonSerializer.Serialize(progress, JsonPlan.Options));

    public static void Publish(string path, TaskProgress? progress)
    {
        if (progress == null)
            Clear(path);
        else
            Write(path, progress);
    }

    public static void Clear(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}

public static class LiveProgress
{
    static readonly string[] PreferredCountStatistics =
    [
        "RocksHitStatistic",
        "WoodcuttingActionsStatistic",
        "TotalCatchesStatistic",
        "RecipesCookedStatistic",
        "TotalAttacksMadeStatistic",
        "TotalStudyActionsStatistics",
    ];

    public static ProgressSample Capture(object game, string actionId, StopSpec stop)
    {
        var sample = new ProgressSample();
        if (stop.Kind == StopKind.CraftCount)
        {
            var stats = FindCountStats(game, actionId);
            var baseline = Sum(stats);
            sample = new ProgressSample
            {
                CountStats = baseline == null ? null : stats,
                CountBaseline = baseline,
                CountTarget = stop.Count,
                StopHost = FindStopHost(game, actionId),
                Counter = AttachCounter(game, actionId),
            };
        }
        else if (stop.Kind == StopKind.Level)
        {
            sample = new ProgressSample
            {
                Experience = FindExperience(game, stop.SkillId),
                LevelTarget = stop.Level,
            };
        }
        else if (stop.Kind == StopKind.Exhaust)
        {
            var (holder, item, baseline) = FindStock(game, actionId);
            sample = new ProgressSample
            {
                StockHolder = holder,
                StockItem = item,
                StockBaseline = baseline,
            };
        }

        return sample;
    }

    public static TaskProgress? Measure(StopKind kind, ProgressSample sample)
    {
        return kind switch
        {
            StopKind.CraftCount => FromCounter(sample)
                ?? ProgressMath.Craft(sample.CountBaseline, Sum(sample.CountStats), sample.CountTarget)
                ?? FromStopPercent(sample),
            StopKind.Level => ProgressMath.Level(ReadLevel(sample.Experience), sample.LevelTarget),
            StopKind.Exhaust => ProgressMath.Exhaust(sample.StockBaseline, Quantity(sample.StockHolder, sample.StockItem)),
            StopKind.Forever => null,
            _ => null,
        };
    }

    static List<object>? FindCountStats(object game, string actionId)
    {
        foreach (var entity in Entities(game))
        {
            if (entity == null || LiveStop.MatchingComponent(entity, actionId) == null)
                continue;
            var stats = ChooseStats(entity);
            if (stats != null)
                return stats;
        }

        return null;
    }

    static List<object>? ChooseStats(object entity)
    {
        if (entity.GetType().GetProperty("Components")?.GetValue(entity) is not System.Collections.IDictionary components)
            return null;
        var found = new List<(string Name, object Stat)>();
        foreach (var component in components.Values)
        {
            if (component == null)
                continue;
            foreach (var prop in DeclaredProps(component.GetType()))
            {
                if (prop.Name != "SimpleStatistics" && !prop.Name.Contains("Statistic", StringComparison.Ordinal))
                    continue;
                object? pv;
                try
                {
                    pv = prop.GetValue(component);
                }
                catch (Exception)
                {
                    continue;
                }

                Consider(pv, found);
            }
        }

        if (found.Count == 0)
            return null;
        foreach (var preferred in PreferredCountStatistics)
        {
            var picked = found.Where(entry => entry.Name == preferred).Select(entry => entry.Stat).ToList();
            if (picked.Count > 0)
                return picked;
        }

        var actions = found.Where(entry => entry.Name.EndsWith("ActionsStatistic", StringComparison.Ordinal) || entry.Name.EndsWith("ActionsStatistics", StringComparison.Ordinal))
            .Select(entry => entry.Stat)
            .ToList();
        return actions.Count > 0 ? actions : null;
    }

    static void Consider(object? pv, List<(string Name, object Stat)> found)
    {
        foreach (var stat in AsItems(pv))
        {
            var name = StatName(stat.GetType());
            if (!IsCountStatistic(name))
                continue;
            if (ToLong(ReadValue(stat)) == null)
                continue;
            found.Add((name, stat));
        }
    }

    static IEnumerable<System.Reflection.PropertyInfo> DeclaredProps(Type type)
    {
        for (var current = type; current != null && current != typeof(object); current = current.BaseType)
        {
            System.Reflection.PropertyInfo[] props;
            try
            {
                props = current.GetProperties(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly);
            }
            catch (Exception)
            {
                continue;
            }

            foreach (var prop in props)
            {
                if (prop.GetIndexParameters().Length == 0)
                    yield return prop;
            }
        }
    }

    static readonly string[] CompletionEvents = ["RecipeCreated", "RecipeFished", "RockMined", "TreeCut"];

    static ActionCounter? AttachCounter(object game, string actionId)
    {
        foreach (var entity in Entities(game))
        {
            if (entity == null)
                continue;
            var component = LiveStop.MatchingComponent(entity, actionId);
            if (component == null)
                continue;
            var counter = new ActionCounter();
            var attached = 0;
            foreach (var ev in Events(component.GetType()))
            {
                if (ev.Name == "PrimaryProductCreated")
                    SubscribeNote(ev, component, counter);
                if (!CompletionEvents.Contains(ev.Name))
                    continue;
                if (SubscribeBump(ev, component, counter))
                    attached++;
            }

            return attached > 0 ? counter : null;
        }

        return null;
    }

    static bool SubscribeNote(System.Reflection.EventInfo ev, object target, ActionCounter counter)
        => Subscribe(ev, target, counter, nameof(ActionCounter.Note));

    static bool SubscribeBump(System.Reflection.EventInfo ev, object target, ActionCounter counter)
        => Subscribe(ev, target, counter, nameof(ActionCounter.BumpFrom));

    static bool Subscribe(System.Reflection.EventInfo ev, object target, ActionCounter counter, string methodName)
    {
        var invoke = ev.EventHandlerType?.GetMethod("Invoke");
        var parameters = invoke?.GetParameters();
        if (ev.EventHandlerType == null || parameters == null || parameters.Length != 2)
            return false;
        var sender = System.Linq.Expressions.Expression.Parameter(parameters[0].ParameterType, "sender");
        var args = System.Linq.Expressions.Expression.Parameter(parameters[1].ParameterType, "args");
        var bump = typeof(ActionCounter).GetMethod(methodName)!;
        var call = System.Linq.Expressions.Expression.Call(
            System.Linq.Expressions.Expression.Constant(counter),
            bump,
            System.Linq.Expressions.Expression.Convert(args, typeof(object)));
        ev.AddEventHandler(target, System.Linq.Expressions.Expression.Lambda(ev.EventHandlerType, call, sender, args).Compile());
        return true;
    }

    static IEnumerable<System.Reflection.EventInfo> Events(Type type)
    {
        for (var current = type; current != null && current != typeof(object); current = current.BaseType)
        {
            System.Reflection.EventInfo[] events;
            try
            {
                events = current.GetEvents(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly);
            }
            catch (Exception)
            {
                continue;
            }

            foreach (var ev in events)
                yield return ev;
        }
    }

    static TaskProgress? FromCounter(ProgressSample sample)
    {
        if (sample.Counter == null || sample.CountTarget == null || sample.CountTarget <= 0)
            return null;
        var done = sample.Counter.Count;
        if (done < 0)
            done = 0;
        return new TaskProgress { Done = done, Target = sample.CountTarget.Value };
    }

    static TaskProgress? FromStopPercent(ProgressSample sample)
    {
        if (sample.CountTarget == null || sample.CountTarget <= 0 || sample.StopHost == null)
            return null;
        var condition = Prop(sample.StopHost, "StopCondition");
        var raw = Prop(condition, "ProgressPercent");
        double? percent = raw switch
        {
            double value => value,
            float value => value,
            int value => value,
            _ => null,
        };
        if (percent == null)
            return null;
        if (percent <= 1.0)
            percent *= 100;
        if (percent < 0)
            percent = 0;
        if (percent > 100)
            percent = 100;
        return new TaskProgress { Done = (long)Math.Round(percent.Value) * sample.CountTarget.Value / 100, Target = sample.CountTarget.Value };
    }

    static object? FindStopHost(object game, string actionId)
    {
        foreach (var entity in Entities(game))
        {
            if (entity == null || LiveStop.MatchingComponent(entity, actionId) == null)
                continue;
            if (entity.GetType().GetProperty("Components")?.GetValue(entity) is not System.Collections.IDictionary components)
                continue;
            foreach (var component in components.Values)
            {
                if (component != null && DeclaredProps(component.GetType()).Any(prop => prop.Name == "StopCondition"))
                    return component;
            }
        }

        return null;
    }

    static object? Prop(object? target, string name)
    {
        if (target == null)
            return null;
        var prop = DeclaredProps(target.GetType()).FirstOrDefault(candidate => candidate.Name == name);
        if (prop == null)
            return null;
        try
        {
            return prop.GetValue(target);
        }
        catch (Exception)
        {
            return null;
        }
    }

    static bool IsCountStatistic(string name)
        => PreferredCountStatistics.Contains(name)
           || name.EndsWith("ActionsStatistic", StringComparison.Ordinal)
           || name.EndsWith("ActionsStatistics", StringComparison.Ordinal);

    static string StatName(Type type)
    {
        var name = type.Name;
        var tick = name.IndexOf('`');
        return tick >= 0 ? name[..tick] : name;
    }

    static long? Sum(IReadOnlyList<object>? stats)
    {
        if (stats == null || stats.Count == 0)
            return null;
        long sum = 0;
        foreach (var stat in stats)
        {
            var value = ToLong(ReadValue(stat));
            if (value == null)
                return null;
            sum += value.Value;
        }

        return sum;
    }

    static object? ReadValue(object stat) => Prop(stat, "Value");

    static object? FindExperience(object game, string? skillId)
    {
        if (string.IsNullOrEmpty(skillId))
            return null;
        foreach (var entity in Entities(game))
        {
            if (entity == null || entity.GetType().GetProperty("Id")?.GetValue(entity) as string != skillId)
                continue;
            if (entity.GetType().GetProperty("Components")?.GetValue(entity) is not System.Collections.IDictionary components)
                continue;
            foreach (var value in components.Values)
            {
                if (value != null && value.GetType().GetProperty("Level") != null && value.GetType().Name.Contains("Experience", StringComparison.Ordinal))
                    return value;
            }
        }

        return null;
    }

    static int? ReadLevel(object? experience)
    {
        if (experience == null)
            return null;
        try
        {
            return experience.GetType().GetProperty("Level")?.GetValue(experience) is int level ? level : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    static (object? Holder, object? Item, long? Baseline) FindStock(object game, string actionId)
    {
        foreach (var entity in Entities(game))
        {
            if (entity == null)
                continue;
            var component = LiveStop.MatchingComponent(entity, actionId);
            if (component == null)
                continue;
            var item = FirstIngredient(component, actionId);
            if (item == null)
                return (null, null, null);
            foreach (var name in new[] { "Inventory", "Wallet" })
            {
                object? holder;
                try
                {
                    holder = component.GetType().GetProperty(name)?.GetValue(component);
                }
                catch (Exception)
                {
                    continue;
                }

                var qty = Quantity(holder, item);
                if (qty != null)
                    return (holder, item, qty);
            }

            return (null, null, null);
        }

        return (null, null, null);
    }

    static object? FirstIngredient(object component, string actionId)
    {
        actionId = ActionAddress.Split(actionId).EntityId;
        object? config;
        try
        {
            config = component.GetType().GetProperty("Config")?.GetValue(component);
        }
        catch (Exception)
        {
            return null;
        }

        if (config == null)
            return null;
        foreach (var property in config.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0 || !property.Name.Contains("Recipe", StringComparison.Ordinal))
                continue;
            object? value;
            try
            {
                value = property.GetValue(config);
            }
            catch (Exception)
            {
                continue;
            }

            if (value is not System.Collections.IEnumerable list || value is string)
                continue;
            foreach (var recipe in list)
            {
                if (recipe == null || recipe.GetType().GetProperty("Id")?.GetValue(recipe) as string != actionId)
                    continue;
                return FirstCost(recipe);
            }
        }

        return null;
    }

    static object? FirstCost(object recipe)
    {
        object? ingredients;
        try
        {
            ingredients = recipe.GetType().GetProperty("Ingredients")?.GetValue(recipe);
        }
        catch (Exception)
        {
            return null;
        }

        if (ingredients == null)
            return null;
        foreach (var propName in new[] { "Items", "Currencies" })
        {
            object? pv;
            try
            {
                pv = ingredients.GetType().GetProperty(propName)?.GetValue(ingredients);
            }
            catch (Exception)
            {
                continue;
            }

            if (pv is not System.Collections.IEnumerable list || pv is string)
                continue;
            foreach (var entry in list)
            {
                if (entry == null)
                    continue;
                var item = entry.GetType().GetProperty(propName == "Items" ? "Item" : "Currency")?.GetValue(entry);
                if (item != null)
                    return item;
            }
        }

        return null;
    }

    static long? Quantity(object? holder, object? item)
    {
        if (holder == null || item == null)
            return null;
        foreach (var method in holder.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            if (method.Name != "GetQuantity")
                continue;
            var parameters = method.GetParameters();
            if (parameters.Length != 1 || !parameters[0].ParameterType.IsInstanceOfType(item))
                continue;
            try
            {
                return ToLong(method.Invoke(holder, new[] { item }));
            }
            catch (Exception)
            {
                return null;
            }
        }

        return null;
    }

    static long? ToLong(object? value)
    {
        switch (value)
        {
            case null:
                return null;
            case byte n:
                return n;
            case short n:
                return n;
            case int n:
                return n;
            case long n:
                return n;
            case float n:
                return (long)n;
            case double n:
                return (long)n;
            default:
                try
                {
                    return Convert.ToInt64(value);
                }
                catch (Exception)
                {
                    return null;
                }
        }
    }

    static IEnumerable<object> AsItems(object? value)
    {
        if (value is System.Collections.IDictionary dictionary)
        {
            foreach (var item in dictionary.Values)
            {
                if (item != null)
                    yield return item;
            }

            yield break;
        }

        if (value is System.Collections.IEnumerable list && value is not string)
        {
            foreach (var item in list)
            {
                if (item != null)
                    yield return item;
            }
        }
    }

    static IEnumerable<object?> Entities(object game)
    {
        var entities = game.GetType().GetProperty("Entities")?.GetValue(game);
        var all = entities?.GetType().GetMethod("GetAllObjects")?.Invoke(entities, null) as System.Collections.IEnumerable;
        if (all == null)
            yield break;
        foreach (var entity in all)
            yield return entity;
    }
}
