using System.Collections;

namespace ActiveActionQueue;

public static class CombatCatalog
{
    public const string SkillId = "MelvorBase:Combat";

    public sealed record Loadout(string Id, string Name, bool Unlocked);

    public sealed record Monster(string Id, string Name, int CombatLevel);

    public sealed record Area(string Id, string Name, string Category, bool Dungeon, IReadOnlyList<Monster> Monsters);

    public static CatalogNode Build(IReadOnlyList<Loadout> loadouts, IReadOnlyList<Area> areas)
    {
        var skill = new CatalogNode { Id = SkillId, Name = "战斗" };
        var categories = new List<string>();
        foreach (var area in areas)
        {
            if (!categories.Contains(area.Category))
                categories.Add(area.Category);
        }

        foreach (var loadout in loadouts)
        {
            if (!loadout.Unlocked)
                continue;
            var loadoutNode = new CatalogNode { Id = loadout.Id, Name = loadout.Name };
            foreach (var category in categories)
            {
                var categoryNode = new CatalogNode { Id = category, Name = category };
                foreach (var area in areas)
                {
                    if (area.Category != category)
                        continue;
                    var areaNode = new CatalogNode { Id = area.Id, Name = area.Name };
                    foreach (var monster in area.Monsters.OrderBy(monster => monster.CombatLevel))
                        areaNode.Children.Add(new CatalogNode { Id = monster.Id, Name = monster.Name, Level = monster.CombatLevel });
                    categoryNode.Children.Add(areaNode);
                }

                if (categoryNode.Children.Count > 0)
                    loadoutNode.Children.Add(categoryNode);
            }

            skill.Children.Add(loadoutNode);
        }

        return skill;
    }
}

public static class CombatEditor
{
    public static string[] LevelLabels(string? skillId)
    {
        if (skillId == QueueSkills.Combat)
            return ["技能", "区域", "地图", "怪物", ""];
        if (skillId == QueueSkills.Slayer)
            return ["技能", "大师", "", "", ""];
        if (skillId == CombatCatalog.SkillId)
            return ["技能", "装备栏", "战斗区域", "区域", "怪物"];
        return ["技能", "子级1", "子级2", "子级3", "子级4"];
    }

    public static bool ExhaustOnly(string? skillId) => skillId == CombatCatalog.SkillId || QueueSkills.IsFight(skillId);
}

public static class CombatPath
{
    public static string? Find(IReadOnlyList<CatalogNode>? catalog, PlanItem item)
    {
        if (catalog == null || string.IsNullOrEmpty(item.LoadoutId) || string.IsNullOrEmpty(item.AreaId))
            return null;
        foreach (var skill in catalog)
        {
            var loadout = skill.Children.FirstOrDefault(node => node.Id == item.LoadoutId);
            if (loadout == null)
                continue;
            var names = new List<string> { skill.Name, loadout.Name };
            if (!AppendPath(loadout, item.AreaId, item.ActionId, names))
                continue;
            return string.Join(" > ", names);
        }

        return null;
    }

    static bool AppendPath(CatalogNode node, string areaId, string actionId, List<string> names)
    {
        foreach (var child in node.Children)
        {
            if (child.Id == areaId)
            {
                names.Add(child.Name);
                var monster = child.Children.FirstOrDefault(item => item.Id == actionId);
                if (monster != null && monster.Id != areaId)
                    names.Add(monster.Name);
                return true;
            }

            var mark = names.Count;
            names.Add(child.Name);
            if (AppendPath(child, areaId, actionId, names))
                return true;
            names.RemoveRange(mark, names.Count - mark);
        }

        return false;
    }
}

public static class CombatReader
{
    public static CatalogNode? Read(object game)
    {
        List<CombatCatalog.Loadout>? loadouts = null;
        List<CombatCatalog.Area>? areas = null;
        foreach (var entity in Entities(game))
        {
            if (Components(entity) is not IDictionary comps)
                continue;
            foreach (var value in comps.Values)
            {
                if (value == null)
                    continue;
                if (loadouts == null && value.GetType().Name == "LoadoutComponent")
                    loadouts = ReadLoadouts(value);
                if (areas == null && value.GetType().Name == "CombatAreasComponent")
                    areas = ReadAreas(value);
            }
        }

        if (loadouts == null || areas == null || loadouts.Count == 0 || areas.Count == 0)
            return null;
        var skill = CombatCatalog.Build(loadouts, areas);
        return skill.Children.Count == 0 ? null : skill;
    }

    static List<CombatCatalog.Loadout> ReadLoadouts(object component)
    {
        var found = new List<CombatCatalog.Loadout>();
        if (Prop(component, "LoadoutDisplayOrder") is not IEnumerable order)
            return found;
        foreach (var slot in order)
        {
            if (slot == null)
                continue;
            var data = Prop(slot, "Data");
            var id = Prop(data, "Id") as string;
            if (string.IsNullOrEmpty(id))
                continue;
            var name = Prop(slot, "Name") as string;
            if (string.IsNullOrWhiteSpace(name))
                name = Text(Prop(data, "DisplayName"));
            var unlocked = Prop(slot, "IsUnlocked") is not bool open || open;
            found.Add(new CombatCatalog.Loadout(id, string.IsNullOrWhiteSpace(name) ? id : name, unlocked));
        }

        return found;
    }

    static List<CombatCatalog.Area> ReadAreas(object component)
    {
        var found = new List<CombatCatalog.Area>();
        if (Prop(Prop(component, "Config"), "Areas") is not IEnumerable areas)
            return found;
        foreach (var area in areas)
        {
            if (area == null)
                continue;
            var kind = area.GetType().Name;
            if (kind is not ("CombatArea" or "Dungeon"))
                continue;
            var id = Prop(area, "Id") as string;
            if (string.IsNullOrEmpty(id))
                continue;
            var category = Text(Prop(Prop(area, "Category"), "DisplayName")) ?? "战斗区域";
            var monsters = new List<CombatCatalog.Monster>();
            if (Prop(area, "Enemies") is IEnumerable enemies)
            {
                foreach (var enemy in enemies)
                {
                    if (enemy == null)
                        continue;
                    var enemyId = Prop(enemy, "Id") as string;
                    if (string.IsNullOrEmpty(enemyId))
                        continue;
                    var level = Prop(enemy, "CombatLevel") is int n ? n : 0;
                    monsters.Add(new CombatCatalog.Monster(enemyId, Text(Prop(enemy, "DisplayName")) ?? enemyId, level));
                }
            }

            if (kind == "CombatArea" && monsters.Count == 0)
                continue;
            found.Add(new CombatCatalog.Area(id, Text(Prop(area, "DisplayName")) ?? id, category, kind == "Dungeon", monsters));
        }

        return found;
    }

    static IEnumerable<object> Entities(object game)
    {
        var entities = Prop(game, "Entities");
        if (entities?.GetType().GetMethod("GetAllObjects")?.Invoke(entities, null) is not IEnumerable all)
            yield break;
        foreach (var entity in all)
        {
            if (entity != null)
                yield return entity;
        }
    }

    static object? Components(object entity) => Prop(entity, "Components");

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

public enum CombatGear
{
    Plain,
    Ammo,
    Stack,
    Spell,
}

public sealed record FoodStack(string Id, int Quantity);

public sealed record RuneStack(int Need, int Have);

public sealed record CombatStock(
    CombatGear Gear,
    bool AmmoReady,
    int AmmoLeft,
    int StackLeft,
    bool SpellReady,
    IReadOnlyList<RuneStack> Runes,
    string? FoodId,
    IReadOnlyList<FoodStack> Foods);

public enum CombatAct
{
    Keep,
    Feed,
    Stop,
}

public readonly record struct CombatActResult(CombatAct Act, string? FoodId);

public static class CombatRules
{
    public static bool GearSpent(CombatStock stock) => stock.Gear switch
    {
        CombatGear.Ammo => !stock.AmmoReady || stock.AmmoLeft <= 0,
        CombatGear.Stack => stock.StackLeft <= 0,
        CombatGear.Spell => !stock.SpellReady || stock.Runes.Any(rune => rune.Have < rune.Need),
        _ => false,
    };

    public static string? LeastFood(IReadOnlyList<FoodStack> foods)
    {
        FoodStack? best = null;
        foreach (var food in foods)
        {
            if (food.Quantity <= 0)
                continue;
            if (best == null || food.Quantity < best.Quantity || (food.Quantity == best.Quantity && string.CompareOrdinal(food.Id, best.Id) < 0))
                best = food;
        }

        return best?.Id;
    }

    public static CombatActResult AtStart(CombatStock stock)
    {
        if (GearSpent(stock) || LeastFood(stock.Foods) == null)
            return new CombatActResult(CombatAct.Stop, null);
        return new CombatActResult(CombatAct.Feed, LeastFood(stock.Foods));
    }

    public static CombatActResult WhileFighting(CombatStock stock)
    {
        if (GearSpent(stock) || LeastFood(stock.Foods) == null)
            return new CombatActResult(CombatAct.Stop, null);
        var current = stock.Foods.FirstOrDefault(food => food.Id == stock.FoodId);
        if (current == null || current.Quantity <= 0)
            return new CombatActResult(CombatAct.Feed, LeastFood(stock.Foods));
        return new CombatActResult(CombatAct.Keep, null);
    }
}

public static class CombatOpening
{
    public static IReadOnlyList<string> Order(CombatStock stock, string loadoutId, string areaId, string enemyId)
    {
        var start = CombatRules.AtStart(stock);
        if (start.Act == CombatAct.Stop)
            return ["done"];
        return ["loadout:" + loadoutId, "food:" + start.FoodId, "enemy:" + areaId + "/" + enemyId, "start:" + enemyId];
    }
}
