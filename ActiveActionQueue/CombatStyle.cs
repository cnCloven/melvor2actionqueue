namespace ActiveActionQueue;

public enum CombatSlot
{
    Melee,
    Ranged,
    Magic,
}

public sealed record SlotChoice(string? LoadoutId, bool Edited);

public sealed record StyleBoard(SlotChoice Melee, SlotChoice Ranged, SlotChoice Magic)
{
    public static StyleBoard Untouched { get; } = new(new(null, false), new(null, false), new(null, false));

    public SlotChoice this[CombatSlot slot] => slot switch
    {
        CombatSlot.Melee => Melee,
        CombatSlot.Ranged => Ranged,
        CombatSlot.Magic => Magic,
        _ => throw new ArgumentOutOfRangeException(nameof(slot)),
    };

    public StyleBoard With(CombatSlot slot, SlotChoice choice) => slot switch
    {
        CombatSlot.Melee => this with { Melee = choice },
        CombatSlot.Ranged => this with { Ranged = choice },
        CombatSlot.Magic => this with { Magic = choice },
        _ => throw new ArgumentOutOfRangeException(nameof(slot)),
    };
}

public sealed record StylePage(string Id, string? Style, bool Unlocked = true);

public static class CombatStyle
{
    public const string Melee = "MelvorBase:Melee";
    public const string Ranged = "MelvorBase:Ranged";
    public const string Magic = "MelvorBase:Magic";

    public static readonly CombatSlot[] Order = [CombatSlot.Melee, CombatSlot.Ranged, CombatSlot.Magic];

    public static string? OneStyle(IEnumerable<string?> styleIds)
    {
        string? found = null;
        foreach (var id in styleIds)
        {
            if (string.IsNullOrEmpty(id))
                continue;
            if (found == null)
                found = id;
            else if (!string.Equals(found, id, StringComparison.Ordinal))
                return null;
        }

        return found;
    }

    public static CombatSlot? Counter(string? enemyStyle) => enemyStyle switch
    {
        Melee => CombatSlot.Magic,
        Ranged => CombatSlot.Melee,
        Magic => CombatSlot.Ranged,
        _ => null,
    };

    public static string? StyleId(CombatSlot slot) => slot switch
    {
        CombatSlot.Melee => Melee,
        CombatSlot.Ranged => Ranged,
        CombatSlot.Magic => Magic,
        _ => null,
    };

    public static string SlotLabel(CombatSlot slot) => slot switch
    {
        CombatSlot.Melee => "近战",
        CombatSlot.Ranged => "远程",
        CombatSlot.Magic => "魔法",
        _ => "",
    };
}

public static class StyleBoardFill
{
    public static StyleBoard Fill(IReadOnlyList<StylePage> pages, StyleBoard current)
    {
        var unlocked = new List<StylePage>();
        foreach (var page in pages)
        {
            if (page.Unlocked)
                unlocked.Add(page);
        }

        var next = StyleBoard.Untouched;
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var slot in CombatStyle.Order)
        {
            var choice = current[slot];
            if (!choice.Edited)
                continue;
            if (choice.LoadoutId != null && unlocked.Exists(page => page.Id == choice.LoadoutId))
            {
                next = next.With(slot, choice);
                used.Add(choice.LoadoutId);
            }
            else
                next = next.With(slot, new SlotChoice(null, true));
        }

        foreach (var slot in CombatStyle.Order)
        {
            if (current[slot].Edited)
                continue;
            string? id = null;
            var want = CombatStyle.StyleId(slot);
            foreach (var page in unlocked)
            {
                if (page.Style != want || used.Contains(page.Id))
                    continue;
                id = page.Id;
                used.Add(page.Id);
                break;
            }

            next = next.With(slot, new SlotChoice(id, false));
        }

        return next;
    }

    public static StyleBoard Choose(StyleBoard current, CombatSlot slot, string? loadoutId)
    {
        var next = current.With(slot, new SlotChoice(loadoutId, true));
        if (string.IsNullOrEmpty(loadoutId))
            return next;
        foreach (var other in CombatStyle.Order)
        {
            if (other == slot || next[other].LoadoutId != loadoutId)
                continue;
            next = next.With(other, new SlotChoice(null, true));
        }

        return next;
    }
}

public static class StyleFight
{
    public static string? BlockReason(IReadOnlyList<string?> monsterStyles, StyleBoard board)
    {
        foreach (var style in monsterStyles)
        {
            if (CombatStyle.Counter(style) == null)
                return "不止一种风格";
        }

        var missing = new List<string>();
        foreach (var style in monsterStyles.Distinct())
        {
            var slot = CombatStyle.Counter(style)!.Value;
            if (!string.IsNullOrEmpty(board[slot].LoadoutId))
                continue;
            var label = CombatStyle.SlotLabel(slot);
            if (!missing.Contains(label))
                missing.Add(label);
        }

        return missing.Count == 0 ? null : "缺" + string.Join("、", missing);
    }

    public static string SwitchLine(string? enemyStyle, StyleBoard board, CombatCatalogFile? catalog)
    {
        var counter = CombatStyle.Counter(enemyStyle);
        CombatSlot? enemySlot = null;
        foreach (var slot in CombatStyle.Order)
        {
            if (CombatStyle.StyleId(slot) == enemyStyle)
                enemySlot = slot;
        }

        if (counter == null || enemySlot == null)
            return "不止一种风格";
        var id = board[counter.Value].LoadoutId;
        if (string.IsNullOrEmpty(id))
            return "缺" + CombatStyle.SlotLabel(counter.Value);
        var name = catalog?.Loadouts.FirstOrDefault(item => item.Id == id)?.Name ?? id;
        return "当前目标战斗风格" + CombatStyle.SlotLabel(enemySlot.Value) + "，已切换战斗风格" + name;
    }

    public static bool NeededSpent(IReadOnlyList<string> enemyStyles, IReadOnlyDictionary<CombatSlot, CombatStock> stocks)
    {
        foreach (var style in enemyStyles.Distinct())
        {
            var slot = CombatStyle.Counter(style);
            if (slot == null || !stocks.TryGetValue(slot.Value, out var stock) || CombatRules.GearSpent(stock))
                return true;
        }

        return false;
    }

    public static CombatActResult Open(IReadOnlyList<string> enemyStyles, IReadOnlyDictionary<CombatSlot, CombatStock> stocks, IReadOnlyList<FoodStack> foods)
    {
        if (NeededSpent(enemyStyles, stocks) || CombatRules.LeastFood(foods) == null)
            return new CombatActResult(CombatAct.Stop, null);
        return new CombatActResult(CombatAct.Feed, CombatRules.LeastFood(foods));
    }
}

public readonly record struct CombatOrder(string? LoadoutId, string? FoodId, bool Start, bool Done, bool Pause, string? Reason);

public static class CombatOrderPlanner
{
    public static CombatOrder Begin(
        string? savedLoadoutId,
        string? enemyStyle,
        IReadOnlyList<string?> encounter,
        StyleBoard board,
        IReadOnlyDictionary<CombatSlot, CombatStock> stocks,
        IReadOnlyList<FoodStack> foods)
    {
        _ = savedLoadoutId;
        var reason = StyleFight.BlockReason(encounter, board);
        if (reason != null)
            return new CombatOrder(null, null, false, false, true, reason);
        var styles = encounter.Select(style => style!).ToList();
        var open = StyleFight.Open(styles, stocks, foods);
        if (open.Act == CombatAct.Stop)
            return new CombatOrder(null, null, false, true, false, null);
        var slot = CombatStyle.Counter(enemyStyle)!.Value;
        return new CombatOrder(board[slot].LoadoutId, open.FoodId, true, false, false, null);
    }

    public static CombatOrder Next(
        string? previousStyle,
        string? enemyStyle,
        IReadOnlyList<string> encounter,
        StyleBoard board,
        IReadOnlyDictionary<CombatSlot, CombatStock> stocks,
        IReadOnlyList<FoodStack> foods,
        string? foodId)
    {
        if (StyleFight.NeededSpent(encounter, stocks) || CombatRules.LeastFood(foods) == null)
            return new CombatOrder(null, null, false, true, false, null);
        if (!string.Equals(previousStyle, enemyStyle, StringComparison.Ordinal))
        {
            var slot = CombatStyle.Counter(enemyStyle);
            if (slot == null || string.IsNullOrEmpty(board[slot.Value].LoadoutId))
                return new CombatOrder(null, null, false, false, true, "不止一种风格");
            return new CombatOrder(board[slot.Value].LoadoutId, null, true, false, false, null);
        }

        var current = foods.FirstOrDefault(food => food.Id == foodId);
        if (current == null || current.Quantity <= 0)
            return new CombatOrder(null, CombatRules.LeastFood(foods), false, false, false, null);
        return new CombatOrder(null, null, false, false, false, null);
    }

    public static CombatOrder InterruptedSwap(bool restarted)
        => restarted
            ? new CombatOrder(null, null, true, false, false, null)
            : new CombatOrder(null, null, false, false, false, null);
}

public enum ShellPage
{
    Queue,
    Farm,
    Combat,
}

public static class ShellPages
{
    public static bool Visible(ShellPage current, ShellPage page) => current == page;
}

public static class CombatPageEditor
{
    public static StyleBoard Shown(CombatCatalogFile? catalog, StyleBoard saved)
        => StyleBoardFill.Fill(Pages(catalog), saved);

    public static StyleBoard Choose(CombatCatalogFile? catalog, StyleBoard shown, CombatSlot slot, string? loadoutId)
        => StyleBoardFill.Fill(Pages(catalog), StyleBoardFill.Choose(shown, slot, loadoutId));

    public static string Note(CombatCatalogFile? catalog, StyleBoard board, string? areaId, string? monsterId)
    {
        var area = catalog?.Areas.FirstOrDefault(item => item.Id == areaId);
        if (area == null)
            return "";
        var action = area.Dungeon ? area.Id : monsterId ?? "";
        var parts = new List<string>();
        foreach (var style in CombatEncounter.Styles(catalog, areaId, action).Distinct())
        {
            if (string.IsNullOrEmpty(style))
            {
                parts.Add("不止一种风格");
                continue;
            }

            parts.Add(StyleFight.SwitchLine(style, board, catalog));
        }

        return string.Join("；", parts);
    }

    public static EditResult TryAdd(QueuePlan plan, CombatCatalogFile? catalog, StyleBoard board, string? areaId, string? monsterId, bool atFront = false, TaskProgress? held = null)
    {
        var area = catalog?.Areas.FirstOrDefault(item => item.Id == areaId);
        if (area == null || (!area.Dungeon && string.IsNullOrEmpty(monsterId)))
            return EditResult.Fail("还没选好");
        var action = area.Dungeon ? area.Id : monsterId!;
        var reason = StyleFight.BlockReason(CombatEncounter.Styles(catalog, areaId, action), board);
        if (reason != null)
            return EditResult.Fail(Note(catalog, board, areaId, monsterId));
        var next = plan.Copy();
        PlanEditor.Place(next, new[]
        {
            new PlanItem
            {
                ActionId = action,
                AreaId = area.Id,
                LoadoutId = null,
                Stop = new StopSpec { Kind = StopKind.Exhaust },
            },
        }, atFront, held);
        return EditResult.Done(next);
    }

    public static IReadOnlyList<string> Categories(CombatCatalogFile? catalog)
    {
        var found = new List<string>();
        if (catalog == null)
            return found;
        foreach (var area in catalog.Areas)
        {
            var name = string.IsNullOrEmpty(area.Category) ? "战斗区域" : area.Category;
            if (!found.Contains(name))
                found.Add(name);
        }

        return found;
    }

    public static IReadOnlyList<CombatAreaFile> Maps(CombatCatalogFile? catalog, string? category)
    {
        var found = new List<CombatAreaFile>();
        if (catalog == null || string.IsNullOrEmpty(category))
            return found;
        foreach (var area in catalog.Areas)
        {
            var name = string.IsNullOrEmpty(area.Category) ? "战斗区域" : area.Category;
            if (name == category)
                found.Add(area);
        }

        return found;
    }

    public static string? Describe(CombatCatalogFile? catalog, string? areaId, string actionId)
    {
        var area = catalog?.Areas.FirstOrDefault(item => item.Id == areaId);
        if (area == null)
            return null;
        if (area.Dungeon || actionId == area.Id)
            return area.Name;
        var monster = area.Monsters.FirstOrDefault(item => item.Id == actionId);
        return monster == null ? area.Name : area.Name + " > " + monster.Name;
    }

    static List<StylePage> Pages(CombatCatalogFile? catalog)
    {
        var pages = new List<StylePage>();
        if (catalog == null)
            return pages;
        foreach (var loadout in catalog.Loadouts)
            pages.Add(new StylePage(loadout.Id, loadout.Style, loadout.Unlocked));
        return pages;
    }
}
