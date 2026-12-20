using System.Text.Json;
using System.Text.Json.Serialization;

namespace ActiveActionQueue;

public sealed class PlanItem
{
    public string ActionId { get; set; } = "";
    public string? LoadoutId { get; set; }
    public string? AreaId { get; set; }
    public string? MasterId { get; set; }
    public StopSpec Stop { get; set; } = new();
    public bool Shortage { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Finished { get; set; }
    public long? HeldDone { get; set; }
    public long? HeldTarget { get; set; }

    public string RunKey => string.IsNullOrEmpty(MasterId) ? ActionId : "slayer:" + MasterId;
}

public enum QueueTone
{
    Pending,
    Current,
    Done,
    Paused,
    Shortage,
}

public readonly record struct Rgb(int R, int G, int B);

public readonly record struct QueueMark(string Status, QueueTone Tone, Rgb Back, Rgb Fore);

public static class QueueMarks
{
    public static readonly Rgb Paper = new(30, 33, 40);
    public static readonly Rgb InkText = new(230, 232, 238);
    public static readonly Rgb Ash = new(139, 145, 157);
    public static readonly Rgb CurrentBack = new(26, 61, 46);
    public static readonly Rgb PausedBack = new(61, 52, 32);
    public static readonly Rgb ShortageBack = new(92, 32, 36);

    public static QueueMark For(QueuePlan plan, int i)
    {
        var item = i >= 0 && i < plan.Items.Count ? plan.Items[i] : null;
        var finished = item != null && (item.Finished || i < plan.Index);
        if (plan.Paused && i == plan.Index && item is not { Finished: true })
            return new QueueMark("暂停", QueueTone.Paused, PausedBack, InkText);
        if (finished && item!.Shortage)
            return new QueueMark("材料不够", QueueTone.Shortage, ShortageBack, InkText);
        if (finished)
            return new QueueMark("已结束", QueueTone.Done, Paper, Ash);
        if (i == plan.Index)
            return new QueueMark("当前", QueueTone.Current, CurrentBack, InkText);
        return new QueueMark("未开始", QueueTone.Pending, Paper, InkText);
    }
}

public sealed class QueuePlan
{
    public bool Paused { get; set; }
    public string PauseReason { get; set; } = "";
    public bool Started { get; set; }
    public int Index { get; set; }
    public List<PlanItem> Items { get; set; } = new();

    public QueuePlan Copy()
    {
        var copy = new QueuePlan { Paused = Paused, PauseReason = PauseReason, Started = Started, Index = Index };
        foreach (var item in Items)
        {
            copy.Items.Add(new PlanItem
            {
                ActionId = item.ActionId,
                LoadoutId = item.LoadoutId,
                AreaId = item.AreaId,
                MasterId = item.MasterId,
                Stop = new StopSpec
                {
                    Kind = item.Stop.Kind,
                    ItemOrCurrencyId = item.Stop.ItemOrCurrencyId,
                    Amount = item.Stop.Amount,
                    SkillId = item.Stop.SkillId,
                    Level = item.Stop.Level,
                    Count = item.Stop.Count,
                },
                Shortage = item.Shortage,
                Finished = item.Finished,
                HeldDone = item.HeldDone,
                HeldTarget = item.HeldTarget,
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
        if (catalog == null || actionId.Length == 0)
            return null;
        var exact = Walk(catalog, node => node.IsLeaf && node.Id == actionId);
        if (exact != null)
            return exact;
        var wanted = ActionAddress.Split(actionId);
        if (wanted.SkillId.Length > 0)
        {
            foreach (var skill in catalog)
            {
                if (skill.Id != wanted.SkillId)
                    continue;
                var path = Walk(new[] { skill }, node => node.IsLeaf && ActionAddress.Split(node.Id).EntityId == wanted.EntityId);
                if (path != null)
                    return path;
            }

            return null;
        }

        return Walk(catalog, node => node.IsLeaf && ActionAddress.Split(node.Id).EntityId == wanted.EntityId);
    }

    static string? Walk(IReadOnlyList<CatalogNode> nodes, Func<CatalogNode, bool> hit)
    {
        foreach (var node in nodes)
        {
            var path = WalkNode(node, hit);
            if (path != null)
                return path;
        }

        return null;
    }

    static string? WalkNode(CatalogNode node, Func<CatalogNode, bool> hit)
    {
        if (node.IsLeaf)
            return hit(node) ? node.Name : null;
        foreach (var child in node.Children)
        {
            var path = WalkNode(child, hit);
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

    public static T? Read<T>(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return JsonSerializer.Deserialize<T>(reader.ReadToEnd(), Options);
    }

    public static void WriteAtomic(string path, string json)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(temporary, json);
        try
        {
            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }
        finally
        {
            try
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}

public readonly record struct PlanUpdate(bool Written, bool Unreadable, QueuePlan? Plan);

static class PlanLock
{
    public static IDisposable Enter(string path)
    {
        var lockPath = path + ".lock";
        var directory = Path.GetDirectoryName(lockPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        var until = Environment.TickCount64 + 3000;
        for (;;)
        {
            try
            {
                return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (Environment.TickCount64 < until)
            {
                Thread.Sleep(2);
            }
        }
    }

    public static bool IsBusy(string path)
    {
        var lockPath = path + ".lock";
        if (!File.Exists(lockPath))
            return false;
        try
        {
            using var stream = new FileStream(lockPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
    }
}

public static class PlanStatus
{
    public static QueuePlan? CopyRun(QueuePlan memory, QueuePlan disk)
    {
        if (memory.Items.Count == 0 && disk.Items.Count > 0)
            return null;
        disk.Index = memory.Index < 0 ? 0 : memory.Index;
        if (disk.Index > disk.Items.Count)
            disk.Index = disk.Items.Count;
        disk.Paused = memory.Paused;
        disk.PauseReason = memory.PauseReason;
        var count = Math.Min(memory.Items.Count, disk.Items.Count);
        for (var i = 0; i < count; i++)
        {
            if (disk.Items[i].RunKey == memory.Items[i].RunKey)
                disk.Items[i].Shortage = memory.Items[i].Shortage;
        }

        return disk;
    }
}

public static class PlanStore
{
    public static QueuePlan? Read(string path) => Read(path, trustMissing: false);

    internal static QueuePlan? Read(string path, bool trustMissing)
    {
        if (!File.Exists(path))
        {
            if (!trustMissing && PlanLock.IsBusy(path))
                return null;
            return new QueuePlan();
        }

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                var text = reader.ReadToEnd();
                if (text.Length == 0)
                    throw new JsonException("empty");
                var plan = JsonSerializer.Deserialize<QueuePlan>(text, JsonPlan.Options);
                if (plan == null)
                    return null;
                plan.Items ??= new List<PlanItem>();
                foreach (var item in plan.Items)
                    item.Stop ??= new StopSpec();
                return plan;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                if (attempt >= 4)
                    return null;
                Thread.Sleep(2);
            }
        }
    }

    public static void Write(string path, QueuePlan plan)
        => JsonPlan.WriteAtomic(path, JsonSerializer.Serialize(plan, JsonPlan.Options));

    public static PlanUpdate TryUpdate(string path, Func<QueuePlan, QueuePlan?> edit, bool allowFewer = false)
    {
        try
        {
            using var gate = PlanLock.Enter(path);
            var disk = Read(path, trustMissing: true);
            if (disk == null)
                return new PlanUpdate(false, true, null);
            var before = disk.Items.Count;
            var next = edit(disk);
            if (next == null)
                return new PlanUpdate(false, false, disk);
            if (!allowFewer && next.Items.Count < before)
                return new PlanUpdate(false, false, disk);
            Write(path, next);
            return new PlanUpdate(true, false, next);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new PlanUpdate(false, true, null);
        }
    }

    public static bool TryBegin(string path)
    {
        var updated = TryUpdate(path, disk =>
        {
            disk.Started = true;
            disk.Paused = false;
            disk.PauseReason = "";
            return disk;
        });
        return updated.Written;
    }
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
    public static EditResult TryAdd(QueuePlan disk, IReadOnlyList<CatalogNode>? catalog, string actionId, StopSpec stop, string? loadoutId = null, string? areaId = null, bool atFront = false, TaskProgress? held = null)
    {
        if (catalog == null)
            return EditResult.Fail("游戏还没报出动作");
        if (!ContainsLeaf(catalog, actionId))
            return EditResult.Fail("只能从名单里添加");
        if (!KnownKind(stop.Kind))
            return EditResult.Fail("停止条件不认识");
        var next = disk.Copy();
        Place(next, new[] { new PlanItem { ActionId = actionId, LoadoutId = loadoutId, AreaId = areaId, Stop = stop } }, atFront, held);
        return EditResult.Done(next);
    }

    public static void Place(QueuePlan plan, IReadOnlyList<PlanItem> items, bool atFront, TaskProgress? held = null)
    {
        if (atFront)
        {
            var cut = plan.Index < 0 ? 0 : plan.Index;
            if (cut > plan.Items.Count)
                cut = plan.Items.Count;
            for (var i = 0; i < cut; i++)
                plan.Items[i].Finished = true;
            if (cut < plan.Items.Count && held is { Target: > 0 })
            {
                plan.Items[cut].HeldDone = held.Done;
                plan.Items[cut].HeldTarget = held.Target;
            }

            plan.Items.InsertRange(0, items);
            plan.Index = 0;
            if (plan.Started)
            {
                plan.Paused = false;
                plan.PauseReason = "";
            }

            return;
        }

        plan.Items.AddRange(items);
    }

    public static StopSpec HandStop(PlanItem item)
    {
        var stop = item.Stop;
        if (stop.Kind != StopKind.CraftCount || item.HeldDone == null || item.HeldTarget is not long target || target <= 0)
            return stop;
        var left = target - Math.Max(0, item.HeldDone.Value);
        if (left < 1)
            left = 1;
        if (left > int.MaxValue)
            left = int.MaxValue;
        return new StopSpec
        {
            Kind = stop.Kind,
            ItemOrCurrencyId = stop.ItemOrCurrencyId,
            Amount = stop.Amount,
            SkillId = stop.SkillId,
            Level = stop.Level,
            Count = (int)left,
        };
    }

    public static int NextOpen(QueuePlan plan, int index)
    {
        while (index >= 0 && index < plan.Items.Count && plan.Items[index].Finished)
            index++;
        return index;
    }

    public static bool ContainsLeaf(IReadOnlyList<CatalogNode> nodes, string id)
        => CatalogPath.Find(nodes, id) != null;

    public static EditResult TryNudge(QueuePlan disk, int index, int delta)
    {
        var target = index + delta;
        if (delta is not (-1 or 1) || index < 0 || target < 0 || index >= disk.Items.Count || target >= disk.Items.Count)
            return EditResult.Fail("到头了");
        var next = disk.Copy();
        var current = disk.Index;
        (next.Items[index], next.Items[target]) = (next.Items[target], next.Items[index]);
        var unstartedTookCurrent = (index > current && target == current) || (index == current && target > current);
        if (unstartedTookCurrent)
            next.Index = Math.Min(index, target);
        else if (current == index)
            next.Index = target;
        else if (current == target)
            next.Index = index;
        return EditResult.Done(next);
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

    public static QueuePlan ClearFinished(QueuePlan disk)
    {
        var next = disk.Copy();
        var drop = new List<int>();
        for (var i = 0; i < next.Items.Count; i++)
        {
            if (QueueMarks.For(next, i).Status == "已结束")
                drop.Add(i);
        }

        foreach (var index in drop.OrderByDescending(i => i))
            next.Items.RemoveAt(index);
        next.Index -= drop.Count(i => i < disk.Index);
        return next;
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
        next.PauseReason = "";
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
        next.PauseReason = "";
        return next;
    }

    internal static bool KnownKind(StopKind kind)
        => kind is StopKind.Quantity or StopKind.Level or StopKind.CraftCount or StopKind.BankFull or StopKind.Exhaust or StopKind.Forever;
}

public sealed class BlueprintItem
{
    public string ActionId { get; set; } = "";
    public string? LoadoutId { get; set; }
    public string? AreaId { get; set; }
    public string? MasterId { get; set; }
    public StopSpec? Stop { get; set; }
}

public sealed class BlueprintFile
{
    public int Version { get; set; }
    public List<BlueprintItem> Items { get; set; } = new();
}

public static class BlueprintStore
{
    public static BlueprintFile? Read(string path)
    {
        try
        {
            if (!File.Exists(path))
                return null;
            var blueprint = JsonSerializer.Deserialize<BlueprintFile>(File.ReadAllText(path), JsonPlan.Options);
            if (blueprint == null)
                return null;
            blueprint.Items ??= new List<BlueprintItem>();
            return blueprint;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static void Write(string path, BlueprintFile blueprint)
        => JsonPlan.WriteAtomic(path, JsonSerializer.Serialize(blueprint, JsonPlan.Options));
}

public sealed record BlueprintTake(bool Ok, string? Error, BlueprintFile? Blueprint)
{
    public static BlueprintTake Fail(string error) => new(false, error, null);
    public static BlueprintTake Done(BlueprintFile blueprint) => new(true, null, blueprint);
}

public static class BlueprintEditor
{
    public static BlueprintTake TryTake(QueuePlan plan, IReadOnlyList<int> indices)
    {
        var ordered = indices.Distinct().OrderBy(index => index).ToList();
        if (ordered.Count == 0 || ordered.Any(index => index < 0 || index >= plan.Items.Count))
            return BlueprintTake.Fail("选中的任务已经不在队列里");

        var blueprint = new BlueprintFile { Version = 1 };
        foreach (var index in ordered)
        {
            var item = plan.Items[index];
            blueprint.Items.Add(new BlueprintItem
            {
                ActionId = item.ActionId,
                LoadoutId = item.LoadoutId,
                AreaId = item.AreaId,
                MasterId = item.MasterId,
                Stop = CopyStop(item.Stop),
            });
        }

        return BlueprintTake.Done(blueprint);
    }

    public static EditResult TryAppend(QueuePlan disk, IReadOnlyList<CatalogNode>? catalog, BlueprintFile? blueprint)
    {
        if (blueprint == null || blueprint.Version != 1)
            return EditResult.Fail("这个蓝图打不开");
        if (blueprint.Items == null || blueprint.Items.Count == 0)
            return EditResult.Fail("这份蓝图里没有任务");
        if (catalog == null)
            return EditResult.Fail("游戏还没报出动作");

        for (var i = 0; i < blueprint.Items.Count; i++)
        {
            var item = blueprint.Items[i];
            var number = (i + 1).ToString();
            if (item.Stop == null)
                return EditResult.Fail("第 " + number + " 件没有结束条件");
            if (!PlanEditor.KnownKind(item.Stop.Kind))
                return EditResult.Fail("第 " + number + " 件的结束条件不认识");
            var slayer = !string.IsNullOrEmpty(item.MasterId);
            if (!slayer && !PlanEditor.ContainsLeaf(catalog, item.ActionId))
                return EditResult.Fail("第 " + number + " 件不在目录里：" + item.ActionId);
        }

        var next = disk.Copy();
        foreach (var item in blueprint.Items)
        {
            var slayer = !string.IsNullOrEmpty(item.MasterId);
            next.Items.Add(new PlanItem
            {
                ActionId = slayer ? "" : item.ActionId,
                LoadoutId = item.LoadoutId,
                AreaId = slayer ? null : item.AreaId,
                MasterId = item.MasterId,
                Stop = CopyStop(item.Stop!),
            });
        }

        return EditResult.Done(next);
    }

    public static string? RejectPlanPath(string target, string planPath)
    {
        try
        {
            var left = Path.GetFullPath(target);
            var right = Path.GetFullPath(planPath);
            if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase))
                return "不能保存到计划文件";
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            if (string.Equals(target, planPath, StringComparison.OrdinalIgnoreCase))
                return "不能保存到计划文件";
        }

        return null;
    }

    static StopSpec CopyStop(StopSpec stop) => new()
    {
        Kind = stop.Kind,
        ItemOrCurrencyId = stop.ItemOrCurrencyId,
        Amount = stop.Amount,
        SkillId = stop.SkillId,
        Level = stop.Level,
        Count = stop.Count,
    };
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
