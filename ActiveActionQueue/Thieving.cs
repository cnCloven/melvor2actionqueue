namespace ActiveActionQueue;

public static class SkillStops
{
    public const string ThievingId = "MelvorBase:Thieving";

    public enum StopGroup
    {
        Infinite,
        Material,
        Thieving,
    }

    static readonly HashSet<string> Infinite = new(StringComparer.Ordinal)
    {
        "MelvorBase:Woodcutting",
        "MelvorBase:Mining",
        "MelvorBase:Fishing",
        "MelvorBase:Agility",
    };

    public static bool IsThieving(string? skillId) => skillId == ThievingId;

    public static StopGroup Group(string? skillId)
    {
        if (IsThieving(skillId))
            return StopGroup.Thieving;
        if (skillId != null && Infinite.Contains(skillId))
            return StopGroup.Infinite;
        return StopGroup.Material;
    }

    public static IReadOnlyList<string> Labels(string? skillId) => Group(skillId) switch
    {
        StopGroup.Thieving => ["等级", "次数", "耗尽"],
        StopGroup.Infinite => ["等级", "次数", "无限"],
        _ => ["消耗次数", "到达等级", "耗尽"],
    };

    public static StopSpec? TryBuild(string? skillId, string choice, string? digits)
    {
        var text = digits?.Trim() ?? "";
        switch (Group(skillId))
        {
            case StopGroup.Thieving:
                if (choice == "耗尽")
                    return new StopSpec { Kind = StopKind.Exhaust };
                if (choice == "等级" && int.TryParse(text, out var thiefLevel))
                    return new StopSpec { Kind = StopKind.Level, SkillId = skillId, Level = thiefLevel };
                if (choice == "次数" && int.TryParse(text, out var thiefCount))
                    return new StopSpec { Kind = StopKind.CraftCount, Count = thiefCount };
                return null;
            case StopGroup.Infinite:
                if (choice == "无限")
                    return new StopSpec { Kind = StopKind.Forever };
                if (choice == "等级" && int.TryParse(text, out var level))
                    return new StopSpec { Kind = StopKind.Level, SkillId = skillId, Level = level };
                if (choice == "次数" && int.TryParse(text, out var count))
                    return new StopSpec { Kind = StopKind.CraftCount, Count = count };
                return null;
            default:
                if (choice == "耗尽")
                    return new StopSpec { Kind = StopKind.Exhaust };
                if (choice == "消耗次数" && int.TryParse(text, out var consume))
                    return new StopSpec { Kind = StopKind.CraftCount, Count = consume };
                if (choice == "到达等级" && int.TryParse(text, out var reach))
                    return new StopSpec { Kind = StopKind.Level, SkillId = skillId, Level = reach };
                return null;
        }
    }
}

public readonly record struct ThievingMove(string? FoodId, bool Start, bool Done);

public static class ThievingFood
{
    public static bool Owns(PlanItem item)
        => item.Stop.Kind == StopKind.Exhaust && ActionAddress.Split(item.ActionId).SkillId == SkillStops.ThievingId;

    public static ThievingMove Next(PlanItem item, IReadOnlyList<FoodStack> foods, string? currentId, bool running)
    {
        if (!Owns(item))
            return new ThievingMove(null, false, false);
        var least = CombatRules.LeastFood(foods);
        if (least == null)
            return new ThievingMove(null, false, true);
        if (!running)
            return new ThievingMove(least, true, false);
        foreach (var food in foods)
        {
            if (food.Id == currentId && food.Quantity > 0)
                return new ThievingMove(null, false, false);
        }

        return new ThievingMove(least, false, false);
    }
}

public readonly record struct FoodFill(IReadOnlyList<string> Chosen, int Eats, bool FoodLeft);

public static class FoodRefill
{
    public static bool EatenUp(IReadOnlyList<FoodStack> foods, string? currentId)
    {
        if (string.IsNullOrEmpty(currentId))
            return false;
        foreach (var food in foods)
        {
            if (food.Id == currentId)
                return food.Quantity <= 0;
        }

        return true;
    }

    public static FoodFill Run(IReadOnlyList<FoodStack> foods, string? currentId, int hp, int maxHp, int healEach)
    {
        var bag = new List<FoodStack>(foods);
        if (!EatenUp(bag, currentId))
            return new FoodFill(Array.Empty<string>(), 0, true);

        var chosen = new List<string>();
        var eats = 0;
        for (var guard = 0; guard < 10000; guard++)
        {
            var least = CombatRules.LeastFood(bag);
            if (least == null)
                return new FoodFill(chosen, eats, false);
            if (least != currentId)
            {
                chosen.Add(least);
                currentId = least;
            }

            if (hp >= maxHp)
                return new FoodFill(chosen, eats, true);
            var index = bag.FindIndex(food => food.Id == currentId);
            bag[index] = bag[index] with { Quantity = bag[index].Quantity - 1 };
            eats++;
            if (healEach <= 0)
                return new FoodFill(chosen, eats, CombatRules.LeastFood(bag) != null || bag[index].Quantity > 0);
            hp = Math.Min(maxHp, hp + healEach);
        }

        return new FoodFill(chosen, eats, CombatRules.LeastFood(bag) != null);
    }
}
