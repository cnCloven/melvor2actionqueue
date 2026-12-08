using System.Text.Json;
using System.Text.Json.Serialization;

namespace ActiveActionQueue;

public sealed class PlanItem
{
    public string ActionId { get; set; } = "";
    public StopSpec Stop { get; set; } = new();
}

public sealed class QueuePlan
{
    public bool Paused { get; set; }
    public bool Started { get; set; }
    public int Index { get; set; }
    public List<PlanItem> Items { get; set; } = new();

    public QueuePlan Copy()
    {
        var copy = new QueuePlan { Paused = Paused, Started = Started, Index = Index };
        foreach (var item in Items)
        {
            copy.Items.Add(new PlanItem
            {
                ActionId = item.ActionId,
                Stop = new StopSpec
                {
                    Kind = item.Stop.Kind,
                    ItemOrCurrencyId = item.Stop.ItemOrCurrencyId,
                    Amount = item.Stop.Amount,
                    SkillId = item.Stop.SkillId,
                    Level = item.Stop.Level,
                    Count = item.Stop.Count,
                },
            });
        }

        return copy;
    }
}

public sealed class CatalogNode
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int? Level { get; set; }
    public List<CatalogNode> Children { get; set; } = new();

    public bool IsLeaf => Children.Count == 0;

    public static CatalogNode Leaf(string id, string name) => new() { Id = id, Name = name };
}

public static class CatalogSort
{
    public static IEnumerable<CatalogNode> ByLevel(IEnumerable<CatalogNode> nodes)
        => nodes.OrderBy(node => node.Level ?? int.MaxValue);
}

public static class CatalogPath
{
    public static string? Find(IReadOnlyList<CatalogNode>? catalog, string actionId)
    {
        if (catalog == null)
            return null;
        foreach (var skill in catalog)
        {
            var path = FindIn(skill, actionId);
            if (path != null)
                return path;
        }

        return null;
    }

    static string? FindIn(CatalogNode node, string actionId)
    {
        if (node.IsLeaf)
            return node.Id == actionId ? node.Name : null;
        foreach (var child in node.Children)
        {
            var path = FindIn(child, actionId);
            if (path != null)
                return node.Name + " > " + path;
        }

        return null;
    }
}

public static class JsonPlan
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static void WriteAtomic(string path, string json)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, json);
        if (File.Exists(path))
            File.Replace(temporary, path, null);
        else
            File.Move(temporary, path);
    }
}

public static class PlanStore
{
    public static QueuePlan? Read(string path)
    {
        if (!File.Exists(path))
            return new QueuePlan();
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            var plan = JsonSerializer.Deserialize<QueuePlan>(reader.ReadToEnd(), JsonPlan.Options);
            if (plan == null)
                return null;
            plan.Items ??= new List<PlanItem>();
            foreach (var item in plan.Items)
                item.Stop ??= new StopSpec();
            return plan;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static void Write(string path, QueuePlan plan)
        => JsonPlan.WriteAtomic(path, JsonSerializer.Serialize(plan, JsonPlan.Options));
}

public static class CatalogStore
{
    sealed class FileShape
    {
        public List<CatalogNode> Skills { get; set; } = new();
    }

    public static IReadOnlyList<CatalogNode>? Read(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            var file = JsonSerializer.Deserialize<FileShape>(File.ReadAllText(path), JsonPlan.Options);
            return file?.Skills ?? new List<CatalogNode>();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static void Write(string path, IReadOnlyList<CatalogNode> skills)
    {
        var json = JsonSerializer.Serialize(new FileShape { Skills = skills.ToList() }, JsonPlan.Options);
        JsonPlan.WriteAtomic(path, json);
    }
}

public sealed record EditResult(bool Ok, string? Error, QueuePlan? Plan)
{
    public static EditResult Fail(string error) => new(false, error, null);
    public static EditResult Done(QueuePlan plan) => new(true, null, plan);
}

public static class PlanEditor
{
    public static EditResult TryAdd(QueuePlan disk, IReadOnlyList<CatalogNode>? catalog, string actionId, StopSpec stop)
    {
        if (catalog == null)
            return EditResult.Fail("游戏还没报出动作");
        if (!ContainsLeaf(catalog, actionId))
            return EditResult.Fail("只能从名单里添加");
        if (!KnownKind(stop.Kind))
            return EditResult.Fail("停止条件不认识");
        var next = disk.Copy();
        next.Items.Add(new PlanItem { ActionId = actionId, Stop = stop });
        return EditResult.Done(next);
    }

    static bool ContainsLeaf(IReadOnlyList<CatalogNode> nodes, string id)
    {
        foreach (var node in nodes)
        {
            if (node.IsLeaf && node.Id == id)
                return true;
            if (ContainsLeaf(node.Children, id))
                return true;
        }

        return false;
    }

    public static EditResult TryMove(QueuePlan disk, int index, int delta)
    {
        var target = index + delta;
        var firstFuture = disk.Index + 1;
        if (index < firstFuture || target < firstFuture || index >= disk.Items.Count || target >= disk.Items.Count)
            return EditResult.Fail("只能调整当前件之后的件");
        var next = disk.Copy();
        (next.Items[index], next.Items[target]) = (next.Items[target], next.Items[index]);
        return EditResult.Done(next);
    }

    public static EditResult TryRemove(QueuePlan disk, IReadOnlyList<int> indices)
    {
        var distinct = indices.Distinct().ToList();
        if (distinct.Count == 0 || distinct.Any(i => i < 0 || i >= disk.Items.Count))
            return EditResult.Fail("只能删除队列里的件");
        var next = disk.Copy();
        foreach (var index in distinct.OrderByDescending(i => i))
            next.Items.RemoveAt(index);
        next.Index -= distinct.Count(i => i < disk.Index);
        return EditResult.Done(next);
    }

    public static EditResult TryMoveRange(QueuePlan disk, IReadOnlyList<int> indices, int delta)
    {
        var sorted = indices.OrderBy(i => i).ToList();
        var contiguous = sorted.Count > 0 && sorted[^1] - sorted[0] + 1 == sorted.Count;
        var start = contiguous ? sorted[0] : -1;
        var end = contiguous ? sorted[^1] : -2;
        var firstFuture = disk.Index + 1;
        if (!contiguous || start < firstFuture || start + delta < firstFuture || end + delta >= disk.Items.Count)
            return EditResult.Fail("只能调整当前件之后的件");
        var next = disk.Copy();
        if (delta < 0)
        {
            var moved = next.Items[start - 1];
            for (var i = start; i <= end; i++)
                next.Items[i - 1] = next.Items[i];
            next.Items[end] = moved;
        }
        else
        {
            var moved = next.Items[end + 1];
            for (var i = end; i >= start; i--)
                next.Items[i + 1] = next.Items[i];
            next.Items[start] = moved;
        }

        return EditResult.Done(next);
    }

    public static QueuePlan Pause(QueuePlan disk)
    {
        var next = disk.Copy();
        next.Paused = true;
        return next;
    }

    public static QueuePlan Clear(QueuePlan disk)
    {
        _ = disk;
        return new QueuePlan();
    }

    public static QueuePlan Continue(QueuePlan disk)
    {
        var next = disk.Copy();
        next.Paused = false;
        return next;
    }

    static bool KnownKind(StopKind kind)
        => kind is StopKind.Quantity or StopKind.Level or StopKind.CraftCount or StopKind.BankFull or StopKind.Exhaust or StopKind.Forever;
}

public sealed class CascadeState
{
    public bool[] LevelVisible { get; }
    public bool AddEnabled { get; }
    public CatalogNode? SelectedLeaf { get; }

    CascadeState(bool[] levelVisible, bool addEnabled, CatalogNode? selectedLeaf)
    {
        LevelVisible = levelVisible;
        AddEnabled = addEnabled;
        SelectedLeaf = selectedLeaf;
    }

    public static CascadeState Compute(IReadOnlyList<CatalogNode>? catalog, IReadOnlyList<CatalogNode?> selected)
    {
        var visible = new bool[selected.Count];
        if (catalog == null || selected.Count == 0)
            return new CascadeState(visible, false, null);
        visible[0] = true;
        CatalogNode? leaf = null;
        for (var i = 0; i < selected.Count; i++)
        {
            var node = selected[i];
            if (node == null)
                break;
            if (node.IsLeaf)
            {
                leaf = node;
                break;
            }

            if (i + 1 < selected.Count)
                visible[i + 1] = true;
        }

        return new CascadeState(visible, leaf != null, leaf);
    }
}
