using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public sealed class CombatStyleTests
{
    [Fact]
    public void OneStance_IsThatStyle_TwoStyles_AreNone()
    {
        Assert.Equal(CombatStyle.Melee, CombatStyle.OneStyle([CombatStyle.Melee]));
        Assert.Null(CombatStyle.OneStyle([CombatStyle.Melee, CombatStyle.Magic]));
        Assert.Null(CombatStyle.OneStyle(Array.Empty<string?>()));
    }

    [Fact]
    public void Counter_MagicBeatsMelee_MeleeBeatsRanged_RangedBeatsMagic()
    {
        Assert.Equal(CombatSlot.Magic, CombatStyle.Counter(CombatStyle.Melee));
        Assert.Equal(CombatSlot.Melee, CombatStyle.Counter(CombatStyle.Ranged));
        Assert.Equal(CombatSlot.Ranged, CombatStyle.Counter(CombatStyle.Magic));
    }

    [Fact]
    public void Fill_TakesFirstUnusedMatch_AndSkipsPagesWithoutAStyle()
    {
        var pages = new StylePage[]
        {
            new("p1", CombatStyle.Melee),
            new("p2", CombatStyle.Melee),
            new("p3", CombatStyle.Ranged),
            new("empty", null),
        };
        var board = StyleBoardFill.Fill(pages, StyleBoard.Untouched);
        Assert.Equal("p1", board.Melee.LoadoutId);
        Assert.Equal("p3", board.Ranged.LoadoutId);
        Assert.Null(board.Magic.LoadoutId);
        Assert.NotEqual("p2", board.Melee.LoadoutId);
        Assert.NotEqual("p2", board.Ranged.LoadoutId);
        Assert.NotEqual("p2", board.Magic.LoadoutId);
    }

    [Fact]
    public void EditedSlot_StaysWhenItsWeaponChangesStyle()
    {
        var picked = StyleBoardFill.Choose(StyleBoard.Untouched, CombatSlot.Melee, "p2");
        var pages = new StylePage[]
        {
            new("p1", CombatStyle.Melee),
            new("p2", CombatStyle.Ranged),
            new("p3", CombatStyle.Ranged),
        };
        var board = StyleBoardFill.Fill(pages, picked);
        Assert.Equal("p2", board.Melee.LoadoutId);
        Assert.True(board.Melee.Edited);
    }

    [Fact]
    public void ChoosingAUsedPage_ClearsTheOtherAndDoesNotRefillIt()
    {
        var pages = new StylePage[]
        {
            new("p1", CombatStyle.Melee),
            new("bow", CombatStyle.Ranged),
        };
        var filled = StyleBoardFill.Fill(pages, StyleBoard.Untouched);
        var picked = StyleBoardFill.Choose(filled, CombatSlot.Magic, "bow");
        var again = StyleBoardFill.Fill(pages, picked);
        Assert.Equal("bow", again.Magic.LoadoutId);
        Assert.Null(again.Ranged.LoadoutId);
        Assert.True(again.Ranged.Edited);
    }

    [Fact]
    public void MeleeOnlyFight_DoesNotNeedTheRangedSlot()
    {
        var board = new StyleBoard(new(null, false), new(null, false), new("magic3", false));
        Assert.Null(StyleFight.BlockReason([CombatStyle.Melee], board));
    }

    [Fact]
    public void Dungeon_MissingRangedSlot_SaysSo()
    {
        var board = new StyleBoard(new("melee1", false), new(null, false), new("magic3", false));
        var reason = StyleFight.BlockReason([CombatStyle.Melee, CombatStyle.Magic], board);
        Assert.Contains("远程", reason);
    }

    [Fact]
    public void MonsterWithTwoStyles_CannotStart()
    {
        var board = new StyleBoard(new("a", false), new("b", false), new("c", false));
        Assert.Equal("不止一种风格", StyleFight.BlockReason([null], board));
    }

    [Fact]
    public void NeededSlotSpent_Stops_UnusedSlotDoesNot_PlainMeleeIgnoresArrows()
    {
        var foods = new[] { new FoodStack("food", 3) };
        var magic = Stock(CombatGear.Spell);
        var rangedEmpty = Stock(CombatGear.Ammo) with { AmmoLeft = 0 };
        var melee = Stock(CombatGear.Plain) with { AmmoLeft = 0, Runes = new[] { new RuneStack(4, 0) } };
        var stocks = new Dictionary<CombatSlot, CombatStock>
        {
            [CombatSlot.Magic] = magic,
            [CombatSlot.Ranged] = rangedEmpty,
            [CombatSlot.Melee] = melee,
        };

        Assert.True(StyleFight.NeededSpent([CombatStyle.Magic], stocks));
        Assert.Equal(CombatAct.Stop, StyleFight.Open([CombatStyle.Magic], stocks, foods).Act);

        Assert.False(StyleFight.NeededSpent([CombatStyle.Melee], stocks));
        Assert.False(StyleFight.NeededSpent([CombatStyle.Ranged], stocks));
        Assert.Equal(CombatAct.Stop, StyleFight.Open([CombatStyle.Ranged], stocks, new[] { new FoodStack("food", 0) }).Act);
    }

    [Fact]
    public void Begin_IgnoresSavedLoadout_AndUsesTheCounterSlot()
    {
        var board = new StyleBoard(new("melee1", true), new("ranged2", true), new("magic3", true));
        var foods = new[] { new FoodStack("sushi", 3), new FoodStack("trout", 195) };
        var stocks = ReadyStocks();
        var order = CombatOrderPlanner.Begin("ranged2", CombatStyle.Melee, [CombatStyle.Melee], board, stocks, foods);
        Assert.Equal("magic3", order.LoadoutId);
        Assert.NotEqual("ranged2", order.LoadoutId);
        Assert.Equal("sushi", order.FoodId);
        Assert.True(order.Start);
        Assert.False(order.Done);
    }

    [Fact]
    public void Begin_AlreadySpentCounter_FinishesWithoutStarting()
    {
        var board = new StyleBoard(new("melee1", false), new("ranged2", false), new("magic3", false));
        var stocks = ReadyStocks();
        stocks[CombatSlot.Ranged] = Stock(CombatGear.Ammo) with { AmmoLeft = 0 };
        var order = CombatOrderPlanner.Begin(null, CombatStyle.Magic, [CombatStyle.Magic], board, stocks, new[] { new FoodStack("food", 3) });
        Assert.True(order.Done);
        Assert.False(order.Start);
        Assert.False(order.Pause);
    }

    [Fact]
    public void Begin_EmptyCounterSlot_PausesAndDoesNotFinish()
    {
        var board = new StyleBoard(new("melee1", false), new("ranged2", false), new(null, true));
        var order = CombatOrderPlanner.Begin(null, CombatStyle.Melee, [CombatStyle.Melee], board, ReadyStocks(), new[] { new FoodStack("food", 3) });
        Assert.True(order.Pause);
        Assert.False(order.Done);
        Assert.False(order.Start);
        Assert.Contains("魔法", order.Reason);
    }

    [Fact]
    public void Next_SwapsWhenStyleChanges_WithoutTouchingFood()
    {
        var board = new StyleBoard(new("melee1", false), new("bow", false), new("magic3", false));
        var foods = new[] { new FoodStack("sushi", 3) };
        var changed = CombatOrderPlanner.Next(CombatStyle.Melee, CombatStyle.Magic, [CombatStyle.Melee, CombatStyle.Magic], board, ReadyStocks(), foods, "sushi");
        Assert.Equal("bow", changed.LoadoutId);
        Assert.Null(changed.FoodId);
        Assert.True(changed.Start);
        Assert.False(changed.Pause);

        var same = CombatOrderPlanner.Next(CombatStyle.Melee, CombatStyle.Melee, [CombatStyle.Melee, CombatStyle.Magic], board, ReadyStocks(), foods, "sushi");
        Assert.Null(same.LoadoutId);
        Assert.False(same.Start);
    }

    [Fact]
    public void InterruptedSwap_DoesNotPause_AndSpentSlotFinishes()
    {
        var held = CombatOrderPlanner.InterruptedSwap(false);
        Assert.False(held.Pause);
        Assert.False(held.Done);
        Assert.False(held.Start);
        var restarted = CombatOrderPlanner.InterruptedSwap(true);
        Assert.False(restarted.Pause);
        Assert.True(restarted.Start);

        var board = new StyleBoard(new("melee1", false), new("bow", false), new("magic3", false));
        var stocks = ReadyStocks();
        stocks[CombatSlot.Ranged] = Stock(CombatGear.Ammo) with { AmmoLeft = 0 };
        var order = CombatOrderPlanner.Next(CombatStyle.Melee, CombatStyle.Melee, [CombatStyle.Melee, CombatStyle.Magic], board, stocks, new[] { new FoodStack("sushi", 3) }, "sushi");
        Assert.True(order.Done);
        Assert.False(order.Pause);
    }

    [Fact]
    public void Page_FillsThreeSlots_KeepsAnEdit_AndAddsOnlyWhenTheCounterExists()
    {
        var catalog = new CombatCatalogFile
        {
            Loadouts =
            {
                new CombatLoadoutFile { Id = "p1", Name = "一", Style = CombatStyle.Melee },
                new CombatLoadoutFile { Id = "p2", Name = "二", Style = CombatStyle.Melee },
                new CombatLoadoutFile { Id = "bow", Name = "弓", Style = CombatStyle.Ranged },
            },
            Areas =
            {
                new CombatAreaFile
                {
                    Id = "area",
                    Name = "农场",
                    Monsters =
                    {
                        new CombatMonsterFile { Id = "slime", Name = "史莱姆", CombatLevel = 2, Style = CombatStyle.Melee },
                        new CombatMonsterFile { Id = "mage", Name = "法师", CombatLevel = 8, Style = CombatStyle.Magic },
                    },
                },
            },
        };
        var shown = CombatPageEditor.Shown(catalog, StyleBoard.Untouched);
        Assert.Equal("p1", shown.Melee.LoadoutId);
        Assert.Equal("bow", shown.Ranged.LoadoutId);
        Assert.Null(shown.Magic.LoadoutId);

        var picked = CombatPageEditor.Choose(catalog, shown, CombatSlot.Melee, "p2");
        var refreshed = CombatPageEditor.Shown(catalog, picked);
        Assert.Equal("p2", refreshed.Melee.LoadoutId);

        var plan = new QueuePlan();
        var emptyRanged = new StyleBoard(new("p1", true), new(null, true), new("magic3", true));
        var blocked = CombatPageEditor.TryAdd(plan, catalog, emptyRanged, "area", "mage");
        Assert.False(blocked.Ok);
        Assert.Contains("远程", blocked.Error);
        Assert.Empty(plan.Items);

        var magic = refreshed.With(CombatSlot.Magic, new SlotChoice("magic3", true));
        catalog.Loadouts.Add(new CombatLoadoutFile { Id = "magic3", Name = "魔法3", Style = CombatStyle.Magic });
        var added = CombatPageEditor.TryAdd(plan, catalog, magic, "area", "slime");
        Assert.True(added.Ok);
        var item = added.Plan!.Items.Single();
        Assert.Equal("area", item.AreaId);
        Assert.Equal("slime", item.ActionId);
        Assert.Null(item.LoadoutId);
        Assert.Equal(StopKind.Exhaust, item.Stop.Kind);
        Assert.Equal("农场 > 史莱姆", CombatPageEditor.Describe(catalog, item.AreaId, item.ActionId));
    }

    [Fact]
    public void Places_GroupByFirstCategory_KeepMapOrder_AndSortTargetsByLevel()
    {
        var catalog = CombatFiles.Build(
            [],
            [
                new CombatAreaFile { Id = "quest", Name = "某任务", Category = "任务" },
                new CombatAreaFile
                {
                    Id = "farm",
                    Name = "农场",
                    Category = "战斗区域",
                    Monsters =
                    {
                        new CombatMonsterFile { Id = "high", Name = "高", CombatLevel = 8 },
                        new CombatMonsterFile { Id = "low", Name = "低", CombatLevel = 2 },
                    },
                },
                new CombatAreaFile { Id = "coast", Name = "海岸", Category = "战斗区域" },
                new CombatAreaFile { Id = "slayer", Name = "某屠杀", Category = "屠杀区域" },
                new CombatAreaFile
                {
                    Id = "camp",
                    Name = "营地",
                    Category = "标准地牢",
                    Dungeon = true,
                    Monsters = { new CombatMonsterFile { Id = "g", Name = "哥布林", CombatLevel = 1, Style = CombatStyle.Melee } },
                },
            ]);
        Assert.Equal(new[] { "任务", "战斗区域", "屠杀区域", "标准地牢" }, CombatPageEditor.Categories(catalog));
        Assert.Equal(new[] { "农场", "海岸" }, CombatPageEditor.Maps(catalog, "战斗区域").Select(area => area.Name).ToArray());
        Assert.Equal(new[] { "low", "high" }, CombatPageEditor.Maps(catalog, "战斗区域")[0].Monsters.Select(monster => monster.Id).ToArray());
        var dungeon = CombatPageEditor.Maps(catalog, "标准地牢").Single();
        Assert.True(dungeon.Dungeon);
        var added = CombatPageEditor.TryAdd(new QueuePlan(), catalog, new StyleBoard(new("a", true), new("b", true), new("c", true)), dungeon.Id, null);
        Assert.True(added.Ok);
        Assert.Equal(StopKind.Exhaust, added.Plan!.Items.Single().Stop.Kind);
        Assert.Equal(dungeon.Id, added.Plan.Items.Single().ActionId);

        var running = new QueuePlan
        {
            Started = true,
            Index = 1,
            Items =
            {
                new PlanItem { ActionId = "done", Stop = new StopSpec { Kind = StopKind.Forever } },
                new PlanItem { ActionId = "now", Stop = new StopSpec { Kind = StopKind.Forever } },
            },
        };
        var board = new StyleBoard(new("a", true), new("b", true), new("c", true));
        var front = CombatPageEditor.TryAdd(running, catalog, board, dungeon.Id, null, atFront: true);
        Assert.True(front.Ok, front.Error);
        Assert.Equal(0, front.Plan!.Index);
        Assert.True(front.Plan.Started);
        Assert.False(front.Plan.Paused);
        Assert.Equal(dungeon.Id, front.Plan.Items[0].ActionId);
        Assert.Equal(new[] { "done", "now" }, front.Plan.Items.Skip(1).Select(item => item.ActionId).ToArray());
        Assert.Equal(1, running.Index);
        Assert.Equal(2, running.Items.Count);
    }

    [Fact]
    public void Shell_ShowsOnePageAtATime()
    {
        Assert.Equal(new[] { ShellPage.Queue, ShellPage.Farm, ShellPage.Combat }, Enum.GetValues<ShellPage>());
        Assert.True(ShellPages.Visible(ShellPage.Combat, ShellPage.Combat));
        Assert.False(ShellPages.Visible(ShellPage.Combat, ShellPage.Queue));
        Assert.False(ShellPages.Visible(ShellPage.Queue, ShellPage.Combat));
        Assert.True(ShellPages.Visible(ShellPage.Farm, ShellPage.Farm));
        Assert.False(ShellPages.Visible(ShellPage.Farm, ShellPage.Queue));
    }

    static Dictionary<CombatSlot, CombatStock> ReadyStocks() => new()
    {
        [CombatSlot.Melee] = Stock(CombatGear.Plain),
        [CombatSlot.Ranged] = Stock(CombatGear.Ammo),
        [CombatSlot.Magic] = Stock(CombatGear.Spell),
    };

    static CombatStock Stock(CombatGear gear) => new(
        gear,
        AmmoReady: true,
        AmmoLeft: 10,
        StackLeft: 10,
        SpellReady: true,
        Runes: new[] { new RuneStack(4, 10) },
        "food",
        new[] { new FoodStack("food", 3) });
}
