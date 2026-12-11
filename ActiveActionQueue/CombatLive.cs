using System.Collections;

namespace ActiveActionQueue;

public static class CombatLive
{
    public static CombatStock Read(object game)
    {
        var foods = new List<FoodStack>();
        string? foodId = null;
        var gear = CombatGear.Plain;
        var ammoReady = false;
        var ammoLeft = 0;
        var stackLeft = 0;
        var spellReady = false;
        var runes = new List<RuneStack>();
        object? bank = null;
        object? equipment = null;
        object? magic = null;
        object? food = null;
        foreach (var component in Components(game))
        {
            var name = component.GetType().Name;
            if (name == "BankInventoryComponent")
                bank = component;
            else if (name == "EquipmentComponent")
                equipment = component;
            else if (name == "MagicSpellsComponent")
                magic = component;
            else if (name == "CombatFoodComponent")
                food = component;
        }

        if (bank != null)
        {
            foreach (var (item, tab) in Entries(Prop(bank, "ItemTabLookup")))
            {
                if (!HasFood(item))
                    continue;
                var qty = QuantityIn(tab, item);
                if (qty > 0)
                    foods.Add(new FoodStack(Id(item), qty));
            }
        }

        if (food != null)
            foodId = Id(ItemOf(Prop(food, "SelectedFood")));
        if (equipment != null)
            (gear, ammoReady, ammoLeft, stackLeft) = ReadGear(equipment);
        if (magic != null && gear == CombatGear.Spell)
            (spellReady, runes) = ReadRunes(magic, bank);
        else if (gear == CombatGear.Spell)
            spellReady = false;

        return new CombatStock(gear, ammoReady, ammoLeft, stackLeft, spellReady, runes, foodId, foods);
    }

    public static void SwapLoadout(object game, string loadoutId)
    {
        foreach (var component in Components(game))
        {
            if (component.GetType().Name != "LoadoutComponent")
                continue;
            var slot = FindSlot(component, loadoutId);
            var method = component.GetType().GetMethod("SwapToLoadout");
            if (slot != null && method != null)
                method.Invoke(component, new[] { slot });
            return;
        }
    }

    public static void SelectFood(object game, string foodId)
    {
        if (!TryItem(game, foodId, out var item))
            return;
        foreach (var component in Components(game))
        {
            if (component.GetType().Name != "CombatFoodComponent")
                continue;
            component.GetType().GetMethod("SelectFood")?.Invoke(component, new[] { item });
            return;
        }
    }

    public static bool SelectEnemy(object game, string areaId, string enemyId)
    {
        foreach (var component in Components(game))
        {
            if (component.GetType().Name != "CombatAreasComponent")
                continue;
            if (Prop(Prop(component, "Config"), "Areas") is not IEnumerable areas)
                return false;
            object? areaById = null;
            foreach (var area in areas)
            {
                if (area == null || Id(area) != areaId)
                    continue;
                areaById = area;
                if (Prop(area, "Enemies") is not IEnumerable enemies)
                    continue;
                foreach (var enemy in enemies)
                {
                    if (enemy == null || Id(enemy) != enemyId)
                        continue;
                    try
                    {
                        component.GetType().GetMethod("SelectEnemy")?.Invoke(component, new[] { area, enemy });
                    }
                    catch (System.Reflection.TargetInvocationException)
                    {
                        return false;
                    }

                    return true;
                }
            }

            if (areaById != null && areaById.GetType().Name == "Dungeon")
            {
                try
                {
                    component.GetType().GetMethod("SelectDungeon")?.Invoke(component, new[] { areaById });
                }
                catch (System.Reflection.TargetInvocationException)
                {
                    return false;
                }

                return true;
            }

            return false;
        }

        return false;
    }

    public static bool Start(object game)
    {
        foreach (var entity in Entities(game))
        {
            object? combat = null;
            var player = false;
            if (Prop(entity, "Components") is not IDictionary comps)
                continue;
            foreach (var value in comps.Values)
            {
                if (value == null)
                    continue;
                var name = value.GetType().Name;
                if (name is "LoadoutComponent" or "CombatFoodComponent")
                    player = true;
                if (name == "CombatActionComponent")
                    combat = value;
            }

            if (!player || combat == null)
                continue;
            if (Prop(combat, "IsStarted") is true)
                return true;
            try
            {
                return combat.GetType().GetMethod("TryStart")?.Invoke(combat, null) is true;
            }
            catch (System.Reflection.TargetInvocationException)
            {
                return false;
            }
        }

        return false;
    }

    static (CombatGear Gear, bool AmmoReady, int AmmoLeft, int StackLeft) ReadGear(object equipment)
    {
        foreach (var (_, slot) in Entries(Prop(equipment, "ActiveSlots") ?? Field(equipment, "_activeSlots")))
        {
            var equipped = Field(slot, "_equipped") ?? Prop(slot, "Equipped");
            var item = ItemOf(equipped);
            var weapon = WeaponOf(item);
            if (weapon == null)
                continue;
            var usesSpells = UsesSpells(Prop(weapon, "Type"));
            if (usesSpells)
                return (CombatGear.Spell, false, 0, 0);
            var required = Prop(weapon, "RequiredAmmoType");
            if (required != null)
            {
                var ammo = AmmoSlot(equipment, required);
                if (ammo == null)
                    return (CombatGear.Ammo, false, 0, 0);
                var qty = Field(ammo, "_quantity") is int n ? n : 0;
                return (CombatGear.Ammo, true, qty, 0);
            }

            var capability = ItemOf(equipped) == null ? null : Prop(equipped, "Equipment");
            var consumes = Prop(capability, "ConsumesOn") is IEnumerable list && list.Cast<object?>().Any(part => part != null);
            var counted = Prop(capability, "CanEquipQuantity") is true;
            if (counted && consumes)
            {
                var qty = Field(slot, "_quantity") is int n ? n : 0;
                return (CombatGear.Stack, false, 0, qty);
            }

            return (CombatGear.Plain, false, 0, 0);
        }

        return (CombatGear.Plain, false, 0, 0);
    }

    static object? AmmoSlot(object equipment, object ammoType)
    {
        foreach (var (key, slot) in Entries(Field(equipment, "_equippedAmmo")))
        {
            if (key == ammoType || Id(key) == Id(ammoType))
                return slot;
        }

        return null;
    }

    static (bool Ready, List<RuneStack> Runes) ReadRunes(object magic, object? bank)
    {
        var spell = Field(magic, "_selectedSpell") ?? Prop(magic, "SelectedSpell");
        if (spell == null)
            return (false, new List<RuneStack>());
        var costs = Prop(Prop(Prop(spell, "RuneStats"), "RuneCosts"), "Values");
        var runes = new List<RuneStack>();
        if (costs is IEnumerable nodes)
        {
            foreach (var node in nodes)
            {
                if (node == null)
                    continue;
                var quantity = Prop(node, "Value");
                var item = Prop(quantity, "Item");
                var need = Prop(quantity, "Quantity") is int n ? n : 0;
                var have = item == null || bank == null ? 0 : BankCount(bank, item);
                runes.Add(new RuneStack(need, have));
            }
        }

        return (true, runes);
    }

    static int BankCount(object bank, object item)
    {
        foreach (var (key, tab) in Entries(Prop(bank, "ItemTabLookup")))
        {
            if (key == item || Id(key) == Id(item))
                return QuantityIn(tab, item);
        }

        return 0;
    }

    static int QuantityIn(object tab, object item)
    {
        foreach (var (key, cache) in Entries(Prop(tab, "ItemLookup")))
        {
            if (key != item && Id(key) != Id(item))
                continue;
            if (Prop(cache, "Quantity") is int qty)
                return qty;
        }

        return 0;
    }

    static object? FindSlot(object loadouts, string loadoutId)
    {
        if (Prop(loadouts, "LoadoutDisplayOrder") is not IEnumerable order)
            return null;
        foreach (var slot in order)
        {
            if (slot != null && Id(Prop(slot, "Data")) == loadoutId)
                return Prop(slot, "Data");
        }

        return null;
    }

    static bool UsesSpells(object? weaponType)
    {
        if (Prop(weaponType, "Stances") is not IEnumerable stances)
            return false;
        foreach (var stance in stances)
        {
            if (Prop(Prop(stance, "CombatStyle"), "UsesSpells") is true)
                return true;
        }

        return false;
    }

    static object? WeaponOf(object? item) => Capability(item, "WeaponCapability");

    static bool HasFood(object item) => Capability(item, "FoodCapability") != null;

    static object? Capability(object? item, string typeName)
    {
        foreach (var (_, value) in Entries(Field(Field(item, "_capabilities"), "_values")))
        {
            if (value?.GetType().Name == typeName)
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

    static bool TryItem(object game, string id, out object item)
    {
        item = null!;
        var data = Prop(game, "Data");
        var type = game.GetType().Assembly.GetType("GamesByMalcs.Melvor2.Data.Items.Item");
        if (data == null || type == null)
            return false;
        var method = data.GetType().GetMethods().FirstOrDefault(candidate => candidate.Name == "TryGetObject" && candidate.IsGenericMethodDefinition && candidate.GetParameters().Length == 2);
        if (method == null)
            return false;
        var args = new object?[] { id, null };
        if (method.MakeGenericMethod(type).Invoke(data, args) is not true || args[1] == null)
            return false;
        item = args[1]!;
        return true;
    }

    static List<(object Key, object Value)> Entries(object? collection)
    {
        var found = new List<(object, object)>();
        if (collection is not IDictionary dictionary)
        {
            if (collection is IEnumerable pairs)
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

        foreach (DictionaryEntry entry in dictionary)
        {
            if (entry.Key != null && entry.Value != null)
                found.Add((entry.Key, entry.Value));
        }

        return found;
    }

    static IEnumerable<object> Components(object game)
    {
        foreach (var entity in Entities(game))
        {
            if (Prop(entity, "Components") is not IDictionary comps)
                continue;
            foreach (var value in comps.Values)
            {
                if (value != null)
                    yield return value;
            }
        }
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

    static string Id(object? value) => Prop(value, "Id") as string ?? "";

    static object? Prop(object? target, string name)
    {
        if (target == null)
            return null;
        try
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var property = type.GetProperty(name, flags | System.Reflection.BindingFlags.DeclaredOnly);
                if (property != null)
                    return property.GetValue(target);
            }

            return null;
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
        try
        {
            return target.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(target);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
