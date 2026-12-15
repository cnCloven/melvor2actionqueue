using System.Collections;
using System.Text.Json;

namespace ActiveActionQueue;

public sealed class CombatLoadoutFile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Style { get; set; }
    public bool Unlocked { get; set; } = true;
}

public sealed class CombatMonsterFile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int CombatLevel { get; set; }
    public string? Style { get; set; }
}

public sealed class CombatAreaFile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public bool Dungeon { get; set; }
    public List<CombatMonsterFile> Monsters { get; set; } = new();
}

public sealed class CombatCatalogFile
{
    public List<CombatLoadoutFile> Loadouts { get; set; } = new();
    public List<CombatAreaFile> Areas { get; set; } = new();
}

public static class CombatFiles
{
    public static CombatCatalogFile Build(IReadOnlyList<CombatLoadoutFile> loadouts, IReadOnlyList<CombatAreaFile> areas)
    {
        var file = new CombatCatalogFile();
        foreach (var loadout in loadouts)
        {
            if (string.IsNullOrEmpty(loadout.Id) || !loadout.Unlocked)
                continue;
            file.Loadouts.Add(new CombatLoadoutFile
            {
                Id = loadout.Id,
                Name = string.IsNullOrWhiteSpace(loadout.Name) ? loadout.Id : loadout.Name,
                Style = loadout.Style,
            });
        }

        foreach (var area in areas)
        {
            var copy = new CombatAreaFile
            {
                Id = area.Id,
                Name = area.Name,
                Category = area.Category,
                Dungeon = area.Dungeon,
            };
            foreach (var monster in area.Monsters.OrderBy(monster => monster.CombatLevel))
                copy.Monsters.Add(monster);
            file.Areas.Add(copy);
        }

        return file;
    }

    public static CombatCatalogFile? Read(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            return JsonPlan.Read<CombatCatalogFile>(path);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static void Write(string path, CombatCatalogFile catalog)
        => JsonPlan.WriteAtomic(path, JsonSerializer.Serialize(catalog, JsonPlan.Options));

    public static bool WriteIfChanged(string path, CombatCatalogFile catalog)
    {
        var json = JsonSerializer.Serialize(catalog, JsonPlan.Options);
        try
        {
            if (File.Exists(path) && File.ReadAllText(path) == json)
                return false;
        }
        catch (IOException)
        {
        }

        JsonPlan.WriteAtomic(path, json);
        return true;
    }

    public static StyleBoard ReadStyles(string path)
    {
        if (!File.Exists(path))
            return StyleBoard.Untouched;
        try
        {
            return JsonPlan.Read<CombatStylesFile>(path)?.ToBoard() ?? StyleBoard.Untouched;
        }
        catch (JsonException)
        {
            return StyleBoard.Untouched;
        }
    }

    public static void WriteStyles(string path, StyleBoard board)
        => JsonPlan.WriteAtomic(path, JsonSerializer.Serialize(CombatStylesFile.From(board), JsonPlan.Options));

    public static CombatCatalogFile? ReadGame(object game)
    {
        object? loadouts = null;
        object? areas = null;
        object? equipment = null;
        foreach (var entity in Entities(game))
        {
            if (Prop(entity, "Components") is not IDictionary comps)
                continue;
            foreach (var value in comps.Values)
            {
                if (value == null)
                    continue;
                var name = value.GetType().Name;
                if (loadouts == null && name == "LoadoutComponent")
                    loadouts = value;
                if (areas == null && name == "CombatAreasComponent")
                    areas = value;
                if (equipment == null && name == "EquipmentComponent")
                    equipment = value;
            }
        }

        if (loadouts == null || areas == null)
            return null;
        var pages = ReadLoadouts(loadouts, equipment);
        var places = ReadAreas(areas);
        if (pages.Count == 0 || places.Count == 0)
            return null;
        return Build(pages, places);
    }

    static List<CombatLoadoutFile> ReadLoadouts(object component, object? equipment)
    {
        var found = new List<CombatLoadoutFile>();
        if (Prop(component, "LoadoutDisplayOrder") is not IEnumerable order)
            return found;
        var currentId = Id(Prop(component, "CurrentLoadout"));
        var styles = StylesOn(equipment);
        foreach (var slot in order)
        {
            if (slot == null)
                continue;
            var data = Prop(slot, "Data");
            var id = Prop(data, "Id") as string;
            if (string.IsNullOrEmpty(id))
                continue;
            if (Prop(slot, "IsUnlocked") is bool open && !open)
                continue;
            var name = Prop(slot, "Name") as string;
            if (string.IsNullOrWhiteSpace(name))
                name = Text(Prop(data, "DisplayName"));
            string? style = null;
            if (id == currentId)
                style = StyleOfItem(Prop(equipment, "CurrentWeapon"));
            else if (styles.TryGetValue(id, out var saved))
                style = saved;
            found.Add(new CombatLoadoutFile
            {
                Id = id,
                Name = string.IsNullOrWhiteSpace(name) ? id : name,
                Style = style,
            });
        }

        return found;
    }

    internal static Dictionary<string, string?> StylesOn(object? equipment)
        => StylesByLoadout(Member(equipment, "Loadouts"));

    internal static Dictionary<string, string?> StylesByLoadout(object? loadouts)
    {
        var styles = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (key, value) in Entries(loadouts))
        {
            var id = Id(key) ?? Id(Prop(key, "Data"));
            if (string.IsNullOrEmpty(id))
                continue;
            styles[id] = StyleOfLoadout(value);
        }

        return styles;
    }

    static string? StyleOfLoadout(object loadout)
    {
        var slots = Prop(loadout, "Slots");
        if (slots is IEnumerable list && slots is not string && slots is not IDictionary)
        {
            foreach (var slot in list)
            {
                var style = StyleOfItem(ItemOf(Prop(slot, "Equipped")) ?? Prop(slot, "Equipped"));
                if (style != null || HasWeapon(ItemOf(Prop(slot, "Equipped")) ?? Prop(slot, "Equipped")))
                    return style;
            }
        }

        foreach (var (_, slot) in Entries(slots))
        {
            var item = ItemOf(Prop(slot, "Equipped")) ?? Prop(slot, "Equipped");
            if (!HasWeapon(item) && StyleOfItem(item) == null)
                continue;
            return StyleOfItem(item);
        }

        return null;
    }

    static bool HasWeapon(object? item) => WeaponOf(item) != null;

    static List<CombatAreaFile> ReadAreas(object component)
    {
        var found = new List<CombatAreaFile>();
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
            var monsters = new List<CombatMonsterFile>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var enemy in FlattenEnemies(Prop(area, "Enemies")))
            {
                var enemyId = Id(enemy);
                if (string.IsNullOrEmpty(enemyId) || !seen.Add(enemyId))
                    continue;
                var level = Prop(enemy, "CombatLevel") is int n ? n : 0;
                monsters.Add(new CombatMonsterFile
                {
                    Id = enemyId,
                    Name = Text(Prop(enemy, "DisplayName")) ?? enemyId,
                    CombatLevel = level,
                    Style = StyleOfEnemy(enemy),
                });
            }

            if (kind == "CombatArea" && monsters.Count == 0)
                continue;
            found.Add(new CombatAreaFile
            {
                Id = id,
                Name = Text(Prop(area, "DisplayName")) ?? id,
                Category = Text(Prop(Prop(area, "Category"), "DisplayName")) ?? "战斗区域",
                Dungeon = kind == "Dungeon",
                Monsters = monsters,
            });
        }

        return found;
    }

    static List<object> FlattenEnemies(object? node)
    {
        var found = new List<object>();
        Walk(node, found, 0);
        return found;
    }

    static void Walk(object? node, List<object> found, int depth)
    {
        if (node == null || depth > 6 || node is string)
            return;
        if (Prop(node, "Stances") is IEnumerable && !string.IsNullOrEmpty(Id(node)))
        {
            found.Add(node);
            return;
        }

        if (node is IEnumerable list)
        {
            foreach (var item in list)
                Walk(item, found, depth + 1);
            return;
        }

        Walk(Prop(node, "Enemy"), found, depth + 1);
        Walk(Prop(node, "Enemies"), found, depth + 1);
    }

    static string? StyleOfEnemy(object enemy)
    {
        if (Prop(enemy, "Stances") is not IEnumerable stances)
            return null;
        var styles = new List<string?>();
        foreach (var weighted in stances)
        {
            if (weighted == null)
                continue;
            var stance = Prop(weighted, "Stance") ?? weighted;
            styles.Add(Prop(Prop(stance, "CombatStyle"), "Id") as string);
        }

        return CombatStyle.OneStyle(styles);
    }

    internal static string? StyleOf(object loadout) => StyleOfLoadout(loadout);

    static string? StyleOfItem(object? item)
    {
        var weapon = WeaponOf(item) ?? Prop(item, "Weapon") ?? (item?.GetType().Name == "WeaponCapability" ? item : null);
        var type = Prop(weapon, "Type");
        if (Prop(type, "Stances") is not IEnumerable stances)
            return null;
        var styles = new List<string?>();
        foreach (var stance in stances)
        {
            if (stance != null)
                styles.Add(Prop(Prop(stance, "CombatStyle"), "Id") as string);
        }

        return CombatStyle.OneStyle(styles);
    }

    static object? WeaponOf(object? item)
    {
        foreach (var (_, value) in Entries(Field(Field(item, "_capabilities"), "_values")))
        {
            if (value?.GetType().Name == "WeaponCapability")
                return value;
        }

        return null;
    }

    static object? ItemOf(object? equipped)
    {
        if (equipped == null)
            return null;
        return Prop(equipped, "Item") ?? Field(equipped, "<Item>k__BackingField");
    }

    static string? Id(object? value)
    {
        if (value == null)
            return null;
        if (value is string text)
            return text;
        return Prop(value, "Id") as string ?? Id(Prop(value, "Data"));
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

    static List<(object Key, object Value)> Entries(object? collection)
    {
        var found = new List<(object, object)>();
        if (collection is IDictionary dictionary)
        {
            foreach (DictionaryEntry entry in dictionary)
            {
                if (entry.Key != null && entry.Value != null)
                    found.Add((entry.Key, entry.Value));
            }

            return found;
        }

        if (collection is IEnumerable pairs && collection is not string)
        {
            foreach (var pair in pairs)
            {
                if (pair == null)
                    continue;
                var key = Prop(pair, "Key");
                var value = Prop(pair, "Value");
                if (key != null && value != null)
                    found.Add((key, value));
            }
        }

        return found;
    }

    static object? Prop(object? target, string name) => Member(target, name, publicOnly: true);

    static object? Member(object? target, string name, bool publicOnly = false)
    {
        if (target == null)
            return null;
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
        if (!publicOnly)
            flags |= System.Reflection.BindingFlags.NonPublic;
        try
        {
            return target.GetType().GetProperty(name, flags)?.GetValue(target)
                ?? target.GetType().GetField(name, flags)?.GetValue(target);
        }
        catch (Exception)
        {
            return null;
        }
    }

    static object? Field(object? target, string name)
    {
        if (target == null)
            return null;
        var type = target.GetType();
        while (type != null)
        {
            var field = type.GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (field != null)
                return field.GetValue(target);
            type = type.BaseType;
        }

        return null;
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

public sealed class CombatStylesFile
{
    public string? MeleeId { get; set; }
    public bool MeleeEdited { get; set; }
    public string? RangedId { get; set; }
    public bool RangedEdited { get; set; }
    public string? MagicId { get; set; }
    public bool MagicEdited { get; set; }

    public StyleBoard ToBoard() => new(
        new SlotChoice(Blank(MeleeId), MeleeEdited),
        new SlotChoice(Blank(RangedId), RangedEdited),
        new SlotChoice(Blank(MagicId), MagicEdited));

    public static CombatStylesFile From(StyleBoard board) => new()
    {
        MeleeId = board.Melee.LoadoutId,
        MeleeEdited = board.Melee.Edited,
        RangedId = board.Ranged.LoadoutId,
        RangedEdited = board.Ranged.Edited,
        MagicId = board.Magic.LoadoutId,
        MagicEdited = board.Magic.Edited,
    };

    static string? Blank(string? id) => string.IsNullOrEmpty(id) ? null : id;
}

public static class CombatEncounter
{
    public static IReadOnlyList<string?> Styles(CombatCatalogFile? catalog, string? areaId, string actionId)
    {
        var area = catalog?.Areas.FirstOrDefault(item => item.Id == areaId);
        if (area == null)
            return [null];
        if (area.Dungeon || actionId == area.Id)
            return area.Monsters.Count == 0 ? [null] : area.Monsters.Select(monster => monster.Style).ToArray();
        var monster = area.Monsters.FirstOrDefault(item => item.Id == actionId);
        return monster == null ? [null] : [monster.Style];
    }

    public static string? Opening(CombatCatalogFile? catalog, string? areaId, string actionId)
    {
        var area = catalog?.Areas.FirstOrDefault(item => item.Id == areaId);
        if (area == null)
            return null;
        if (!area.Dungeon && actionId != area.Id)
            return area.Monsters.FirstOrDefault(item => item.Id == actionId)?.Style;
        return area.Monsters.FirstOrDefault()?.Style;
    }
}

public static class ActionCatalog
{
    public static List<CatalogNode> WithoutCombat(IEnumerable<CatalogNode> skills)
    {
        var listed = new List<CatalogNode>();
        foreach (var skill in skills)
        {
            if (skill.Id == CombatCatalog.SkillId)
                continue;
            listed.Add(skill);
        }

        return listed;
    }
}
