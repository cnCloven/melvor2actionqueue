namespace ActiveActionQueue;

public sealed class SlayerMasterFile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int UnlockLevel { get; set; }
    public int TaskLength { get; set; }
    public List<string> Areas { get; set; } = new();
}

public sealed class SlayerMastersFile
{
    public int SlayerLevel { get; set; }
    public List<SlayerMasterFile> Masters { get; set; } = new();
}

public sealed class SlayerNowEntry
{
    public string Id { get; set; } = "";
    public string? EnemyId { get; set; }
    public string? EnemyName { get; set; }
    public int Done { get; set; }
    public int Left { get; set; }
}

public sealed class SlayerNowFile
{
    public List<SlayerNowEntry> Masters { get; set; } = new();
}

public static class SlayerMasters
{
    public static List<SlayerMasterFile> Ordered(IEnumerable<SlayerMasterFile> masters)
    {
        var indexed = masters.Select((master, index) => (master, index)).ToList();
        return indexed
            .OrderBy(item => item.master.UnlockLevel)
            .ThenBy(item => item.master.TaskLength)
            .ThenBy(item => item.index)
            .Select(item => item.master)
            .ToList();
    }

    public static bool Unlocked(int slayerLevel, SlayerMasterFile master)
        => slayerLevel >= master.UnlockLevel;
}

public static class SlayerEncounter
{
    public static List<string?> Styles(CombatCatalogFile? catalog, IReadOnlyList<string> areaIds)
    {
        var found = new List<string?>();
        if (catalog == null)
            return found;
        foreach (var areaId in areaIds)
        {
            var area = catalog.Areas.FirstOrDefault(item => item.Id == areaId);
            if (area == null)
                continue;
            foreach (var monster in area.Monsters)
            {
                if (!found.Contains(monster.Style))
                    found.Add(monster.Style);
            }
        }

        return found;
    }

    public static string? Block(CombatCatalogFile? catalog, IReadOnlyList<string> areaIds, StyleBoard board)
    {
        var styles = Styles(catalog, areaIds);
        if (styles.Count == 0)
            return "还没有这场的风格";
        return StyleFight.BlockReason(styles, board);
    }

    public static string? AreaOf(CombatCatalogFile? catalog, IReadOnlyList<string> areaIds, string enemyId)
    {
        if (catalog == null)
            return null;
        foreach (var areaId in areaIds)
        {
            var area = catalog.Areas.FirstOrDefault(item => item.Id == areaId);
            if (area?.Monsters.Any(monster => monster.Id == enemyId) == true)
                return area.Id;
        }

        return null;
    }

    public static bool TryStyle(CombatCatalogFile? catalog, IReadOnlyList<string> areaIds, string enemyId, out string? style)
    {
        style = null;
        if (catalog == null)
            return false;
        foreach (var areaId in areaIds)
        {
            var area = catalog.Areas.FirstOrDefault(item => item.Id == areaId);
            var monster = area?.Monsters.FirstOrDefault(item => item.Id == enemyId);
            if (monster == null)
                continue;
            style = monster.Style;
            return true;
        }

        return false;
    }
}

public static class SlayerFiles
{
    public static SlayerMastersFile Build(int slayerLevel, IEnumerable<SlayerMasterFile> masters)
    {
        var file = new SlayerMastersFile { SlayerLevel = slayerLevel };
        foreach (var master in SlayerMasters.Ordered(masters))
        {
            file.Masters.Add(new SlayerMasterFile
            {
                Id = master.Id,
                Name = string.IsNullOrWhiteSpace(master.Name) ? master.Id : master.Name,
                UnlockLevel = master.UnlockLevel,
                TaskLength = master.TaskLength,
                Areas = master.Areas.Where(area => !string.IsNullOrEmpty(area)).ToList(),
            });
        }

        return file;
    }

    public static SlayerMastersFile? Read(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            return JsonPlan.Read<SlayerMastersFile>(path);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    public static void Write(string path, SlayerMastersFile file)
        => JsonPlan.WriteAtomic(path, System.Text.Json.JsonSerializer.Serialize(file, JsonPlan.Options));

    public static void WriteIfChanged(string path, SlayerMastersFile file)
        => WriteChanged(path, System.Text.Json.JsonSerializer.Serialize(file, JsonPlan.Options));

    public static SlayerNowFile BuildNow(IEnumerable<SlayerNowEntry> entries)
    {
        var file = new SlayerNowFile();
        foreach (var entry in entries)
        {
            file.Masters.Add(new SlayerNowEntry
            {
                Id = entry.Id,
                EnemyId = string.IsNullOrEmpty(entry.EnemyId) ? null : entry.EnemyId,
                EnemyName = entry.EnemyName,
                Done = entry.Done,
                Left = entry.Left,
            });
        }

        return file;
    }

    public static SlayerNowFile? ReadNow(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            return JsonPlan.Read<SlayerNowFile>(path);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    public static void WriteNow(string path, SlayerNowFile file)
        => JsonPlan.WriteAtomic(path, System.Text.Json.JsonSerializer.Serialize(file, JsonPlan.Options));

    public static void WriteNowIfChanged(string path, SlayerNowFile file)
        => WriteChanged(path, System.Text.Json.JsonSerializer.Serialize(file, JsonPlan.Options));

    static void WriteChanged(string path, string json)
    {
        try
        {
            if (File.Exists(path) && File.ReadAllText(path) == json)
                return;
        }
        catch (IOException)
        {
        }

        JsonPlan.WriteAtomic(path, json);
    }
}

public static class SlayerWait
{
    public const string Reason = "slayer-wait";

    public static bool CanRelease(QueuePlan plan, SlayerNowFile? now)
    {
        if (plan.PauseReason != Reason || plan.Index < 0 || plan.Index >= plan.Items.Count)
            return false;
        var masterId = plan.Items[plan.Index].MasterId;
        if (string.IsNullOrEmpty(masterId))
            return false;
        var row = now?.Masters.FirstOrDefault(item => item.Id == masterId);
        return !string.IsNullOrEmpty(row?.EnemyId);
    }

    public static QueuePlan Release(QueuePlan plan)
    {
        var next = plan.Copy();
        next.Paused = false;
        next.PauseReason = "";
        return next;
    }
}

public static class SlayerPlanner
{
    public static CombatOrder Begin(
        string? enemyId,
        string? enemyStyle,
        string? areaId,
        IReadOnlyList<string?> encounter,
        StyleBoard board,
        IReadOnlyDictionary<CombatSlot, CombatStock> stocks,
        IReadOnlyList<FoodStack> foods)
    {
        if (string.IsNullOrEmpty(enemyId))
            return new CombatOrder(null, null, false, false, true, SlayerWait.Reason);
        var blocked = StyleFight.BlockReason(encounter, board);
        if (blocked != null)
            return new CombatOrder(null, null, false, false, true, blocked);
        if (string.IsNullOrEmpty(areaId))
            return new CombatOrder(null, null, false, false, true, "还没有这只怪物的地图");
        return CombatOrderPlanner.Begin(null, enemyStyle, encounter, board, stocks, foods);
    }

    public static CombatOrder Follow(
        string? previousEnemyId,
        string? enemyId,
        string? previousStyle,
        string? enemyStyle,
        IReadOnlyList<string> encounter,
        StyleBoard board,
        IReadOnlyDictionary<CombatSlot, CombatStock> stocks,
        IReadOnlyList<FoodStack> foods,
        string? foodId)
    {
        if (string.IsNullOrEmpty(enemyId))
            return new CombatOrder(null, null, false, false, true, SlayerWait.Reason);
        if (string.Equals(previousEnemyId, enemyId, StringComparison.Ordinal))
            return CombatOrderPlanner.Next(enemyStyle, enemyStyle, encounter, board, stocks, foods, foodId);
        return CombatOrderPlanner.Next(previousStyle, enemyStyle, encounter, board, stocks, foods, foodId);
    }

    public static bool SwitchTarget(string? previousEnemyId, string? enemyId)
        => !string.IsNullOrEmpty(enemyId) && !string.Equals(previousEnemyId, enemyId, StringComparison.Ordinal);
}

public static class CombatConfig
{
    public const string Title = "战斗配置";
    public static readonly string[] Slots = ["近战", "远程", "魔法"];
    public static readonly string[] Absent = ["区域", "地图", "怪物", "加入队列"];
}

public static class QueueSkills
{
    public const string Combat = "launcher:combat";
    public const string Slayer = "launcher:slayer";

    public static bool IsFight(string? skillId) => skillId is Combat or Slayer;

    public static List<CatalogNode> Append(IEnumerable<CatalogNode> skills, CatalogNode combat, CatalogNode slayer)
    {
        var listed = new List<CatalogNode>();
        foreach (var skill in skills)
        {
            if (skill.Id is Combat or Slayer)
                continue;
            listed.Add(skill);
        }

        listed.Add(combat);
        listed.Add(slayer);
        return listed;
    }
}

public static class QueueCombat
{
    public static CatalogNode Skill(CombatCatalogFile? catalog)
    {
        var skill = new CatalogNode { Id = QueueSkills.Combat, Name = "战斗" };
        if (catalog == null)
            return skill;
        foreach (var category in CombatPageEditor.Categories(catalog))
        {
            var group = new CatalogNode { Id = "category:" + category, Name = category };
            foreach (var map in CombatPageEditor.Maps(catalog, category))
            {
                if (map.Dungeon)
                {
                    group.Children.Add(CatalogNode.Leaf(map.Id, map.Name));
                    continue;
                }

                var area = new CatalogNode { Id = map.Id, Name = map.Name };
                foreach (var monster in map.Monsters)
                    area.Children.Add(new CatalogNode { Id = monster.Id, Name = monster.Name, Level = monster.CombatLevel });
                group.Children.Add(area);
            }

            if (group.Children.Count > 0)
                skill.Children.Add(group);
        }

        return skill;
    }
}

public static class SlayerLive
{
    public static (SlayerMastersFile Masters, SlayerNowFile Now)? Read(object game)
    {
        object? tasks = null;
        object? slayer = null;
        foreach (var entity in Entities(game))
        {
            var id = Prop(entity, "Id") as string;
            if (id == "MelvorBase:Slayer")
                slayer = entity;
            if (Prop(entity, "Components") is not System.Collections.IDictionary comps)
                continue;
            foreach (var value in comps.Values)
            {
                if (value?.GetType().Name == "SlayerTasksComponent")
                    tasks = value;
            }
        }

        if (tasks == null)
            return null;
        var level = Int(Prop(Prop(tasks, "Experience"), "Level")) ?? Level(slayer);
        return FromComponent(tasks, level);
    }

    public static (SlayerMastersFile Masters, SlayerNowFile Now)? FromComponent(object tasks, int slayerLevel)
    {
        var raw = Prop(Prop(tasks, "Config"), "SlayerMasters");
        var masters = Items(raw).ToList();
        if (masters.Count == 0)
            return null;
        var live = new Dictionary<string, SlayerNowEntry>(StringComparer.Ordinal);
        foreach (var active in Items(Prop(tasks, "ActiveMasters")))
            Remember(live, active);
        Remember(live, Prop(tasks, "SelectedMaster"));
        var built = new List<SlayerMasterFile>();
        var now = new List<SlayerNowEntry>();
        foreach (var master in masters)
        {
            var id = Prop(master, "Id") as string ?? "";
            if (id.Length == 0)
                continue;
            var areas = new List<string>();
            foreach (var place in Items(Prop(master, "Areas")))
            {
                var areaId = place as string ?? Prop(place, "Id") as string;
                if (!string.IsNullOrEmpty(areaId))
                    areas.Add(areaId);
            }

            built.Add(new SlayerMasterFile
            {
                Id = id,
                Name = Text(Prop(master, "DisplayName")) ?? id,
                UnlockLevel = Unlock(Prop(master, "UnlockRequirements")),
                TaskLength = Int(Prop(master, "BaseTaskLength")) ?? 0,
                Areas = areas,
            });
            now.Add(live.TryGetValue(id, out var entry) ? entry : new SlayerNowEntry { Id = id });
        }

        return (SlayerFiles.Build(slayerLevel, built), SlayerFiles.BuildNow(now));
    }

    static void Remember(Dictionary<string, SlayerNowEntry> live, object? active)
    {
        if (active == null)
            return;
        var data = Prop(active, "Data") ?? active;
        var id = Prop(data, "Id") as string ?? Prop(active, "Id") as string ?? "";
        if (id.Length == 0)
            return;
        var enemy = Prop(active, "Enemy");
        if (enemy == null && Prop(active, "CurrentTask") is object task && Prop(task, "Id") is string)
            enemy = task;
        var enemyId = enemy as string ?? Prop(enemy, "Id") as string;
        if (live.TryGetValue(id, out var existing) && !string.IsNullOrEmpty(existing.EnemyId) && string.IsNullOrEmpty(enemyId))
            return;
        var done = Int(Prop(active, "TaskProgress")) ?? 0;
        var length = Int(Prop(active, "TaskLength")) ?? done;
        live[id] = new SlayerNowEntry
        {
            Id = id,
            EnemyId = string.IsNullOrEmpty(enemyId) ? null : enemyId,
            EnemyName = Text(Prop(enemy, "DisplayName")),
            Done = done,
            Left = Math.Max(0, length - done),
        };
    }

    static IEnumerable<object> Items(object? raw)
    {
        if (raw is System.Collections.IDictionary dict)
        {
            foreach (var value in dict.Values)
            {
                if (value != null)
                    yield return value;
            }

            yield break;
        }

        if (raw is not System.Collections.IEnumerable list)
            yield break;
        foreach (var item in list)
        {
            if (item != null)
                yield return item;
        }
    }

    static int Level(object? slayer)
    {
        if (Prop(slayer, "Components") is not System.Collections.IDictionary comps)
            return 0;
        foreach (var value in comps.Values)
        {
            var level = Int(Prop(value, "Level"));
            if (level != null)
                return level.Value;
        }

        return 0;
    }

    static int Unlock(object? requirements)
    {
        if (requirements is not System.Collections.IEnumerable list)
            return 0;
        var level = 0;
        foreach (var requirement in list)
        {
            var found = Int(Prop(requirement, "Level")) ?? Int(Prop(Prop(requirement, "Data"), "Level"));
            if (found != null)
                level = Math.Max(level, found.Value);
        }

        return level;
    }

    static int? Int(object? value) => value is int number ? number : value is long wide ? (int)wide : null;

    static IEnumerable<object> Entities(object game)
    {
        var entities = Prop(game, "Entities");
        if (entities?.GetType().GetMethod("GetAllObjects")?.Invoke(entities, null) is not System.Collections.IEnumerable all)
            yield break;
        foreach (var entity in all)
        {
            if (entity != null)
                yield return entity;
        }
    }

    static object? Prop(object? target, string name)
    {
        if (target == null)
            return null;
        try
        {
            return target.GetType().GetProperty(name)?.GetValue(target);
        }
        catch (Exception)
        {
            return null;
        }
    }

    static string? Text(object? display)
    {
        if (display == null)
            return null;
        if (Prop(display, "Text") is string text && !string.IsNullOrWhiteSpace(text))
            return text;
        var raw = display.ToString();
        return string.IsNullOrWhiteSpace(raw) ? null : raw;
    }
}

public static class QueueSlayer
{
    public const string WaitingId = "launcher:slayer-waiting";
    public const string WaitingLabel = "等待进入游戏后显示";

    public static string LockedName(SlayerMasterFile master, int slayerLevel)
        => SlayerMasters.Unlocked(slayerLevel, master) ? master.Name : master.Name + "（" + master.UnlockLevel + "）";

    public static string Live(string name, SlayerNowFile? now, string masterId)
    {
        if (now == null)
            return name;
        var row = now.Masters.FirstOrDefault(item => item.Id == masterId);
        if (row == null || string.IsNullOrEmpty(row.EnemyId))
            return name + " 还没有";
        var enemy = string.IsNullOrWhiteSpace(row.EnemyName) ? row.EnemyId : row.EnemyName;
        return name + " " + enemy + " " + row.Done + " " + row.Left;
    }

    public static CatalogNode Skill(SlayerMastersFile? masters, SlayerNowFile? now, bool inGame = true)
    {
        var skill = new CatalogNode { Id = QueueSkills.Slayer, Name = "屠杀者" };
        if (!inGame || masters == null || masters.Masters.Count == 0)
        {
            skill.Children.Add(CatalogNode.Leaf(WaitingId, WaitingLabel));
            return skill;
        }

        foreach (var master in SlayerMasters.Ordered(masters.Masters))
        {
            var name = Live(LockedName(master, masters.SlayerLevel), now, master.Id);
            skill.Children.Add(CatalogNode.Leaf(master.Id, name));
        }

        return skill;
    }

    public static string Note(CombatCatalogFile? catalog, StyleBoard board, SlayerMasterFile master, SlayerNowFile? now)
    {
        var enemyId = now?.Masters.FirstOrDefault(item => item.Id == master.Id)?.EnemyId;
        if (string.IsNullOrEmpty(enemyId))
            return "还没有这场的目标";
        if (!SlayerEncounter.TryStyle(catalog, master.Areas, enemyId, out var style))
            return "还没有这场的风格";
        return StyleFight.SwitchLine(style, board, catalog);
    }

    public static EditResult TryAdd(QueuePlan plan, SlayerMastersFile? masters, CombatCatalogFile? catalog, StyleBoard board, string? masterId, bool atFront = false, TaskProgress? held = null)
    {
        if (masterId == WaitingId)
            return EditResult.Fail(WaitingLabel);
        var master = masters?.Masters.FirstOrDefault(item => item.Id == masterId);
        if (master == null)
            return EditResult.Fail("还没选好");
        if (!SlayerMasters.Unlocked(masters!.SlayerLevel, master))
            return EditResult.Fail("还没解锁");
        var reason = SlayerEncounter.Block(catalog, master.Areas, board);
        if (reason != null)
            return EditResult.Fail(reason);
        var next = plan.Copy();
        PlanEditor.Place(next, new[]
        {
            new PlanItem
            {
                MasterId = master.Id,
                ActionId = "",
                AreaId = null,
                LoadoutId = null,
                Stop = new StopSpec { Kind = StopKind.Exhaust },
            },
        }, atFront, held);
        return EditResult.Done(next);
    }

    public static string? Describe(SlayerMastersFile? masters, SlayerNowFile? now, string? masterId)
    {
        if (string.IsNullOrEmpty(masterId))
            return null;
        var master = masters?.Masters.FirstOrDefault(item => item.Id == masterId);
        var name = master?.Name ?? masterId;
        return Live(name, now, masterId);
    }
}
